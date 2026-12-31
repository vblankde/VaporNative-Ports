#if UNITY_ANDROID && !UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed class DrCargoPage : IDrPage
{
    const float Margin = 16f, GridScale = 1.2f, LooksEvery = 0.25f;

    readonly Transform _root;
    readonly int _layer;
    readonly RectTransform _area, _grid;
    readonly GridUI _game;
    readonly Transform _cells, _items, _under;
    readonly DrItemCard _card;
    readonly Dictionary<RectTransform, SpatialItemInstance> _shown = new Dictionary<RectTransform, SpatialItemInstance>();

    int _contents;
    float _nextLook;
    SpatialItemInstance _read;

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
    }

    public void Show(bool shown)
    {
        _area.gameObject.SetActive(shown);
        _contents = 0;
        _nextLook = 0f;
    }

    public void Touch(DsGesture gesture, Vector2 point)
    {
        if (gesture.Type != DsGestureType.Tap) return;
        _read = null;
        foreach (var item in _shown)
            if (DrParts.Contains(item.Key, _root, point)) _read = item.Value;
        _card.Show(_read);
        DrParts.OnLayer(_area, _layer);
    }

    public void Refresh(GameManager game)
    {
        _card.Settle();
        if (Time.unscaledTime < _nextLook) return;
        _nextLook = Time.unscaledTime + LooksEvery;
        SerializableGrid hold = game.SaveData.GetGridByKey(GridKey.INVENTORY);
        int contents = Look(hold, game.Player.CanMoveInstalledItems);
        if (contents == _contents) return;
        _contents = contents;
        Draw(game, hold);
        if (_read != null && !hold.spatialItems.Contains(_read)) _card.Show(_read = null);
        DrParts.OnLayer(_area, _layer);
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
        _under.gameObject.SetActive(hold.GridConfiguration.HasUnderlay);
        float cell = game.GridManager.cellSize;
        Vector2 size = _grid.rect.size;
        var corner = new Vector2(
            (size.x - hold.GridConfiguration.columns * cell) * 0.5f,
            ((hold.GridConfiguration.rows - 1) * cell - size.y) * 0.5f);
        foreach (var data in hold.Grid)
        {
            var place = DrParts.Copy(_game.gridCellPrefab.transform, _cells);
            place.anchoredPosition = new Vector2(corner.x + data.x * cell, corner.y - data.y * cell);
            place.sizeDelta = new Vector2(cell, cell);
            Paint(place.GetComponent<GridCell>(), data, game);
        }
        foreach (var item in hold.spatialItems) DrawItem(hold, item, _items, corner, cell);
        if (hold.GridConfiguration.HasUnderlay)
            foreach (var item in hold.spatialUnderlayItems) DrawItem(hold, item, _under, corner, cell);
        DrParts.Quiet(_grid);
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
