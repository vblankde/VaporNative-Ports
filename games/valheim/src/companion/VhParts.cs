#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class VhParts
{
    static readonly Type[] Kept =
    {
        typeof(Graphic), typeof(Selectable), typeof(BaseMeshEffect), typeof(InventoryGrid),
        typeof(InventoryElement), typeof(UITooltip), typeof(GuiBar),
    };

    public static RectTransform Copy(Component original, Transform holder, params string[] without)
    {
        var copy = (RectTransform)UnityEngine.Object.Instantiate(original.gameObject, holder).transform;
        foreach (var part in copy.GetComponentsInChildren<Transform>(true).Where(part => part != copy).ToArray())
            if (part != null && (without.Contains(part.name) || part.name.StartsWith("gamepad_hint")))
                UnityEngine.Object.DestroyImmediate(part.gameObject);
        foreach (var script in copy.GetComponentsInChildren<MonoBehaviour>(true).Reverse())
            if (script != null && !Kept.Any(kind => kind.IsInstanceOfType(script)))
                UnityEngine.Object.DestroyImmediate(script);
        foreach (var group in copy.GetComponentsInChildren<CanvasGroup>(true))
            UnityEngine.Object.DestroyImmediate(group);
        Quiet(copy);
        copy.gameObject.SetActive(true);
        return copy;
    }

    public static void Quiet(Transform root)
    {
        foreach (var control in root.GetComponentsInChildren<Selectable>(true))
            control.navigation = new Navigation { mode = Navigation.Mode.None };
        foreach (var graphic in root.GetComponentsInChildren<Graphic>(true))
            graphic.raycastTarget = false;
        foreach (var tooltip in root.GetComponentsInChildren<UITooltip>(true))
            tooltip.enabled = false;
    }

    public static void OnLayer(Transform root, int layer)
    {
        foreach (var part in root.GetComponentsInChildren<Transform>(true))
            part.gameObject.layer = layer;
    }

    public static RectTransform Box(string name, Transform parent, Rect place)
    {
        var box = new GameObject(name).AddComponent<RectTransform>();
        box.SetParent(parent, false);
        Place(box, place);
        return box;
    }

    public static void Place(RectTransform part, Rect place)
    {
        part.anchorMin = part.anchorMax = part.pivot = new Vector2(0f, 1f);
        part.localScale = Vector3.one;
        part.localRotation = Quaternion.identity;
        part.sizeDelta = place.size;
        part.anchoredPosition3D = new Vector3(place.x, -place.y, 0f);
    }

    public static TMP_Text Words(TMP_Text original, Transform parent, Rect place, float size, TextAlignmentOptions alignment)
    {
        var text = Copy(original, parent).GetComponent<TMP_Text>();
        Place(text.rectTransform, place);
        text.enableAutoSizing = true;
        text.fontSizeMax = size;
        text.fontSizeMin = size * 0.5f;
        text.alignment = alignment;
        text.text = "";
        return text;
    }

    public static void Say(TMP_Text text, string words)
    {
        if (text.text != words) text.text = words;
    }

    public static void SameSize(TMP_Text one, TMP_Text other)
    {
        one.enableAutoSizing = other.enableAutoSizing = true;
        one.ForceMeshUpdate();
        other.ForceMeshUpdate();
        float size = Mathf.Min(one.fontSize, other.fontSize);
        one.enableAutoSizing = other.enableAutoSizing = false;
        one.fontSize = other.fontSize = size;
    }

    public static bool Contains(RectTransform part, Transform root, Vector2 point) =>
        part.gameObject.activeInHierarchy &&
        part.rect.Contains((Vector2)part.InverseTransformPoint(root.TransformPoint(point)));
}
#endif
