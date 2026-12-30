#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using UnityEngine;
using Random = UnityEngine.Random;
using TmpAlign = TMProOld.TextAlignmentOptions;
using TmpText = TMProOld.TextMeshPro;

namespace HollowKnightPatches.Lower
{
    sealed class HkCharmsPage : IHkPage
    {
        const float RefreshSeconds = 0.5f;
        const float RowX = -7.28f, RowY = -3.86f, RowZ = -10f, RowScale = 1.15f;
        const float Hidden = -50f;
        const float NotchStep = 0.81f, OverBackY = -3.91f;
        const float CursorSize = 1.5f, Reach = 0.95f;
        const float FlySeconds = 0.25f;
        const float Jitter = 0.075f, JitterSeconds = 0.02f;
        const int Notches = 12, Pips = 6;
        static readonly Color Dim = new Color(0.471f, 0.471f, 0.471f, 1f);

        readonly HkMenuCopy _copy;
        readonly PlayerData _player = PlayerData.instance;
        readonly HkCursor _cursor;
        readonly TmpText _name, _desc, _equipWord;
        readonly DsMenuPrompt _equip;
        readonly GameObject _worn, _over, _cost, _flames, _overIndicator;
        readonly Transform _overBack, _dot;
        readonly SpriteRenderer _detail;
        readonly InvCharmBackboard[] _boards = new InvCharmBackboard[HkCharmRules.Count + 1];
        readonly Transform[] _charms = new Transform[HkCharmRules.Count + 1];
        readonly SpriteRenderer[] _row = new SpriteRenderer[HkCharmRules.Count];
        readonly GameObject[] _notch = new GameObject[Notches], _full = new GameObject[Notches], _empty = new GameObject[Notches];
        readonly GameObject[] _overPips = new GameObject[Pips], _costPips = new GameObject[Pips];
        readonly SpriteRenderer[] _flame = new SpriteRenderer[3];
        readonly Sprite _flameLit, _flameOut;
        readonly Sprite _brokenHeart, _brokenGreed, _brokenStrength, _queen, _king, _white, _black;
        readonly AudioClip _confirm, _place, _click, _remove, _crack, _hit, _break, _strain, _reject;
        int _selected = -1, _down = -1;
        int _attempts;
        int _seen;
        float _nextRefresh, _nextJitter;
        int _flying = -1;
        float _flight;
        Vector3 _from;
        string _notice;

        public HkCharmsPage(HkMenuCopy copy)
        {
            _copy = copy;
            _cursor = new HkCursor(copy.Find("Charms/Cursor"));
            _name = copy.Text("Charms/Text Name");
            _desc = copy.Text("Charms/Text Desc");
            _worn = copy.Find("Charms/Equipped Charms/Text Equipped").gameObject;
            _over = copy.Find("Charms/Equipped Charms/Text Overcharmed").gameObject;
            _dot = copy.Find("Charms/Equipped Charms/Next Dot");
            _overBack = copy.Find("Charms/Overcharm/OC Backboard");
            _overIndicator = copy.Find("Charms/Equipped Charms/Notches/Over Indicator").gameObject;
            _detail = copy.Find("Charms/Details/Detail Sprite").GetComponent<SpriteRenderer>();
            _cost = copy.Find("Charms/Details/Cost").gameObject;
            _flames = copy.Find("Charms/Grimm Flame UI/Set 1").gameObject;
            foreach (var board in copy.Find("Charms/Backboards").GetComponentsInChildren<InvCharmBackboard>(true))
            {
                _boards[board.charmNum] = board;
                _charms[board.charmNum] = board.charmObject.transform;
            }
            for (int i = 0; i < Notches; i++)
            {
                var notch = copy.Find("Charms/Equipped Charms/Notches/Charm Cost " + (i + 1));
                _notch[i] = notch.gameObject;
                _full[i] = Level(notch.Find("Sprite Full"));
                _empty[i] = Level(notch.Find("Sprite Empty"));
            }
            for (int i = 0; i < Pips; i++)
            {
                _overPips[i] = copy.Find("Charms/Equipped Charms/Notches/Over Indicator/Over " + (i + 1)).gameObject;
                _costPips[i] = copy.Find("Charms/Details/Cost/Cost " + (i + 1)).gameObject;
            }
            for (int i = 0; i < 3; i++)
                _flame[i] = copy.Find("Charms/Grimm Flame UI/Set 1/Flame " + (i + 1)).GetComponent<SpriteRenderer>();

            var native = copy.Native;
            _flameLit = HkMenuRules.Find<Sprite>(native, "Charms/Grimm Flame UI", "Control", "S1 F 3");
            _flameOut = HkMenuRules.Find<Sprite>(native, "Charms/Grimm Flame UI", "Control", "None");
            _brokenHeart = Icon("Glass HP");
            _brokenGreed = Icon("Glass Geo");
            _brokenStrength = Icon("Glass Attack");
            _queen = Icon("R Queen");
            _king = Icon("R King");
            _white = Icon("R Final");
            _black = Icon("R Shade");
            _confirm = Clip("Return Points");
            _remove = Clip("Return Points", 1);
            _place = Clip("Set");
            _click = Clip("Set", 1);
            _crack = Clip("Crack 1");
            _hit = Clip("Crack 1", 1);
            _break = Clip("Break");
            _strain = Clip("Set Overcharm");
            _reject = Clip("Tink");

            Arrange();
            var action = copy.Find("Charms/Confirm Action");
            copy.Off("Charms/Confirm Action/ActionButtonIcon");
            _equipWord = action.Find("Text").GetComponent<TmpText>();
            _equip = copy.Prompt(action, _equipWord, HkMenuCopy.RightPrompt, true);
        }

