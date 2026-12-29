using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Dual-screen for the AYN Thor (native GPU blit, GLES3). Three private/empty Unity layers are
// taken over and rendered by dedicated cameras into one RenderTexture, which libhkgpu blits onto a
// second EGL window surface on the bottom panel:
//   hudLayer(6) -> persistent HUD (Hud Canvas) + menu logo, drawn by hudCam2 (bottom, 75% top-left)
//   effectsLayer(7) -> focus-heal particles + the black fade, drawn by effectsCam (100%)
//   ATTR_LAYER(3) -> the bottom-screen COMPANION, drawn by attrCam
// Dialogue, tutorials, prompts, lore and credits are never moved: they stay on the main screen.
// The three private layers are stripped from every on-screen camera EVERY frame so nothing leaks to
// the main display (also keeps the menu logo off the main screen during the intro). Live-tunable
// values come from hkds_layout.json in persistentDataPath (hot-reloads; see HKLayout.cs).
//
// The class is a `partial` split by concern (all parts share one instance's private fields; ownership is by
// placement — a field lives in the file that owns its lifecycle):
//   HKDualScreen.cs                  [M]  MAIN GAME: MonoBehaviour lifecycle, Boot, the per-frame Tick() ORCHESTRATOR,
//                                         config load/hot-reload, aux/input bridge pushes, inventory-button toggle,
//                                         L3+R3 combo, HK HUD re-layer, heal splash routing, hero halo.
//   HKDualScreen.Bottom.Layering.cs  [B1] BOTTOM SCREEN: the bottom cameras, private layers, dual-screen toggle,
//                                         pause gate, fade observation.
//   HKDualScreen.Shell.cs            [B2] the shared DsShell lower screen (pages in src/lower): build, touch,
//                                         idle/pause/visibility, header band for the live HUD.
//   HKDualScreen.Bottom.Hud.cs       [B3] hudCam2 mirror of HK's masks/soul/geo.
//   HKDualScreen.Bottom.NativeHud.cs [B3] the live HUD's fit into the shell's header band.
//   HKDualScreen.Util.cs             [U]  shared helpers (find/layer).
public partial class HKDualScreen : MonoBehaviour
{


    HKLayout cfg = new HKLayout();

    bool wired;

    bool bgShow;

    readonly Dictionary<Transform, Vector3> healBase = new Dictionary<Transform, Vector3>();  // heal-fx clone -> base pos

    readonly List<Transform> healDead = new List<Transform>(); // scratch for pruning destroyed clones

    int cfgTick; long cfgMtime, cfgBadMtime;                    // config hot-reload throttle; cfgBadMtime = last mtime that failed to parse (log once per bad version)

    readonly DsCompanion companion = new DsCompanion();   // L3+R3, over the config and across its hot-reloads


    readonly WaitForEndOfFrame _eof = new WaitForEndOfFrame();   // cached yield object (per-frame `new` is a GC alloc)

    // GameCameras.instance / GameManager.instance log an error every time their
    // singleton has not been created yet. The launcher/title startup path can
    // legitimately run HKDualScreen before those scene owners exist, so cache
    // them through Unity's silent scene lookup and do no HUD work until both
    // are ready. Unity's destroyed-object null semantics automatically re-arm
    // discovery if either owner is ever replaced.
    GameCameras resolvedGameCameras;
    GameManager resolvedGameManager;

    bool TryResolveSceneManagers(out GameCameras cameras, out GameManager manager)
    {
        if (resolvedGameCameras == null)
            resolvedGameCameras = UnityEngine.Object.FindFirstObjectByType<GameCameras>();
        if (resolvedGameManager == null)
            resolvedGameManager = UnityEngine.Object.FindFirstObjectByType<GameManager>();
        cameras = resolvedGameCameras;
        manager = resolvedGameManager;
        return cameras != null && manager != null;
    }

    // ---- focus-heal splash: route "HP Up Particles(Clone)" to the bottom -----------------------
    // The mask-fill splash is "HP Up Particles(Clone)" (ParticleSystems "Max Up 1/2"), instantiated
    // on layer 5 OUTSIDE the HUD each heal, so it gets stuck at the top-left of the main screen. Its
    // particles default to World simulation space (ignore the transform) and HK re-drives its
    // position every frame. Fix: switch the systems to Local space, then PIN base+offset every frame
    // (overriding HK) so cfg.healOffX/Y/Scale place it on the bottom, on the healed mask.
    int healFind;

