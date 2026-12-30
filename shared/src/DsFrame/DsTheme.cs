// DsTheme — the game's own look, borrowed rather than imitated.
//
// Nothing here is authored by us and nothing is committed to the repo. Fonts,
// icons and strings are taken from the running game, which is the only way the
// second screen can look like part of Silksong rather than like a mod of it,
// and the only way it stays correct when the game is patched. The repo
// continues to contain no game content.
//
// The one trap, and it is a silent one: the game does NOT use stock
// TextMeshPro. Team Cherry vendored an older copy into Assembly-CSharp under
// the namespace TMProOld, so the font assets are TMProOld.TMP_FontAsset and a
// stock TMPro.TextMeshProUGUI simply cannot be given one. The two type sets
// have identical names, so the mistake compiles and then produces blank text.
// The alias below is deliberate: everything in this project that touches text
// goes through it.

#if UNITY_ANDROID && !UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using TMP = TMProOld.TMP_Text;
using TmpFont = TMProOld.TMP_FontAsset;

public static partial class DsTheme
{
    // ── colour ──────────────────────────────────────────────────────────────
    public static readonly Color Ground      = Color.black;
    public static readonly Color InkDim      = new Color(0.62f, 0.60f, 0.58f, 1f);

    public const float SmallSize    = 24f;

    // ── fonts ───────────────────────────────────────────────────────────────
    //
    // The game uses two typefaces, and using the wrong one for body text is
    // very visible: trajan_bold_tmpro is a CAPS display face whose lowercase
    // glyphs are broken (an "l" renders as a stub with a black foot), while
    // perpetua_tmpro is the serif text face with real lowercase. The game's own
    // menus do exactly this -- Trajan for headings, Perpetua for prose -- so
    // matching it is both correct and free.

    static TmpFont _display, _body;
    static bool _searched;
    static float _nextSearch;
    static float _firstSearch;

    // Characters the panel needs and has been seen to lose: a capital M, and
    // the curly apostrophe the game's prose is written with. They are the test
    // because they are what broke -- "Massive Mossgrub" came out as two
    // apostrophes and a box, from a font whose NAME was right.
    const string Required = "MACSIFmacsif\u2019";

    /// <summary>
    /// How good a candidate this is: its atlas size, except that a font which
    /// cannot draw what we need loses to one that can, however large its atlas.
    ///
    /// The vendored TMP is the OLD one -- a single static atlas and a plain
    /// dictionary, with no runtime glyph population -- so a character is either
    /// baked in or it can never be drawn. That makes picking the RIGHT asset
    /// the whole game: more than one loaded asset answers to "perpetua", and
    /// taking the first found meant taking whichever Unity happened to
    /// enumerate first, which could be a subset cut for some other screen.
    /// </summary>
    static int Coverage(TmpFont f)
    {
        int chars = 0;
        try { chars = f.characterDictionary == null ? 0 : f.characterDictionary.Count; } catch { }

        int missing = 0;
        for (int i = 0; i < Required.Length; i++)
        {
            bool has = true;
            try { has = f.HasCharacter(Required[i]); } catch { }
            if (!has) missing++;
        }
        return chars - missing * 100000 - (Sound(f) ? 0 : 50000);
    }

    /// <summary>
    /// Whether the asset's glyphs can be drawn from what its material samples.
    /// A font whose material points at another atlas, or whose capital M lies
    /// outside its own atlas, still reports every character yet draws slivers
    /// of the wrong texture ("Map" came out as two apostrophes and "ap").
    /// </summary>
    static bool Sound(TmpFont f)
    {
        try
        {
            var atlas = f.atlas;
            var material = f.material;
            if (atlas == null || material == null) return false;
            if (material.HasProperty("_MainTex") && material.mainTexture != atlas) return false;
            TMProOld.TMP_Glyph m;
            if (f.characterDictionary == null || !f.characterDictionary.TryGetValue('M', out m) || m == null) return false;
            return m.width > 0f && m.height > 0f && m.x >= 0f && m.y >= 0f &&
                   m.x + m.width <= atlas.width + 1f && m.y + m.height <= atlas.height + 1f;
        }
        catch { return false; }
    }

