#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using TmpAlign = TMProOld.TextAlignmentOptions;
using TmpText = TMProOld.TextMeshPro;

namespace HollowKnightPatches.Lower
{
    sealed class HkInventoryPage : IHkPage
    {
        const float RefreshSeconds = 0.5f;
        const int Columns = 4, FullColumns = 5, Full = 16;
        const float GridX = 4.9f, GridY = -2.83f, StepX = 2.08f, StepY = -2.18f;
        const float FullX = 4.4f, FullStepX = 1.72f, FullFit = 0.88f;
        const float GridBottom = -9.6f;
        const float Reach = 0.35f;
        const float TextX = -2.6f, WideText = 13.3f, PromptText = 10.8f;

        sealed class Item
        {
            public string Key;
            public string Prompt;
        }

        readonly HkMenuCopy _copy;
        readonly PlayerData _player = PlayerData.instance;
        readonly HkCursor _cursor;
        readonly TmpText _name, _desc, _completion;
        readonly Transform _prompts;
        readonly GameObject _gates;
        readonly Dictionary<Transform, Item> _items = new Dictionary<Transform, Item>();
        readonly List<Transform> _grid = new List<Transform>();
        readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>();
        readonly Dictionary<Transform, Vector3> _sizes = new Dictionary<Transform, Vector3>();
        Transform _selected, _down;
        float _nextRefresh;
        int _seen;

        public HkInventoryPage(HkMenuCopy copy)
        {
            _copy = copy;
            _cursor = new HkCursor(copy.Find("Inv/Cursor"));
            _name = copy.Text("Inv/Text Name");
            _desc = copy.Text("Inv/Text Desc");
            _completion = copy.Text("Inv/Text Completion/Percentage");
            _prompts = copy.Find("Inv/Item Control");
            _gates = copy.Find("Inv/Godfinder Icons").gameObject;
            Arrange();
            foreach (var part in new[] { "Fireball", "Quake", "Scream" })
            for (int level = 1; level <= 2; level++)
                _sprites[part + level] = HkMenuRules.Find<Sprite>(
                    copy.Native, "Inv/Inv_Items/Spell " + part, "Check Active", "Lv " + level);
            foreach (string part in new[] { "Map", "Quill", "Map and Quill" })
                _sprites[part] = HkMenuRules.Find<Sprite>(copy.Native, "Inv/Equipment", "Build Equipment List", part);
            foreach (Transform part in copy.Find("Inv/Equipment")) _sizes[part] = part.localScale;
        }

        void Arrange()
        {
            _copy.At("Inv/Inv_Items", 2.73f, -0.13f).localScale = new Vector3(0.76f, 0.76f, 0.76f);
            _copy.Off("Inv/Divider R", "Inv/Text Desc Low", "Inv/trinket_backboard");
            var divider = _copy.At("Inv/Divider L", 4.05f, -10.9f);
            divider.localEulerAngles = Vector3.zero;
            divider.localScale = new Vector3(8.2f, 0.81f, 1f);
            HkText.Box(_name, 4.05f, -11.15f, 10f, 1.1f, TmpAlign.Top, false);
            HkText.Box(_desc, TextX, -12.1f, WideText, 2.45f, TmpAlign.TopLeft, true);
            _copy.At("Inv/Item Control", -2.6f, -9.1f);
            _copy.At("Inv/Godfinder Icons", 10.6f, -13f).localScale = new Vector3(0.5f, 0.5f, 0.5f);
            HkText.Box(_copy.Text("Inv/Text Completion"), 10.6f, -11.25f, 4f, 1f, TmpAlign.TopRight, false);
            HkText.Box(_completion, 0.25f, 0f, 2f, 1f, TmpAlign.TopLeft, false);
            foreach (Transform icon in _prompts)
            foreach (var part in icon.GetComponentsInChildren<Transform>(true))
                if (part != icon) part.gameObject.SetActive(true);
        }

        public void Open()
        {
            _down = null;
            if (_player.unlockedCompletionRate) _player.CountGameCompletion();
            Refresh();
        }

        public void Close() { }
        public void Cancel() { _down = null; }

        public void Tick(float dt)
        {
            if (Time.unscaledTime < _nextRefresh) return;
            _nextRefresh = Time.unscaledTime + RefreshSeconds;
            if (Signature() != _seen) Refresh();
        }