    void RouteHealParticles()
    {
        if (cfg.routeHudFx != 1 || ShowTopHud) return;
        // Pin tracked clones EVERY frame (HK re-drives their position) + prune destroyed ones. Cheap:
        // the dict holds ~1 entry, and is empty except during the ~1s heal effect.
        if (healBase.Count > 0)
        {
            healDead.Clear();
            foreach (var k in healBase.Keys) if (k == null) healDead.Add(k);
            for (int i = 0; i < healDead.Count; i++) healBase.Remove(healDead[i]);
            foreach (var kv in healBase)
            {
                var root = kv.Key;
                if (root == null) continue;
                root.position = kv.Value + new Vector3(cfg.healOffX, cfg.healOffY, 0f);
                if (root.gameObject.layer != effectsLayer) RouteToLayer(root, effectsLayer);
            }
        }
        // Catch a NEW clone only every 6th frame: GameObject.Find walks all active scene objects and
        // (on the common no-heal frame) returns null only after a full traversal — doing that every
        // frame is the lag. Every ~6 frames (~100ms) still catches the ~1s effect before it's visible.
        if ((healFind++ % 6) != 0) return;
        var found = GameObject.Find("HP Up Particles(Clone)");
        if (found == null || healBase.ContainsKey(found.transform)) return;
        var t = found.transform;
        // fix(171): HK spawns a NEW clone per heal and the previous one can still be alive, so
        // GameObject.Find (first match only) kept returning the already-tracked clone and every
        // heal after the first was never routed — it played on the MAIN screen [user]. Renaming a
        // tracked clone makes the next Find return the NEXT untracked one. Safe: no HK script
        // looks this object up by name (decomp-checked; it's referenced by the spawner directly).
        found.name = "HP Up Particles(HKDS)";
        var systems = t.GetComponentsInChildren<ParticleSystem>(true);
        for (int i = 0; i < systems.Length; i++)
        {
            var main = systems[i].main;
            if (main.simulationSpace != ParticleSystemSimulationSpace.Local)
            {
                main.simulationSpace = ParticleSystemSimulationSpace.Local;  // follow the transform
                systems[i].Clear(true); systems[i].Play(true);               // re-emit in local space
            }
        }
        healBase[t] = t.position;
        if (cfg.healScale != 1f) t.localScale *= cfg.healScale;
        RouteToLayer(t, effectsLayer);
        Dbg($"HKDS heal-fx base=({t.position.x:F1},{t.position.y:F1})");
    }

    void SyncBgCapture(GameCameras gc)
    {
        // The canonical gameplay shell is opaque black. bgShow remains the
        // gameplay/title authority used by LogoTick, not a capture switch.
        if (clearCam != null) clearCam.clearFlags = CameraClearFlags.SolidColor;
    }

    static bool started;

    // Idempotent: the companion is created either at process start (data already good) or the
    // moment the hub hands over to the game. Both paths land here so neither can double-create it.
    public static HKDualScreen EnsureStarted()
    {
        if (started && activeInstance != null) return activeInstance;
        started = true;
        var go = new GameObject("HKDualScreen");
        DontDestroyOnLoad(go);
        activeInstance = go.AddComponent<HKDualScreen>();
        return activeInstance;
    }
    static HKDualScreen activeInstance;


    // Config hot-reload: check the file's mtime a few times a second and only re-parse on change
    // (avoids per-frame disk I/O + GC while keeping the adb-push live-tuning workflow).
    void LoadConfig(bool force)
    {
        if (!force && (cfgTick++ % 20) != 0) return;
        try
        {
            string p = Path.Combine(Application.persistentDataPath, "hkds_layout.json");
            if (!File.Exists(p)) return;
            long mt = File.GetLastWriteTimeUtc(p).ToFileTimeUtc();
            if (mt == cfgMtime && !force) return;
            // Parse into a TEMP and only then commit cfg + cfgMtime. Previously cfgMtime was advanced BEFORE the parse,
            // so a half-written / truncated / empty file (adb push mid-write, bad edit) threw, was swallowed, and the
            // mtime gate then rejected that same file forever -> hot-reload silently WEDGED until the file was touched
            // again. (JsonUtility.FromJson("") THROWS rather than returning null, so the old `?? new HKLayout()` guard
            // never helped.) Now a bad file keeps the previous config and is retried on the next tick.
            string txt = File.ReadAllText(p);
            if (string.IsNullOrWhiteSpace(txt)) return;   // mid-write / empty -> retry next tick, keep cfgMtime
            // Overlay the file onto a fully initialized layout. FromJson<T>
            // zeroes fields omitted by a partial tuning file on this IL2CPP
            // runtime, despite HKLayout's field initializers; that can turn a
            // harmless {"debug":1} edit into a collapsed/disabled companion.
            HKLayout parsed = new HKLayout();
            try { JsonUtility.FromJsonOverwrite(txt, parsed); }
            catch (Exception pe)
            {
                if (mt != cfgBadMtime) { cfgBadMtime = mt; Debug.Log($"HKDS cfg parse error (keeping previous config, will retry): {pe.Message}"); }   // once per bad file version, not 3x/s
                return;
            }
            cfg = parsed; cfgMtime = mt;
            LogUnknownConfigKeys(txt);
        }
        catch (Exception e) { Debug.Log($"HKDS cfg error {e.Message}"); }
    }