    static string Describe(TmpFont f)
    {
        try
        {
            var atlas = f.atlas;
            var material = f.material;
            var tex = material != null && material.HasProperty("_MainTex") ? material.mainTexture : null;
            TMProOld.TMP_Glyph m = null;
            if (f.characterDictionary != null) f.characterDictionary.TryGetValue('M', out m);
            return f.name + "#" + f.GetInstanceID() + " chars=" + (f.characterDictionary != null ? f.characterDictionary.Count : 0) +
                   " atlas=" + (atlas != null ? atlas.name + " " + atlas.width + "x" + atlas.height : "-") +
                   " matTex=" + (tex != null ? tex.name + (tex == atlas ? "(own)" : "(OTHER)") : "-") +
                   " M=" + (m != null ? m.x + "," + m.y + " " + m.width + "x" + m.height : "-") +
                   " sound=" + Sound(f);
        }
        catch (System.Exception e) { return f.name + " ?" + e.GetType().Name; }
    }

    static bool Complete(TmpFont f)
    {
        if (f == null) return false;
        for (int i = 0; i < Required.Length; i++)
        {
            try { if (!f.HasCharacter(Required[i])) return false; } catch { }
        }
        return true;
    }

    /// <summary>Caps display face, for tabs and titles.</summary>
    public static TmpFont Display { get { Search(); return _display ?? _body; } }

    /// <summary>Text face with real lowercase, for descriptions.</summary>
    public static TmpFont Body { get { Search(); return _body ?? _display; } }

    /// <summary>Anything usable at all yet?</summary>
    public static bool HasFont { get { Search(); return _display != null || _body != null; } }

    static void Search()
    {
        if (_searched) return;

        // The scan walks every loaded font asset, so a miss must not repeat per
        // label: before the game's UI exists there can be dozens of Label calls
        // in a single build pass.
        if (Time.unscaledTime < _nextSearch) return;
        if (_firstSearch == 0f) _firstSearch = Time.unscaledTime;
        _nextSearch = Time.unscaledTime + 1f;

        try
        {
            var fonts = Resources.FindObjectsOfTypeAll<TmpFont>();
            int bestDisplay = int.MinValue, bestBody = int.MinValue;

            // An exact asset name can be forced from the knob file, so a font
            // that looks right by name but renders wrong can be swapped for
            // another candidate with a restart instead of a ten-minute build.
            // The game ships several assets per face -- two Perpetuas, two
            // Trajans -- and which one is sound is not something the name says.
            string wantBody = DsConfig.Str("font_body", null);
            string wantDisplay = DsConfig.Str("font_display", null);

            // Every candidate is scored rather than the first one taken, so the
            // scan cannot stop early: the better asset may be enumerated last.
            for (int i = 0; i < fonts.Length; i++)
            {
                var f = fonts[i];
                if (f == null || string.IsNullOrEmpty(f.name)) continue;
                string n = f.name.ToLowerInvariant();

                // TMP ships its own default and will happily hand it out;
                // adopting it is how this screen ended up in Arial once.
                if (n.Contains("arial") || n.Contains("liberation")) continue;

                // A forced name wins outright, whatever it scores.
                if (!string.IsNullOrEmpty(wantBody) &&
                    string.Equals(f.name, wantBody, System.StringComparison.OrdinalIgnoreCase))
                {
                    bestBody = int.MaxValue; _body = f; continue;
                }
                if (!string.IsNullOrEmpty(wantDisplay) &&
                    string.Equals(f.name, wantDisplay, System.StringComparison.OrdinalIgnoreCase))
                {
                    bestDisplay = int.MaxValue; _display = f; continue;
                }

                int score = Coverage(f);
                if (n.Contains("trajan"))
                {
                    if (score > bestDisplay) { bestDisplay = score; _display = f; }
                }
                else if (n.Contains("perpetua") || n.Contains("amor"))
                {
                    // HK ships perpetua_tmpro and Perpetua-SDF with identical glyph
                    // tables, but on device only the SDF asset draws 'M' from the
                    // right part of its atlas ("Map" rendered as "``ap"); A/B-tested
                    // on Thor 2026-11-15 through the font_body knob. The bonus outranks
                    // any glyph-count difference but not the missing/unsound penalties.
                    if (n.Contains("sdf")) score += 20000;
                    if (score > bestBody) { bestBody = score; _body = f; }
                }
            }

            if (_display == null && _body == null) return;

            // Keep looking while what we have cannot draw the characters we
            // need. The game loads its UI progressively, and latching onto an
            // incomplete asset found early is exactly the failure this fixes.
            // Give up after half a minute and take the best seen, because a
            // font that renders most things beats no text at all.
            bool good = Complete(_body) && Sound(_body) && (_display == null || Complete(_display));
            if (!good && Time.unscaledTime - _firstSearch < 30f) return;

            _searched = true;
            for (int i = 0; i < fonts.Length; i++)
            {
                var f = fonts[i];
                if (f == null || string.IsNullOrEmpty(f.name)) continue;
                string n = f.name.ToLowerInvariant();
                if (n.Contains("trajan") || n.Contains("perpetua") || n.Contains("amor"))
                    Debug.Log("[DsTheme] candidate " + Describe(f) + (f == _body ? " <body" : "") + (f == _display ? " <display" : ""));
            }
            Debug.Log("[DsTheme] fonts: display='" + (_display != null ? _display.name : "-") +
                      "' body='" + (_body != null ? _body.name : "-") +
                      "' complete=" + good);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[DsTheme] font lookup failed: " + e.Message);
        }
    }

