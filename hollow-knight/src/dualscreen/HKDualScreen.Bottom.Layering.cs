using System;
using System.Collections.Generic;
using UnityEngine;

// [B1] BOTTOM SCREEN — layering + show/hide. The RenderTexture, the four bottom cameras (depth clear98 < attr99 <
// hud100 < effects101), the three private layers, the native libhkgpu blit, the dual-screen master toggle, the companion
// SHOW/HIDE gate (HUD-faded), and the debug RT->PNG dump.
public partial class HKDualScreen
{
    const int DEFAULT_BOTTOM_W = 1240, DEFAULT_BOTTOM_H = 1080;
    int bottomWidth = DEFAULT_BOTTOM_W, bottomHeight = DEFAULT_BOTTOM_H;
    int BOTTOM_W => bottomWidth;
    int BOTTOM_H => bottomHeight;

    const int UI_LAYER = 5;

    // HK names layers 8-31; the only genuinely EMPTY Unity layers are 3,6,7 (TagManager). Layer 30 is
    // "Map Pin" — must NOT be used (the per-frame private-layer strip would blank real map pins).
    const int HUD_LAYER = 6, EFFECTS_LAYER = 7, ATTR_LAYER = 3;

    int hudLayer = HUD_LAYER, effectsLayer = EFFECTS_LAYER;

    Camera hudCam2, effectsCam, attrCam, clearCam;

    // ---- bottom fade sync (dusklight-style): mirror the MAIN screen's fade onto the bottom ----
    MeshRenderer fadeQuadMR; Transform fadeQuadT;                            // our black overlay quad (child of effectsCam, effects layer, drawn on top of the whole bottom RT)
    SpriteRenderer fadeSrc1, fadeSrc2; Material fadeSrc1Mat, fadeSrc2Mat;    // HK's fade quads + their INSTANCED materials — the CameraFade FSM animates the MATERIAL tint (_Color.a), NOT sprite.color (constant 1, probe-verified)
    UnityEngine.Object fadeSrcFor;
    float fadeEnv;                                                           // our smoothed fade envelope (0..1) driven by sampled alpha + the transition window
    float fadeGrace;                                                         // hold-black until this time after a deep sampled fade (bridges the action-exit -> load-flag gap)
    bool fadePostIn;                                                         // fade-IN under way/finished -> the hold window must not re-darken (cleared by the next fade-out)
    float fadeQuadOrtho = -1f;                                               // quad sized for this ortho (re-laid only on change)
    float fadeQuadAspect = -1f;                                              // panel aspect can change without an ortho change

    bool dsWas = true;

    Camera[] _allCams;                // reused buffer for Camera.GetAllCameras (avoids per-frame Camera.allCameras alloc)

    Camera MakeBottomCam(string name, int layer, int depth, CameraClearFlags clear)
    {
        if (transport == null) return null;
        return transport.CreateRoleCamera(name, layer, depth, clear);
    }

    // ---- Tick() helpers, split by owning module (bodies moved verbatim from the former inline loop) ----

    // [B1] RT + the four bottom cameras. Depth band (low draws first): clear(98, whole RT) < companion(99, a sub-rect
    // BOX) < HUD(100) < effects(101). A dedicated full-screen clear lets the companion camera be confined to
    // a box below the HUD while the rest of the RT still clears each frame (companion clears Nothing).
    void SetupBottomCameras()
    {
        if (transport == null) throw new InvalidOperationException("direct display transport is not bound");
        transport.ConfigureSharedRoleCameras();
        clearCam = MakeBottomCam("HKClearCam", 0, 98, CameraClearFlags.SolidColor);
        clearCam.backgroundColor = new Color(0f, 0f, 0f, 0f);
        clearCam.cullingMask = 0;
        attrCam = transport.AttributeCamera;
        hudCam2 = transport.HudCamera;
        hudCam2.orthographicSize = 8f;                          // placeholder; reframed every frame below
        effectsCam = MakeBottomCam("HKEffectsCam", effectsLayer, 101, CameraClearFlags.Nothing);
        SetRoleCamerasEnabled(directDisplayActive);
    }

