#if UNITY_ANDROID && !UNITY_EDITOR
using System.Collections.Generic;
using Splatform;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class VhMapPage : VhPage
{
    sealed class Marker
    {
        public RectTransform Place, NamePlace;
        public Image Icon;
        public GameObject Checked;
        public TMP_Text Name;
        public string Words;
    }

    const float PinScale = 1.4f, DragStart = 34f;

    readonly Minimap _game;
    readonly Transform _root;
    readonly RectTransform _pins, _player, _ship, _centre;
    readonly RawImage _map;
    readonly Material _paint, _gamePaint;
    readonly TMP_Text _biome;
    readonly List<Marker> _markers = new List<Marker>();
    readonly GameObject _nameOriginal;
    readonly int _layer;
    readonly MapView _view;
    Vector2 _pressedAt;
    bool _dragging;
    ChangeCheck _check;

    public VhMapPage(Minimap game, Transform root, Rect place, Component button, int layer) : base("Map", root, place)
    {
        _game = game;
        _root = root;
        _layer = layer;
        _view = new MapView(game.m_minZoom, game.m_maxZoom, game.LargeZoom) { Aspect = place.width / place.height };
        _gamePaint = game.m_mapImageLarge.material;
        _paint = new Material(_gamePaint);
        _map = VhParts.Box("Land", Page, new Rect(Vector2.zero, place.size)).gameObject.AddComponent<RawImage>();
        _map.texture = game.m_mapImageLarge.texture;
        _map.material = _paint;
        _map.raycastTarget = false;
        _pins = VhParts.Box("Pins", Page, new Rect(Vector2.zero, place.size));
        _nameOriginal = DsPrivate.Get<GameObject>(game, "m_pinNamePrefab");
        _ship = Pinned(VhParts.Copy(game.m_largeShipMarker, Page));
        _player = Pinned(VhParts.Copy(game.m_largeMarker, Page));
        _biome = VhParts.Words(game.m_biomeNameLarge, Page, new Rect(place.width - 624f, 12f, 600f, 48f), 36f, TextAlignmentOptions.Right);
        _centre = VhScreen.Button(button, Page, new Rect(place.width - 250f, place.height - 78f, 230f, 62f), "$hud_snappoint_center");
    }

    public override void Touch(DsGesture gesture, Vector2 point, Player player)
    {
        Vector2 size = Page.rect.size;
        switch (gesture.Type)
        {
            case DsGestureType.Down:
                _pressedAt = point;
                _dragging = false;
                break;
            case DsGestureType.Drag:
                _dragging |= (point - _pressedAt).magnitude > DragStart;
                if (_dragging) _view.Pan(gesture.Delta.x / size.x, gesture.Delta.y / size.y);
                break;
            case DsGestureType.Pinch:
                Vector2 at = (Vector2)Page.InverseTransformPoint(_root.TransformPoint(point)) - Page.rect.min;
                _view.ZoomAt(at.x / size.x, at.y / size.y, gesture.Scale);
                break;
            case DsGestureType.Tap:
                if (VhParts.Contains(_centre, _root, point)) _view.Return();
                break;
        }
    }

    public override void Refresh(Player player)
    {
        Vector2 here = OnMap(player.transform.position);
        _view.Follow(here.x, here.y);
        float shared = DsPrivate.Get<float>(_game, "m_sharedMapDataFade");
        bool[] visible = DsPrivate.Get<bool[]>(_game, "m_visibleIconTypes");
        var pins = DsPrivate.Get<List<Minimap.PinData>>(_game, "m_pins");
        Ship ship = player.GetControlledShip();
        float heading = Utils.GetMainCamera().transform.eulerAngles.y;
        if (!SomethingChanged(player, here, heading, ship, pins, visible, shared)) return;
        VhParts.Changed();
        _centre.gameObject.SetActive(!_view.Following);
        _map.uvRect = new Rect(_view.Left, _view.Bottom, _view.Width, _view.Height);
        _paint.SetFloat("_zoom", _view.Zoom);
        _paint.SetFloat("_pixelSize", 200f / _view.Zoom);
        _paint.SetFloat("_SharedFade", _gamePaint.GetFloat("_SharedFade"));
        float world = _game.m_textureSize * _game.m_pixelSize;
        _paint.SetVector("_mapCenter", new Vector3((_view.X - 0.5f) * world, 0f, (_view.Y - 0.5f) * world));
        VhParts.Say(_biome, Localization.instance.Localize(player.GetCurrentBiomeData().GetName()));

        Point(_player, true, player.transform.position, heading);
        Point(_ship, ship != null, ship != null ? ship.transform.position : Vector3.zero, ship != null ? ship.transform.eulerAngles.y : 0f);
        RefreshPins(pins, visible, shared);
    }

    bool SomethingChanged(Player player, Vector2 here, float heading, Ship ship, List<Minimap.PinData> pins, bool[] visible, float shared)
    {
        float point = _view.Height / Page.rect.height;
        _check.Add(_view.X, point);
        _check.Add(_view.Y, point);
        _check.Add(_view.Zoom, _view.Zoom * 0.001f);
        _check.Add(_view.Following);
        _check.Add(here.x, point);
        _check.Add(here.y, point);
        _check.Add(heading, 2f);
        _check.Add(player.GetCurrentBiome().GetHashCode());
        _check.Add(shared, 0.02f);
        if (ship != null)
        {
            Vector2 at = OnMap(ship.transform.position);
            _check.Add(at.x, point);
            _check.Add(at.y, point);
            _check.Add(ship.transform.eulerAngles.y, 2f);
        }
        foreach (bool kind in visible) _check.Add(kind);
        foreach (var pin in pins)
        {
            Vector2 at = OnMap(pin.m_pos);
            if (!_view.Shows(at.x, at.y)) continue;
            _check.Add(at.x, point);
            _check.Add(at.y, point);
            _check.Add(pin.m_icon);
            _check.Add(pin.m_name);
            _check.Add(pin.m_checked);
            if (pin.m_animate) _check.Add(Time.time, 0.1f);
        }
        return _check.Changed();
    }

    public override void Dispose() => Object.Destroy(_paint);

    void Point(RectTransform marker, bool shown, Vector3 position, float heading)
    {
        Vector2 at = OnMap(position);
        shown &= _view.Shows(at.x, at.y);
        marker.gameObject.SetActive(shown);
        if (!shown) return;
        marker.anchoredPosition = Local(at);
        marker.localRotation = Quaternion.Euler(0f, 0f, -heading);
    }

    void RefreshPins(List<Minimap.PinData> pins, bool[] visible, float shared)
    {
        int used = 0;
        foreach (var pin in pins)
        {
            Vector2 at = OnMap(pin.m_pos);
            if (!_view.Shows(at.x, at.y) || !visible[(int)pin.m_type] || (pin.m_ownerID != 0L && shared <= 0f)) continue;
            if (used == _markers.Count) _markers.Add(NewMarker());
            Draw(_markers[used++], pin, Local(at), shared);
        }
        for (int i = used; i < _markers.Count; i++)
        {
            _markers[i].Place.gameObject.SetActive(false);
            _markers[i].NamePlace.gameObject.SetActive(false);
        }
    }

    void Draw(Marker marker, Minimap.PinData pin, Vector2 at, float shared)
    {
        Color colour = pin.m_ownerID != 0L ? new Color(0.7f, 0.7f, 0.7f, 0.8f * shared) : Color.white;
        float size = _game.m_pinSizeLarge * PinScale * (pin.m_doubleSize ? 2f : 1f);
        if (pin.m_animate) size *= 0.8f + Mathf.Sin(Time.time * 5f) * 0.2f;
        if (pin.m_worldSize > 0f) size = pin.m_worldSize / _game.m_pixelSize / _game.m_textureSize / _view.Height * Page.rect.height;
        marker.Place.gameObject.SetActive(true);
        marker.Place.anchoredPosition = at;
        marker.Place.sizeDelta = new Vector2(size, size);
        marker.Icon.sprite = pin.m_icon;
        marker.Icon.color = colour;
        marker.Checked.SetActive(pin.m_checked);

        bool named = pin.m_name.Length > 0 && _view.Zoom < _game.m_showNamesZoom;
        marker.NamePlace.gameObject.SetActive(named);
        if (!named) return;
        marker.NamePlace.anchoredPosition = at;
        marker.Name.color = colour;
        if (marker.Words == pin.m_name) return;
        marker.Words = pin.m_name;
        marker.Name.text = NameOf(pin);
    }

    static string NameOf(Minimap.PinData pin)
    {
        string name = Localization.instance.Localize(pin.m_name);
        bool mine = !pin.m_author.IsValid || pin.m_author == PlatformManager.DistributionPlatform.LocalUser.PlatformUserID;
        return mine ? name : CensorShittyWords.FilterUGC(name, UGCType.Text, pin.m_author, 0L);
    }

    Marker NewMarker()
    {
        var place = Pinned(VhParts.Copy(_game.m_pinPrefab.transform, _pins));
        var name = Pinned(VhParts.Copy(_nameOriginal.transform, _pins));
        name.localScale = Vector3.one * PinScale;
        VhParts.OnLayer(_pins, _layer);
        return new Marker
        {
            Place = place,
            NamePlace = name,
            Icon = place.GetComponent<Image>(),
            Checked = place.Find("Checked").gameObject,
            Name = name.GetComponentInChildren<TMP_Text>(true),
        };
    }

    static RectTransform Pinned(RectTransform marker)
    {
        marker.anchorMin = marker.anchorMax = Vector2.zero;
        marker.localScale = Vector3.one * PinScale;
        return marker;
    }

    Vector2 OnMap(Vector3 position)
    {
        float world = _game.m_textureSize * _game.m_pixelSize;
        return new Vector2(position.x / world + 0.5f, position.z / world + 0.5f);
    }

    Vector2 Local(Vector2 at) => Vector2.Scale(new Vector2(_view.Across(at.x), _view.Up(at.y)), Page.rect.size);
}
#endif
