#if UNITY_ANDROID && !UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

public sealed class DrMessagesPage : IDrPage
{
    const float Margin = 16f, TabsTop = 30f, ListWidth = 510f, TabsHeight = 72f, Inset = 30f;
    const float RowScale = 1.3f, RowHeight = 78f, RowGap = 14f, CounterHeight = 78f, LooksEvery = 0.25f;

    sealed class Row
    {
        public NonSpatialItemInstance Message;
        public RectTransform Place;
        public Image Header;
        public GameObject Unseen;
    }

    readonly Transform _root;
    readonly int _layer;
    readonly RectTransform _area, _paper;
    readonly GameObject _entry;
    readonly Color _header;
    readonly LocalizeStringEvent _title, _text;
    readonly TextMeshProUGUI _counter;
    readonly DrList _list;
    readonly List<TabUI> _tabs = new List<TabUI>();
    readonly List<Image> _tabFaces = new List<Image>();
    readonly List<Row> _rows = new List<Row>();

    bool _tabsPlaced;
    int _set, _state;
    float _nextLook;
    NonSpatialItemInstance _read;

    public DrMessagesPage(PopupWindow window, Transform root, Rect place, int layer)
    {
        _root = root;
        _layer = layer;
        _area = DrParts.Box("Messages", root, place);
        _area.gameObject.AddComponent<Image>().color = Color.black;
        _entry = DsPrivate.Get<GameObject>(window, "listEntryPrefab");
        _header = _entry.transform.Find("Header").GetComponent<Image>().color;

        foreach (var set in DsPrivate.Get<TabbedPanelContainer>(window, "tabbedPanelContainer").TabbedPanels)
        {
            _tabs.Add(DrParts.Copy(set.tab, _area).GetComponent<TabUI>());
            _tabFaces.Add(_tabs[_tabs.Count - 1].Button.image);
        }
        float top = TabsTop + TabsHeight, bottom = place.height - Margin - CounterHeight;
        var back = DsPrivate.Get<ScrollRect>(window, "scrollRect").transform.parent.Find("Image").GetComponent<Image>();
        DrParts.Picture(back, _area, new Rect(Margin, top, ListWidth, place.height - Margin - top));
        _list = new DrList("List", _area, new Rect(Margin, top + Margin, ListWidth, bottom - top - Margin));

        var number = DsPrivate.Get<TextMeshProUGUI>(window, "messageCounterText");
        var plate = DrParts.Copy(number.transform.parent, _area);
        _counter = DrParts.Twin(number.transform.parent, plate, number);
        DrParts.Place(plate, new Rect(Margin, bottom, 160f, CounterHeight), 1.3f);

        var reader = DsPrivate.Get<MessageDetailWindow>(window, "messageDetailWindow");
        Transform sheet = DsPrivate.Get<CanvasGroup>(reader, "containerCanvasGroup").transform;
        _paper = DrParts.Copy(sheet, _area);
        _paper.GetComponent<CanvasGroup>().alpha = 1f;
        _title = DrParts.Twin(sheet, _paper, DsPrivate.Get<LocalizeStringEvent>(reader, "localizedTitleString"));
        _text = DrParts.Twin(sheet, _paper, DsPrivate.Get<LocalizeStringEvent>(reader, "localizedBodyString"));
        float left = 2f * Margin + ListWidth;
        DrParts.Place(_paper, new Rect(left, Margin, place.width - left - Margin, place.height - 2f * Margin), 1f);
        var title = (RectTransform)_title.transform;
        title.anchorMin = new Vector2(0f, 1f);
        title.anchorMax = title.pivot = new Vector2(1f, 1f);
        title.anchoredPosition = Vector2.zero;
        title.sizeDelta = new Vector2(0f, title.sizeDelta.y);
        _paper.gameObject.SetActive(false);
    }

    public void Show(bool shown)
    {
        _area.gameObject.SetActive(shown);
        _state = 0;
        _nextLook = 0f;
    }

    public void Touch(DsGesture gesture, Vector2 point)
    {
        if (_list.Touch(gesture, _root, point))
        {
            var touched = _rows.Find(row => DrParts.Contains(row.Place, _root, point));
            if (touched == null) return;
            GameManager.Instance.ItemManager.MarkNonSpatialItemAsSeen(touched.Message);
            Read(touched.Message);
        }
        else if (gesture.Type == DsGestureType.Tap)
            for (int i = 0; i < _tabs.Count; i++)
                if (i != _set && DrParts.Contains((RectTransform)_tabs[i].transform, _root, point))
                {
                    _set = i;
                    _nextLook = 0f;
                    _read = null;
                    _list.Return();
                }
    }

