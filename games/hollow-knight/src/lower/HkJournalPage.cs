#if UNITY_ANDROID && !UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using TmpAlign = TMProOld.TextAlignmentOptions;
using TmpText = TMProOld.TextMeshPro;

namespace HollowKnightPatches.Lower
{
    sealed class HkJournalPage : IHkPage
    {
        const float RefreshSeconds = 0.5f;
        const float ListX = -3.5f, CentreY = -7.16f, Step = 1.5f;
        const float Top = -1.75f, Bottom = -13.2f;
        const float LightAlpha = 0.55f;
        const float ListRight = 1.9f;
        const float Settle = 14f, Glide = 5f;
        const int Rows = 11;
        const float Spread = 1.15f;
        const float PictureX = 7.6f, PictureY = -4.1f, PictureW = 8.6f, PictureH = 4.8f;
        const float DotScale = 0.48f, DotShrink = 3f;
        static readonly Color Dim = new Color(0.471f, 0.471f, 0.471f, 1f);

        sealed class Row
        {
            public Transform At, Portrait, Name, Dot;
            public SpriteRenderer Picture, Frame, New;
            public TmpText Words;
            public int Shown = -1;
        }

        readonly HkMenuCopy _copy;
        readonly PlayerData _player = PlayerData.instance;
        readonly TmpText _name, _desc, _notes, _amount, _total, _seenAmount, _seenTotal;
        readonly SpriteRenderer _picture, _symbol;
        readonly Transform _completion;
        readonly GameObject _up, _downArrow;
        readonly List<JournalEntryStats> _all = new List<JournalEntryStats>();
        readonly List<JournalEntryStats> _known = new List<JournalEntryStats>();
        readonly Row[] _rows = new Row[Rows];
        float _at, _speed;
        int _selected = -1;
        bool _inside, _held, _moving;
        float _nextRefresh;
        int _seen;
        string _shrinking;
        float _dot;

        public HkJournalPage(HkMenuCopy copy)
        {
            _copy = copy;
            _name = copy.Text("Journal/Text Name");
            _desc = copy.Text("Journal/Text Desc");
            _notes = copy.Text("Journal/Text Notes");
            _picture = copy.Find("Journal/Enemy Sprite").GetComponent<SpriteRenderer>();
            _symbol = copy.Find("Journal/hunter_symbol").GetComponent<SpriteRenderer>();
            _completion = copy.Find("Journal/Text Completion");
            _amount = copy.Text("Journal/Text Completion/Amount");
            _total = copy.Text("Journal/Text Completion/Total");
            _seenAmount = copy.Text("Journal/Text Completion/Text Encountered/Amount");
            _seenTotal = copy.Text("Journal/Text Completion/Text Encountered/Total");
            _up = copy.Find("Journal/Arrow U").gameObject;
            _downArrow = copy.Find("Journal/Arrow D").gameObject;
            foreach (var entry in copy.NativeJournal.list)
                if (entry != null) _all.Add(entry.GetComponent<JournalEntryStats>());
            Arrange();
            BuildRows();
        }

        void Arrange()
        {
            _copy.Off("Journal/divider (1)", "Journal/Cursor");
            _copy.At("Journal/divider", 2.25f, -7.3f);
            _copy.At("Journal/Arrow U", -1.2f, -5.98f);
            _copy.At("Journal/Arrow D", -1.2f, -8.25f);
            var selector = _copy.At("Journal/selector", -1.2f, -7.11f);
            selector.gameObject.SetActive(true);
            var light = _copy.At("Journal/Light", PictureX, PictureY);
            light.localScale = new Vector3(1.5f, 1.3f, 0.82f);
            light.GetComponent<SpriteRenderer>().color = new Color(1f, 1f, 1f, LightAlpha);
            _copy.At("Journal/hunter_symbol", PictureX, -9.95f);
            HkText.Box(_name, PictureX, -6.75f, 9.4f, 1.1f, TmpAlign.Top, true);
            HkText.Box(_desc, 3.1f, -7.8f, 9f, 1.75f, TmpAlign.TopLeft, true);
            HkText.Box(_notes, 3.1f, -10.4f, 9f, 2.9f, TmpAlign.TopLeft, true);
            _completion.localPosition = new Vector3(6.5f, -15.4f, _completion.localPosition.z);
            _completion.localScale = new Vector3(0.8f, 0.8f, 1f);
        }

