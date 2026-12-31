#if UNITY_ANDROID && !UNITY_EDITOR
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class VhScreen
{
    const float Interval = 0.1f, TabsHeight = 92f;

    readonly InventoryGui _inventory;
    readonly Minimap _minimap;
    readonly RectTransform _root, _mapTab, _inventoryTab;
    readonly VhMapPage _mapPage;
    readonly VhInventoryPage _inventoryPage;
    readonly DsInput _input = new DsInput();

    bool _onMap = true, _touchBelowTabs;
    float _next;

    public VhScreen(RectTransform canvas, int layer, InventoryGui inventory, Minimap minimap)
    {
        _inventory = inventory;
        _minimap = minimap;
        var workshop = new GameObject("Workshop").AddComponent<RectTransform>();
        workshop.gameObject.SetActive(false);
        workshop.SetParent(canvas, false);
        Vector2 size = canvas.rect.size;
        _root = VhParts.Box("Valheim", workshop, new Rect(Vector2.zero, size));
        var page = new Rect(0f, TabsHeight, size.x, size.y - TabsHeight);
        _mapPage = new VhMapPage(minimap, _root, page, inventory.m_tabCraft, layer);
        _inventoryPage = new VhInventoryPage(inventory, _root, page, workshop, layer);
        var tabs = VhParts.Box("Tabs", _root, new Rect(0f, 0f, size.x, TabsHeight)).gameObject.AddComponent<Image>();
        tabs.color = Color.black;
        tabs.raycastTarget = false;
        _mapTab = Button(inventory.m_tabCraft, tabs.transform, new Rect(17f, 14f, 230f, 62f), "$settings_map");
        _inventoryTab = Button(inventory.m_tabCraft, tabs.transform, new Rect(261f, 14f, 230f, 62f), "$settings_inventory");
        VhParts.OnLayer(_root, layer);
        _root.SetParent(canvas, false);
        Object.Destroy(workshop.gameObject);
        Open(_onMap);
    }

    public bool BelongsTo(InventoryGui inventory, Minimap minimap) =>
        _root != null && _inventory == inventory && _minimap == minimap;

    public void Update(Player player)
    {
        bool shown = player != null && !player.IsDead();
        if (_root.gameObject.activeSelf != shown) _root.gameObject.SetActive(shown);
        _input.Poll();
        if (!shown) return;
        if (Game.m_noMap == _mapTab.gameObject.activeSelf)
        {
            _mapTab.gameObject.SetActive(!Game.m_noMap);
            Open(!Game.m_noMap && _onMap);
        }
        foreach (var gesture in _input.Gestures) Touch(gesture, player);
        if (_input.Gestures.Count == 0 && Time.unscaledTime < _next) return;
        _next = Time.unscaledTime + Interval;
        if (_onMap) _mapPage.Refresh(player);
        else _inventoryPage.Refresh(player);
    }

    public void Dispose()
    {
        _mapPage.Dispose();
        if (_root != null) Object.Destroy(_root.gameObject);
    }

    void Touch(DsGesture gesture, Player player)
    {
        Vector2 point = gesture.Position + _root.rect.min;
        if (gesture.Type == DsGestureType.Down) _touchBelowTabs = point.y < _root.rect.yMax - TabsHeight;
        if (gesture.Type == DsGestureType.Tap && !_touchBelowTabs)
        {
            if (VhParts.Contains(_mapTab, _root, point)) Open(true);
            if (VhParts.Contains(_inventoryTab, _root, point)) Open(false);
        }
        if (!_touchBelowTabs) return;
        if (_onMap) _mapPage.Touch(gesture, point);
        else _inventoryPage.Touch(gesture, point, player);
    }

    void Open(bool map)
    {
        _onMap = map;
        _next = 0f;
        _mapPage.Show(map);
        _inventoryPage.Show(!map);
        Select(_mapTab, map);
        Select(_inventoryTab, !map);
    }

    static void Select(RectTransform tab, bool selected) => tab.GetComponent<Button>().interactable = !selected;

    public static RectTransform Button(Component original, Transform parent, Rect place, string words)
    {
        var button = VhParts.Copy(original, parent);
        VhParts.Place(button, place);
        button.GetComponent<Button>().interactable = true;
        foreach (var text in button.GetComponentsInChildren<TMP_Text>(true))
        {
            text.enableAutoSizing = true;
            text.fontSizeMin = 14f;
            text.fontSizeMax = 27f;
            text.text = Localization.instance.Localize(words);
        }
        return button;
    }
}
#endif