        Sprite Icon(string state)
        {
            return HkMenuRules.Find<Sprite>(_copy.Native, "Charms/Collected Charms/36", "charm_show_if_collected", state);
        }

        AudioClip Clip(string state, int which = 0)
        {
            return HkMenuRules.Find<AudioClip>(_copy.Native, "Charms", "UI Charms", state, which);
        }

        static GameObject Level(Transform at)
        {
            at.localPosition = new Vector3(at.localPosition.x, 0f, at.localPosition.z);
            return at.gameObject;
        }

        void Arrange()
        {
            _copy.Off("Charms/Tweener Charm", "Charms/Overcharm/Overcharm_crack1", "Charms/Overcharm/Overcharm_crack2",
                "Charms/Overcharm/Overcharm_Break", "Charms/Overcharm/Overcharm Set", "Charms/Overcharm/Fail Tink");
            var pane = _copy.Find("Charms");
            var block = new GameObject("Block") { layer = pane.gameObject.layer }.transform;
            block.SetParent(pane, false);
            block.localPosition = new Vector3(4.6f, 0.3f, 0f);
            block.localScale = new Vector3(0.84f, 0.84f, 1f);
            foreach (string part in new[] { "Backboards", "Collected Charms", "Equipped Charms", "Overcharm", "Cursor" })
                pane.Find(part).SetParent(block, false);

            HkText.Reveal(_worn.GetComponent<TmpText>());
            HkText.Reveal(_over.GetComponent<TmpText>());
            HkText.Reveal(_copy.Text("Charms/Block/Equipped Charms/Notches/Text Notches"));
            HkText.Box(_name, -0.9f, -11.05f, 7.9f, 1.1f, TmpAlign.TopLeft, true);
            HkText.Box(_desc, -0.9f, -12.05f, 12.4f, 2.5f, TmpAlign.TopLeft, true);
            _detail.transform.localPosition = new Vector3(-2.3f, -12.5f, _detail.transform.localPosition.z);
            _cost.transform.localPosition = Vector3.zero;
            var word = _cost.transform.Find("Text Cost").GetComponent<TmpText>();
            word.gameObject.SetActive(true);
            HkText.Box(word, 8.6f, -11.25f, 3f, 1f, TmpAlign.TopRight, false);
            for (int i = 0; i < Pips; i++)
                _costPips[i].transform.localPosition =
                    new Vector3(9.15f + i * 0.62f, -11.62f, _costPips[i].transform.localPosition.z);
            var flames = _flames.transform.parent;
            flames.localPosition = new Vector3(8.4f, -14.3f, flames.localPosition.z);
            flames.localScale = new Vector3(0.7f, 0.7f, 1f);
            _over.SetActive(false);
        }

        public void Open()
        {
            _down = -1;
            _notice = null;
            _flying = -1;
            if (_selected < 0 || !HkCharmRules.Got(_player, _selected)) _selected = First();
            Refresh();
        }

        int First()
        {
            for (int i = 0; i < _player.equippedCharms.Count; i++) return _player.equippedCharms[i];
            for (int charm = 1; charm <= HkCharmRules.Count; charm++) if (HkCharmRules.Got(_player, charm)) return charm;
            return 1;
        }

        public void Close() { }
        public void Cancel() { _down = -1; }

        public void Tick(float dt)
        {
            Fly(dt);
            if (_player.overcharmed) Shake();
            if (Time.unscaledTime < _nextRefresh) return;
            _nextRefresh = Time.unscaledTime + RefreshSeconds;
            if (Signature() != _seen) { _notice = null; Refresh(); }
        }