        void BuildRows()
        {
            var list = _copy.Find("Journal/Enemy List");
            var holder = new GameObject("Rows").transform;
            holder.gameObject.SetActive(false);
            for (int i = 0; i < Rows; i++)
            {
                var entry = _all[0];
                var at = Object.Instantiate(entry.gameObject, holder).transform;
                Object.DestroyImmediate(at.GetComponent<JournalEntryStats>());
                foreach (var part in at.GetComponentsInChildren<PlayMakerFSM>(true)) Object.DestroyImmediate(part);
                foreach (var part in at.GetComponentsInChildren<SetTextMeshProGameText>(true)) Object.DestroyImmediate(part);
                var row = new Row { At = at, Portrait = at.Find("Portrait"), Name = at.Find("Name") };
                row.Picture = row.Portrait.GetComponent<SpriteRenderer>();
                row.Words = row.Name.GetComponent<TmpText>();
                var frame = Object.Instantiate(entry.frameObject, row.Portrait, false).transform;
                frame.localPosition = new Vector3(0f, 0f, -0.0001f);
                frame.localScale = Vector3.one;
                row.Frame = frame.GetComponent<SpriteRenderer>();
                row.Dot = Object.Instantiate(entry.newDotObject, at, false).transform;
                row.New = row.Dot.GetComponent<SpriteRenderer>();
                foreach (var part in at.GetComponentsInChildren<Transform>(true))
                {
                    part.gameObject.layer = list.gameObject.layer;
                    part.gameObject.SetActive(true);
                }
                at.gameObject.SetActive(false);
                at.SetParent(list, false);
                _rows[i] = row;
            }
            list.localPosition = new Vector3(ListX, CentreY, list.localPosition.z);
            Object.Destroy(holder.gameObject);
        }

        bool Known(JournalEntryStats entry)
        {
            return _player.fillJournal || _player.GetBool("killed" + entry.playerDataName);
        }

        bool Understood(JournalEntryStats entry)
        {
            return _player.fillJournal || _player.GetInt("kills" + entry.playerDataName) <= 0;
        }

        bool IsNew(JournalEntryStats entry) { return _player.GetBool("newData" + entry.playerDataName); }

        public void Open()
        {
            _held = false;
            _moving = false;
            _speed = 0f;
            _shrinking = null;
            _selected = -1;
            Collect();
            int first = _known.FindIndex(IsNew);
            _at = Mathf.Clamp(first >= 0 ? first : _player.lastJournalItem, 0, Mathf.Max(0, _known.Count - 1));
            _copy.Refresh();
            Land();
            Place();
        }

        public void Close() { }
        public void Cancel() { _inside = _held = false; }

        void Collect()
        {
            var kept = _selected >= 0 && _selected < _known.Count ? _known[_selected] : null;
            _known.Clear();
            foreach (var entry in _all)
            {
                if (!Known(entry)) continue;
                _known.Add(entry);
            }
            int index = kept != null ? _known.IndexOf(kept) : -1;
            if (index >= 0 && index != _selected)
            {
                _at += index - _selected;
                _selected = index;
            }
            _seen = Signature();
            _completion.gameObject.SetActive(_player.unlockedCompletionRate);
            _player.CountJournalEntries();
            _amount.text = _player.journalNotesCompleted.ToString();
            _seenAmount.text = _player.journalEntriesCompleted.ToString();
            _total.text = _seenTotal.text = "/ " + _player.journalEntriesTotal;
            foreach (var row in _rows) row.Shown = -1;
        }

        int Signature()
        {
            var hash = new System.HashCode();
            foreach (var entry in _all)
            {
                hash.Add(Known(entry));
                hash.Add(_player.GetInt("kills" + entry.playerDataName));
                hash.Add(IsNew(entry));
            }
            hash.Add(_player.unlockedCompletionRate);
            return hash.ToHashCode();
        }

        public void Tick(float dt)
        {
            if (Time.unscaledTime >= _nextRefresh)
            {
                _nextRefresh = Time.unscaledTime + RefreshSeconds;
                if (Signature() != _seen)
                {
                    Collect();
                    if (_known.Count > 0) Describe();
                }
            }
            if (_known.Count == 0) { Place(); return; }
            float end = _known.Count - 1;
            if (!_held)
            {
                if (_speed != 0f)
                {
                    _at += _speed * dt;
                    _speed *= Mathf.Exp(-Glide * dt);
                    if (Mathf.Abs(_speed) < 1.5f || _at < 0f || _at > end) _speed = 0f;
                }
                else
                {
                    float goal = _moving ? _selected : Mathf.Clamp(Mathf.Round(_at), 0f, end);
                    _at = Mathf.Lerp(_at, goal, 1f - Mathf.Exp(-Settle * dt));
                    if (Mathf.Abs(_at - goal) < 0.01f) { _at = goal; _moving = false; }
                }
            }
            if (!_moving) Land();
            Shrink(dt);
            Place();
        }

        void Land()
        {
            if (_known.Count == 0)
            {
                _selected = -1;
                Blank();
                return;
            }
            int index = Mathf.Clamp(Mathf.RoundToInt(_at), 0, _known.Count - 1);
            if (index == _selected) return;
            if (_selected >= 0) _copy.Play(_copy.Move);
            Choose(index);
        }

        void Choose(int index)
        {
            _shrinking = null;
            _selected = index;
            _player.lastJournalItem = index;
            var entry = _known[index];
            if (IsNew(entry))
            {
                _player.SetBool("newData" + entry.playerDataName, false);
                _shrinking = entry.playerDataName;
                _dot = DotScale;
                _seen = Signature();
            }
            Describe();
        }

