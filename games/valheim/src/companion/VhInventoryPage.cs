#if UNITY_ANDROID && !UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class VhInventoryPage : VhPage
{
    const float Scale = 1.85f, DragStart = 34f;
    static readonly Vector2Int Nowhere = new Vector2Int(-1, -1);

    readonly InventoryGui _game;
    readonly Transform _root;
    readonly int _layer;
    readonly RectTransform _panel, _details;
    readonly InventoryGrid _grid;
    readonly TMP_Text _armour, _weight, _name, _description, _first, _second;
    readonly Image _icon, _held;

    List<InventoryElement> _slots = new List<InventoryElement>();
    Vector2Int _selected = Nowhere, _pressed = Nowhere;
    Vector2 _pressedAt;
    ItemDrop.ItemData _dragged;
    ChangeCheck _check;

    public VhInventoryPage(InventoryGui game, Transform root, Rect place, Transform workshop, int layer) : base("Inventory", root, place)
    {
        _game = game;
        _root = root;
        _layer = layer;
        _panel = VhParts.Copy(game.m_player, workshop, "Container", "selected_frame", "Darken", "TooltipAnchor", "TouchSplitAnchor", "help_Text");
        _armour = _panel.Find("Armor/ac_text").GetComponent<TMP_Text>();
        _weight = _panel.Find("Weight/weight_text").GetComponent<TMP_Text>();
        _grid = _panel.GetComponentInChildren<InventoryGrid>(true);
        _grid.enabled = false;
        foreach (var slot in _grid.GetComponentsInChildren<InventoryElement>(true))
            Object.DestroyImmediate(slot.gameObject);
        var noPad = new GameObject("NoPad");
        noPad.SetActive(false);
        noPad.transform.SetParent(Page, false);
        _grid.m_uiGroup = noPad.AddComponent<UIGroupHandler>();
        DsPrivate.Set(_grid.m_uiGroup, "m_active", false);
        _grid.CanDropDragOntoItem = item => false;
        Vector2 size = game.m_player.rect.size;
        float scale = Mathf.Min(Scale, 540f / size.y);
        _panel.SetParent(Page, false);
        VhParts.Place(_panel, new Rect(27f, 12f, size.x, size.y));
        _panel.localScale = Vector3.one * scale;

        float top = 12f + size.y * scale + 36f;
        _details = VhParts.Box("Details", Page, new Rect(27f, top, place.width - 54f, place.height - top - 18f));
        var wood = VhParts.Copy(game.m_crafting.Find("Bkg"), _details);
        VhParts.Place(wood, new Rect(-10f, -10f, _details.rect.width + 20f, _details.rect.height + 20f));
        VhParts.Shade(game.m_crafting.Find("Decription").GetComponent<Image>(), _details, new Rect(12f, 14f, _details.rect.width - 24f, _details.rect.height - 28f));

        float wide = _details.rect.width - 60f;
        _icon = VhParts.Picture("Icon", _details, new Rect(30f, 28f, 110f, 110f));
        _name = VhParts.Words(game.m_recipeName, _details, new Rect(162f, 24f, wide - 132f, 58f), 46f, TextAlignmentOptions.Left);
        _description = VhParts.Words(game.m_recipeDecription, _details, new Rect(162f, 82f, wide - 132f, 72f), 29f, TextAlignmentOptions.TopLeft);
        _first = VhParts.Words(game.m_recipeDecription, _details, new Rect(30f, 160f, wide / 2f - 12f, _details.rect.height - 184f), 30f, TextAlignmentOptions.TopLeft);
        _second = VhParts.Words(game.m_recipeDecription, _details, new Rect(42f + wide / 2f, 160f, wide / 2f - 12f, _details.rect.height - 184f), 30f, TextAlignmentOptions.TopLeft);
        _held = VhParts.Picture("Held", Page, new Rect(0f, 0f, 130f, 130f));
        _held.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        _held.gameObject.SetActive(false);
        Describe(null);
    }

    public override void Show(bool shown)
    {
        if (!shown) LetGo();
        base.Show(shown);
    }

    public override void Touch(DsGesture gesture, Vector2 point, Player player)
    {
        switch (gesture.Type)
        {
            case DsGestureType.Down:
                _pressed = SlotAt(point);
                _pressedAt = point;
                break;
            case DsGestureType.Drag:
                if (_dragged == null && _pressed != Nowhere && (point - _pressedAt).magnitude > DragStart) PickUp(player);
                if (_dragged != null) Carry(point);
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

    public override void Refresh(Player player)
    {
        Inventory inventory = player.GetInventory();
        if (_dragged != null && !inventory.ContainsItem(_dragged)) LetGo();
        int weight = Mathf.CeilToInt(inventory.GetTotalWeight()), most = Mathf.CeilToInt(player.GetMaxCarryWeight());
        bool warn = weight > most && VhParts.Flash;
        if (!SomethingChanged(inventory, player, weight, most, warn)) return;
        VhParts.Changed();
        _grid.UpdateInventory(inventory, player, _dragged);
        var slots = DsPrivate.Get<List<InventoryElement>>(_grid, "m_elements");
        if (_slots.Count != slots.Count || (slots.Count > 0 && _slots[0] != slots[0]))
        {
            _slots = slots.ToList();
            VhParts.Quiet(_grid.transform);
            VhParts.OnLayer(_grid.transform, _layer);
            foreach (var slot in _slots) slot.m_durability.enabled = false;
        }
        foreach (var slot in _slots)
            if (slot.m_durability.gameObject.activeSelf) DsPrivate.Call(slot.m_durability, "LateUpdate");
        foreach (var slot in _slots)
            slot.m_selected.SetActive(slot.Position.x == _selected.x && slot.Position.y == _selected.y);

        VhParts.Say(_armour, player.GetBodyArmor().ToString());
        VhParts.Say(_weight, warn ? $"<color=red>{weight}</color>/{most}" : $"{weight}/{most}");

        Describe(_selected == Nowhere ? null : inventory.GetItemAt(_selected.x, _selected.y));
    }

    bool SomethingChanged(Inventory inventory, Player player, int weight, int most, bool warn)
    {
        foreach (var item in inventory.GetAllItems())
        {
            _check.Add(item);
            _check.Add(item.m_gridPos.x + item.m_gridPos.y * 64);
            _check.Add(item.m_stack);
            _check.Add(item.m_quality);
            _check.Add(item.m_equipped);
            _check.Add(player.IsEquipActionQueued(item));
            if (!item.m_shared.m_useDurability) continue;
            _check.Add(item.GetDurabilityPercentage(), 0.01f);
            _check.Add(item.m_durability <= 0f && VhParts.Flash);
        }
        _check.Add(inventory.GetWidth() + inventory.GetHeight() * 64);
        _check.Add(player.GetBodyArmor(), 0.1f);
        _check.Add(weight);
        _check.Add(most);
        _check.Add(warn);
        _check.Add(_selected.x + _selected.y * 64);
        _check.Add(_dragged);
        return _check.Changed();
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
        VhParts.Face(_held, _dragged.GetIcon());
        VhParts.Show(_held.gameObject, true);
    }

    void Carry(Vector2 point)
    {
        _held.rectTransform.localPosition = Page.InverseTransformPoint(_root.TransformPoint(point));
        VhParts.Changed();
    }

    void LetGo()
    {
        _dragged = null;
        _pressed = Nowhere;
        VhParts.Show(_held.gameObject, false);
    }

    bool CanAct(Player player) => VhScreen.CanAct(_game, player);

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
}
#endif
