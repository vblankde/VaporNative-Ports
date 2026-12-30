#if UNITY_ANDROID && !UNITY_EDITOR
using System.Linq;
using GlobalEnums;
using UnityEngine;
using UnityEngine.UI;

public sealed class DsMenuMap
{
    enum View { Undecided, Full, Area, Markers }

    static readonly Rect FullWindow = Rect.MinMaxRect(-4.2f, -13.6f, 12.3f, -1.6f);
    const float GrabRadius = 0.7f;
    const float PinchIn = 1.15f;

    readonly DsMenuCopy _copy;
    readonly DsMapView _view;
    readonly RawImage _raw;
    readonly GameObject _area;
    readonly Rect _panel;
    readonly Rect _window;
    readonly float _unit;
    InventoryWideMap _wide;
    InventoryItemWideMapZone[] _zones;
    Vector3 _wideScale;
    View _shown;
    MapZone _here;
    float _nextWide;
    float _pinch = 1f;

    public DsMenuMap(RectTransform root, DsMenuCopy copy, System.Func<Vector2, Vector2> toLayout, float unit)
    {
        _copy = copy;
        _unit = unit;
        _window = Rect.MinMaxRect(-4.95f, -13.3f, 13.05f, copy.Layout.HealthInCorner ? -1.1f : -0.6f);
        Vector2 origin = copy.Menu.position;
        Vector2 a = toLayout(origin + new Vector2(_window.xMin, _window.yMax));
        Vector2 b = toLayout(origin + new Vector2(_window.xMax, _window.yMin));
        _panel = Rect.MinMaxRect(a.x, a.y, b.x, b.y);

        var area = DsWidgets.Rect(root, "map");
        DsWidgets.Place(area, _panel);
        _area = area.gameObject;
        var render = DsWidgets.Rect(area, "render");
        DsWidgets.Stretch(render);
        _raw = render.gameObject.AddComponent<RawImage>();
        _raw.raycastTarget = false;
        _view = new DsMapView(area) { Mode = DsMapView.Frame.World };
        _view.Build(Mathf.RoundToInt(_panel.width), Mathf.RoundToInt(_panel.height));
        _raw.texture = _view.Texture;
        var fade = DsWidgets.Icon(area, "edge-fade", DsTheme.EdgeFade, Color.white);
        fade.type = Image.Type.Sliced;
        fade.useSpriteMesh = false;
        fade.preserveAspect = false;
        DsWidgets.Stretch(fade.rectTransform);
        _area.SetActive(false);
        copy.Picker.Close();
        Buttons();
    }

    public void Destroy()
    {
        _view.Destroy();
        Object.Destroy(_area);
    }

    public void Open()
    {
        _shown = View.Undecided;
        _view.Focus = null;
        _view.ResetView();
    }

    public void Close()
    {
        _copy.Picker.Close();
        _view.SetVisible(false);
        _area.SetActive(false);
        _shown = View.Undecided;
    }

    public void Suspend()
    {
        _view.SetVisible(false);
        _area.SetActive(false);
    }

    public void Tick()
    {
        if (!_view.Poll()) { _view.SetVisible(false); return; }
        if (_shown == View.Undecided)
        {
            _here = _view.CurrentZone;
            Show(_view.HasMapHere ? View.Area : View.Full);
        }
        if (_shown == View.Full)
        {
            _view.SetVisible(false);
            if (Time.unscaledTime >= _nextWide) PlaceWide();
        }
        else
        {
            var zone = _view.CurrentZone;
            if (zone != _here)
            {
                _here = zone;
                if (_view.Focus == null && !_view.ViewMoved) _view.ResetAnimated();
            }
            _area.SetActive(true);
            _view.SetVisible(_view.Drive());
        }
        Buttons();
    }

    void Show(View view)
    {
        _shown = view;
        bool full = view == View.Full;
        _view.MarkerZoom = view == View.Markers;
        _area.SetActive(!full);
        if (full)
        {
            if (_wide == null) BuildWide();
            PlaceWide();
        }
        if (_wide != null) _wide.FadeGroup.AlphaSelf = full ? 1f : 0f;
        if (view == View.Markers) _copy.Picker.Open(ToWorld(_panel.center));
        else _copy.Picker.Close();
        Buttons();
    }

    void Buttons()
    {
        var layout = _copy.Layout;
        layout.Markers.Show(_shown == View.Area && _copy.Picker.Any);
        layout.ZoomOut.Show(_shown == View.Area);
        layout.Reset.Show(_shown == View.Area && (_view.ViewMoved || _view.Focus != null) && !_view.Resetting);
        layout.CancelMarkers.Show(_shown == View.Markers);
        bool pins = _shown == View.Area && _copy.Pins.Any;
        layout.Key.Show(pins);
        if (pins) layout.Key.Label(_copy.Pins.NextLabel);
        layout.MapKey.SetActive(pins && _copy.Pins.KeyShown);
        layout.MapArrows.Show(_shown == View.Area, _view.Edges);
    }

    void BuildWide()
    {
        _wide = Object.Instantiate(_copy.WideMapPrefab, _copy.Layout.Find("Map"));
        _wideScale = _wide.transform.localScale;
        _zones = _wide.GetComponentsInChildren<InventoryItemWideMapZone>(true);
    }

