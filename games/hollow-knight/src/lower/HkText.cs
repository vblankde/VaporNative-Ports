#if UNITY_ANDROID && !UNITY_EDITOR
using TeamCherry.Localization;
using UnityEngine;
using TmpAlign = TMProOld.TextAlignmentOptions;
using TmpText = TMProOld.TextMeshPro;

namespace HollowKnightPatches.Lower
{
    static class HkText
    {
        const float Smallest = 0.6f;

        public static string Get(string key, string sheet = "UI")
        {
            return Language.Has(key, sheet) ? Language.Get(key, sheet).Replace("<br>", "\n") : "";
        }

        public static void Box(TmpText text, float x, float y, float width, float height, TmpAlign align, bool shrink)
        {
            var rect = text.rectTransform;
            float across = IsRight(align) ? 1f : IsLeft(align) ? 0f : 0.5f;
            rect.pivot = new Vector2(across, 1f);
            rect.sizeDelta = new Vector2(width, height);
            rect.localPosition = new Vector3(x, y, rect.localPosition.z);
            text.alignment = align;
            if (!shrink) return;
            text.fontSizeMax = text.fontSize;
            text.fontSizeMin = text.fontSize * Smallest;
            text.enableAutoSizing = true;
        }

        public static void Reveal(TmpText text)
        {
            text.GetComponent<Renderer>().enabled = true;
            Paint(text, 1f);
        }

        public static void Paint(TmpText text, float alpha)
        {
            var color = new Color(text.color.r, text.color.g, text.color.b, alpha);
            text.color = color;
            DsPrivate.Set(text, "m_fontColor32", (Color32)color);
        }

        static bool IsLeft(TmpAlign align) { return align == TmpAlign.TopLeft || align == TmpAlign.Left; }
        static bool IsRight(TmpAlign align) { return align == TmpAlign.TopRight || align == TmpAlign.Right; }
    }
}
#endif
