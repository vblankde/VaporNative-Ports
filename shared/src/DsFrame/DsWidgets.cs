// DsWidgets — the small set of things every screen is built from.
//
// Deliberately thin. This is not a UI framework: it is the four or five shapes
// the second screen actually needs (a rect, a label, an icon, a bordered
// panel), with the layer and the font already correct so no screen has to
// remember either. Everything returns the RectTransform, because that is what
// layout code wants next.
//
// Nothing here creates a raycast target. The second screen has no EventSystem
// and no GraphicRaycaster -- we own every rect on it and hit-test our own
// rectangles -- so leaving raycastTarget on would only cost layout work.

#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using TmpText = TMProOld.TextMeshProUGUI;
using TmpAlign = TMProOld.TextAlignmentOptions;

public static class DsWidgets
{
    public static RectTransform Rect(Transform parent, string name)
    {
        var go = new GameObject(name) { layer = DsFrame.ContentLayer };
        var rt = go.AddComponent<RectTransform>();
        rt.SetParent(parent, false);
        return rt;
    }

    /// <summary>
    /// Text in one of the game's fonts. Returns null if none has been found
    /// yet, which is a legitimate state early in startup.
    ///
    /// <paramref name="display"/> selects the caps face used for tabs and
    /// titles. THE RULE: use it only for strings you have written yourself and
    /// know to be uppercase. Trajan's lowercase glyphs are broken -- an "l"
    /// renders as a stub with a black foot -- so any label carrying text FROM
    /// THE GAME (an item name, a crest name, a zone name) must leave this false
    /// and take the body face, which is what the game uses for the same strings
    /// in its own UI.
    ///
    /// This is worth being blunt about because it does not look like a bug when
    /// it happens: a zone header reading "She??wood" reads as a broken font, or
    /// a broken atlas, or a missing glyph range, and the actual cause is one
    /// boolean at the call site.
    /// </summary>
    public static TmpText Label(Transform parent, string name, string text, float size,
                                Color color, TmpAlign align = TmpAlign.Left, bool display = false)
    {
        var rt = Rect(parent, name);
        var t = rt.gameObject.AddComponent<TmpText>();
        var font = display ? DsTheme.Display : DsTheme.Body;
        if (font != null)
        {
            t.font = font;
            // And the material with it. A TMP component built at runtime keeps
            // whatever material it was constructed with, and a material carries
            // the ATLAS TEXTURE: leave it behind and the glyph rects of one font
            // are used to sample another font's atlas, which does not fail
            // loudly -- most letters land on something plausible and a few come
            // out as fragments of the wrong glyph.
            try { if (font.material != null) t.fontSharedMaterial = font.material; } catch { }
        }
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        t.enableWordWrapping = true;
        t.OverflowMode = TMProOld.TextOverflowModes.Truncate;
        return t;
    }

    /// <summary>
    /// An icon. A null sprite is normal -- the game loads art through
    /// Addressables and it may not be resident yet -- so it draws a faint
    /// placeholder block instead of nothing, which makes a missing icon
    /// visible rather than mysterious.
    ///
    /// useSpriteMesh matters here. The game's icons are packed in atlases, and
    /// a UI Image drawn as a plain quad samples the sprite's whole rectangle --
    /// including the padding, which in an atlas is the NEIGHBOURING sprite.
    /// That showed up as fragments of other icons in the corners of every cell.
    /// Drawing the sprite's own tight mesh samples only the sprite.
    /// </summary>
    public static Image Icon(Transform parent, string name, Sprite sprite, Color tint)
    {
        var rt = Rect(parent, name);
        var img = rt.gameObject.AddComponent<Image>();
        img.type = Image.Type.Simple;
        img.useSpriteMesh = true;
        img.preserveAspect = true;
        img.sprite = sprite;
        // Nothing to show means show nothing. This used to fall back to a grey
        // block, which reads as a deliberate "empty" only in a grid of slots --
        // everywhere else it is indistinguishable from a bug, and it hid two:
        // an empty crest socket looked filled with something unnameable, and a
        // currency icon whose art failed to convert looked identical to one
        // that had simply not loaded yet. Callers that do want a placeholder
        // set one explicitly.
        img.color = sprite != null ? tint : Color.clear;
        img.raycastTarget = false;
        return img;
    }

    public static void Stretch(RectTransform rt, float pad = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(pad, pad);
        rt.offsetMax = new Vector2(-pad, -pad);
    }

    public static void Place(RectTransform rt, UnityEngine.Rect bounds)
    {
        Place(rt, bounds.x, bounds.y, bounds.width, bounds.height);
    }

    /// <summary>Place a rect by top-left corner, in panel pixels with y down.</summary>
    public static void Place(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -y);
        rt.sizeDelta = new Vector2(w, h);
    }

    public static void SetActive(Component c, bool on)
    {
        if (c != null && c.gameObject.activeSelf != on) c.gameObject.SetActive(on);
    }
}
#endif