        int Signature()
        {
            var hash = new HashCode();
            foreach (int number in new[]
            {
                _player.nailSmithUpgrades, _player.fireballLevel, _player.quakeLevel, _player.screamLevel,
                _player.heartPieces, _player.vesselFragments, _player.MPReserveMax, _player.geo, _player.simpleKeys,
                _player.ore, _player.rancidEggs, _player.trinket1, _player.trinket2, _player.trinket3,
                _player.trinket4, _player.dreamOrbs, Mathf.RoundToInt(_player.completionPercentage),
            }) hash.Add(number);
            foreach (bool owned in new[]
            {
                _player.heartPieceCollected, _player.heartPieceMax, _player.vesselFragmentMax, _player.hasNailArt,
                _player.hasDash, _player.hasShadowDash, _player.hasWalljump, _player.hasSuperDash, _player.hasLantern,
                _player.hasDoubleJump, _player.hasAcidArmour, _player.hasMap, _player.hasQuill, _player.hasKingsBrand,
                _player.hasTramPass, _player.hasCityKey, _player.hasSlykey, _player.hasWhiteKey, _player.usedWhiteKey,
                _player.hasLoveKey, _player.hasXunFlower, _player.xunFlowerBroken,
                _player.hasDreamNail, _player.dreamNailUpgraded, _player.hasDreamGate, _player.hasCyclone,
                _player.hasDashSlash, _player.hasUpwardSlash, _player.hasGodfinder, _player.unlockedNewBossStatue,
                _player.foundTrinket1, _player.foundTrinket2, _player.foundTrinket3, _player.foundTrinket4,
                _player.unlockedCompletionRate, _player.extraFlowerAppear,
            }) hash.Add(owned);
            return hash.ToHashCode();
        }

        void Refresh()
        {
            _seen = Signature();
            _items.Clear();
            _grid.Clear();
            Kit();
            foreach (Transform part in _copy.Find("Inv/Equipment")) part.gameObject.SetActive(false);
            Equipment();
            Place();
            _copy.Find("Inv/Text Completion").gameObject.SetActive(_player.unlockedCompletionRate);
            _completion.text = Mathf.FloorToInt(_player.completionPercentage) + "%";
            _copy.Refresh();
            if (_selected == null || !_items.ContainsKey(_selected)) _selected = _copy.Find("Inv/Inv_Items/Heart Pieces");
            Describe();
        }

        void Kit()
        {
            int pieces = _player.heartPieceMax ? 4 : _player.heartPieces;
            for (int i = 1; i <= 4; i++)
                _copy.Find("Inv/Inv_Items/Heart Pieces/Pieces " + i).gameObject.SetActive(i == pieces);
            Add("Inv_Items/Heart Pieces", _player.heartPieceMax ? "HEARTPIECE_ALL"
                : "HEARTPIECE_" + _player.heartPieces);
            bool full = _player.vesselFragmentMax || _player.MPReserveMax == _player.MPReserveCap;
            Add("Inv_Items/Soul Orb", full ? "SOULORBS_ALL"
                : "SOULORBS_" + _player.vesselFragments);
            Add("Inv_Items/Nail", "NAIL" + (_player.nailSmithUpgrades + 1), "IconSlash");
            Add("Inv_Items/Geo", "GEO");
            Add("Inv_Items/Spell Focus", "SPELL_FOCUS", "IconFocus");
            Spell("Fireball", _player.fireballLevel);
            Spell("Quake", _player.quakeLevel);
            Spell("Scream", _player.screamLevel);
            float up = _player.hasNailArt ? 0.55f : 0f;
            Row("Spell Fireball", -6.46f + up);
            Row("Spell Quake", -6.46f + up);
            Row("Spell Focus", -7.71f + up);
            Row("Spell Scream", -9.44f + up);
            if (_player.hasCyclone) Add("Inv_Items/Art Cyclone", "ART_CYCLONE", "IconCycloneSlash");
            if (_player.hasUpwardSlash) Add("Inv_Items/Art Uppercut", "ART_UPPER", "IconDashSlash");
            if (_player.hasDashSlash) Add("Inv_Items/Art Dash", "ART_DASH", "IconGreatSlash");
            if (_player.hasDreamNail)
                Add("Inv_Items/Dream Nail", _player.dreamNailUpgraded ? "DREAMNAIL_B" : "DREAMNAIL_A", "IconDreamnail");
            if (_player.hasDreamGate) Add("Inv_Items/Dream Gate", "DREAMGATE");
            if (_player.hasGodfinder) Add("Inv_Items/Godfinder", "GODFINDER");
        }

        void Row(string name, float y)
        {
            var at = _copy.Find("Inv/Inv_Items/" + name);
            at.localPosition = new Vector3(at.localPosition.x, y, at.localPosition.z);
        }

        void Spell(string name, int level)
        {
            var at = _copy.Find("Inv/Inv_Items/Spell " + name);
            at.gameObject.SetActive(level > 0);
            if (level <= 0) return;
            foreach (Transform part in at) part.gameObject.SetActive(true);
            level = Mathf.Min(level, 2);
            at.GetComponent<SpriteRenderer>().sprite = _sprites[name + level];
            Add("Inv_Items/Spell " + name, "SPELL_" + name.ToUpperInvariant() + level, "Icon" + name);
        }

