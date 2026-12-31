#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using System.Collections;
using VaporNative.DualScreen;
using UnityEngine;

public sealed class VhCompanion : MonoBehaviour, IDirectDisplayContent
{
    const int DisplayIndex = 1, ContentLayer = 3, OverlayLayer = 6;
    const string Setting = "dualscreen_enabled";

    static VhCompanion _instance;

    DirectDisplayPresentation _presentation;
    DirectDisplayHost _host;
    VhScreen _screen;
    bool _active;

    static void Bootstrap()
    {
        PortSettings.Changed += Apply;
        Apply();
    }

    static void Apply()
    {
        bool wanted = PortSettings.GetBool(Setting);
        if (_instance != null)
        {
            _instance._host.SetEnabled(wanted);
            if (!wanted) _instance.DropScreen();
            _instance.enabled = wanted;
        }
        if (!wanted || _instance != null) return;
        var holder = new GameObject("VhCompanion");
        DontDestroyOnLoad(holder);
        _instance = holder.AddComponent<VhCompanion>();
    }

    static bool Connected => Display.displays.Length > DisplayIndex;

    void Awake()
    {
        DsTouch.RestInterval = 0.05f;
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
            _presentation.OverlayCamera.gameObject.SetActive(false);
            _presentation.KeepPicture();
            _host.SetPresentationReady(true, _presentation.Width, _presentation.Height);
        }
        else _host.SetPresentationReady(false);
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
        var inventory = InventoryGui.instance;
        var minimap = Minimap.instance;
        if (_screen != null && !_screen.BelongsTo(inventory, minimap)) DropScreen();
        if (_screen == null && inventory != null && minimap != null && Player.m_localPlayer != null)
            _screen = new VhScreen(_presentation.Root, ContentLayer, inventory, minimap);
        if (_screen != null) _screen.Update(Player.m_localPlayer);
        _presentation.DrawWhenChanged(VhParts.TakeChanged());
    }

    void DropScreen()
    {
        if (_screen == null) return;
        _screen.Dispose();
        _screen = null;
        VhParts.Changed();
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

    public void SetTransportActive(bool active)
    {
        _active = active;
        VhParts.Changed();
    }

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
