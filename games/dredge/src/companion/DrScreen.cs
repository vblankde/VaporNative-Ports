#if UNITY_ANDROID && !UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

public interface IDrPage
{
    void Show(bool shown);
    void Touch(DsGesture gesture, Vector2 point);
    void Refresh(GameManager game);
}

public sealed class DrScreen
{
    const float TabsHeight = 84f, TabScale = 1.6f;

    readonly UIController _menus;
    readonly RectTransform _root;
    readonly DsInput _input = new DsInput();
    readonly List<TabUI> _tabs = new List<TabUI>();
    readonly List<Image> _tabFaces = new List<Image>();
    readonly List<IDrPage> _pages = new List<IDrPage>();

    int _open;
    bool _touchBelowTabs;

    public DrScreen(RectTransform canvas, int layer, UIController menus)
    {
        _menus = menus;
        var workshop = new GameObject("Workshop").AddComponent<RectTransform>();
        workshop.gameObject.SetActive(false);
        workshop.SetParent(canvas, false);
        Vector2 size = canvas.rect.size;
        _root = DrParts.Box("Dredge", workshop, new Rect(Vector2.zero, size));
        var page = new Rect(0f, TabsHeight, size.x, size.y - TabsHeight);
        _pages.Add(new DrMapPage((MapWindow)menus.MapWindow, _root, page, layer));
        _pages.Add(new DrCargoPage(menus, _root, page, layer));
        _pages.Add(new DrPursuitsPage(menus.JournalWindow, _root, page));
        _pages.Add(new DrMessagesPage(menus.MessagesWindow, _root, page, layer));
        _pages.Add(new DrEncyclopediaPage(menus.EncyclopediaWindow, _root, page, layer));

        var bar = DrParts.Box("Tabs", _root, new Rect(0f, 0f, size.x, TabsHeight)).gameObject.AddComponent<Image>();
        bar.color = Color.black;
        TabUI original = menus.PlayerTabbedPanel.TabbedPanels[1].tab;
        TabbedPanel cabin = menus.PlayerTabbedPanel.TabbedPanels[2].panel;
        LocalizedString[] names =
        {
            new LocalizedString(LanguageManager.STRING_TABLE, "map.header"), null,
            Label(cabin, "journalButton"), Label(cabin, "messagesButton"),
            Label(cabin, "encyclopediaButton"),
        };
        float width = size.x / names.Length;
        for (int i = 0; i < names.Length; i++)
        {
            var tab = DrParts.Copy(original, bar.transform);
            DrParts.Place(tab, new Rect(i * width, 4f, width, TabsHeight - 4f), TabScale);
            DrParts.Fill(tab, 6f, 22f);
            if (names[i] != null) DrParts.Say(tab, names[i]);
            _tabs.Add(tab.GetComponent<TabUI>());
            _tabFaces.Add(_tabs[i].Button.image);
        }
        DrParts.Quiet(_root);
        DrParts.OnLayer(_root, layer);
        _root.SetParent(canvas, false);
        Object.Destroy(workshop.gameObject);
        Open(0);
    }

    static LocalizedString Label(TabbedPanel cabin, string button) =>
        DsPrivate.Get<BasicButtonWrapper>(cabin, button).LocalizedString.StringReference;

    public bool BelongsTo(UIController menus) => _root != null && _menus == menus;

    public void Update(GameManager game)
    {
        _input.Poll();
        foreach (var gesture in _input.Gestures) Touch(gesture);
        _pages[_open].Refresh(game);
    }

    public void Dispose()
    {
        if (_root != null) Object.Destroy(_root.gameObject);
    }

    void Touch(DsGesture gesture)
    {
        Vector2 point = gesture.Position + _root.rect.min;
        if (gesture.Type == DsGestureType.Down) _touchBelowTabs = point.y < _root.rect.yMax - TabsHeight;
        if (_touchBelowTabs) _pages[_open].Touch(gesture, point);
        else if (gesture.Type == DsGestureType.Tap)
            for (int i = 0; i < _tabs.Count; i++)
                if (DrParts.Contains((RectTransform)_tabs[i].transform, _root, point)) Open(i);
    }

    void Open(int page)
    {
        _open = page;
        for (int i = 0; i < _pages.Count; i++)
        {
            _pages[i].Show(i == page);
            _tabFaces[i].sprite = i == page ? _tabs[i].SelectedSprite : _tabs[i].UnselectedSprite;
        }
    }
}
#endif