        void Equipment()
        {
            Gear(_player.hasDash, "Dash Cloak", _player.hasShadowDash ? "SHADOWDASH" : "DASH", "IconDash");
            Gear(_player.hasWalljump, "Mantis Claw", "WALLJUMP", "IconJump");
            Gear(_player.hasSuperDash, "Super Dash", "SUPERDASH", "IconSuperdash");
            Gear(_player.hasDoubleJump, "Double Jump", "DOUBLEJUMP", "IconJump");
            Gear(_player.hasAcidArmour, "Acid Armour", "ACIDARMOUR");
            Gear(_player.hasLantern, "Lantern", "LANTERN");
            string map = !_player.hasQuill ? "Map" : _player.hasMap ? "Map and Quill" : "Quill";
            _copy.Find("Inv/Equipment/Map and Quill").GetComponent<SpriteRenderer>().sprite = _sprites[map];
            Gear(_player.hasMap || _player.hasQuill, "Map and Quill",
                map == "Map and Quill" ? "MAPQUILL" : map.ToUpperInvariant(), "IconQuickmap");
            Gear(_player.hasKingsBrand, "Kings Brand", "KINGSBRAND");
            Gear(_player.hasTramPass, "Tram Pass", "TRAM_PASS");
            Gear(_player.hasCityKey, "City Key", "CITYKEY");
            Gear(_player.hasSlykey, "Store Key", "STOREKEY");
            Gear(_player.hasWhiteKey && !_player.usedWhiteKey && !_player.hasSlykey, "White Key", "WHITEKEY");
            Gear(_player.hasLoveKey, "Love Key", "LOVEKEY");
            Gear(_player.hasXunFlower || _player.extraFlowerAppear, "Xun Flower",
                _player.xunFlowerBroken ? "FLOWER_BROKEN" : "FLOWER");
            Gear(_player.simpleKeys > 0, "Simple Key", "SIMPLEKEY");
            Gear(_player.ore > 0, "Ore", "ORE");
            Gear(_player.rancidEggs > 0, "Rancid Egg", "RANCIDEGG");
            Gear(_player.foundTrinket1, "Trinket1", "TRINKET1");
            Gear(_player.foundTrinket2, "Trinket2", "TRINKET2");
            Gear(_player.foundTrinket3, "Trinket3", "TRINKET3");
            Gear(_player.foundTrinket4, "Trinket4", "TRINKET4");
        }

        void Gear(bool owned, string name, string key, string prompt = null)
        {
            if (!owned) return;
            var at = _copy.Find("Inv/Equipment/" + name);
            at.gameObject.SetActive(true);
            _grid.Add(at);
            Add("Equipment/" + name, key, prompt);
        }

        void Place()
        {
            bool full = _grid.Count > Full;
            int columns = full ? FullColumns : Columns;
            int rows = (_grid.Count + columns - 1) / columns;
            float left = full ? FullX : GridX, across = full ? FullStepX : StepX;
            float fit = Mathf.Min(full ? FullFit : 1f, (GridY - GridBottom) / Mathf.Max(1f, (rows - 1) * -StepY));
            for (int i = 0; i < _grid.Count; i++)
            {
                var at = _grid[i];
                at.localScale = _sizes[at] * fit;
                at.localPosition = new Vector3(left + i % columns * across, GridY + i / columns * StepY * fit, at.localPosition.z);
            }
        }

        void Add(string path, string key, string prompt = null)
        {
            _items[_copy.Find("Inv/" + path)] = new Item { Key = key, Prompt = prompt };
        }

        void Describe()
        {
            var item = _items[_selected];
            string sheet = item.Key == "GODFINDER" ? "CP3" : "UI";
            _name.text = HkText.Get("INV_NAME_" + item.Key, sheet);
            _desc.rectTransform.sizeDelta = new Vector2(
                item.Prompt != null ? PromptText : WideText, _desc.rectTransform.sizeDelta.y);
            _desc.text = HkText.Get("INV_DESC_" + item.Key, sheet);
            _prompts.gameObject.SetActive(item.Prompt != null);
            foreach (Transform icon in _prompts) icon.gameObject.SetActive(icon.name == item.Prompt);
            _gates.SetActive(_selected.name == "Godfinder");
            _cursor.Show(_copy.BoxOf(_selected));
        }

        public void OnGesture(DsGesture gesture, Vector2 layoutPoint, Vector2 world, float unitsPerPixel)
        {
            if (gesture.Type == DsGestureType.Down) _down = ItemAt(world);
            if (gesture.Type != DsGestureType.Tap) return;
            var item = ItemAt(world);
            if (item == null || item != _down) return;
            _selected = item;
            Describe();
        }

        Transform ItemAt(Vector2 world)
        {
            Transform best = null;
            float nearest = float.MaxValue;
            foreach (var item in _items.Keys)
            {
                Bounds box = _copy.BoxOf(item);
                box.Expand(Reach * 2f);
                if (!box.Contains(new Vector3(world.x, world.y, box.center.z))) continue;
                float off = ((Vector2)box.center - world).sqrMagnitude;
                if (off >= nearest) continue;
                nearest = off;
                best = item;
            }
            return best;
        }
    }
}
#endif
