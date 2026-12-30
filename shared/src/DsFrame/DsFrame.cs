// DsFrame — the seam between the game-neutral lower-screen frame (DsGameMenu and
// its widgets) and the game that hosts it. Each game installs one host before
// it builds a menu; the frame asks the host for the few things only the game
// can answer (the canvas, the resident HUD) and never names a game type itself.

#if UNITY_ANDROID && !UNITY_EDITOR
using VaporNative.DualScreen;
using UnityEngine;

/// <summary>The resident HUD drawn in the menu's top left corner.</summary>
public interface IDsHeaderHud
{
    void SetVisible(bool visible);
    void Stop();
}

public interface IDsFrameHost
{
    /// <summary>The canvas' logical size; zero while the presentation is not built.</summary>
    Vector2 LayoutSize { get; }
    /// <summary>The private display-1 layer the shell's canvas draws on.</summary>
    int ContentLayer { get; }
    /// <summary>Build the resident HUD inside the header; a scale of 1 is 55 pixels a mask.</summary>
    IDsHeaderHud CreateHud(RectTransform header, Rect place, float scale);
}

public static class DsFrame
{
    public static IDsFrameHost Host { get; set; }

    public static int ContentLayer { get { return Host != null ? Host.ContentLayer : 0; } }

    public static Vector2 LayoutSize
    {
        get
        {
            Vector2 size = Host != null ? Host.LayoutSize : Vector2.zero;
            if (size.x > 0f && size.y > 0f) return size;
            return new Vector2(DirectDisplayPresentation.PanelW > 0 ? DirectDisplayPresentation.PanelW : 1240,
                               DirectDisplayPresentation.PanelH > 0 ? DirectDisplayPresentation.PanelH : 1080);
        }
    }

    public static float InputHeight
    {
        get { return DirectDisplayPresentation.PanelH > 0 ? DirectDisplayPresentation.PanelH : LayoutSize.y; }
    }

    public static Vector2 ToLayout(Vector2 panelPoint) { return DirectDisplayPresentation.ToLayout(panelPoint); }
}
#endif
