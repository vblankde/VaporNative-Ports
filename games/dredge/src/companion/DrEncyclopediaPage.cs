#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public sealed class DrEncyclopediaPage : IDrPage
{
    const float BookScale = 0.95f, RowHeight = 66f, ButtonScale = 1.3f, CornerSize = 200f, SwipeDistance = 100f, LooksEvery = 0.25f;

    sealed class Choice
    {
        public RectTransform Place;
        public Action Chosen;
    }

    readonly Transform _root;
    readonly int _layer;
    readonly RectTransform _area;
    readonly EncyclopediaPage _left, _right;
    readonly GameObject _before, _after;
    readonly List<AberrationInfoUI> _links = new List<AberrationInfoUI>();
    readonly List<Choice> _choices = new List<Choice>();
    readonly List<HarvestableType> _kinds;
    readonly List<Image> _kindFaces = new List<Image>();
    readonly List<Color> _kindColors = new List<Color>();
    readonly ColorBlock _on, _off;
    readonly List<FishItemData> _all;
    readonly HashSet<HarvestableType> _chosen;
    readonly BookView _view = new BookView();

    List<FishItemData> _shown;
    Vector2 _from;
    float _nextLook;
    int _state;

    public DrEncyclopediaPage(PopupWindow window, Transform root, Rect place, int layer)
    {
        _root = root;
        _layer = layer;
        _area = DrParts.Box("Encyclopedia", root, place);
        _area.gameObject.AddComponent<Image>().color = Color.black;

        EntitlementManager owned = GameManager.Instance.EntitlementManager;
        bool north = owned.GetHasEntitlement(Entitlement.DLC_1), rig = owned.GetHasEntitlement(Entitlement.DLC_2);
        var original = window.GetComponentInChildren<Encyclopedia>(true);
        _all = DsPrivate.Get<List<FishItemData>>(original, "allFish").Where(fish =>
            (north || !fish.entitlementsRequired.Contains(Entitlement.DLC_1)) &&
            (rig || !fish.entitlementsRequired.Contains(Entitlement.DLC_2))).ToList();
        _on = DsPrivate.Get<ColorBlock>(original, "harvestTypeActiveColorBlock");
        _off = DsPrivate.Get<ColorBlock>(original, "harvestTypeInactiveColorBlock");

        RectTransform book = DrParts.Copy(original, _area);
        T Twin<T>(string name) where T : Component => DrParts.Twin(original, book, DsPrivate.Get<T>(original, name));
        T Same<T>(T part) where T : Component => DrParts.Twin(original, book, part);
        _left = Twin<EncyclopediaPage>("leftPage");
        _right = Twin<EncyclopediaPage>("rightPage");
        _before = Same(DsPrivate.Get<GameObject>(original, "prevPageGroup").transform).gameObject;
        _after = Same(DsPrivate.Get<GameObject>(original, "nextPageGroup").transform).gameObject;
        var tags = DsPrivate.Get<List<HarvestableTypeTagUI>>(original, "harvestTypeTags").Select(Same).ToList();
        var zones = DsPrivate.Get<List<BasicButtonWrapper>>(original, "zoneButtons").Select(Same).ToList();
        var ice = Twin<HarvestableTypeTagUI>("iceHarvestTypeTag");
        var reach = Twin<BasicButtonWrapper>("dlc1ZoneButton");
        _kinds = new List<HarvestableType>
        {
            HarvestableType.COASTAL, HarvestableType.SHALLOW, HarvestableType.OCEANIC, HarvestableType.ABYSSAL,
            HarvestableType.HADAL, HarvestableType.MANGROVE, HarvestableType.VOLCANIC, HarvestableType.CRAB,
        };
        var places = new List<ZoneEnum>
        {
            ZoneEnum.THE_MARROWS, ZoneEnum.GALE_CLIFFS, ZoneEnum.STELLAR_BASIN,
            ZoneEnum.TWISTED_STRAND, ZoneEnum.DEVILS_SPINE, ZoneEnum.OPEN_OCEAN,
        };
        if (north)
        {
            _kinds.Add(HarvestableType.ICE);
            places.Add(ZoneEnum.PALE_REACH);
            if (!tags.Contains(ice)) tags.Add(ice);
            if (!zones.Contains(reach)) zones.Insert(zones.Count - 2, reach);
        }

        foreach (var side in new[] { _left, _right })
        {
            _links.AddRange(DsPrivate.Get<List<AberrationInfoUI>>(side, "aberrationInfos"));
            side.PageLinkRequest = Follow;
        }
        float rows = place.height - 2f * RowHeight;
        for (int i = 0; i < _kinds.Count; i++)
        {
            HarvestableType kind = _kinds[i];
            tags[i].Init(kind, false);
            _kindFaces.Add(DsPrivate.Get<Image>(tags[i], "tagImage"));
            _kindColors.Add(_kindFaces[i].color);
            Put(tags[i], i, _kinds.Count, rows, () => Filter(kind));
        }
        for (int i = 0; i < places.Count; i++)
        {
            ZoneEnum zone = places[i];
            Put(zones[i], i, zones.Count, rows + RowHeight, () => Jump(fish => fish.zonesFoundIn.HasFlag(zone)));
        }
        Put(zones[places.Count], places.Count, zones.Count, rows + RowHeight, () => Jump(fish => fish.LocationHiddenUntilCaught));
        Put(zones[places.Count + 1], places.Count + 1, zones.Count, rows + RowHeight, () => Jump(fish => fish.IsAberration));

        foreach (string part in new[] { "Zones", "Types", "DiscoveryCounter", "PageCounter" }) DrParts.Remove(book.Find(part));
        foreach (var corner in new[] { _before.transform, _after.transform })
        {
            DrParts.Remove(corner.Find("ArrowImage"));
            DrParts.Remove(corner.GetComponentInChildren<ControlPromptIcon>(true));
        }
        UnityEngine.Object.DestroyImmediate(book.GetComponent<Encyclopedia>());
        Vector2 size = book.sizeDelta * BookScale;
        DrParts.Place(book, new Rect((place.width - size.x) * 0.5f, (rows - size.y) * 0.5f, size.x, size.y), BookScale);

        _chosen = new HashSet<HarvestableType>(_kinds);
        List();
    }

    void Put(Component button, int column, int columns, float top, Action chosen)
    {
        var place = (RectTransform)button.transform;
        float width = _area.rect.width / columns;
        button.gameObject.SetActive(true);
        place.SetParent(_area, false);
        DrParts.Place(place, new Rect(column * width, top, width, RowHeight), ButtonScale);
        DrParts.Fill(place, 6f, 21f);
        _choices.Add(new Choice { Place = place, Chosen = chosen });
    }

    public void Show(bool shown)
    {
        _area.gameObject.SetActive(shown);
        if (!shown) return;
        SaveData save = GameManager.Instance.SaveData;
        string caught = save.LastUnseenCaughtSpecies;
        if (!string.IsNullOrEmpty(caught))
        {
            save.LastUnseenCaughtSpecies = "";
            GameEvents.Instance.TriggerHasUnseenItemsChanged();
            Follow(_all.Find(fish => fish.id == caught));
        }
        else Read();
    }

    public void Touch(DsGesture gesture, Vector2 point)
    {
        switch (gesture.Type)
        {
            case DsGestureType.Down:
                _from = point;
                break;
            case DsGestureType.Up:
                Vector2 moved = point - _from;
                if (Mathf.Abs(moved.x) > SwipeDistance && Mathf.Abs(moved.x) > Mathf.Abs(moved.y)) Turn(moved.x < 0f ? 1 : -1);
                break;
            case DsGestureType.Tap:
                Tap(point);
                break;
        }
    }

    public void Refresh(GameManager game)
    {
        if (Time.unscaledTime < _nextLook) return;
        _nextLook = Time.unscaledTime + LooksEvery;
        if (Look() != _state) Read();
    }

    void Tap(Vector2 point)
    {
        var choice = _choices.Find(button => DrParts.Contains(button.Place, _root, point));
        var link = _links.Find(info => DrParts.Contains((RectTransform)info.transform, _root, point));
        Vector2 inside = _area.InverseTransformPoint(_root.TransformPoint(point));
        if (choice != null) choice.Chosen();
        else if (link != null) link.BasicButtonWrapper.OnSubmitAction();
        else if (_area.rect.yMax - inside.y < CornerSize)
        {
            if (inside.x - _area.rect.xMin < CornerSize) Turn(-1);
            else if (_area.rect.xMax - inside.x < CornerSize) Turn(1);
        }
    }

    void Turn(int sheets)
    {
        if (_view.Turn(sheets)) Read();
    }

    void Jump(Predicate<FishItemData> wanted)
    {
        _view.Open(_shown.FindIndex(wanted));
        Read();
    }

    void Follow(FishItemData fish)
    {
        if (!_shown.Contains(fish))
        {
            _chosen.UnionWith(_kinds);
            List();
        }
        _view.Open(_shown.IndexOf(fish));
        Read();
    }

    void Filter(HarvestableType kind)
    {
        FishItemData open = _shown[_view.At];
        if (_chosen.Count == _kinds.Count) _chosen.Clear();
        if (!_chosen.Remove(kind)) _chosen.Add(kind);
        if (_chosen.Count == 0) _chosen.UnionWith(_kinds);
        List();
        _view.Open(_shown.IndexOf(open));
        Read();
    }

    void List()
    {
        _shown = _all.Where(fish => _chosen.Count == _kinds.Count || _chosen.Contains(fish.harvestableType)).ToList();
        _view.Fit(_shown.Count);
        for (int i = 0; i < _kinds.Count; i++)
            _kindFaces[i].color = _kindColors[i] * (_chosen.Contains(_kinds[i]) ? _on : _off).normalColor;
    }

    void Read()
    {
        _state = Look();
        Read(_left, _view.At);
        Read(_right, _view.At + 1);
        _before.SetActive(_view.HasBefore);
        _after.SetActive(_view.HasAfter);
        DrParts.OnLayer(_area, _layer);
    }

    void Read(EncyclopediaPage page, int index)
    {
        FishItemData fish = index < _shown.Count ? _shown[index] : null;
        page.RefreshUI(fish, fish == null ? -1 : _all.IndexOf(fish));
    }

    int Look()
    {
        int look = 17;
        foreach (var fish in _shown.Skip(_view.At).Take(2))
            look = look * 31 + GameManager.Instance.SaveData.GetCaughtCountById(fish.id);
        return look;
    }
}
#endif