        void Shrink(float dt)
        {
            if (_shrinking == null) return;
            _dot -= DotShrink * DotScale * dt;
            if (_dot <= 0f) _shrinking = null;
        }

        void Blank()
        {
            _name.text = _desc.text = _notes.text = "";
            _picture.enabled = false;
            _symbol.enabled = false;
        }

        void Describe()
        {
            var entry = _known[_selected];
            _name.text = HkText.Get("NAME_" + entry.convoName, "Journal");
            _desc.text = HkText.Get("DESC_" + entry.convoName, "Journal");
            _picture.enabled = true;
            _picture.sprite = entry.sprite;
            Vector2 size = entry.sprite.bounds.size, centre = entry.sprite.bounds.center;
            float fit = Mathf.Min(1f, PictureW / size.x, PictureH / size.y);
            var at = _picture.transform;
            at.localScale = new Vector3(fit, fit, 1f);
            at.localPosition = new Vector3(PictureX - centre.x * fit, PictureY - centre.y * fit, at.localPosition.z);
            bool understood = Understood(entry);
            _notes.text = understood ? HkText.Get("NOTE_" + entry.convoName, "Journal")
                : HkText.Get("KILL_COUNT_1", "Journal") + " " + _player.GetInt("kills" + entry.playerDataName) + " " +
                  HkText.Get("KILL_COUNT_2", "Journal");
            _symbol.enabled = true;
            _notes.color = _symbol.color = understood ? Color.white : Dim;
        }

        void Place()
        {
            int first = Mathf.RoundToInt(_at) - Rows / 2;
            for (int i = 0; i < Rows; i++)
            {
                int index = first + i;
                var row = _rows[((index % Rows) + Rows) % Rows];
                float off = index - _at;
                float y = -off * Step;
                float push = Mathf.Clamp(-off, -1f, 1f) * Spread;
                float level = CentreY + y + push;
                bool on = index >= 0 && index < _known.Count && level < Top && level > Bottom;
                if (row.At.gameObject.activeSelf != on) row.At.gameObject.SetActive(on);
                if (!on) { row.Shown = -1; continue; }
                Fill(row, index);
                row.At.localPosition = new Vector3(0f, y + push, 0f);
                float near = 1f - Mathf.Clamp01(Mathf.Abs(off));
                float scale = Mathf.Lerp(0.5f, 0.634f, near);
                row.Portrait.localScale = new Vector3(scale, scale, scale);
                row.Portrait.localPosition = Vector3.zero;
                row.Name.localPosition = new Vector3(2.16f, 0.009f, 0f);
                row.Dot.localPosition = new Vector3(-0.65f, 0f, -0.0001f);
                var entry = _known[index];
                bool shrinking = _shrinking == entry.playerDataName;
                row.New.enabled = shrinking || IsNew(entry);
                float dot = shrinking ? _dot : DotScale;
                row.Dot.localScale = new Vector3(dot, dot, dot);
            }
            bool any = _known.Count > 0;
            _up.SetActive(any && _at > 0.5f);
            _downArrow.SetActive(any && _at < _known.Count - 1.5f);
        }

        void Fill(Row row, int index)
        {
            if (row.Shown == index) return;
            row.Shown = index;
            var entry = _known[index];
            var from = entry.transform.Find("Portrait").GetComponent<SpriteRenderer>();
            row.Picture.sprite = from.sprite;
            row.Words.text = HkText.Get("NAME_" + entry.convoName, "Journal");
            row.Frame.enabled = _player.GetInt("kills" + entry.playerDataName) <= 0;
        }

        public void OnGesture(DsGesture gesture, Vector2 layoutPoint, Vector2 world, float unitsPerPixel)
        {
            Vector2 at = world - (Vector2)_copy.Menu.position;
            if (gesture.Type == DsGestureType.Down)
            {
                _held = _inside = _known.Count > 0 && at.x < ListRight && at.y < Top + 1f && at.y > Bottom - 1f;
                if (_held) { _speed = 0f; _moving = false; }
                return;
            }
            if (gesture.Type == DsGestureType.Up) { _held = false; return; }
            if (!_inside || _known.Count == 0) return;
            if (gesture.Type == DsGestureType.Drag)
                _at = Mathf.Clamp(_at + gesture.Delta.y * unitsPerPixel / Step, -0.4f, _known.Count - 0.6f);
            else if (gesture.Type == DsGestureType.Fling)
                _speed = gesture.Delta.y * unitsPerPixel / Step;
            else if (gesture.Type == DsGestureType.Tap)
                Tap(at.y);
        }

        void Tap(float y)
        {
            for (int i = 0; i < Rows; i++)
            {
                var row = _rows[i];
                if (row.Shown < 0 || Mathf.Abs(CentreY + row.At.localPosition.y - y) > Step * 0.5f) continue;
                if (row.Shown == _selected) return;
                _copy.Play(_copy.Move);
                Choose(row.Shown);
                _moving = true;
                return;
            }
        }
    }
}
#endif