    // Unknown-key audit: JsonUtility silently IGNORES keys that don't match an HKLayout field, so a stale/renamed key
    // in hkds_layout.json is an invisible no-op (the deployed file already carried 7 such keys). Log them once per
    // reload so a live-tuning edit that "does nothing" is diagnosable, and so pruned keys can be cleaned out.
    static HashSet<string> _cfgFieldNames;

    static void LogUnknownConfigKeys(string json)
    {
        try
        {
            if (_cfgFieldNames == null)
            {
                _cfgFieldNames = new HashSet<string>();
                foreach (var f in typeof(HKLayout).GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public)) _cfgFieldNames.Add(f.Name);
            }
            var unknown = new List<string>();
            // top-level keys only: `"name"` followed by optional whitespace and ':' (values are flat scalars/strings)
            foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(json, "\"([A-Za-z_][A-Za-z0-9_]*)\"\\s*:"))
            { var k = m.Groups[1].Value; if (!_cfgFieldNames.Contains(k) && !unknown.Contains(k)) unknown.Add(k); }
            if (unknown.Count > 0) Debug.Log($"HKDS cfg unknown keys ({unknown.Count}, ignored): {string.Join(", ", unknown)}");
        }
        catch { }
    }

    IEnumerator Start()
    {
        while (transport == null && !directDisplayShuttingDown) yield return null;
        if (directDisplayShuttingDown) yield break;
        LoadConfig(true);
        SetupBottomCameras();
        // One-shot GPU capability report (asset-pipeline planning: can this device use the PC's DXT/BC textures
        // directly, or must the OBB stay ASTC?). One log line at boot, debug-independent.
        try
        {
            Debug.Log("HKDS texcaps DXT1=" + SystemInfo.SupportsTextureFormat(TextureFormat.DXT1)
                    + " DXT5=" + SystemInfo.SupportsTextureFormat(TextureFormat.DXT5)
                    + " BC4=" + SystemInfo.SupportsTextureFormat(TextureFormat.BC4)
                    + " BC7=" + SystemInfo.SupportsTextureFormat(TextureFormat.BC7)
                    + " ASTC6x6=" + SystemInfo.SupportsTextureFormat(TextureFormat.ASTC_6x6)
                    + " gpu='" + SystemInfo.graphicsDeviceName + "' api=" + SystemInfo.graphicsDeviceType);
        }
        catch { }

        // ONE per-frame orchestrator. The body lives in Tick() so it can be try/caught: C# forbids `yield` inside a
        // try that has a catch, and before this a single uncaught exception (destroyed attrCam on scene reload, a
        // dead TMP in frameTabs, a clone destroyed mid-frame...) terminated the coroutine PERMANENTLY -> HUD mirror,
        // backdrop, companion AND the native blit all stopped for the rest of the session with no recovery.
        while (!directDisplayShuttingDown)
        {
            try
            {
                if (directDisplayRestorePending)
                    RetryPendingDirectDisplayRestore();
                else
                    Tick();
            }
            catch (Exception e) { TickError(e); }
            yield return _eof;   // PERF: cached; `new WaitForEndOfFrame()` every frame is a GC alloc
        }
    }

    // Rate-limited error reporter for Tick(): first occurrence of a distinct message immediately, then at most one
    // line per 5 s, so a permanently-broken frame doesn't flood logcat but is never silent either.
    string _lastTickErr; float _nextTickErrLog; int _tickErrN;

    void TickError(Exception e)
    {
        _tickErrN++;
        string msg = e.GetType().Name + ": " + e.Message;
        if (msg != _lastTickErr || Time.unscaledTime >= _nextTickErrLog)
        {
            _lastTickErr = msg; _nextTickErrLog = Time.unscaledTime + 5f;
            Debug.Log($"HKDS tick err #{_tickErrN} {msg}\n{e.StackTrace}");
        }
    }

    // The per-frame body (runs at end-of-frame from the Start() coroutine). This is the ORCHESTRATOR. ORDER MATTERS:
    //   dsOn before the camera enables; the HUD framing before ShellTick.
    void Tick()
    {
        LoadConfig(false);
        GameCameras gc;
        GameManager gm;
        if (!TryResolveSceneManagers(out gc, out gm)) { RestoreHudCameraState(); HideShell(); return; }
        ValidateHudCameraState(gc);
        HkJoystick.Tick();

        bool paused = false;
        // As Silksong: pause-owned Options menus keep UIState.PAUSED even where
        // the manager's own pause flag does not cover them.
        try { paused = gm.IsGamePaused() || (gm.ui != null && gm.ui.uiState == GlobalEnums.UIState.PAUSED); } catch { }

        bool invOpen = PollInventoryToggle(gc, paused);   // M : invBtn toggle + is-inventory-open
        PollCompanionCombo();                             // M : L3+R3 runtime companion toggle
        bool dsOn = ApplyDualScreenToggle();              // B1: dual-screen master + camera enables (BEFORE companionOn)
        // Display loss, pause teardown, or a product toggle has already run
        // SetTransportActive(false), which restores the live HUD and every
        // routed overlay. Stop here so none of the bottom-screen hooks can
        // route those objects again while transport is inactive.
        if (!dsOn) { RestoreHudCameraState(); HideShell(); return; }
        bool companionOn = companion.On(cfg.companion == 1);

        bgShow = gc != null && gc.hudCanvas != null && gc.hudCanvas.transform.gameObject.activeInHierarchy && !paused && !invOpen;
        bool hudFadedInGameplay = HudFadedInGameplay(gc);   // B1: HK faded its HUD (lore tablet / cutscene) -> hide companion

        bool atMenu = false; try { atMenu = gm.gameState == GlobalEnums.GameState.MAIN_MENU; } catch { }
        StripPrivateLayers(gc, atMenu);     // B1: keep the 3 private layers off every on-screen camera
        if (atMenu) RestoreHudCameraState();
        // QUIT-TO-MENU is the session boundary: the next save starts fresh on the Map page
        // with its own data and any language chosen in the menu.
        if (atMenu && !wasAtMenu && shell != null) { DisposeShell(); Dbg("HKDS session reset: quit-to-menu -> shell rebuilt on next use"); }
        wasAtMenu = atMenu;

        ApplyLowerPauseGate(gc, paused); // B1: paused gameplay roles stay hidden
        if (!paused && !atMenu && gc != null && gc.hudCamera != null)
        {
            var src = gc.hudCamera;
            bool dsOff = cfg.dualScreen == 0;
            if (dsOff)
            {
                if (routedLayers.Count > 0) { RestoreRoutedLayers(); Dbg("HKDS dual-screen OFF -> routed objects returned to the main screen"); }
                FixWipedTilemap();
            }
            else { RouteHealParticles(); FixWipedTilemap(); }
            SyncBgCapture(gc);        // black shell; never construct or render a second scenery camera
            ApplyMainFocusLift();      // M : lift the REAL inventory's Focus+3-spells cluster
            if (invOpen) FixEmptyCounterDetail();   // M : mask-shard / vessel counters with 0 found: informative *_0 keys
            // The live HUD draws in the shell's header band; with the companion off it keeps that band alone.
            bool hudBlocked = (companionOn && !shellHudWanted) || !shellHudDestinationValid;
            FrameHudCams(src, hudBlocked);   // B3: hudCam2 (HUD in the header) + effectsCam framing
            SyncBottomFade();          // B1: mirror the main screen's CameraFade (room/death/cutscene dims) onto the bottom
            if (!wired) { Dbg($"HKDS wired (direct display) hud={hudLayer} effects={effectsLayer}"); wired = true; }
            ApplyHalo();
        }
        else
        {
            if (hudCam2 != null) hudCam2.cullingMask = 0;   // menu/intro/pause: the shell is blank
        }

        ShellTick(gm, paused, companionOn, hudFadedInGameplay);
    }

    // [M] Inventory: (a) toggle it from a chosen button — HK's openInventory (InControl Select/View/Back)
    // never reaches the Thor pad and HK exposes no rebind; (b) track whether it's open so the
    // bottom screen goes to black+logo (like pause) while it's up. Returns invOpen.
    bool PollInventoryToggle(GameCameras gc, bool paused)
    {
        bool invOpen = false;
        try
        {
            var g = GameManager.instance;
            var invFsm = g != null ? g.inventoryFSM : null;
            if (invFsm != null)
            {
                string invState = invFsm.ActiveStateName;
                invOpen = invState != "Closed";
                if (gc != null && !paused && cfg.invBtn >= 0 && cfg.invBtn <= 19 &&
                    Input.GetKeyDown(HkJoystick.Button(cfg.invBtn)))
                {
                    // Native toggle. Open: "BUTTON PRESSED" (what Closed's own listener raises).
                    // Close: "CLOSE" — the event both openInventory AND B/menuCancel raise; it routes
                    // through the FSM's "Regain Control" state, which calls HeroController.RegainControl()
                    // so hero input is restored. (The old INVENTORY CANCEL path hit "R Lock Close" /
                    // "Regain Control 2", which restore timeScale but NOT input → dead pad.) CLOSE is only
                    // handled in "Opened" and BUTTON PRESSED in "Closed"; mid-transition presses are
                    // ignored, which avoids dropped or duplicated toggles. (InjectCancelFrames B-press is
                    // kept in HKInputDebug as a labeled fallback but no longer the primary path.)
                    if (invState == "Closed") invFsm.SendEvent("BUTTON PRESSED");
                    else if (invState == "Opened") invFsm.SendEvent("CLOSE");
                }
            }
        }
        catch (Exception e) { Debug.Log($"HKDS inv err {e.Message}"); }
        return invOpen;
    }

    // [M] Gamepad toggle for the companion (Android 13 blocks editing the on-device config without
    // adb): hold L3+R3 to flip it on/off. This runtime override survives config hot-reloads and
    // doubles as an escape hatch if the companion render misbehaves.
    void PollCompanionCombo()
    {
        bool combo = Input.GetKey(HkJoystick.Button(8)) && Input.GetKey(HkJoystick.Button(9));
        if (companion.Poll(combo, cfg.companion == 1))
            Debug.Log($"HKDS companion {(companion.On(true) ? "ON" : "OFF")} (L3+R3)");
    }

    // [M] Move the whole top-left HUD anchor (Anchor TL, two levels above Hud Canvas) onto the
    // private lower-display HUD layer while direct display owns it. Product/transport teardown explicitly
    // requests restoration to the original upper UI layer.
    void RelayerHud(GameCameras gc, bool restoreToUpperDisplay, bool suppressForPause = false)
    {
        ValidateHudCameraState(gc);
        if (restoreToUpperDisplay) RestoreHudCameraState();
        if (gc.hudCanvas != null)
        {
            var hudRoot = gc.hudCanvas.transform;
            if (hudRoot.parent != null && hudRoot.parent.parent != null)
                hudRoot = hudRoot.parent.parent;   // Anchor TL (fallback: Hud Canvas)
            // A replaced live root belongs to native upper UI again, not the lower role it last used.
            if (hudRootApplied != null && hudRootApplied != hudRoot)
                SetLayerRecursive(hudRootApplied, UI_LAYER);
            // Pause keeps the live HUD on hudLayer; ApplyLowerPauseGate culls it from hudCam2.
            // Product/transport restoration returns this subtree to the original upper UI layer.
            // New resident children are handled by the bounded structural-edge cache,
            // not an unchanged-gameplay periodic hierarchy walk.
            int wantLayer = restoreToUpperDisplay ? UI_LAYER : hudLayer;
            if (wantLayer != hudLayerApplied || hudRoot != hudRootApplied)
            { SetLayerRecursive(hudRoot, wantLayer); hudLayerApplied = wantLayer; hudRootApplied = hudRoot; }
            PreserveNativeHudVignette(hudRoot);
        }
    }
    int hudLayerApplied = -1; Transform hudRootApplied;   // RelayerHud change-detect

    bool tilemapCheckPending;   // armed by any scene transition; one post-arrival check per transition (edge-based, NOT
    int tilemapFixDelay;        // scene-name-based: a dreamgate reloads the SAME scene, so names never change)

    // Dreamgate teleports reload the CURRENT scene: for a moment two copies of it are loaded, and when the old copy
    // unloads, tk2dTileMap.OnDestroy's mesh cleanup (SpriteChunk.DestroyGameData -> DestroyMesh) takes the surviving
    // scene's chunk RENDER meshes with it — zero-vertex "Scenemap" chunks, so the flat ground fill vanishes and the
    // backdrop shows through below the floor. Collider meshes are separate objects and survive (floor stays solid).
    // Proven by renderer-dump diff 2026-08-17: clean Chunk 0 1/0 2 bounds y 0..32 -> bugged y 0..0 / missing.
    // No game code calls Build() at runtime and the DLL can't be patched, so: detect empty chunks after every
    // transition settles and rebuild in place via the public tk2dTileMap.Build(ForceBuild) (regenerates render +
    // collider data from the tilemap's serialized `data` + `spriteCollection`; heals identically to a room change).
    void FixWipedTilemap()
    {
        try
        {
            var g = GameManager.instance; if (g == null) return;
            bool settled = false;
            try { settled = !g.IsInSceneTransition && g.gameState == GlobalEnums.GameState.PLAYING; } catch { }
            if (!settled) { tilemapCheckPending = true; tilemapFixDelay = 20; return; }
            if (!tilemapCheckPending) return;
            if (tilemapFixDelay-- > 0) return;                     // ~1/3 s after PLAYING so the load fully settles
            tilemapCheckPending = false;
            tk2dTileMap tm = null; try { tm = g.tilemap; } catch { }
            if (tm == null || tm.renderData == null) return;
            var mfs = tm.renderData.GetComponentsInChildren<MeshFilter>(false);
            int alive = 0; bool wiped = false;
            for (int i = 0; i < mfs.Length; i++)
            {
                var m = mfs[i] != null ? mfs[i].sharedMesh : null;
                if (m == null) continue;                           // destroyed mesh reads fake-null
                alive++;
                if (m.vertexCount == 0) { wiped = true; break; }   // alive but cleared
            }
            if (!wiped && mfs.Length > 0 && alive == 0) wiped = true;   // filters exist, every mesh destroyed
            if (!wiped) return;
            try { tm.Build(tk2dTileMap.BuildFlags.ForceBuild); }
            catch (Exception be) { Debug.Log("HKDS tilemap rebuild err " + be.Message); return; }
            // verify: did the rebuild actually restore vertices? (Build no-ops if data/spriteCollection are gone)
            int verts = 0;
            var mfs2 = tm.renderData != null ? tm.renderData.GetComponentsInChildren<MeshFilter>(false) : null;
            if (mfs2 != null) for (int i = 0; i < mfs2.Length; i++) { var m = mfs2[i] != null ? mfs2[i].sharedMesh : null; if (m != null) verts += m.vertexCount; }
            Debug.Log("HKDS tilemap chunks were wiped (dreamgate reload) -> ForceBuild, verts now " + verts);
        }
        catch (Exception e) { WarnOnce("tilemap fix", e); }
    }

    // ---- hero light / halo (all config-gated; default config leaves HK's light untouched) -------
    Transform heroLight;

    Vector3 haloBaseScale = Vector3.one;

    bool haloCaptured;

    Sprite haloGlowSprite;

    int idleScan, darkTries; Camera darknessCam; bool darkSearched;

    void ApplyHalo()
    {
        try
        {
            bool tick = (idleScan++ % 20) == 0;
            if (cfg.killIdleGlow == 1 && tick)
            {
                var ig = GameObject.Find("Idle Glow");
                if (ig != null && ig.activeSelf) ig.SetActive(false);
            }
            // THE ring: the Knight's own "white_light_donut" ring-shaped light sprites.
            if (cfg.killDonut == 1 && tick)
            {
                var d1 = GameObject.Find("white_light_donut");
                if (d1 != null && d1.activeSelf) d1.SetActive(false);
                var d2 = GameObject.Find("white_light_donut2");
                if (d2 != null && d2.activeSelf) d2.SetActive(false);
            }
            // Dark-room "lit bubble" = HK's Darkness Camera (black overlay masked by the hero light).
            if (darknessCam == null && !darkSearched && tick)
            {
                var dc = GameObject.Find("Darkness Camera");
                if (dc != null) darknessCam = dc.GetComponent<Camera>();
                else if (++darkTries >= 30) darkSearched = true;   // ~10 min of 20-frame ticks without it -> stop the global Find (was: forever; darkSearched was never set)
            }
            if (darknessCam != null)
            {
                bool want = cfg.killDarkness != 1;
                if (darknessCam.enabled != want) darknessCam.enabled = want;
            }

            if (heroLight == null)
            {
                var go = GameObject.FindGameObjectWithTag("HeroLightMain");
                if (go != null) { heroLight = go.transform; haloBaseScale = heroLight.localScale; haloCaptured = true; }
            }
            // haloAlpha < 0 => leave HK's DEFAULT hero light untouched.
            if (heroLight != null && haloCaptured)
            {
                var sr = heroLight.GetComponent<SpriteRenderer>();
                if (cfg.haloSolid == 1 && sr != null)
                {
                    if (haloGlowSprite == null) haloGlowSprite = MakeGlowSprite(256);
                    if (sr.sprite != haloGlowSprite) sr.sprite = haloGlowSprite;
                    var c = sr.color; c.a = Mathf.Clamp01(cfg.haloAlpha >= 0f ? cfg.haloAlpha : 0.5f); sr.color = c;
                    heroLight.localScale = Vector3.one * Mathf.Max(0.01f, cfg.haloScale);
                }
                else if (cfg.haloAlpha >= 0f && sr != null)
                {
                    var c = sr.color; c.a = Mathf.Clamp01(cfg.haloAlpha); sr.color = c;
                    heroLight.localScale = haloBaseScale * Mathf.Max(0.01f, cfg.haloScale);
                }
            }
        }
        catch { }
    }

    Sprite MakeGlowSprite(int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        float c = (size - 1) / 2f;
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x - c) / c, dy = (y - c) / c;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(1f - d); a = a * a * a;   // gentle cubic falloff -> soft glow, no hard ring
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        tex.SetPixels32(px); tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    // ==== Main-screen Focus-cluster lift ==================================================================
    // HK positions Spell Fireball/Focus/Quake/Scream each pane-open via their own "Check Active" PlayMakerFSM,
    // which writes Y from the FSM float vars "Up Y"/"Down Y" (hasNailArt branch). A transform nudge would be
    // overwritten every open — so lift the VARS once (base + cfg.compFocusDY): HK itself then places the whole
    // cluster lifted on every open, exactly like the bottom screen. The clone inherits the lifted vars via
    // Instantiate, so FinalizeInvPane skips its own NudgeFocusCluster while this is active (mainFocusBase != null).
    static readonly string[] FOCUS_SPELL_GOS = { "Spell Fireball", "Spell Focus", "Spell Quake", "Spell Scream" };
    bool wasAtMenu;                    // edge detector for the quit-to-menu session reset (Tick)
    UnityEngine.Object mainFocusSrc;   // inventoryFSM identity the lift was applied to (re-apply if HK rebuilds it)
    float[] mainFocusBase;             // captured original Up Y/Down Y per spell (4 x 2) — null until applied
    float mainFocusApplied;            // the compFocusDY currently baked into the vars (hot-reload re-applies)

    // The Focus-cluster lift, god-aware: with the God Tuner owned, HK's SetPosIfPlayerdataBool shuffle slides the
    // soul gauge into the column directly ABOVE the spells, so the full compFocusDY lift clipped it — Godhome saves
    // use the smaller compFocusDYGod instead. Applied to the FSM vars (main) AND the clone nudge fallback.
    float EffectiveFocusDY()
    {
        try { var pd = PlayerData.instance; if (pd != null && pd.hasGodfinder) return cfg.compFocusDYGod; } catch { }
        return cfg.compFocusDY;
    }

    void ApplyMainFocusLift()
    {
        try
        {
            var gm = GameManager.instance; var invFsm = gm != null ? gm.inventoryFSM : null;
            if (invFsm == null) return;
            if (!ReferenceEquals(mainFocusSrc, (UnityEngine.Object)invFsm)) { mainFocusSrc = invFsm; mainFocusBase = null; mainFocusApplied = 0f; }
            float wantDY = EffectiveFocusDY();
            if (mainFocusBase != null && mainFocusApplied == wantDY) return;   // steady state: cheap compares per frame (re-applies when cfg OR hasGodfinder changes)
            var inv = FindDeep(invFsm.transform, "Inv"); if (inv == null) return;
            var items = FindDeep(inv, "Inv_Items"); if (items == null) return;
            // collect ALL FOUR pairs first (all-or-nothing — no partial lifts if a var name ever differs)
            var ups = new HutongGames.PlayMaker.FsmFloat[4]; var dns = new HutongGames.PlayMaker.FsmFloat[4];
            for (int i = 0; i < 4; i++)
            {
                var t = FindDeep(items, FOCUS_SPELL_GOS[i]); if (t == null) return;
                foreach (var fsm in t.GetComponents<PlayMakerFSM>())
                {
                    if (fsm == null || fsm.FsmName != "Check Active") continue;
                    ups[i] = fsm.FsmVariables.FindFsmFloat("Up Y"); dns[i] = fsm.FsmVariables.FindFsmFloat("Down Y");
                    break;
                }
                if (ups[i] == null || dns[i] == null) return;   // vars not found -> leave vanilla (bottom falls back to NudgeFocusCluster)
            }
            bool fresh = mainFocusBase == null;
            if (fresh) { mainFocusBase = new float[8]; for (int i = 0; i < 4; i++) { mainFocusBase[i * 2] = ups[i].Value; mainFocusBase[i * 2 + 1] = dns[i].Value; } }
            for (int i = 0; i < 4; i++) { ups[i].Value = mainFocusBase[i * 2] + wantDY; dns[i].Value = mainFocusBase[i * 2 + 1] + wantDY; }
            mainFocusApplied = wantDY;
            Dbg($"HKDS mainFocusLift applied dy={wantDY:F2} (Check Active Up/Down Y vars, 4 spells)");
        }
        catch (Exception e) { WarnOnce("main focus lift", e); }
    }

    // ==== Main-screen mask-shard / vessel-fragment detail =================================================
    // Vanilla pushes INV_NAME/DESC_HEARTPIECE_NONE (and SOULORBS_NONE) when 0 shards/fragments are held — and
    // those strings are EMPTY in every language sheet (verified EN/ES), so the cursor shows no name/desc. The
    // bottom companion uses the *_0 keys ("Mask Shards / collect four…"), so make the main screen match: when
    // the UI Inventory FSM's convo vars hold a *_NONE key, rewrite them to *_0 — and if that counter is the
    // CURRENTLY displayed item (the pane even OPENS on Heart Pieces), re-push through the Update Text FSM
    // ("Convo Name"/"Convo Desc" + the UPDATE TEXT event: Idle -> State 1 -> Change Text redraws the TMPs).
    PlayMakerFSM uiInvMain, updTextMain; UnityEngine.Object uiInvMainSrc;
    void FixEmptyCounterDetail()
    {
        try
        {
            var gm = GameManager.instance; var root = gm != null ? gm.inventoryFSM : null;
            if (root == null) return;
            if (!ReferenceEquals(uiInvMainSrc, (UnityEngine.Object)root) || uiInvMain == null)
            {
                uiInvMainSrc = root; uiInvMain = updTextMain = null;
                var inv = FindDeep(root.transform, "Inv"); if (inv == null) return;
                foreach (var f in inv.GetComponents<PlayMakerFSM>())
                {
                    if (f == null) continue;
                    if (f.FsmName == "UI Inventory") uiInvMain = f;
                    else if (f.FsmName == "Update Text") updTextMain = f;
                }
            }
            if (uiInvMain == null) return;
            bool hpFixed = SwapNoneConvo("H Piece Title Convo", "INV_NAME_HEARTPIECE_NONE", "INV_NAME_HEARTPIECE_0")
                         | SwapNoneConvo("H Piece Desc Convo",  "INV_DESC_HEARTPIECE_NONE", "INV_DESC_HEARTPIECE_0");
            bool soFixed = SwapNoneConvo("Vessel Title Convo",  "INV_NAME_SOULORBS_NONE",   "INV_NAME_SOULORBS_0")
                         | SwapNoneConvo("Vessel Desc Convo",   "INV_DESC_SOULORBS_NONE",   "INV_DESC_SOULORBS_0");
            if (!hpFixed && !soFixed) return;   // vars already informative (or some shards held) — nothing displayed empty
            // If the fixed counter is what the cursor is showing RIGHT NOW (initial state IS Heart Pieces), redraw it.
            string st = uiInvMain.ActiveStateName;
            if (updTextMain != null && ((hpFixed && st == "Heart Pieces") || (soFixed && st == "Soul Orb")))
            {
                var cn = updTextMain.FsmVariables.FindFsmString("Convo Name"); var cd = updTextMain.FsmVariables.FindFsmString("Convo Desc");
                if (cn != null) cn.Value = hpFixed && st == "Heart Pieces" ? "INV_NAME_HEARTPIECE_0" : "INV_NAME_SOULORBS_0";
                if (cd != null) cd.Value = hpFixed && st == "Heart Pieces" ? "INV_DESC_HEARTPIECE_0" : "INV_DESC_SOULORBS_0";
                updTextMain.SendEvent("UPDATE TEXT");
            }
            Dbg($"HKDS counterDetail swapped NONE->0 (hp={hpFixed} vessel={soFixed} at '{st}')");
        }
        catch (Exception e) { WarnOnce("counter detail", e); }
    }

    // Replace an exact *_NONE convo key with its *_0 twin on the UI Inventory FSM; true if it rewrote.
    bool SwapNoneConvo(string varName, string noneKey, string zeroKey)
    {
        var v = uiInvMain.FsmVariables.FindFsmString(varName);
        if (v == null || v.Value != noneKey) return false;
        v.Value = zeroKey; return true;
    }


}
