#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using System.Collections;
using VaporNative.DualScreen;
using UnityEngine;
using UnityEngine.UI;

public sealed class DrCompanion : MonoBehaviour, IDirectDisplayContent
{
    const int DisplayIndex = 1, ContentLayer = 3, OverlayLayer = 31;
    const string Setting = "dualscreen_enabled";

    static DrCompanion _instance;

    DirectDisplayPresentation _presentation;
    DirectDisplayHost _host;
    DrScreen _screen;
    Image _backdrop;
    bool _active;

    static void Bootstrap()
    {
        PortSettings.Changed += Apply;
        Apply();
    }

    static void Apply()
    {
        bool wanted = PortSettings.GetBool(Setting);
        if (_instance != null) _instance._host.SetEnabled(wanted);
        if (!wanted || _instance != null) return;
        var holder = new GameObject("DrCompanion");
        DontDestroyOnLoad(holder);
        _instance = holder.AddComponent<DrCompanion>();
    }

    static bool Connected => Display.displays.Length > DisplayIndex;

    void Awake()
    {
        _presentation = new DirectDisplayPresentation(
            transform, DisplayIndex, ContentLayer, OverlayLayer, 1240, 1080, (key, fallback) => fallback,
            DsTouch.Begin, () => DsTouch.Ready, () => DsTouch.SurfaceSize, DsTouch.Stop);
        _host = new DirectDisplayHost(
            () => StartCoroutine(Bringup()), _presentation.SetVisible, FenceTouches, _presentation.Dispose);
        _host.AttachContent(this);
        Display.onDisplaysUpdated += DisplaysChanged;
        _host.SetDisplayPresent(Connected);
    }

    IEnumerator Bringup()
    {
        yield return _presentation.Bringup();
        if (_host.IsDisposed) yield break;
        _host.SetDisplayPresent(Connected);
        if (Connected && _presentation.Ready)
        {
            DrawWithoutCameras();
            _host.SetPresentationReady(true, _presentation.Width, _presentation.Height);
        }
        else _host.SetPresentationReady(false);
    }

    void DrawWithoutCameras()
    {
        _presentation.Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _presentation.Canvas.targetDisplay = DisplayIndex;
        _presentation.Camera.gameObject.SetActive(false);
        _presentation.OverlayCamera.gameObject.SetActive(false);
        if (_backdrop != null) return;
        Vector2 size = _presentation.Root.rect.size;
        _backdrop = DrParts.Box("Backdrop", _presentation.Root, new Rect(Vector2.zero, size)).gameObject.AddComponent<Image>();
        _backdrop.color = Color.black;
        _backdrop.raycastTarget = false;
    }

    void Update()
    {
        if (!_active) return;
        if (!DsTouch.Ready)
        {
            _host.SetPresentationReady(false);
            _presentation.MarkUnavailable();
            _host.SetDisplayPresent(Connected);
            return;
        }
        _presentation.SweepCameras();
        var game = GameManager.Instance;
        UIController menus = game != null ? game.UI : null;
        bool sailing = menus != null && game.Player != null && game.IsPlaying;
        if (_screen != null && !(sailing && _screen.BelongsTo(menus))) DropScreen();
        if (!sailing) return;
        if (_screen == null) _screen = new DrScreen(_presentation.Root, ContentLayer, menus);
        _screen.Update(game);
    }

    void DropScreen()
    {
        if (_screen != null) _screen.Dispose();
        _screen = null;
    }

    void DisplaysChanged()
    {
        _host.SetDisplayPresent(Connected);
        if (!Connected) _presentation.MarkUnavailable();
    }

    void OnApplicationPause(bool paused)
    {
        _host.SetDisplayPresent(Connected);
        if (!Connected) _presentation.MarkUnavailable();
        _host.SetPaused(paused);
    }

    static void FenceTouches(bool active)
    {
        if (!active) DsTouch.Stop();
        else if (!DsTouch.Begin()) throw new InvalidOperationException("The bottom screen's touches could not be captured");
    }

    public void SetTransportActive(bool active) => _active = active;

    public void OnPanelGeometry(float width, float height) => DropScreen();

    public void Dispose() => DropScreen();

    void OnDestroy()
    {
        Display.onDisplaysUpdated -= DisplaysChanged;
        _instance = null;
        _host.Dispose();
    }
}
#endif
