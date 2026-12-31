#if UNITY_ANDROID && !UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public sealed class DrCargoPage : IDrPage
{
    const float Margin = 16f, GridScale = 1.2f, LooksEvery = 0.25f, ButtonHeight = 90f, ButtonScale = 1.5f, DiscardHold = 0.75f, Lit = 0.7f;

    readonly Transform _root;
    readonly int _layer;
    readonly RectTransform _area, _grid;
    readonly GridUI _game;
    readonly Transform _cells, _items, _under;
    readonly DrItemCard _card;
    readonly Dictionary<RectTransform, SpatialItemInstance> _shown = new Dictionary<RectTransform, SpatialItemInstance>();

    readonly Dictionary<(int, int), Image> _squares = new Dictionary<(int, int), Image>();
    readonly Dictionary<Image, Color> _colors = new Dictionary<Image, Color>();
    readonly RectTransform _rotate, _discard, _held;

    int _contents;
    float _nextLook, _cell;
    float? _pressed;
    Vector2 _corner;
    SpatialItemInstance _read;
    RectTransform _dragged;

    public DrCargoPage(UIController menus, Transform root, Rect place, int layer)
    {
        _root = root;
        _layer = layer;
        _game = menus.InventoryGrid;
        _area = DrParts.Box("Cargo", root, place);
        _area.gameObject.AddComponent<Image>().color = Color.black;

        Transform original = _game.transform.parent;
        RectTransform panel = DrParts.Copy(original, _area);
        GridUI grid = DrParts.Twin(original, panel, _game);
        _cells = DrParts.Twin(original, panel, DsPrivate.Get<Transform>(_game, "cellContainer"));
        _items = DrParts.Twin(original, panel, DsPrivate.Get<Transform>(_game, "objectContainer"));
        _under = DrParts.Twin(original, panel, DsPrivate.Get<Transform>(_game, "underlayContainer"));
        Transform hints = DrParts.Twin(original, panel, DsPrivate.Get<Transform>(_game, "hintObjectContainer"));
        foreach (var holder in new[] { _cells, _items, _under, hints }) DrParts.Empty(holder);
        _grid = (RectTransform)grid.transform;
        Object.DestroyImmediate(grid);
        DrParts.Remove<CanvasGroupDisabler>(panel);

        var frame = DrParts.Copy(DsPrivate.Get<SlidePanel>(menus, "inventorySlidePanel").transform.Find("Backplate"), _area);
        Vector2 size = new Vector2(547f, 656f);
        float width = (size.x + 60f) * GridScale, left = place.width - Margin - width;
        DrParts.Place(frame, new Rect(left, Margin, width, place.height - 2f * Margin), GridScale);
        _grid.SetParent(frame, false);
        _grid.anchorMin = _grid.anchorMax = _grid.pivot = new Vector2(0.5f, 0.5f);
        _grid.anchoredPosition = Vector2.zero;
        _grid.sizeDelta = size;

        var stats = (RectTransform)panel.GetComponentInChildren<PlayerStatsUI>(true).transform.parent;
        var damage = (RectTransform)panel.GetComponentInChildren<DamageNotchUI>(true).transform;
        float column = left - 2f * Margin, scale = column / 650f;
        stats.SetParent(_area, false);
        DrParts.Place(stats, new Rect(Margin, Margin, column, 145f * scale), scale);
        damage.SetParent(_area, false);
        DrParts.Place(damage, new Rect(Margin + 100f * scale, Margin + 141f * scale, 450f * scale, 50f * scale), scale);
        DrParts.Remove(panel);

        float below = Margin * 2f + 191f * scale;
        _card = new DrItemCard(_area, new Rect(Margin, below, column, place.height - below - Margin));

        TabUI button = menus.PlayerTabbedPanel.TabbedPanels[1].tab;
        float half = (column - Margin) * 0.5f, foot = place.height - Margin - ButtonHeight;
        _rotate = Button(button, "prompt.rotate", new Rect(Margin, foot, half, ButtonHeight));
        _discard = Button(button, "prompt.discard", new Rect(Margin * 2f + half, foot, half, ButtonHeight));
        _held = DrParts.Box("Held", _discard, new Rect(0f, 0f, 0f, 0f));
        _held.anchorMin = Vector2.zero;
        Color filled = GameManager.Instance.LanguageManager.GetColor(DredgeColorTypeEnum.NEGATIVE);
        _held.gameObject.AddComponent<Image>().color = new Color(filled.r, filled.g, filled.b, 0.5f);
        Offer();
    }

    RectTransform Button(TabUI original, string words, Rect place)
    {
        var button = DrParts.Copy(original, _area);
        var look = button.GetComponent<TabUI>();
        look.Button.image.sprite = look.SelectedSprite;
        DrParts.Place(button, place, ButtonScale);
        DrParts.Say(button, words);
        return button;
    }

    public void Show(bool shown)
    {
        _area.gameObject.SetActive(shown);
        _pressed = null;
        _dragged = null;
        Again();
    }

    public void Touch(DsGesture gesture, Vector2 point)
    {
        switch (gesture.Type)
        {
            case DsGestureType.Down:
                if (DrParts.Contains(_discard, _root, point)) _pressed = Time.unscaledTime;
                else
                {
                    var under = At(point);
                    if (under != null && DrHold.CanMove(_shown[under])) _dragged = under;
                }
                break;
            case DsGestureType.Drag:
                if (_dragged != null) Drag(gesture.Delta);
                break;
            case DsGestureType.Up:
                _pressed = null;
                if (_dragged != null) Drop();
                break;
            case DsGestureType.Tap:
                if (DrParts.Contains(_rotate, _root, point)) Rotate();
                else if (!DrParts.Contains(_discard, _root, point))
                {
                    var tapped = At(point);
                    Read(tapped == null ? null : _shown[tapped]);
                }
                break;
        }
    }

    RectTransform At(Vector2 point) => _shown.Keys.LastOrDefault(place => DrParts.Contains(place, _root, point));

    void Read(SpatialItemInstance item)
    {
        _read = item;
        _card.Show(item);
        Offer();
        Light();
        DrParts.OnLayer(_area, _layer);
    }

    void Offer()
    {
        _rotate.gameObject.SetActive(_read != null && DrHold.CanMove(_read));
        _discard.gameObject.SetActive(_read != null && DrHold.CanDiscard(_read));
        if (!_discard.gameObject.activeSelf) _pressed = null;
    }

    void Drag(Vector2 moved)
    {
        SpatialItemInstance item = _shown[_dragged];
        if (_read != item) Read(item);
        _dragged.SetAsLastSibling();
        _dragged.anchoredPosition += (Vector2)_grid.InverseTransformVector(_root.TransformVector(moved));
        Vector3Int place = Under(_dragged, item);
        Clear();
        Color color = GameManager.Instance.LanguageManager.GetColor(
            DrHold.Fits(item, place) ? DredgeColorTypeEnum.POSITIVE : DredgeColorTypeEnum.NEGATIVE);
        foreach (var cell in DrHold.Cells(item, place))
            Light(cell, color);
    }

    void Drop()
    {
        var (dragged, item) = (_dragged, _shown[_dragged]);
        _dragged = null;
        DrHold.Move(item, Under(dragged, item));
        Again();
    }

    void Rotate()
    {
        var shape = Shape(_read, (_read.z + 90) % 360);
        Vector2 middle = Middle(_shown.First(shown => shown.Value == _read).Key);
        foreach (var (x, y) in shape.RootsNear(middle.x, middle.y, 1))
            if (DrHold.Move(_read, new Vector3Int(x, y, (_read.z + 90) % 360))) break;
        Again();
    }

    static CargoShape Shape(SpatialItemInstance item, int turn)
    {
        var cells = item.GetItemData<SpatialItemData>().dimensions;
        return new CargoShape(cells.Select(cell => cell.x), cells.Select(cell => cell.y), turn);
    }

    Vector2 Middle(RectTransform place) =>
        new Vector2(place.anchoredPosition.x - _corner.x, _corner.y - place.anchoredPosition.y) / _cell;

    Vector3Int Under(RectTransform place, SpatialItemInstance item)
    {
        Vector2 middle = Middle(place);
        var (x, y) = Shape(item, item.z).RootNear(middle.x, middle.y);
        return new Vector3Int(x, y, item.z);
    }

    void Clear()
    {
        foreach (var square in _colors) square.Key.color = square.Value;
    }

    void Light(GridCellData cell, Color color)
    {
        if (_squares.TryGetValue((cell.x, cell.y), out var square)) square.color = Color.Lerp(_colors[square], color, Lit);
    }

    void Light()
    {
        Clear();
        if (_read == null) return;
        Color color = GameManager.Instance.LanguageManager.GetColor(DredgeColorTypeEnum.POSITIVE);
        foreach (var cell in DrHold.Cells(_read, _read.GetPosition())) Light(cell, color);
    }

    void Again()
    {
        _contents = 0;
        _nextLook = 0f;
    }

    public void Refresh(GameManager game)
    {
        _card.Settle();
        float held = _pressed == null ? 0f : (Time.unscaledTime - _pressed.Value) / Wait(_read);
        _held.anchorMax = new Vector2(Mathf.Clamp01(held), 1f);
        if (held >= 1f)
        {
            _pressed = null;
            DrHold.Discard(_read);
            Again();
        }
        if (Time.unscaledTime < _nextLook) return;
        _nextLook = Time.unscaledTime + LooksEvery;
        Offer();
        SerializableGrid hold = DrHold.Grid;
        int contents = Look(hold, game.Player.CanMoveInstalledItems);
        if (contents == _contents) return;
        _contents = contents;
        _dragged = null;
        Draw(game, hold);
        if (_read != null && !hold.spatialItems.Contains(_read)) Read(null);
        Light();
        DrParts.OnLayer(_area, _layer);
    }

    static float Wait(SpatialItemInstance item)
    {
        var data = item.GetItemData<SpatialItemData>();
        return data.discardHoldTimeOverride ? data.discardHoldTimeSec : DiscardHold;
    }

    static int Look(SerializableGrid hold, bool open)
    {
        int look = hold.GridConfiguration.GetHashCode() * 31 + (open ? 1 : 2);
        foreach (var list in new[] { hold.spatialItems, hold.spatialUnderlayItems })
            foreach (var item in list)
                look = (((look * 31 + item.GetHashCode()) * 31 + item.x) * 31 + item.y) * 31 + item.z;
        return look;
    }

    void Draw(GameManager game, SerializableGrid hold)
    {
        _grid.gameObject.SetActive(false);
        foreach (var holder in new[] { _cells, _items, _under }) DrParts.Empty(holder);
        _shown.Clear();
        _squares.Clear();
        _colors.Clear();
        _under.gameObject.SetActive(hold.GridConfiguration.HasUnderlay);
        float cell = game.GridManager.cellSize;
        Vector2 size = _grid.rect.size;
        var corner = new Vector2(
            (size.x - hold.GridConfiguration.columns * cell) * 0.5f,
            ((hold.GridConfiguration.rows - 1) * cell - size.y) * 0.5f);
        (_corner, _cell) = (corner, cell);
        foreach (var data in hold.Grid)
        {
            var place = DrParts.Copy(_game.gridCellPrefab.transform, _cells);
            place.anchoredPosition = new Vector2(corner.x + data.x * cell, corner.y - data.y * cell);
            place.sizeDelta = new Vector2(cell, cell);
            var square = place.GetComponent<GridCell>();
            if (!data.IsHidden) _squares[(data.x, data.y)] = data.spatialItemInstance == null ? square.backplateImage : square.occupationImage;
            Paint(square, data, game);
        }
        foreach (var item in hold.spatialItems) DrawItem(hold, item, _items, corner, cell);
        if (hold.GridConfiguration.HasUnderlay)
            foreach (var item in hold.spatialUnderlayItems) DrawItem(hold, item, _under, corner, cell);
        DrParts.Quiet(_grid);
        foreach (var square in _squares.Values) _colors[square] = square.color;
        _grid.gameObject.SetActive(true);
    }

    static void Paint(GridCell cell, GridCellData data, GameManager game)
    {
        SpatialItemInstance item = data.spatialItemInstance;
        cell.fillImage.color = data.IsHidden ? cell.hiddenColor : cell.regularColor;
        if (data.IsHidden) cell.backplateImage.color = cell.hiddenColor;
        cell.occupationImage.gameObject.SetActive(item != null && !data.IsHidden);
        if (item != null) cell.occupationImage.color = Behind(item, cell, game);
        bool slot = item == null && !data.IsHidden && data.acceptedItemType != ItemType.ALL && game.Player.CanMoveInstalledItems;
        cell.acceptedTypeImage.gameObject.SetActive(slot);
        if (slot)
        {
            cell.acceptedTypeImage.sprite = Accepts(cell, data.acceptedItemSubtype);
            cell.acceptedTypeImage.color = cell.acceptedTypeImageIdleTint;
        }
        Object.DestroyImmediate(cell);
    }

    static Color Behind(SpatialItemInstance item, GridCell cell, GameManager game)
    {
        var data = item.GetItemData<SpatialItemData>();
        if (item is FishItemInstance fish)
        {
            if (((FishItemData)data).IsAberration) return game.LanguageManager.GetColor(DredgeColorTypeEnum.CRITICAL);
            if (fish.IsTrophySize())
            {
                Color trophy = game.LanguageManager.GetColor(DredgeColorTypeEnum.VALUABLE) * cell.trophyBackgroundMultiplier;
                return new Color(trophy.r, trophy.g, trophy.b, 1f);
            }
        }
        return data.itemColor;
    }

    static Sprite Accepts(GridCell cell, ItemSubtype kind)
    {
        if (kind.HasFlag(ItemSubtype.ENGINE)) return cell.engineSprite;
        if (kind.HasFlag(ItemSubtype.NET)) return cell.trawlSprite;
        if (kind.HasFlag(ItemSubtype.ROD)) return cell.tackleSprite;
        if (kind.HasFlag(ItemSubtype.LIGHT)) return cell.lightSprite;
        return cell.regularSprite;
    }

    void DrawItem(SerializableGrid hold, SpatialItemInstance item, Transform holder, Vector2 corner, float cell)
    {
        var data = item.GetItemData<SpatialItemData>();
        float left = float.MaxValue, top = float.MaxValue, right = 0f, bottom = 0f;
        foreach (var under in hold.GetCellsAffectedByObjectAtPosition(data.dimensions, item.GetPosition()))
        {
            left = Mathf.Min(left, under.x);
            top = Mathf.Min(top, under.y);
            right = Mathf.Max(right, under.x);
            bottom = Mathf.Max(bottom, under.y);
        }
        var place = DrParts.Copy(_game.gridObjectPrefab.transform, holder);
        var picture = DsPrivate.Get<Image>(place.GetComponent<GridObject>(), "image");
        Object.DestroyImmediate(place.GetComponent<GridObject>());
        picture.sprite = data.GetSprite();
        place.pivot = new Vector2(0.5f, 0.5f);
        place.sizeDelta = new Vector2(data.GetWidth() * cell, data.GetHeight() * cell);
        place.localRotation = Quaternion.Euler(0f, 0f, item.z);
        place.anchoredPosition = new Vector2(
            corner.x + (left + right + 1f) * 0.5f * cell, corner.y - (top + bottom + 1f) * 0.5f * cell);
        if (holder == _items) _shown[place] = item;
    }
}
#endif
