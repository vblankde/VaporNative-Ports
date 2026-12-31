#if UNITY_ANDROID && !UNITY_EDITOR
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class VhTextsPage : VhPage
{
    sealed class Row
    {
        public RectTransform Place;
        public TMP_Text Name;
        public GameObject Selected;
    }

    const int ActiveEffects = 0, MessageLog = 1;
    const float Scale = 2.1f, Spacing = 74f;

    readonly Transform _root;
    readonly TextsDialog _game;
    readonly VhList _topics, _reading;
    readonly TMP_Text _topic, _text;
    readonly List<Row> _rows = new List<Row>();
    readonly List<StatusEffect> _effects = new List<StatusEffect>();
    readonly int _layer;
    readonly float _width;
    List<TextsDialog.TextInfo> _texts = new List<TextsDialog.TextInfo>();
    int _selected;
    ChangeCheck _check;

    public VhTextsPage(InventoryGui game, Transform root, Rect place, int layer) : base("Texts", root, place)
    {
        _root = root;
        _game = game.m_textsDialog;
        _layer = layer;
        Transform frame = _game.transform.Find("Texts_frame");
        VhParts.Place(VhParts.Copy(frame.Find("bkg"), Page), new Rect(17f, 6f, place.width - 34f, place.height - 16f));
        var title = VhParts.Words(frame.Find("topic").GetComponent<TMP_Text>(), Page, new Rect(120f, 20f, place.width - 240f, 66f), 58f, TextAlignmentOptions.Center);
        title.text = Localization.instance.Localize("$inventory_texts");
        float height = place.height - 132f;
        var left = new Rect(38f, 98f, 340f, height);
        var right = new Rect(390f, 98f, place.width - 430f, height);
        VhParts.Shade(frame.Find("TextList").GetComponent<Image>(), Page, left);
        VhParts.Shade(frame.Find("TextArea").GetComponent<Image>(), Page, right);
        _topics = new VhList(Page, new Rect(left.x + 4f, left.y + 4f, left.width - 8f, left.height - 8f));
        _reading = new VhList(Page, new Rect(right.x + 24f, right.y + 10f, right.width - 48f, right.height - 20f));
        _width = right.width - 48f;
        _topic = VhParts.Words(_game.m_textAreaTopic, _reading.Contents, new Rect(0f, 4f, _width, 64f), 46f, TextAlignmentOptions.Center);
        _text = VhParts.Words(_game.m_textArea, _reading.Contents, new Rect(0f, 84f, _width, 100f), 32f, TextAlignmentOptions.TopLeft);
        _text.enableAutoSizing = false;
        _text.fontSize = 32f;
    }

    public override float Interval => 1f;

    public override void Show(bool shown)
    {
        base.Show(shown);
        _check.Forget();
    }

    public override void Touch(DsGesture gesture, Vector2 point, Player player)
    {
        _topics.Touch(gesture, _root, point);
        _reading.Touch(gesture, _root, point);
        if (gesture.Type != DsGestureType.Tap || !_topics.Holds(_root, point)) return;
        for (int i = 0; i < _texts.Count; i++)
        {
            if (!VhParts.Contains(_rows[i].Place, _root, point)) continue;
            _selected = i;
            _reading.Return();
            _check.Forget();
        }
    }

    public override void Step(float seconds)
    {
        _topics.Step(seconds);
        _reading.Step(seconds);
    }

    public override void Refresh(Player player)
    {
        _check.Add(_selected);
        if (_selected == ActiveEffects) AddEffects(player);
        if (_selected == MessageLog) AddMessages();
        if (!_check.Changed()) return;
        string topic = _selected < _texts.Count ? _texts[_selected].m_topic : null;
        if (!_game.gameObject.activeSelf) DsPrivate.Call(_game, "UpdateTextsList");
        _texts = DsPrivate.Get<List<TextsDialog.TextInfo>>(_game, "m_texts");
        if (topic != null) _selected = Mathf.Max(0, _texts.FindIndex(text => text.m_topic == topic));
        while (_rows.Count < _texts.Count) _rows.Add(NewRow(_rows.Count));
        for (int i = 0; i < _rows.Count; i++)
        {
            VhParts.Show(_rows[i].Place.gameObject, i < _texts.Count);
            if (i >= _texts.Count) continue;
            VhParts.Say(_rows[i].Name, Localization.instance.Localize(_texts[i].m_topic));
            VhParts.Show(_rows[i].Selected, i == _selected);
        }
        _topics.Fit(_texts.Count * Spacing);
        VhParts.Say(_topic, Localization.instance.Localize(_texts[_selected].m_topic));
        VhParts.Say(_text, Localization.instance.Localize(_texts[_selected].m_text));
        float height = _text.GetPreferredValues(_text.text, _width, 0f).y;
        _text.rectTransform.sizeDelta = new Vector2(_width, height);
        _reading.Fit(84f + height);
        VhParts.Changed();
    }

    void AddEffects(Player player)
    {
        _effects.Clear();
        player.GetSEMan().GetHUDStatusEffects(_effects);
        foreach (var effect in _effects) _check.Add(effect);
        player.GetGuardianPowerHUD(out var power, out _);
        _check.Add(power);
    }

    void AddMessages()
    {
        foreach (string message in MessageHud.instance.GetLog()) _check.Add(message);
    }

    Row NewRow(int index)
    {
        var place = VhParts.Copy(_game.m_elementPrefab.transform, _topics.Contents);
        VhParts.Place(place, new Rect(0f, index * Spacing, 332f / Scale, 70f / Scale));
        place.localScale = Vector3.one * Scale;
        VhParts.OnLayer(place, _layer);
        return new Row
        {
            Place = place,
            Name = Utils.FindChild(place, "name").GetComponent<TMP_Text>(),
            Selected = Utils.FindChild(place, "selected").gameObject,
        };
    }
}
#endif
