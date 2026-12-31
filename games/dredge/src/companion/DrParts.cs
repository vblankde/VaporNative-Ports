#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

public static class DrParts
{
    public static T Twin<T>(Component original, Component copy, T part) where T : Component
    {
        var path = new Stack<int>();
        for (Transform at = part.transform; at != original.transform; at = at.parent) path.Push(at.GetSiblingIndex());
        Transform found = copy.transform;
        foreach (int index in path) found = found.GetChild(index);
        return found.GetComponent<T>();
    }

    public static RectTransform Copy(Component original, Transform holder)
    {
        var copy = (RectTransform)UnityEngine.Object.Instantiate(original.gameObject, holder).transform;
        copy.gameObject.SetActive(true);
        return copy;
    }

    public static void Remove<T>(Transform root) where T : Component
    {
        foreach (var part in root.GetComponentsInChildren<T>(true).Reverse())
            if (part != null) UnityEngine.Object.DestroyImmediate(part);
    }

    public static void Remove(Component part) => UnityEngine.Object.DestroyImmediate(part.gameObject);

    public static void Quiet(Transform root)
    {
        foreach (var button in root.GetComponentsInChildren<Selectable>(true))
            if (button.transition == Selectable.Transition.ColorTint && button.targetGraphic != null)
                button.targetGraphic.color *= button.colors.normalColor * button.colors.colorMultiplier;
        foreach (var script in root.GetComponentsInChildren<MonoBehaviour>(true).Reverse())
            if (script is IEventSystemHandler && !(script is Graphic)) UnityEngine.Object.DestroyImmediate(script);
        foreach (var graphic in root.GetComponentsInChildren<Graphic>(true)) graphic.raycastTarget = false;
    }

    public static void Empty(Transform holder)
    {
        for (int i = holder.childCount - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(holder.GetChild(i).gameObject);
    }

    public static void OnLayer(Transform root, int layer)
    {
        foreach (var part in root.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = layer;
    }

    public static RectTransform Box(string name, Transform parent, Rect place)
    {
        var box = new GameObject(name).AddComponent<RectTransform>();
        box.SetParent(parent, false);
        Place(box, place, 1f);
        return box;
    }

    public static void Picture(Image original, Transform parent, Rect place)
    {
        var picture = Box(original.name, parent, place).gameObject.AddComponent<Image>();
        picture.sprite = original.sprite;
        picture.type = original.type;
        picture.color = original.color;
        picture.pixelsPerUnitMultiplier = original.pixelsPerUnitMultiplier;
    }

    public static void Place(RectTransform part, Rect place, float scale)
    {
        part.anchorMin = part.anchorMax = part.pivot = new Vector2(0f, 1f);
        part.localScale = new Vector3(scale, scale, 1f);
        part.localRotation = Quaternion.identity;
        part.sizeDelta = place.size / scale;
        part.anchoredPosition3D = new Vector3(place.x, -place.y, 0f);
    }

    public static void Say(Component text, string key) => Say(text, new LocalizedString(LanguageManager.STRING_TABLE, key));

    public static void Say(Component text, LocalizedString words) =>
        text.GetComponentInChildren<LocalizeStringEvent>(true).StringReference = words;

    public static void Fill(RectTransform button, float margin, float largest)
    {
        foreach (var text in button.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = new Vector2(margin, margin);
            text.rectTransform.offsetMax = new Vector2(-margin, -margin);
            text.fontSizeMax = largest;
            text.fontSizeMin = 10f;
            text.enableAutoSizing = true;
            text.enableWordWrapping = false;
            text.alignment = TextAlignmentOptions.Center;
        }
    }

    public static bool Contains(RectTransform part, Transform root, Vector2 point) =>
        part.gameObject.activeInHierarchy &&
        part.rect.Contains((Vector2)part.InverseTransformPoint(root.TransformPoint(point)));
}
#endif