        int Signature()
        {
            var hash = new HashCode();
            for (int charm = 1; charm <= HkCharmRules.Count; charm++)
            {
                hash.Add(HkCharmRules.Got(_player, charm));
                hash.Add(HkCharmRules.Cost(_player, charm));
            }
            foreach (int charm in _player.equippedCharms) hash.Add(charm);
            foreach (int number in new[]
            {
                _player.charmSlots, _player.charmSlotsFilled, _player.royalCharmState, _player.grimmChildLevel,
                _player.flamesCollected,
            }) hash.Add(number);
            foreach (bool set in new[]
            {
                _player.atBench, _player.overcharmed, _player.brokenCharm_23, _player.brokenCharm_24,
                _player.brokenCharm_25, _player.fragileHealth_unbreakable, _player.fragileGreed_unbreakable,
                _player.fragileStrength_unbreakable, BossSequenceController.BoundCharms,
            }) hash.Add(set);
            return hash.ToHashCode();
        }

        Sprite IconFor(int charm)
        {
            if (charm == 23 && _player.brokenCharm_23) return _brokenHeart;
            if (charm == 24 && _player.brokenCharm_24) return _brokenGreed;
            if (charm == 25 && _player.brokenCharm_25) return _brokenStrength;
            if (charm == 36)
                return _player.royalCharmState > 3 ? _black : _player.royalCharmState == 3 ? _white
                    : _player.royalCharmState == 2 ? _king : _queen;
            return CharmIconList.Instance.GetSprite(charm);
        }

        void Refresh()
        {
            _seen = Signature();
            for (int charm = 1; charm <= HkCharmRules.Count; charm++)
            {
                bool got = HkCharmRules.Got(_player, charm), worn = HkCharmRules.Worn(_player, charm);
                var at = _charms[charm];
                at.gameObject.SetActive(got);
                if (!got) continue;
                var sprite = at.Find("Sprite").GetComponent<SpriteRenderer>();
                sprite.gameObject.SetActive(true);
                sprite.sprite = IconFor(charm);
                sprite.color = worn ? Dim : Color.white;
                at.Find("Glow").gameObject.SetActive(worn);
            }
            Row();
            Slots();
            _copy.Refresh();
            Describe();
        }

        float Step()
        {
            int worn = _player.equippedCharms.Count;
            return worn > 10 ? 1.4f : worn == 10 ? 1.5f : worn == 9 ? 1.7f : 1.76f;
        }

        Vector3 Slot(int index) { return new Vector3(RowX + index * Step(), RowY, RowZ); }

        void Row()
        {
            var worn = _player.equippedCharms;
            for (int i = 0; i < _row.Length; i++)
            {
                bool on = i < worn.Count;
                if (_row[i] == null)
                {
                    if (!on) continue;
                    var made = new GameObject("Equipped " + i) { layer = _dot.gameObject.layer };
                    made.transform.SetParent(_dot.parent, false);
                    made.transform.localScale = new Vector3(RowScale, RowScale, 1f);
                    _row[i] = made.AddComponent<SpriteRenderer>();
                    _row[i].sharedMaterial = _detail.sharedMaterial;
                }
                _row[i].gameObject.SetActive(on);
                if (!on) continue;
                _row[i].sprite = IconFor(worn[i]);
                _row[i].transform.localPosition = Slot(i);
            }
            bool free = _player.charmSlotsFilled < _player.charmSlots;
            _dot.localPosition = new Vector3(Slot(worn.Count).x, free ? RowY : Hidden, _dot.localPosition.z);
        }

        void Slots()
        {
            for (int i = 0; i < Notches; i++)
            {
                bool there = i < _player.charmSlots, full = i < _player.charmSlotsFilled;
                _notch[i].SetActive(there);
                _full[i].SetActive(full);
                _empty[i].SetActive(!full);
            }
            int over = Mathf.Max(0, _player.charmSlotsFilled - _player.charmSlots);
            _overIndicator.SetActive(over > 0);
            _overIndicator.transform.localPosition = new Vector3(_player.charmSlots * NotchStep, 0f, 0f);
            for (int i = 0; i < Pips; i++) _overPips[i].SetActive(i < over);
            _worn.SetActive(!_player.overcharmed);
            _over.SetActive(_player.overcharmed);
            _overBack.localPosition = new Vector3(_overBack.localPosition.x, _player.overcharmed ? OverBackY : Hidden,
                _overBack.localPosition.z);
        }