    // [B1] Keep the three private layers OFF every on-screen camera, ALWAYS (incl. the intro/menu,
    // so the bottom-screen logo can't leak onto the main display via an "Everything"-mask cam).
    // The one exception is the player's choice "Show health HUD on top screen": the game's own HUD
    // camera then draws the HUD layer too, where it always drew it, while a save is being played.
    void StripPrivateLayers(GameCameras gc, bool atMenu)
    {
        Camera topHud = ShowTopHud && !atMenu && gc != null ? gc.hudCamera : null;
        int privMask = (1 << hudLayer) | (1 << effectsLayer) | (1 << ATTR_LAYER);
        int camN = Camera.allCamerasCount;                                  // PERF: Camera.allCameras allocs a
        if (_allCams == null || _allCams.Length < camN) _allCams = new Camera[camN];   // fresh array every frame;
        Camera.GetAllCameras(_allCams);                                     // fill a reused buffer instead.
        for (int ci = 0; ci < camN; ci++)
        {
            var cam = _allCams[ci];
            if (cam == null || cam == hudCam2 || cam == effectsCam || cam == attrCam) continue;
            if (VaporNative.DualScreen.DirectDisplayPresentation.IsPrivateCamera(cam)) continue;   // the lower map's off-screen camera
            int m = cam.cullingMask;
            int want = m & ~privMask;
            if (cam == topHud) want |= 1 << hudLayer;
            if (m != want) cam.cullingMask = want;   // write only on a change (native setter isn't free)
        }
    }

    static bool ShowTopHud => DsConfig.Bool("hud_show_top", PortSettings.GetBool("dualscreen_show_top_hud", false));

    // [B1] Dual-screen master toggle (Options): off -> HUD stays on the TOP screen, companion off, and the
    // bottom Presentation is dismissed (blank). Flip the aux visibility only on change. Dual-screen off:
    // disable the bottom cameras so nothing (not even a stale frame) renders to the bottom/overlay. Returns dsOn.
    bool ApplyDualScreenToggle()
    {
        bool requested = cfg.dualScreen != 0;
        if (requested != dsWas)
        {
            if (transport != null) transport.SetProductEnabled(requested);
            dsWas = requested;
        }
        bool dsOn = requested && directDisplayActive;
        // Dual-screen off: disable the bottom cameras so nothing (not even a stale frame) renders to the
        // bottom/overlay; the companion flow below is skipped too (companionOn=false).
        if (clearCam != null) clearCam.enabled = dsOn;
        if (attrCam != null) attrCam.enabled = dsOn;
        if (effectsCam != null) effectsCam.enabled = dsOn;
        if (hudCam2 != null) hudCam2.enabled = dsOn;
        return dsOn;
    }

    // [B1] Native HudGlobalHide owns suppression even though Hud Canvas is an ordinary Transform.
    // Retain the optional CanvasGroup fade compatibility input; never use it as the sole hide authority.
    bool HudFadedInGameplay(GameCameras gc)
    {
        bool hudFadedInGameplay = HudGlobalHide.IsHidden; float hudAlpha = 1f;
        try
        {
            if (cfg.compHudSync == 1 && gc != null && gc.hudCanvas != null)
            {
                var hgo = gc.hudCanvas.transform.gameObject;
                var hcg = hgo.GetComponent<CanvasGroup>();
                if (hgo.activeInHierarchy && hcg != null) { hudAlpha = hcg.alpha; hudFadedInGameplay |= hudAlpha <= 0.5f; }
            }
        }
        catch { }
        if (cfg.debug == 1 && (Time.frameCount % 90) == 0) Dbg($"HKDS hudFaded={hudFadedInGameplay} alpha={hudAlpha:F2} sync={cfg.compHudSync}");
        return hudFadedInGameplay;
    }

    // [B1] Gameplay pause gate, before the gameplay render/update branch. The paused
    // live HUD is culled while the shell is blank.
    // Never alter role-camera enables or resident pages: normal policy restores them on the first unpaused Tick.
    void ApplyLowerPauseGate(GameCameras gc, bool paused)
    {
        ValidateHudCameraState(gc);
        if (paused) RestoreHudCameraState(); // BEFORE paused bypass/relayer and the logo's first presentation.
        RelayerHud(gc, false, paused);
        if (effectsCam != null) effectsCam.cullingMask = paused ? 0 : 1 << effectsLayer;
        if (!paused) return;
        if (hudCam2 != null) hudCam2.cullingMask = 0;
        bgShow = false;
        if (clearCam != null) clearCam.clearFlags = CameraClearFlags.SolidColor;
    }