    void PlaceWide()
    {
        _nextWide = Time.unscaledTime + 1f;
        var here = _view.CurrentZone;
        foreach (var zone in _zones)
        {
            DsPrivate.Call(zone, "EvaluateUnlocked");
            if (!zone.gameObject.activeSelf) continue;
            if (zone.EnumerateMapZones().Contains(here)) zone.Select(null);
            else zone.Deselect();
        }
        var at = _wide.transform;
        at.localScale = _wideScale;
        _wide.UpdatePositions();

        var parts = _wide.GetComponentsInChildren<SpriteRenderer>().Where(part => part.enabled && part.sprite != null).ToArray();
        if (parts.Length == 0) return;
        Bounds bounds = parts[0].bounds;
        foreach (var part in parts) bounds.Encapsulate(part.bounds);
        float fit = Mathf.Min(1f, FullWindow.width / bounds.size.x, FullWindow.height / bounds.size.y);
        Vector2 centre = (Vector2)_copy.Menu.position + FullWindow.center;
        Vector2 from = at.position;
        Vector2 off = ((Vector2)bounds.center - from) * fit;
        at.localScale = new Vector3(_wideScale.x * fit, _wideScale.y * fit, _wideScale.z);
        at.position = new Vector3(centre.x - off.x, centre.y - off.y, at.position.z);
    }

    public void OnGesture(DsGesture g, Vector2 layoutPoint, Vector2 world)
    {
        if (_shown == View.Undecided) return;
        if (g.Type == DsGestureType.Tap && Button(world)) return;
        if (_shown == View.Full) { FullGesture(g, world); return; }

        if (g.Type == DsGestureType.Down) _view.StopMotion();
        if (_shown == View.Markers && g.Type == DsGestureType.Tap)
        {
            if (!_copy.Picker.Tap(world) && _panel.Contains(layoutPoint)) Mark(layoutPoint, world);
            return;
        }
        if (!_panel.Contains(layoutPoint)) return;
        if (g.Type == DsGestureType.Drag) _view.Pan(g.Delta);
        else if (g.Type == DsGestureType.Fling) _view.Fling(g.Delta);
        else if (g.Type == DsGestureType.Pinch)
        {
            Vector2 from = layoutPoint - _panel.center;
            _view.Zoom(g.Scale, new Vector2(from.x, -from.y));
        }
    }

    bool Button(Vector2 world)
    {
        var layout = _copy.Layout;
        if (layout.Markers.Hit(world)) Show(View.Markers);
        else if (layout.CancelMarkers.Hit(world)) Show(View.Area);
        else if (layout.ZoomOut.Hit(world)) Show(View.Full);
        else if (layout.Key.Hit(world)) _copy.Pins.Next(world);
        else if (layout.Reset.Hit(world))
        {
            _view.Focus = null;
            _view.ResetAnimated();
        }
        else return false;
        return true;
    }

    void FullGesture(DsGesture g, Vector2 world)
    {
        if (g.Type == DsGestureType.Down) _pinch = 1f;
        else if (g.Type == DsGestureType.Pinch)
        {
            _pinch *= g.Scale;
            if (_pinch < PinchIn) return;
        }
        else if (g.Type != DsGestureType.Tap) return;
        if (g.Type == DsGestureType.Down) return;

        var zone = ZoneAt(world);
        if (zone == null) return;
        _pinch = 1f;
        bool here = zone.EnumerateMapZones().Contains(_view.CurrentZone);
        _view.Focus = here ? (Vector2?)null : -GameManager.instance.gameMap.GetZoomPositionNew(zone.ZoomToZone);
        _view.ResetView();
        Show(View.Area);
    }

    InventoryItemWideMapZone ZoneAt(Vector2 world)
    {
        InventoryItemWideMapZone best = null;
        float smallest = float.MaxValue;
        foreach (var zone in _zones)
        {
            if (!zone.gameObject.activeInHierarchy) continue;
            Bounds bounds = zone.GetComponent<SpriteRenderer>().bounds;
            float size = bounds.size.x * bounds.size.y;
            if (size >= smallest || !bounds.Contains(new Vector3(world.x, world.y, bounds.center.z))) continue;
            smallest = size;
            best = zone;
        }
        return best;
    }

    void Mark(Vector2 layoutPoint, Vector2 world)
    {
        var picker = _copy.Picker;
        picker.MovePin(world);
        if (RemoveNear(layoutPoint)) picker.Placed(false);
        else
        {
            int left;
            var list = DsMarkers.Placed(picker.Selected, out left);
            Vector2 local;
            if (left <= 0) { picker.Failed(); return; }
            if (!_view.TryToMapLocal(ToViewport(layoutPoint), out local)) return;
            list.Add(local);
            picker.Placed(true);
        }
        _view.RefreshMarkers();
    }

    bool RemoveNear(Vector2 layoutPoint)
    {
        float nearest = GrabRadius / _unit;
        System.Collections.Generic.List<Vector2> from = null;
        int index = -1;
        for (int type = 0; type < _copy.Picker.Types; type++)
        {
            int left;
            var list = DsMarkers.Placed(type, out left);
            for (int i = 0; i < list.Count; i++)
            {
                Vector2 uv;
                if (!_view.TryToViewport(list[i], out uv)) continue;
                Vector2 at = new Vector2(_panel.x + uv.x * _panel.width, _panel.y + (1f - uv.y) * _panel.height);
                float off = Vector2.Distance(at, layoutPoint);
                if (off >= nearest) continue;
                nearest = off;
                from = list;
                index = i;
            }
        }
        if (from == null) return false;
        from.RemoveAt(index);
        return true;
    }

    Vector2 ToViewport(Vector2 layoutPoint) =>
        new Vector2((layoutPoint.x - _panel.x) / _panel.width, 1f - (layoutPoint.y - _panel.y) / _panel.height);

    Vector2 ToWorld(Vector2 layoutPoint)
    {
        Vector2 centre = (Vector2)_copy.Menu.position + _window.center;
        return centre + new Vector2(layoutPoint.x - _panel.center.x, _panel.center.y - layoutPoint.y) * _unit;
    }
}
#endif