        void Describe()
        {
            bool got = HkCharmRules.Got(_player, _selected);
            _cursor.Show(new Bounds(_boards[_selected].transform.position,
                _cursor.Scale * CursorSize * Vector3.one));
            _detail.gameObject.SetActive(got);
            _cost.SetActive(got && HkCharmRules.Cost(_player, _selected) > 0);
            _flames.SetActive(got && _selected == 40 && _player.grimmChildLevel <= 3);
            _equip.Show(got && HkCharmRules.Usable(_player, _selected) && !BossSequenceController.BoundCharms);
            _name.text = got ? HkCharmRules.Text(_player, "NAME", _selected) : "";
            _desc.text = _notice ?? (got ? HkCharmRules.Text(_player, "DESC", _selected) : "");
            if (!got) return;
            _detail.sprite = IconFor(_selected);
            for (int i = 0; i < Pips; i++) _costPips[i].SetActive(i < HkCharmRules.Cost(_player, _selected));
            for (int i = 0; i < _flame.Length; i++) _flame[i].sprite = i < _player.flamesCollected ? _flameLit : _flameOut;
            _equipWord.text = HkText.Get(HkCharmRules.Worn(_player, _selected) ? "CTRL_UNEQUIP" : "CTRL_EQUIP");
        }

        public void OnGesture(DsGesture gesture, Vector2 layoutPoint, Vector2 world, float unitsPerPixel)
        {
            if (gesture.Type == DsGestureType.Down) _down = CharmAt(world);
            if (gesture.Type != DsGestureType.Tap) return;
            if (_equip.Hit(world)) { Toggle(); return; }
            int charm = CharmAt(world);
            if (charm < 0 || charm != _down) return;
            if (charm == _selected && HkCharmRules.Got(_player, charm)) { Toggle(); return; }
            Select(charm);
        }

        void Select(int charm)
        {
            _selected = charm;
            _notice = null;
            _attempts = 0;
            _copy.Play(_copy.Move);
            _boards[charm].SelectCharm();
            Describe();
        }

        int CharmAt(Vector2 world)
        {
            int best = -1;
            float nearest = Reach * Reach;
            for (int charm = 1; charm <= HkCharmRules.Count; charm++) Nearer(_boards[charm].transform, charm, world, ref nearest, ref best);
            for (int i = 0; i < _player.equippedCharms.Count && _row[i] != null; i++)
                Nearer(_row[i].transform, _player.equippedCharms[i], world, ref nearest, ref best);
            return best;
        }

        static void Nearer(Transform at, int charm, Vector2 world, ref float nearest, ref int best)
        {
            float off = ((Vector2)at.position - world).sqrMagnitude;
            if (off >= nearest) return;
            nearest = off;
            best = charm;
        }

        void Toggle()
        {
            var outcome = HkCharmRules.Toggle(_selected, ref _attempts);
            _notice = outcome == HkCharmRules.Outcome.NoBench ? HkText.Get("CHARM_REMINDER", "Prompts") : null;
            switch (outcome)
            {
                case HkCharmRules.Outcome.Refused:
                case HkCharmRules.Outcome.NoBench:
                case HkCharmRules.Outcome.NoNotches:
                    _copy.Play(_reject);
                    break;
                case HkCharmRules.Outcome.Strained:
                    _copy.Play(_crack);
                    _copy.Play(_hit);
                    break;
                case HkCharmRules.Outcome.Unequipped:
                    _copy.Play(_confirm);
                    _copy.Play(_remove);
                    break;
                case HkCharmRules.Outcome.Overcharmed:
                    _copy.Play(_break);
                    _copy.Play(_strain);
                    break;
                default:
                    _copy.Play(_place);
                    _copy.Play(_click);
                    break;
            }
            Refresh();
            if (outcome == HkCharmRules.Outcome.Equipped || outcome == HkCharmRules.Outcome.Overcharmed) Launch();
        }

        void Launch()
        {
            _flying = _player.equippedCharms.IndexOf(_selected);
            _flight = 0f;
            var at = _row[_flying].transform;
            _from = at.parent.InverseTransformPoint(_boards[_selected].transform.position);
            _from.z = RowZ;
            at.localPosition = _from;
        }

        void Fly(float dt)
        {
            if (_flying < 0) return;
            _flight += dt / FlySeconds;
            bool there = _flight >= 1f || _flying >= _player.equippedCharms.Count;
            if (_flying < _player.equippedCharms.Count)
                _row[_flying].transform.localPosition = Vector3.Lerp(_from, Slot(_flying), Mathf.Sin(Mathf.Clamp01(_flight) * Mathf.PI * 0.5f));
            if (there) _flying = -1;
        }

        void Shake()
        {
            if (Time.unscaledTime < _nextJitter) return;
            _nextJitter = Time.unscaledTime + JitterSeconds;
            for (int i = 0; i < _player.equippedCharms.Count && _row[i] != null; i++)
                if (i != _flying)
                    _row[i].transform.localPosition = Slot(i) +
                        new Vector3(Random.Range(-Jitter, Jitter), Random.Range(-Jitter, Jitter), 0f);
        }
    }
}
#endif
