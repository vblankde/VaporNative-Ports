#if UNITY_ANDROID && !UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class VhInventoryPage
{
    const float Scale = 1.85f, DragStart = 34f;
    static readonly Vector2Int Nowhere = new Vector2Int(-1, -1);

    readonly InventoryGui _game;
    readonly Transform _root;
    readonly int _layer;
    readonly RectTransform _page, _panel, _details;
    readonly InventoryGrid _grid;
    readonly TMP_Text _armour, _weight, _name, _description, _first, _second;
    readonly Image _icon, _held;

    List<InventoryElement> _slots = new List<InventoryElement>();
    Vector2Int _selected = Nowhere, _pressed = Nowhere;
    Vector2 _pressedAt;
    ItemDrop.ItemData _dragged, _described;
    float _nextDescription;

    public VhInventoryPage(InventoryGui game, Transform root, Rect place, Transform workshop, int layer)
    {
        _game = game;
        _root = root;
        _layer = layer;
        _page = VhParts.Box("Inventory", root, place);

        _panel = VhParts.Copy(game.m_player, workshop, "Container", "selected_frame", "Darken", "TooltipAnchor", "TouchSplitAnchor", "help_Text");
        _armour = _panel.Find("Armor/ac_text").GetComponent<TMP_Text>();
        _weight = _panel.Find("Weight/weight_text").GetComponent<TMP_Text>();
        _grid = _panel.GetComponentInChildren<InventoryGrid>(true);
        _grid.enabled = false;
        foreach (var slot in _grid.GetComponentsInChildren<InventoryElement>(true))
            Object.DestroyImmediate(slot.gameObject);
        var noPad = new GameObject("NoPad");
        noPad.SetActive(false);
        noPad.transform.SetParent(_page, false);
        _grid.m_uiGroup = noPad.AddComponent<UIGroupHandler>();
        DsPrivate.Set(_grid.m_uiGroup, "m_active", false);
        _grid.CanDropDragOntoItem = item => false;
        Vector2 size = game.m_player.rect.size;
        float scale = Mathf.Min(Scale, 540f / size.y);
        _panel.SetParent(_page, false);
        VhParts.Place(_panel, new Rect(27f, 12f, size.x, size.y));
        _panel.localScale = Vector3.one * scale;

        float top = 12f + size.y * scale + 36f;
        _details = VhParts.Box("Details", _page, new Rect(27f, top, place.width - 54f, place.height - top - 18f));
        var wood = VhParts.Copy(game.m_crafting.Find("Bkg"), _details);
        VhParts.Place(wood, new Rect(-10f, -10f, _details.rect.width + 20f, _details.rect.height + 20f));
        var dark = VhParts.Box("Dark", _details, new Rect(12f, 14f, _details.rect.width - 24f, _details.rect.height - 28f)).gameObject.AddComponent<Image>();
        var original = game.m_crafting.Find("Decription").GetComponent<Image>();
        dark.sprite = original.sprite;
        dark.type = original.type;
        dark.color = original.color;
        dark.material = original.material;
        dark.raycastTarget = false;

        float wide = _details.rect.width - 60f;
        _icon = Picture("Icon", _details, new Rect(30f, 28f, 110f, 110f));
        _name = VhParts.Words(game.m_recipeName, _details, new Rect(162f, 24f, wide - 132f, 58f), 46f, TextAlignmentOptions.Left);
        _description = VhParts.Words(game.m_recipeDecription, _details, new Rect(162f, 82f, wide - 132f, 72f), 29f, TextAlignmentOptions.TopLeft);
        _first = VhParts.Words(game.m_recipeDecription, _details, new Rect(30f, 160f, wide / 2f - 12f, _details.rect.height - 184f), 30f, TextAlignmentOptions.TopLeft);
        _second = VhParts.Words(game.m_recipeDecription, _details, new Rect(42f + wide / 2f, 160f, wide / 2f - 12f, _details.rect.height - 184f), 30f, TextAlignmentOptions.TopLeft);
        _held = Picture("Held", _page, new Rect(0f, 0f, 130f, 130f));
        _held.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        _held.gameObject.SetActive(false);
        Describe(null);
    }

    public void Show(bool shown)
    {
        if (!shown) LetGo();
        _page.gameObject.SetActive(shown);
    }

    public void Touch(DsGesture gesture, Vector2 point, Player player)
    {
        switch (gesture.Type)
        {
            case DsGestureType.Down:
                _pressed = SlotAt(point);
                _pressedAt = point;
                break;
            case DsGestureType.Drag:
                if (_dragged == null && _pressed != Nowhere && (point - _pressedAt).magnitude > DragStart) PickUp(player);
                if (_dragged != null) _held.rectTransform.localPosition = _page.InverseTransformPoint(_root.TransformPoint(point));
                break;
            case DsGestureType.Up:
                Vector2Int target = SlotAt(point);
                if (_dragged != null && target != Nowhere && CanAct(player)) Move(player, _dragged, target);
                LetGo();
                break;
            case DsGestureType.Tap:
                Tap(SlotAt(point), player);
                break;
            case DsGestureType.Pinch:
                LetGo();
                break;
        }
    }

    public void Refresh(Player player)
    {
        Inventory inventory = player.GetInventory();
        if (_dragged != null && !inventory.ContainsItem(_dragged)) LetGo();
        _grid.UpdateInventory(inventory, player, _dragged);
        var slots = DsPrivate.Get<List<InventoryElement>>(_grid, "m_elements");
        if (_slots.Count != slots.Count || (slots.Count > 0 && _slots[0] != slots[0]))
        {
            _slots = slots.ToList();
            VhParts.Quiet(_grid.transform);
            VhParts.OnLayer(_grid.transform, _layer);
        }
        foreach (var slot in _slots)
            slot.m_selected.SetActive(slot.Position.x == _selected.x && slot.Position.y == _selected.y);

        VhParts.Say(_armour, player.GetBodyArmor().ToString());
        int weight = Mathf.CeilToInt(inventory.GetTotalWeight()), most = Mathf.CeilToInt(player.GetMaxCarryWeight());
        bool warn = weight > most && Mathf.Sin(Time.time * 10f) > 0f;
        VhParts.Say(_weight, warn ? $"<color=red>{weight}</color>/{most}" : $"{weight}/{most}");

        var item = _selected == Nowhere ? null : inventory.GetItemAt(_selected.x, _selected.y);
        if (item == _described && Time.unscaledTime < _nextDescription) return;
        _nextDescription = Time.unscaledTime + 1f;
        Describe(item);
    }

    void Tap(Vector2Int slot, Player player)
    {
        var item = slot == Nowhere ? null : player.GetInventory().GetItemAt(slot.x, slot.y);
        if (item == null) _selected = Nowhere;
        else if (slot != _selected) _selected = slot;
        else if (CanAct(player)) player.UseItem(player.GetInventory(), item, fromInventoryGui: true);
    }

    void PickUp(Player player)
    {
        _dragged = CanAct(player) ? player.GetInventory().GetItemAt(_pressed.x, _pressed.y) : null;
        if (_dragged == null) { _pressed = Nowhere; return; }
        _held.sprite = _dragged.GetIcon();
        _held.gameObject.SetActive(true);
    }

    void LetGo()
    {
        _dragged = null;
        _pressed = Nowhere;
        _held.gameObject.SetActive(false);
    }

    bool CanAct(Player player) =>
        !player.IsTeleporting() && !player.InCutscene() && !player.IsDead() && !Game.IsPaused() &&
        DsPrivate.Get<GameObject>(_game, "m_dragGo") == null;

    void Move(Player player, ItemDrop.ItemData item, Vector2Int target)
    {
        Inventory inventory = player.GetInventory();
        var other = inventory.GetItemAt(target.x, target.y);
        if (other == item || !inventory.ContainsItem(item)) return;
        Vector2i from = item.m_gridPos;
        bool worn = player.IsItemEquiped(item), otherWorn = other != null && player.IsItemEquiped(other);
        player.RemoveEquipAction(other);
        player.RemoveEquipAction(item);
        player.UnequipItem(item, triggerEquipEffects: false);
        player.UnequipItem(other, triggerEquipEffects: false);
        _grid.DropItem(inventory, item, item.m_stack, new Vector2i(target.x, target.y));
        if (worn) WearAgain(player, inventory, item, target.x, target.y);
        if (otherWorn) WearAgain(player, inventory, other, from.x, from.y);
        _game.m_moveItemEffects.Create(player.transform.position, Quaternion.identity);
        _selected = target;
    }

    static void WearAgain(Player player, Inventory inventory, ItemDrop.ItemData item, int x, int y)
    {
        var there = inventory.GetItemAt(x, y);
        if (there != null) player.EquipItem(there, triggerEquipEffects: false);
        if (inventory.ContainsItem(item)) player.EquipItem(item, triggerEquipEffects: false);
    }

    void Describe(ItemDrop.ItemData item)
    {
        _described = item;
        _details.gameObject.SetActive(item != null);
        if (item == null) return;
        _icon.sprite = item.GetIcon();
        VhParts.Say(_name, Localization.instance.Localize(item.m_shared.m_name));
        var text = ItemText.Split(Localization.instance.Localize(item.GetTooltip()));
        VhParts.Say(_description, text.Description);
        if (_first.text == text.First && _second.text == text.Second) return;
        _first.text = text.First;
        _second.text = text.Second;
        VhParts.SameSize(_first, _second);
    }

    Vector2Int SlotAt(Vector2 point)
    {
        foreach (var slot in _slots)
            if (VhParts.Contains((RectTransform)slot.transform, _root, point))
                return new Vector2Int(slot.Position.x, slot.Position.y);
        return Nowhere;
    }

    static Image Picture(string name, Transform parent, Rect place)
    {
        var image = VhParts.Box(name, parent, place).gameObject.AddComponent<Image>();
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }
}
#endif
