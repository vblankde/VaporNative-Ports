// Silksong's answers to the shared lower-screen frame.

#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;

public sealed class SilksongFrameHost : IDsFrameHost
{
    public static readonly SilksongFrameHost Instance = new SilksongFrameHost();

    public Vector2 LayoutSize { get { return DsPresentation.LayoutSize; } }
    public int ContentLayer { get { return DsPresentation.LAYER; } }

    public IDsHeaderHud CreateHud(RectTransform header, Rect place, float scale)
    {
        var hud = header.gameObject.AddComponent<DsHudView>();
        hud.Build(header, place.width, place.height, scale);
        return hud;
    }
}
#endif
