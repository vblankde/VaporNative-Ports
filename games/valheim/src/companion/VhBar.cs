#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;

public sealed class VhBar
{
    readonly RectTransform _bar;
    readonly float _full;

    public VhBar(GuiBar original)
    {
        Whole = original.gameObject;
        _bar = original.m_bar;
        _full = _bar.sizeDelta.x;
        Object.DestroyImmediate(original);
    }

    public GameObject Whole { get; }

    public void Set(float share)
    {
        float width = _full * Mathf.Clamp01(share);
        if (Mathf.Abs(_bar.rect.width - width) < 0.05f) return;
        _bar.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        VhParts.Changed();
    }
}
#endif
