#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class VhScreen
{
    const float TabsHeight = 92f, TabWidth = 230f, TabGap = 14f;
    static readonly string[] Titles = { "$settings_map", "$settings_inventory", "$hud_crafting", "$inventory_skills", "$inventory_texts" };

    const int Map = 0, Bag = 1;

    readonly InventoryGui _inventory;
    readonly Minimap _minimap;
    readonly int _layer;
    readonly RectTransform _canvas, _root;
    readonly RectTransform[] _tabs = new RectTransform[Titles.Length];
    readonly VhPage[] _pages = new VhPage[Titles.Length];
    readonly DsInput _input = new DsInput();

    int _open;
    bool _touchBelowTabs;
    float _next;

    public VhScreen(RectTransform canvas, int layer, InventoryGui inventory, Minimap minimap)
    {
        _inventory = inventory;
        _minimap = minimap;
        _layer = layer;
        _canvas = canvas;
        _root = VhParts.Box("Valheim", canvas, new Rect(Vector2.zero, canvas.rect.size));
        Aside(workshop =>
        {
            var tabs = VhParts.Box("Tabs", workshop, new Rect(0f, 0f, _root.rect.width, TabsHeight));
            var back = tabs.gameObject.AddComponent<Image>();
            back.color = Color.black;
            back.raycastTarget = false;
            for (int i = 0; i < Titles.Length; i++)
                _tabs[i] = Button(inventory.m_tabCraft, tabs, new Rect(17f + i * (TabWidth + TabGap), 14f, TabWidth, 62f), Titles[i]);
            return tabs;
        });
        Open(Game.m_noMap ? Bag : Map);
    }

    public bool BelongsTo(InventoryGui inventory, Minimap minimap) =>
        _root != null && _inventory == inventory && _minimap == minimap;

    public void Update(Player player)
    {
        bool shown = player != null && !player.IsDead();
        VhParts.Show(_root.gameObject, shown);
        _input.Poll();
        if (!shown) return;
        if (Game.m_noMap == _tabs[Map].gameObject.activeSelf)
        {
            VhParts.Show(_tabs[Map].gameObject, !Game.m_noMap);
            if (_open == Map) Open(Bag);
        }
        foreach (var gesture in _input.Gestures) Touch(gesture, player);
        _pages[_open].Step(Time.unscaledDeltaTime);
        if (_input.Gestures.Count == 0 && Time.unscaledTime < _next) return;
        _next = Time.unscaledTime + _pages[_open].Interval;
        _pages[_open].Refresh(player);
    }

    public void Dispose()
    {
        foreach (var page in _pages)
            if (page != null) page.Dispose();
        if (_root != null) UnityEngine.Object.Destroy(_root.gameObject);
    }

    public static bool CanAct(InventoryGui inventory, Player player) =>
        !player.IsTeleporting() && !player.InCutscene() && !player.IsDead() && !Game.IsPaused() &&
        (InventoryGui.IsVisible() || InventoryCouldOpen()) &&
        DsPrivate.Get<GameObject>(inventory, "m_dragGo") == null;

    static bool InventoryCouldOpen() =>
        (Chat.instance == null || !Chat.instance.HasFocus()) && !Console.IsVisible() && !Menu.IsVisible() &&
        TextViewer.instance != null && !TextViewer.instance.IsVisible() && !GameCamera.InFreeFly() &&
        !Minimap.IsOpen() && !Hud.InRadial() && !Hud.InBuildUi();

    void Touch(DsGesture gesture, Player player)
    {
        Vector2 point = gesture.Position + _root.rect.min;
        if (gesture.Type == DsGestureType.Down) _touchBelowTabs = point.y < _root.rect.yMax - TabsHeight;
        if (_touchBelowTabs) _pages[_open].Touch(gesture, point, player);
        else if (gesture.Type == DsGestureType.Tap)
            for (int i = 0; i < _tabs.Length; i++)
                if (i != _open && VhParts.Contains(_tabs[i], _root, point)) { Open(i); return; }
    }

    void Open(int page)
    {
        if (_pages[_open] != null) _pages[_open].Show(false);
        _open = page;
        _next = 0f;
        if (_pages[page] == null) Aside(workshop => Build(page, workshop));
        _pages[page].Show(true);
        for (int i = 0; i < _tabs.Length; i++) VhParts.Enable(_tabs[i].GetComponent<Button>(), i != page);
        VhParts.Changed();
    }

    Transform Build(int page, Transform workshop)
    {
        var holder = VhParts.Box("Page", workshop, new Rect(Vector2.zero, _root.rect.size));
        var place = new Rect(0f, TabsHeight, _root.rect.width, _root.rect.height - TabsHeight);
        switch (page)
        {
            case Map: _pages[page] = new VhMapPage(_minimap, holder, place, _inventory.m_tabCraft, _layer); break;
            case Bag: _pages[page] = new VhInventoryPage(_inventory, holder, place, workshop, _layer); break;
            case 2: _pages[page] = new VhCraftingPage(_inventory, holder, place, _layer); break;
            case 3: _pages[page] = new VhSkillsPage(_inventory, holder, place, _layer); break;
            default: _pages[page] = new VhTextsPage(_inventory, holder, place, _layer); break;
        }
        return holder;
    }

    void Aside(Func<Transform, Transform> build)
    {
        var workshop = new GameObject("Workshop").AddComponent<RectTransform>();
        workshop.gameObject.SetActive(false);
        workshop.SetParent(_canvas, false);
        var built = build(workshop);
        VhParts.OnLayer(built, _layer);
        built.SetParent(_root, false);
        UnityEngine.Object.Destroy(workshop.gameObject);
    }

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
