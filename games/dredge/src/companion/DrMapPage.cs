#if UNITY_ANDROID && !UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed class DrMapPage : IDrPage
{
    const float DragStart = 34f, MarkersEvery = 0.5f;
    static readonly Vector2 Paper = new Vector2(1800f, 1050f);

    readonly MapWindow _game;
    readonly Transform _root;
    readonly int _layer;
    readonly RectTransform _area, _mask, _contents, _boat, _lines, _letters, _numbers, _centre;
    readonly Transform _markers, _ooze, _fish;
    readonly RawImage _grid;
    readonly Image _boatImage;
    readonly Sprite[] _headings;
    readonly ChartView _view;
    readonly List<RectTransform> _steady = new List<RectTransform>();
    readonly List<GameObject> _placed = new List<GameObject>();
    readonly float _steadyScale, _perMetre;
    readonly int _columns, _rows;

    Vector2 _pressedAt;
    bool _dragging;
    float _nextMarkers;
    int _shownMarkers;

    public DrMapPage(MapWindow game, Transform root, Rect place, int layer)
    {
        _game = game;
        _root = root;
        _layer = layer;
        _area = DrParts.Box("Map", root, place);

        var contents = Part<RectTransform>("mapContents");
        Transform original = contents.parent.parent;
        RectTransform paper = DrParts.Copy(original, _area);
        _contents = DrParts.Twin(original, paper, contents);
        _mask = (RectTransform)_contents.parent;
        _boat = DrParts.Twin(original, paper, Part<RectTransform>("youAreHereMarkerTransform"));
        _boatImage = DrParts.Twin(original, paper, Part<Image>("boatImage"));
        _lines = DrParts.Twin(original, paper, Part<RectTransform>("gridLines"));
        _grid = DrParts.Twin(original, paper, Part<RawImage>("gridLinesImage"));
        _letters = DrParts.Twin(original, paper, Part<RectTransform>("coordsHorizontal"));
        _numbers = DrParts.Twin(original, paper, Part<RectTransform>("coordsVertical"));
        _markers = DrParts.Twin(original, paper, Part<Transform>("mapMarkerContainer"));
        _ooze = DrParts.Twin(original, paper, Part<Transform>("oozeMarkerContainer"));
        _fish = DrParts.Twin(original, paper, Part<Transform>("harvestPOIContainer"));
        var scales = Part<MapElementScaleMaintainer>("elementScaleMaintainer");
        _steadyScale = DsPrivate.Get<float>(scales, "fixedScale");
        foreach (var element in DsPrivate.Get<List<RectTransform>>(scales, "transforms"))
            if (element != null && element.IsChildOf(contents)) _steady.Add(DrParts.Twin(original, paper, element));

        var stamps = DrParts.Twin(original, paper, Part<MapStampContainer>("mapStampContainer"));
        var cursor = DrParts.Twin(original, paper, Part<Image>("crosshairImage"));
        DrParts.Remove(stamps);
        DrParts.Remove(cursor);
        foreach (var holder in new[] { _markers, _ooze, _fish }) DrParts.Empty(holder);

        paper.anchorMin = paper.anchorMax = paper.pivot = new Vector2(0.5f, 0.5f);
        paper.anchoredPosition = Vector2.zero;
        paper.sizeDelta = Paper;

        _headings = DsPrivate.Get<Sprite[]>(game, "boatSprites");
        _columns = DsPrivate.Get<int>(game, "horizontalSectors");
        _rows = DsPrivate.Get<int>(game, "verticalSectors");
        _perMetre = DsPrivate.Get<float>(game, "mapViewRectWidth") / 2000f / 0.95f;
        _view = new ChartView(
            DsPrivate.Get<float>(game, "minZoom"), DsPrivate.Get<float>(game, "maxZoom"),
            DsPrivate.Get<float>(game, "confinementRadius"), DsPrivate.Get<float>(game, "currentZoomLevel"));

        var cabin = (CabinPanel)GameManager.Instance.UI.PlayerTabbedPanel.TabbedPanels[2].panel;
        _centre = DrParts.Copy(DsPrivate.Get<BasicButtonWrapper>(cabin, "mapButton"), _area);
        DrParts.Place(_centre, new Rect(place.width - 440f, place.height - 116f, 385f, 63f), 1.4f);
        DrParts.Remove(_centre.GetComponentInChildren<ControlPromptIcon>(true));
        DrParts.Say(_centre, "prompt.recenter-map");
    }

    T Part<T>(string name) => DsPrivate.Get<T>(_game, name);

    public void Show(bool shown)
    {
        _area.gameObject.SetActive(shown);
        _nextMarkers = 0f;
    }

    public void Touch(DsGesture gesture, Vector2 point)
    {
        Vector2 size = _contents.rect.size;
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
                Vector2 at = (Vector2)_mask.InverseTransformPoint(_root.TransformPoint(point)) - _mask.rect.center;
                _view.ZoomAt(at.x / size.x, at.y / size.y, gesture.Scale);
                break;
            case DsGestureType.Tap:
                if (DrParts.Contains(_centre, _root, point)) _view.Return();
                break;
        }
    }

    public void Refresh(GameManager game)
    {
        Vector2 size = _contents.rect.size, boat = OnMap(game.Player.transform.position);
        _view.Follow(boat.x / size.x + 0.5f, boat.y / size.y + 0.5f);
        if (_centre.gameObject.activeSelf == _view.Following) _centre.gameObject.SetActive(!_view.Following);

        var pivot = new Vector2(_view.X, _view.Y);
        var scale = new Vector3(_view.Zoom, _view.Zoom, _view.Zoom);
        _contents.pivot = pivot;
        _letters.pivot = new Vector2(pivot.x, 0.5f);
        _numbers.pivot = new Vector2(0.5f, pivot.y);
        _contents.localScale = _lines.localScale = _letters.localScale = _numbers.localScale = scale;
        Rect lines = _grid.uvRect;
        lines.position = new Vector2(pivot.x * _columns + 0.5f, pivot.y * _rows + 0.5f);
        _grid.uvRect = lines;

        _boat.anchoredPosition = boat;
        _boatImage.sprite = _headings[Mathf.RoundToInt(game.Player.transform.eulerAngles.y / 22.5f)];

        if (Time.unscaledTime >= _nextMarkers)
        {
            _nextMarkers = Time.unscaledTime + MarkersEvery;
            PlaceMarkers(game);
        }
        float steady = _steadyScale / _view.Zoom;
        foreach (var element in _steady)
            if (element != null) element.localScale = new Vector3(steady, steady, steady);
    }

    Vector2 OnMap(Vector3 place) => new Vector2(place.x, place.z) * _perMetre;

    void PlaceMarkers(GameManager game)
    {
        SaveData save = game.SaveData;
        List<OozePatch> ooze = game.OozePatchManager ? game.OozePatchManager.GetAllActiveOozePatches() : new List<OozePatch>();
        int shown = 17;
        foreach (var marker in save.mapMarkers) shown = shown * 31 + marker.id.GetHashCode();
        foreach (var pot in save.serializedCrabPotPOIs) shown = shown * 31 + pot.GetPosition().GetHashCode();
        foreach (var stamp in save.mapStamps) shown = shown * 31 + stamp.x.GetHashCode() ^ stamp.z.GetHashCode() ^ (int)stamp.stampType;
        foreach (string id in save.harvestPOIMapMarkers) shown = shown * 31 + id.GetHashCode();
        foreach (var patch in ooze) shown = shown * 31 + patch.GetInstanceID();
        if (shown == _shownMarkers) return;
        _shownMarkers = shown;

        foreach (var marker in _placed)
        {
            _steady.Remove((RectTransform)marker.transform);
            Object.Destroy(marker);
        }
        _placed.Clear();

        foreach (var saved in save.mapMarkers)
        {
            MapMarkerData data = game.DataLoader.allMapMarkers.Find(marker => marker.name == saved.id);
            if (data == null) continue;
            bool wreck = data.mapMarkerType == MapMarkerType.IRONHAVEN_WRECK;
            Place(wreck ? "ironhavenWreckMapMarkerPrefab" : "mainMapMarkerPrefab", _markers, data.x, data.z);
        }
        string material = Part<SpatialItemData>("materialPotData").id;
        foreach (var pot in save.serializedCrabPotPOIs)
        {
            Vector2 at = pot.GetPosition();
            Place(pot.deployableItemId == material ? "materialPotPrefab" : "crabPotPrefab", _markers, at.x, at.y);
        }
        foreach (var patch in ooze) Place("oozeSpotPrefab", _ooze, patch.transform.position.x, patch.transform.position.z);
        var looks = Part<MapStampConfig>("config");
        foreach (var stamp in save.mapStamps)
            Place("mapStampPrefab", _markers, stamp.x, stamp.z).GetComponent<MapStamp>().Init(
                looks.stampSprites[(int)stamp.stampType], game.LanguageManager.GetColor(looks.stampColors[(int)stamp.stampType]), stamp);
        foreach (string id in save.harvestPOIMapMarkers)
            if (game.HarvestPOIManager.harvestPOILookup.TryGetValue(id, out HarvestPOI spot))
                Place("harvestPOIPrefab", _fish, spot.transform.position.x, spot.transform.position.z).GetComponent<MapHarvestPOIMarker>().Init(spot);
    }

    GameObject Place(string prefab, Transform holder, float x, float z)
    {
        GameObject marker = Object.Instantiate(Part<GameObject>(prefab), holder);
        var place = (RectTransform)marker.transform;
        place.anchoredPosition = new Vector2(x, z) * _perMetre;
        DrParts.OnLayer(place, _layer);
        _placed.Add(marker);
        _steady.Add(place);
        return marker;
    }
}
#endif
