#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using VaporNative.DualScreen;
using UnityEngine;

public interface IDsMenuCopy
{
    int Index { get; }
    bool Ready { get; }
    bool Stale { get; }
    bool NativeOpen { get; }
    int TabAt(Vector2 world);
    void Open(int index);
    void Tick();
    void Release();
    void Destroy();
}

public abstract class DsGameMenu
{
    public static readonly Vector3 Place = new Vector3(2000f, 0f, 0f);

    const int BottomDisplay = 1;
    const float HalfHeight = 8.71f;
    const float HalfWidth = 10f;
    const float RetrySeconds = 2f;
    const float DrawnHeight = 1080f;

    readonly RectTransform _root;
    readonly string[] _ids;
    readonly DsLayout _layout;
    readonly DsHealthPlace _place;
    readonly Camera _camera;
    readonly IDsHeaderHud _hud;
    IDsMenuCopy _copy;
    int _wanted;
    float _nextTry;
    bool _idle = true, _paused, _visible, _transitioning, _companion = true, _disposed, _nativeOpen, _pressed;

    public static DsHealthPlace HealthPlace => DsHealthPlaces.Parse(PortSettings.GetString("dualscreen_hud"));

    protected DsGameMenu(RectTransform root, string[] ids, int layers, float depth, Vector2 health, float healthScale)
    {
        _root = root;
        _ids = ids;
        _layout = DsLayout.Current;
        _place = HealthPlace;
        _camera = BuildCamera(layers, depth);
        if (!HealthInCorner) return;
        float size = 2f * HalfHeight / DrawnHeight / UnitsPerPixel;
        var place = new Rect(ToLayout((Vector2)Place + new Vector2(-HalfWidth, HalfHeight)), health * size);
        var header = DsWidgets.Rect(root, "hud-header");
        DsWidgets.Place(header, place);
        _hud = DsFrame.Host.CreateHud(header, place, healthScale * size);
    }

    protected abstract IDsMenuCopy CreateCopy();
    protected abstract void Opened(int before, int index);
    protected abstract void TickPage(int index, float dt);
    protected abstract void PageGesture(int index, DsGesture gesture, Vector2 layoutPoint, Vector2 world);
    protected abstract void CancelPage();
    protected abstract void SuspendPage();
    protected abstract void DropPages();

    Camera BuildCamera(int layers, float depth)
    {
        var at = new GameObject("DsMenuCamera");
        UnityEngine.Object.DontDestroyOnLoad(at);
        at.transform.position = new Vector3(Place.x, 0f, -38.1f);
        var camera = at.AddComponent<Camera>();
        camera.enabled = false;
        camera.targetDisplay = BottomDisplay;
        camera.clearFlags = CameraClearFlags.Depth;
        camera.cullingMask = layers;
        camera.orthographic = true;
        camera.orthographicSize = Mathf.Max(HalfHeight, HalfWidth * _layout.Height / _layout.Width);
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 200f;
        camera.allowHDR = false;
        camera.allowMSAA = false;
        camera.useOcclusionCulling = false;
        camera.depth = depth;
        DirectDisplayPresentation.AddPrivateCamera(camera);
        return camera;
    }

    protected RectTransform Root => _root;
    protected bool HealthInCorner => _place.OnBottom();
    Vector2 Centre => new Vector2(_layout.Width, _layout.Height) * 0.5f;
    protected float UnitsPerPixel => 2f * _camera.orthographicSize / _layout.Height;

    Vector2 ToWorld(Vector2 layoutPoint) => (Vector2)Place +
        new Vector2(layoutPoint.x - Centre.x, Centre.y - layoutPoint.y) * UnitsPerPixel;

    protected Vector2 ToLayout(Vector2 world)
    {
        Vector2 off = (world - (Vector2)Place) / UnitsPerPixel;
        return new Vector2(Centre.x + off.x, Centre.y - off.y);
    }

    public string ActiveId => _ids[_wanted];
    public bool LayoutChanged => _place != HealthPlace || !_layout.MatchesSize(DsFrame.LayoutSize);
    public bool Paused => _paused;
    public bool Companion => _companion;

    bool Playing => !_disposed && _visible && !_idle && !_paused;
    bool Drawing => Playing && _companion && _copy != null && _copy.Ready;
    bool Live => Drawing && !_transitioning && !_nativeOpen;

    public void Finish(string preferredId) { _wanted = Mathf.Max(0, Array.IndexOf(_ids, preferredId)); }

    public void SetIdle(bool idle) { Change(ref _idle, idle); }
    public void SetPaused(bool paused) { Change(ref _paused, paused); }
    public void SetCompanion(bool on) { Change(ref _companion, on); }
    public void SetVisible(bool visible) { Change(ref _visible, visible); }
    public void SetTransitioning(bool transitioning) { Change(ref _transitioning, transitioning); }

    void Change(ref bool field, bool value)
    {
        if (_disposed || field == value) return;
        CancelTouch();
        field = value;
        Apply();
        if (_copy != null && !Live) _copy.Release();
    }

    protected void CancelTouch()
    {
        _pressed = false;
        if (_copy != null && !_copy.Stale && _copy.Index >= 0) CancelPage();
    }

    void Apply()
    {
        _camera.enabled = Drawing;
        if (_copy != null && !Drawing) SuspendPage();
        if (_hud != null) _hud.SetVisible(Playing && !_transitioning);
    }

    public void RestoreNative()
    {
        if (_hud != null) _hud.SetVisible(false);
        CancelTouch();
        if (_copy != null) _copy.Release();
    }

    public void Dispose()
    {
        if (_disposed) return;
        RestoreNative();
        _disposed = true;
        Drop();
        if (_hud != null) _hud.Stop();
        DirectDisplayPresentation.RemovePrivateCamera(_camera);
        UnityEngine.Object.Destroy(_camera.gameObject);
    }

    void Drop()
    {
        if (_copy == null) return;
        DropPages();
        _copy.Destroy();
        _copy = null;
    }

    public void Tick(float dt)
    {
        if (_disposed) return;
        if (_hud != null) _hud.SetVisible(Playing && !_transitioning);
        if (_copy != null && _copy.Stale)
        {
            Drop();
            Apply();
        }
        if (!Playing || !_companion || _transitioning) return;
        if (_copy == null)
        {
            if (Time.unscaledTime < _nextTry) return;
            _nextTry = Time.unscaledTime + RetrySeconds;
            _copy = CreateCopy();
            if (_copy == null) return;
        }
        _nativeOpen = _copy.NativeOpen;
        if (_nativeOpen) return;
        if (_copy.Ready && _copy.Index < 0)
        {
            Show(_wanted);
            Apply();
        }
        _copy.Tick();
        if (_copy.Ready && _copy.Index >= 0) TickPage(_copy.Index, dt);
    }

    void Show(int index)
    {
        int before = _copy.Index;
        if (before >= 0) CancelPage();
        _copy.Open(index);
        if (_copy.Index != before) Opened(before, _copy.Index);
    }

    public void OnGesture(DsGesture g)
    {
        if (!Live || _copy.Index < 0) return;
        Vector2 at = DsFrame.ToLayout(g.Position);
        if (g.Type == DsGestureType.Down) _pressed = _layout.Contains(at);
        if (!_pressed) return;
        Vector2 world = ToWorld(at);
        if (g.Type == DsGestureType.Tap)
        {
            int tab = _copy.TabAt(world);
            if (tab >= 0)
            {
                _wanted = tab;
                if (tab != _copy.Index) Show(tab);
                return;
            }
        }
        PageGesture(_copy.Index, g, at, world);
    }
}
#endif