    public void Refresh(GameManager game)
    {
        if (!_tabsPlaced) PlaceTabs();
        _list.Step();
        if (Time.unscaledTime < _nextLook) return;
        _nextLook = Time.unscaledTime + LooksEvery;
        var messages = game.SaveData.GetMessages().Where(message => Data(message).set == _set).ToList();
        int state = _set + 17;
        foreach (var message in messages) state = state * 31 + message.id.GetHashCode();
        if (state != _state)
        {
            _state = state;
            List(game, messages);
        }
        foreach (var row in _rows)
            if (row.Unseen.activeSelf != row.Message.isNew) row.Unseen.SetActive(row.Message.isNew);
    }

    static MessageItemData Data(NonSpatialItemInstance message) => message.GetItemData<MessageItemData>();

    void PlaceTabs()
    {
        _tabsPlaced = true;
        var shown = _tabs.Where(tab => tab.TabShowQuery.GetCanShow()).ToList();
        foreach (var tab in _tabs) tab.gameObject.SetActive(shown.Contains(tab));
        float width = ListWidth / shown.Count;
        for (int i = 0; i < shown.Count; i++)
            DrParts.Place((RectTransform)shown[i].transform, new Rect(Margin + i * width, TabsTop, width, TabsHeight), 1.3f);
    }

    void List(GameManager game, List<NonSpatialItemInstance> messages)
    {
        for (int i = 0; i < _tabs.Count; i++)
            _tabFaces[i].sprite = i == _set ? _tabs[i].SelectedSprite : _tabs[i].UnselectedSprite;
        RectTransform contents = _list.Contents;
        contents.gameObject.SetActive(false);
        DrParts.Empty(contents);
        _rows.Clear();
        foreach (var message in messages.OrderByDescending(m => m.isNew).ThenBy(m => Data(m).chronologicalOrder))
            _rows.Add(Write(message, contents, _rows.Count * (RowHeight + RowGap)));
        contents.gameObject.SetActive(true);
        _list.Fit(_rows.Count * (RowHeight + RowGap));
        int all = game.ItemManager.GetAllItemsOfType<MessageItemData>().Count(message => message.set == _set);
        _counter.text = $"{messages.Count} / {all}";
        Read(_read ?? _rows.Select(row => row.Message).FirstOrDefault(message => !message.isNew));
        DrParts.OnLayer(contents, _layer);
    }

    Row Write(NonSpatialItemInstance message, Transform holder, float top)
    {
        var place = DrParts.Copy(_entry.transform, holder);
        DrParts.Place(place, new Rect(Inset, top, ListWidth - 2f * Inset, RowHeight), RowScale);
        var entry = place.GetComponent<MessageListEntry>();
        entry.Init(message);
        var title = DsPrivate.Get<LocalizeStringEvent>(entry, "localizedTitleField").GetComponent<TextMeshProUGUI>();
        title.rectTransform.offsetMax = new Vector2(-8f, title.rectTransform.offsetMax.y);
        title.fontSizeMin = 18f;
        title.fontSizeMax = title.fontSize;
        title.enableAutoSizing = true;
        DrParts.Remove(DsPrivate.Get<LocalizeStringEvent>(entry, "localizedDescriptionField"));
        var unseen = DsPrivate.Get<GameObject>(entry, "unseenImage");
        var icon = (RectTransform)unseen.transform;
        icon.anchorMin = icon.anchorMax = new Vector2(0f, 0.5f);
        icon.pivot = new Vector2(0.5f, 0.5f);
        icon.anchoredPosition = new Vector2(4f, 4f);
        DrParts.Quiet(place);
        return new Row { Message = message, Place = place, Header = place.Find("Header").GetComponent<Image>(), Unseen = unseen };
    }

    void Read(NonSpatialItemInstance message)
    {
        _read = message;
        _paper.gameObject.SetActive(message != null);
        foreach (var row in _rows) row.Header.color = row.Message == message ? Color.white : _header;
        if (message == null) return;
        _title.StringReference = Data(message).itemNameKey;
        _text.StringReference = Data(message).messageBodyKey;
    }
}
#endif