    /// <summary>Fonts appear once the game has loaded its UI; allow a retry.</summary>
    public static void ForgetFont()
    {
        _display = null; _body = null; _searched = false; _nextSearch = 0f; _firstSearch = 0f;
    }

    // ── sprites ─────────────────────────────────────────────────────────────

    static Sprite _edgeFade;

    /// <summary>
    /// A transparent rectangle with its outer edge fading to black, generated
    /// once and nine-sliced.
    ///
    /// Drawn over the map so it does not end on a hard rectangular cut. Sliced
    /// rather than stretched: the
    /// fade has to be the SAME WIDTH on every edge, and a stretched gradient
    /// would be as wide as the panel is on two sides and as tall as it is on
    /// the other two. The middle region is fully transparent, so all the
    /// stretching happens where there is nothing to distort.
    ///
    /// The curve matters as much as the width. A linear ramp reads as a grey
    /// haze creeping a long way in; raising it to a power keeps almost the
    /// whole band clear and turns to black only in the last few pixels, which
    /// is what "fade at the edge" actually looks like.
    /// </summary>
    public static Sprite EdgeFade
    {
        get
        {
            if (_edgeFade != null) return _edgeFade;
            const int fade = 40;
            const int size = fade * 2 + 2;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "DsEdgeFade" };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int d = Mathf.Min(Mathf.Min(x, y), Mathf.Min(size - 1 - x, size - 1 - y));
                    float t = Mathf.Clamp01(1f - d / (float)fade);
                    float a = Mathf.Pow(t, 3f);
                    px[y * size + x] = new Color32(0, 0, 0, (byte)(a * 255f));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.hideFlags = HideFlags.HideAndDontSave;
            _edgeFade = Sprite.Create(tex, new UnityEngine.Rect(0, 0, size, size),
                                      new Vector2(0.5f, 0.5f), 100f, 0,
                                      SpriteMeshType.FullRect,
                                      new Vector4(fade, fade, fade, fade));
            _edgeFade.hideFlags = HideFlags.HideAndDontSave;
            return _edgeFade;
        }
    }
}
#endif
