#if UNITY_ANDROID && !UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

public sealed class DrPursuitsPage : IDrPage
{
    const int Columns = 2;
    const float Edge = 26f, NoteScale = 1.5f, RowHeight = 300f, FirstRow = 170f;
    const float ReadScale = 1.45f, ReadMargin = 30f, LooksEvery = 0.25f;

    readonly Transform _root;
    readonly RectTransform _area;
    readonly DrList _list;
    readonly QuestDetailWindow _reader;
    readonly GameObject _reading;
    readonly CanvasGroup _readerFade;
    readonly List<QuestEntryUI> _notes = new List<QuestEntryUI>();
    readonly List<QuestEntryUI> _pinned = new List<QuestEntryUI>();

    int _state;
    float _nextLook;
    QuestData _read;

    public DrPursuitsPage(PopupWindow journal, Transform root, Rect place)
    {
        _root = root;
        _area = DrParts.Box("Pursuits", root, place);
        var board = DsPrivate.Get<GameObject>(journal.GetComponentInChildren<QuestTabbedPanel>(true), "container").GetComponent<Image>();
        DrParts.Picture(board, _area, new Rect(Vector2.zero, place.size));
        _list = new DrList("Notes", _area, new Rect(Edge, Edge, place.width - 2f * Edge, place.height - 2f * Edge));
        foreach (var original in journal.GetComponentsInChildren<QuestEntryUI>(true))
        {
            RectTransform note = DrParts.Copy(original, _list.Contents);
            note.anchorMin = note.anchorMax = new Vector2(0f, 1f);
            note.localScale = new Vector3(NoteScale, NoteScale, 1f);
            _notes.Add(note.GetComponent<QuestEntryUI>());
        }

        var window = DrParts.Copy(DsPrivate.Get<QuestDetailWindow>(journal, "questDetailWindow"), _area);
        DrParts.Place(window, new Rect(Vector2.zero, place.size), 1f);
        window.GetComponent<CanvasGroup>().alpha = 1f;
        _reader = window.GetComponent<QuestDetailWindow>();
        _reading = DsPrivate.Get<GameObject>(_reader, "container");
        _readerFade = DsPrivate.Get<CanvasGroup>(_reader, "containerCanvasGroup");
        _reading.SetActive(false);
    }

    public void Show(bool shown)
    {
        _area.gameObject.SetActive(shown);
        _state = 0;
        _nextLook = 0f;
        Read(null);
    }

    public void Touch(DsGesture gesture, Vector2 point)
    {
        if (_read != null)
        {
            if (gesture.Type == DsGestureType.Tap) Read(null);
            return;
        }
        if (!_list.Touch(gesture, _root, point)) return;
        var touched = _pinned.Find(note => DrParts.Contains((RectTransform)note.transform, _root, point));
        if (touched != null) Read(touched.QuestData);
    }

    public void Refresh(GameManager game)
    {
        _list.Step();
        if (_read != null)
        {
            var sheet = (RectTransform)_readerFade.transform;
            float room = _area.rect.height - 2f * ReadMargin, height = Mathf.Max(sheet.rect.height, 1f);
            float scale = Mathf.Min(ReadScale, room / height);
            sheet.localScale = new Vector3(scale, scale, 1f);
        }
        if (Time.unscaledTime < _nextLook) return;
        _nextLook = Time.unscaledTime + LooksEvery;
        int state = Look(game.SaveData);
        if (state == _state) return;
        _state = state;
        Pin(game.QuestManager);
        if (_read != null) Read(_read);
    }

    static int Look(SaveData save)
    {
        int look = 17;
        foreach (var quest in save.questEntries)
        {
            look = look * 31 + quest.Key.GetHashCode();
            look = (look * 31 + (int)quest.Value.state) * 31 + quest.Value.completedStepIds.Count;
            look = look * 31 + (quest.Value.activeStepId ?? "").GetHashCode();
        }
        return look;
    }

    void Pin(QuestManager quests)
    {
        _pinned.Clear();
        foreach (var note in _notes) note.RefreshUI();
        _pinned.AddRange(_notes.Where(note => quests.IsQuestStarted(note.QuestData.name)));
        _pinned.AddRange(_notes.Where(note => quests.IsQuestCompleted(note.QuestData.name)));
        float column = _list.Contents.rect.width / Columns;
        for (int i = 0; i < _pinned.Count; i++)
            ((RectTransform)_pinned[i].transform).anchoredPosition =
                new Vector2(column * (i % Columns + 0.5f), -FirstRow - RowHeight * (i / Columns));
        _list.Fit(RowHeight * ((_pinned.Count + Columns - 1) / Columns));
    }

    void Read(QuestData quest)
    {
        _read = quest;
        _reading.SetActive(quest != null);
        if (quest == null) return;
        _readerFade.alpha = 0f;
        _reader.Init(quest);
    }
}
#endif