    // [B1] Mirror the main screen's fade level onto the bottom. HK dims the TOP via the tk2dCamera's CameraFade
    // FSM (room/stag/tram/elevator transitions FADE OUT, death RESPAWN FADE, hazard HAZARD FADE, cutscene JUST
    // FADE, game-start START FADE, failsafe FADE SCENE IN), which animates the fade quads' MATERIAL colour —
    // effective alpha = sprite.color.a * material _Color.a (probe-verified: sprite.color.a is constant 1). Sampling
    // that product each frame catches every trigger without hooking any of them, and drives an identical black
    // mesh quad over the whole bottom RT (child of effectsCam = the last, depth-101 bottom camera; mesh+material
    // recipe borrowed from the separators — a runtime SpriteRenderer proved not to render on the bottom cams).
    void SyncBottomFade()
    {
        if (effectsCam == null || !effectsCam.enabled || cfg.compDimSync == 0) { if (fadeQuadMR != null && fadeQuadMR.enabled) fadeQuadMR.enabled = false; return; }
        try
        {
            var gcams = resolvedGameCameras; var fadeFsm = gcams != null ? gcams.cameraFadeFSM : null;
            if (fadeFsm == null)
            {
                if (fadeQuadMR != null && fadeQuadMR.enabled) fadeQuadMR.enabled = false;
                return;
            }
            if (!ReferenceEquals(fadeSrcFor, (UnityEngine.Object)fadeFsm) || (fadeSrc1 == null && fadeSrc2 == null))
            {
                fadeSrcFor = fadeFsm; fadeSrc1Mat = fadeSrc2Mat = null;
                var a = FindDeep(fadeFsm.transform, "Start Blanker");  fadeSrc1 = a != null ? a.GetComponent<SpriteRenderer>() : null;
                var b = FindDeep(fadeFsm.transform, "Masker Blackout"); fadeSrc2 = b != null ? b.GetComponent<SpriteRenderer>() : null;
                try { if (fadeSrc1 != null) fadeSrc1Mat = fadeSrc1.material; } catch { }   // instanced once, cached
                try { if (fadeSrc2 != null) fadeSrc2Mat = fadeSrc2.material; } catch { }
            }
            // EXACT 1:1 SYNC (dusklight-grade). HK's fades are drawn by PlayMaker's CameraFadeOut/In actions via
            // IMGUI on the MAIN display (no renderer to sample; their private colorLerp has no IL2CPP reflection
            // metadata) -> FsmStateFadeAlpha reproduces the identical lerp from the FSM's state + entry clock +
            // the actions' public time/delay fields. The renderer/material sample covers legacy/white fades that
            // animate the Start Blanker material. Only the load-time BLACK HOLD has no signal (the main is black
            // because nothing renders) — there the transition window holds our envelope, with the live-tunable
            // ramps bridging its edges. compDimSync: 0=off, 1=sync, 2=force 55% (render test).
            float sampled = Mathf.Max(FadeSrcAlpha(fadeSrc1, fadeSrc1Mat), FadeSrcAlpha(fadeSrc2, fadeSrc2Mat));
            sampled = Mathf.Max(sampled, FsmStateFadeAlpha(fadeFsm));
            bool hold = false;
            try
            {
                var g = GameManager.instance;
                if (g != null)
                {
                    var st = g.gameState;
                    hold = g.IsInSceneTransition || st == GlobalEnums.GameState.ENTERING_LEVEL || st == GlobalEnums.GameState.EXITING_LEVEL || st == GlobalEnums.GameState.LOADING;
                }
            }
            catch { }
            // fadePostIn latch: once a fade-IN is under way (or done), the hold window must NOT re-darken —
            // the whole fade-in runs during ENTERING_LEVEL (= the hold window), and on slow loads the fade-in
            // finishes BEFORE gm reaches PLAYING, so the hold branch used to yank the just-cleared bottom back
            // to black ("fade in happening again after the real fade in"). A new fade-out re-arms the hold.
            if (fadeStKind == 3) fadePostIn = true;
            else if (fadeStKind == 1 || fadeStKind == 2) fadePostIn = false;
            float alpha;
            if (cfg.compDimSync == 2) alpha = fadeEnv = 0.55f;                 // debug force: verify the overlay renders
            else if (sampled > 0.01f)
            {
                // TRUE signal — copy it, with monotonicity guards killing single-frame seams at state changes:
                // a fade-OUT can only rise (the hold ramp may have started a frame early), a fade-IN can only fall.
                if (fadeStKind == 1) alpha = fadeEnv = Mathf.Max(sampled, fadeEnv);
                else if (fadeStKind == 3) alpha = fadeEnv = Mathf.Min(sampled, fadeEnv <= 0.011f ? 1f : fadeEnv);
                else alpha = fadeEnv = sampled;
                if (sampled > 0.5f && fadeStKind != 3) fadeGrace = Time.unscaledTime + 0.3f;   // deep OUT/HOLD fades arm a short grace (never during fade-IN)
            }
            else if ((hold || Time.unscaledTime < fadeGrace) && !fadePostIn) alpha = fadeEnv = Mathf.MoveTowards(fadeEnv, 1f, Time.unscaledDeltaTime * Mathf.Max(0.5f, cfg.compDimOutRate));   // signal-less black hold (bridged by the grace across the action-exit -> load-flag gap)
            else alpha = fadeEnv = Mathf.MoveTowards(fadeEnv, 0f, Time.unscaledDeltaTime * Mathf.Max(0.5f, cfg.compDimInRate));             // window edges only
            FadeSyncDiag(alpha);
            if (alpha < 0.01f) { if (fadeQuadMR != null && fadeQuadMR.enabled) fadeQuadMR.enabled = false; return; }
            if (fadeQuadMR == null)
            {
                var go = new GameObject("HKDS FadeSync");
                go.layer = effectsLayer;
                go.transform.SetParent(effectsCam.transform, false);
                fadeQuadT = go.transform;
                var mf = go.AddComponent<MeshFilter>();
                fadeQuadMR = go.AddComponent<MeshRenderer>();
                var mesh = new Mesh { name = "HKDS FadeQuad" };
                mesh.vertices = new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f) };
                mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) };
                mesh.colors = new[] { Color.white, Color.white, Color.white, Color.white };
                mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
                mesh.RecalculateBounds(); mf.mesh = mesh;
                Shader fsh = Shader.Find("Sprites/Default-ColorFlash") ?? Shader.Find("Sprites/Default") ?? Shader.Find("UI/Default");
                fadeQuadMR.sharedMaterial = new Material(fsh) { color = new Color(0f, 0f, 0f, 0f) };
                fadeQuadMR.sortingOrder = 32000;   // over everything effectsCam draws (and effectsCam is the last bottom cam)
            }
            float o = effectsCam.orthographicSize, asp = effectsCam.aspect;
            if (o != fadeQuadOrtho || asp != fadeQuadAspect)
            {
                fadeQuadOrtho = o;
                fadeQuadAspect = asp;
                fadeQuadT.localPosition = new Vector3(0f, 0f, effectsCam.nearClipPlane + 0.5f);
                fadeQuadT.localScale = new Vector3(o * 2.2f * asp, o * 2.2f, 1f);   // 10% overscan
            }
            fadeQuadMR.sharedMaterial.color = new Color(0f, 0f, 0f, alpha);
            if (!fadeQuadMR.enabled) fadeQuadMR.enabled = true;
        }
        catch (System.Exception e) { WarnOnce("bottom fade sync", e); }
    }

    // EXACT reproduction of the IMGUI fade PlayMaker draws on the MAIN screen. The CameraFade FSM's fade
    // states run CameraFadeOut / CameraFadeIn(WithDelay) actions whose visible alpha is literally
    // elapsed/time (Color.Lerp from OnEnter) — but their private `colorLerp` has no reflection metadata under
    // IL2CPP (read as null -> the earlier gui=0.00 trace). So: track the state-ENTER time ourselves and read the
    // actions' PUBLIC serialized fields (`time`, `delay` — metadata guaranteed) to recompute the same lerp,
    // frame-accurate. State families from the decoded camera_fade template; durations fall back to trace-measured
    // values (out 0.5s, in 0.05+0.55s) if the field read ever fails.
    string fadeStLast; float fadeStEnter, fadeStDur = 0.5f, fadeStDelay;
    int fadeStKind;   // 0 = none/clear, 1 = fading OUT (0->1), 2 = BLACK hold, 3 = fading IN (1->0)
    float FsmStateFadeAlpha(PlayMakerFSM fsm)
    {
        try
        {
            string st = fsm != null ? fsm.ActiveStateName : null;
            if (string.IsNullOrEmpty(st)) return 0f;
            if (st != fadeStLast)
            {
                fadeStLast = st; fadeStEnter = Time.unscaledTime; fadeStDelay = 0f;
                switch (st)
                {
                    case "FadingOut": case "RespawnFadingOut": case "HazardFadingOut":
                    case "Just Fading": case "Start Fade": case "Wait For Fade In":
                        fadeStKind = 1; fadeStDur = ActionFloat(fsm, "time", 0.5f); break;
                    case "Instant Fade": case "Insta Fade Out": case "Fade Out Instant":
                        fadeStKind = 2; break;                                        // instant black
                    case "Pre Fade": case "Pre Fade Menu": case "Pause":
                    case "WaitForRespawn": case "WaitForHazardRespawn":
                    case "Set Black": case "Set Black 2": case "Set White": case "Set White 2":
                        fadeStKind = 2; break;                                        // hold (between out and in)
                    case "FadeIn": case "Fade Back": case "Slow Fade In": case "Instant Fade In": case "Done":
                        fadeStKind = 3; fadeStDur = ActionFloat(fsm, "time", 0.55f); fadeStDelay = ActionFloat(fsm, "delay", 0.05f); break;
                    default:
                        fadeStKind = 0; break;                                        // Normal / event stubs -> clear
                }
            }
            float el = Time.unscaledTime - fadeStEnter;
            switch (fadeStKind)
            {
                case 1: return Mathf.Clamp01(fadeStDur > 0.01f ? el / fadeStDur : 1f);            // same lerp as CameraFadeOut
                case 2: return 1f;
                case 3: return el <= fadeStDelay ? 1f : Mathf.Clamp01(1f - (el - fadeStDelay) / Mathf.Max(0.01f, fadeStDur));   // same as CameraFadeInWithDelay
                default: return 0f;
            }
        }
        catch { return 0f; }
    }

    // Read a PUBLIC FsmFloat field (e.g. "time"/"delay") off the first CameraFade* action in the FSM's active state.
    static float ActionFloat(PlayMakerFSM fsm, string field, float fallback)
    {
        try
        {
            var st = fsm.Fsm != null ? fsm.Fsm.ActiveState : null;
            if (st == null || st.Actions == null) return fallback;
            foreach (var act in st.Actions)
            {
                if (act == null) continue;
                string n = act.GetType().Name;
                if (n != "CameraFadeOut" && n != "CameraFadeIn" && n != "CameraFadeInWithDelay") continue;
                var f = act.GetType().GetField(field);
                var ff = f != null ? f.GetValue(act) as HutongGames.PlayMaker.FsmFloat : null;
                if (ff != null && ff.Value > 0.001f) return ff.Value;
            }
        }
        catch { }
        return fallback;
    }

    // Effective rendered alpha of a fade quad: sprite tint x material tint (whichever exists), zero when hidden.
    static float FadeSrcAlpha(SpriteRenderer sr, Material m)
    {
        if (sr == null || !sr.enabled || !sr.gameObject.activeInHierarchy) return 0f;
        float a = sr.color.a;
        if (m != null) { try { if (m.HasProperty("_Color")) a *= m.GetColor("_Color").a; } catch { } }
        return Mathf.Clamp01(a);
    }

    // Debug probe (debug=1): EVENT-DRIVEN — logs whenever the alpha/gui/hold/FSM-state changes materially, so a
    // whole transition reads as a compact trace (which channel drove it, where any gap/lag came from).
    float diagLastA = -1f, diagLastGui = -1f; string diagLastSt; bool diagLastHold;
    void FadeSyncDiag(float alpha)
    {
        if (cfg.debug != 1) return;
        try
        {
            bool hold = false; string gs = "?";
            try { var g = GameManager.instance; if (g != null) { hold = g.IsInSceneTransition; gs = g.gameState.ToString(); } } catch { }
            var gcams2 = resolvedGameCameras; var ff = gcams2 != null ? gcams2.cameraFadeFSM : null;
            float gui = FsmStateFadeAlpha(ff);
            string st = ff != null ? ff.ActiveStateName : "?";
            if (Mathf.Abs(alpha - diagLastA) > 0.03f || Mathf.Abs(gui - diagLastGui) > 0.03f || st != diagLastSt || hold != diagLastHold)
            {
                diagLastA = alpha; diagLastGui = gui; diagLastSt = st; diagLastHold = hold;
                Debug.Log($"HKDS fadesync a={alpha:F2} gui={gui:F2} fsm='{st}' inTrans={hold} gm={gs} t={Time.unscaledTime:F2}");
            }
        }
        catch { }
    }
}
