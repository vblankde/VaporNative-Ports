#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using TmpText = TMProOld.TextMeshPro;
using TmpAlign = TMProOld.TextAlignmentOptions;

namespace HollowKnightPatches.Lower
{
    sealed class HkMenuCopy : IDsMenuCopy
    {
        public const int Inventory = 0, Charms = 1, Journal = 2, Map = 3;
        public static readonly string[] Ids = { "inventory", "charms", "journal", "map" };
        static readonly string[] Panes = { "Inv", "Charms", "Journal", "Map" };
        static readonly string[] Names = { "PANE_INVENTORY", "PANE_CHARMS", "PANE_JOURNAL", "PANE_MAP" };

        static readonly Color Unselected = new Color(0.55f, 0.55f, 0.55f, 1f);
        static readonly Vector3 Inside = new Vector3(-4.05f, 7.55f, 2.30f);
        const int SettleFrames = 3;
        const float PromptY = -15.55f;
        const float NameRow = -1.1f;
        const float NameTop = 0.6f, NameGap = 1.7f, BelowHealth = 0.25f;
        const float ArrowY = -7.2f, ArrowReach = 1.9f;

        static readonly HashSet<Type> Kept = new HashSet<Type>
        {
            typeof(TmpText), typeof(TMProOld.TextContainer), typeof(ChangeFontByLanguage), typeof(MeshSortingOrder),
            typeof(UnboldIfCJK), typeof(tk2dSprite), typeof(tk2dSpriteAnimator), typeof(InvAnimateUpAndDown),
            typeof(InvNailSprite), typeof(InvVesselFragments), typeof(InvItemDisplay), typeof(InvRelicBackboard),
            typeof(InvNailArtBackboard), typeof(SetPosIfPlayerdataBool), typeof(DisplayItemAmount),
            typeof(GodfinderInvIcon), typeof(GodfinderGateIconManager), typeof(GodfinderGateIcon),
            typeof(ActionButtonIcon), typeof(SimpleFadeOut), typeof(FlamePin), typeof(BrummFlamePin),
            typeof(InvCharmBackboard),
        };

        readonly float _nameTop, _namesCentre, _namesWidth;
        readonly GameObject _holder;
        readonly PlayMakerFSM _native;
        readonly PlayerData _player;
        readonly Transform _menu;
        readonly Dictionary<Material, Material> _materials = new Dictionary<Material, Material>();
        readonly Dictionary<Transform, Rect> _boxes = new Dictionary<Transform, Rect>();
        readonly List<Condition> _conditions = new List<Condition>();
        readonly TmpText _title;
        readonly TmpText[] _names = new TmpText[Panes.Length];
        readonly GameObject _arrowLeft, _arrowRight;
        readonly List<DsMenuPrompt> _prompts = new List<DsMenuPrompt>();
        readonly AudioSource _audio;
        int _frames;
        int _pages;

        public static readonly Vector2 LeftPrompt = new Vector2(-5.3f, PromptY);
        public static readonly Vector2 RightPrompt = new Vector2(13.4f, PromptY);

        struct Condition
        {
            public GameObject At;
            public string Name;
            public bool Wanted;
        }

        public Transform Menu => _menu;
        public Transform Native => _native.transform;
        public MapMarkerMenu NativeMarkers { get; }
        public JournalList NativeJournal { get; }
        public AudioClip Move { get; }
        public int Index { get; private set; } = -1;
        public bool Ready => _frames >= SettleFrames;
        public bool Stale => _holder == null || _native == null || !ReferenceEquals(_player, PlayerData.instance);
        public bool NativeOpen => _native.ActiveStateName != "Closed";

        public static HkMenuCopy TryCreate(bool healthInCorner)
        {
            var game = GameManager.UnsafeInstance;
            if (game == null || game.inventoryFSM == null || HeroController.UnsafeInstance == null) return null;
            return game.inventoryFSM.ActiveStateName == "Closed" ? new HkMenuCopy(game.inventoryFSM, healthInCorner) : null;
        }

        HkMenuCopy(PlayMakerFSM native, bool healthInCorner)
        {
            float below = healthInCorner ? BelowHealth : 0f;
            _nameTop = NameTop + below;
            _namesCentre = healthInCorner ? 7.32f : 4.05f;
            _namesWidth = healthInCorner ? 12.34f : 18f;
            _native = native;
            _player = PlayerData.instance;
            NativeMarkers = native.GetComponentInChildren<MapMarkerMenu>(true);
            NativeJournal = native.GetComponentInChildren<JournalList>(true);
            Move = HkMenuRules.Find<AudioClip>(native.transform, "Journal/Enemy List", "Item List Control", "Move Down");
            _holder = new GameObject("HkMenuCopy");
            _holder.SetActive(false);
            UnityEngine.Object.DontDestroyOnLoad(_holder);
            _holder.transform.position = DsGameMenu.Place;
            _audio = _holder.AddComponent<AudioSource>();
            _audio.outputAudioMixerGroup = NativeMarkers.audioSource.outputAudioMixerGroup;
            _audio.spatialBlend = 0f;
            _audio.ignoreListenerPause = true;
            try
            {
                _menu = UnityEngine.Object.Instantiate(native.gameObject, _holder.transform).transform;
                _menu.localPosition = Inside + Vector3.down * below;
                _menu.gameObject.SetActive(true);
                Detach();
                _title = Text("Border/Pane Name");
                _names[0] = Text("Border/Pane Name L");
                for (int i = 1; i < _names.Length; i++)
                    _names[i] = UnityEngine.Object.Instantiate(_names[0], _names[0].transform.parent);
                _arrowLeft = Find("Border/Arrow Left").gameObject;
                _arrowRight = Find("Border/Arrow Right").gameObject;
                Frame();
                foreach (string pane in Panes)
                {
                    Find(pane).localPosition = Vector3.zero;
                    Find(pane).gameObject.SetActive(false);
                }
                _holder.SetActive(true);
                foreach (var part in Find("Border").GetComponentsInChildren<InvAnimateUpAndDown>()) part.AnimateUp();
            }
            catch
            {
                Destroy();
                throw;
            }
        }

        public Transform Find(string path)
        {
            var found = _menu.Find(path);
            if (found == null) throw new MissingReferenceException("Menu has no '" + path + "'");
            return found;
        }

        public TmpText Text(string path) { return Find(path).GetComponent<TmpText>(); }

        public Transform At(string path, float x, float y)
        {
            var at = Find(path);
            at.localPosition = new Vector3(x, y, at.localPosition.z);
            return at;
        }

        public void Off(params string[] paths)
        {
            foreach (string path in paths) Find(path).gameObject.SetActive(false);
        }

        public DsMenuPrompt Prompt(Transform root, TmpText text, Vector2 at, bool right)
        {
            var prompt = new DsMenuPrompt(root, text, (Vector2)_menu.position + at, right);
            _prompts.Add(prompt);
            return prompt;
        }

        public void Play(AudioClip clip) { _audio.PlayOneShot(clip); }

        public Bounds BoxOf(Transform item)
        {
            Rect box;
            if (!_boxes.TryGetValue(item, out box)) return item.GetComponentInChildren<Renderer>(true).bounds;
            Vector3 scale = item.lossyScale;
            return new Bounds(item.TransformPoint(box.center),
                new Vector3(Mathf.Abs(box.width * scale.x), Mathf.Abs(box.height * scale.y), 1f));
        }

        void Detach()
        {
            Trim();
            foreach (var part in _menu.GetComponentsInChildren<Transform>(true)) part.gameObject.tag = "Untagged";
            foreach (var box in _menu.GetComponentsInChildren<BoxCollider2D>(true))
                _boxes[box.transform] = new Rect(box.offset - box.size * 0.5f, box.size);
            foreach (var group in _menu.GetComponentsInChildren<FadeGroup>(true)) Reveal(group);
            foreach (var part in _menu.GetComponentsInChildren<DeactivateIfPlayerdataFalse>(true))
                Keep(part.gameObject, part.boolName, true);
            foreach (var part in _menu.GetComponentsInChildren<DeactivateIfPlayerdataTrue>(true))
                Keep(part.gameObject, part.boolName, false);
            foreach (var part in _menu.GetComponentsInChildren<MonoBehaviour>(true))
                if (part != null && !Kept.Contains(part.GetType())) UnityEngine.Object.DestroyImmediate(part);
            foreach (var part in _menu.GetComponentsInChildren<Collider2D>(true)) UnityEngine.Object.DestroyImmediate(part);
            foreach (var part in _menu.GetComponentsInChildren<SpriteRenderer>(true)) Own(part);
        }

        void Trim()
        {
            Empty(Find("Journal/Enemy List"));
            Empty(Find("Charms/Equipped Charms/Charms"));
            UnityEngine.Object.DestroyImmediate(Find("Border/Inventory ScreenPlane").gameObject);
            UnityEngine.Object.DestroyImmediate(Find("Map/World Map/Map Markers/Placement Box").gameObject);
        }

        static void Empty(Transform at)
        {
            for (int i = at.childCount - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(at.GetChild(i).gameObject);
        }

        void Keep(GameObject at, string name, bool wanted)
        {
            _conditions.Add(new Condition { At = at, Name = name, Wanted = wanted });
        }

        static void Reveal(FadeGroup group)
        {
            foreach (var part in group.spriteRenderers)
            {
                if (part == null) continue;
                part.enabled = true;
                part.color = Shown(part.color, group.fullAlpha);
            }
            foreach (var part in group.texts)
            {
                if (part == null) continue;
                part.GetComponent<Renderer>().enabled = true;
                HkText.Paint(part, group.fullAlpha);
            }
        }

        static Color Shown(Color color, float alpha) { return new Color(color.r, color.g, color.b, alpha); }

        void Own(SpriteRenderer part)
        {
            part.enabled = true;
            var shared = part.sharedMaterial;
            if (shared == null || !shared.name.EndsWith("(Instance)")) return;
            Material mine;
            if (!_materials.TryGetValue(shared, out mine))
            {
                mine = new Material(shared);
                if (mine.HasProperty("_Color")) mine.color = Color.white;
                _materials[shared] = mine;
            }
            part.sharedMaterial = mine;
        }

        void Frame()
        {
            Off("Border/backboard", "Border/Menu_Border_Black", "Border/border left", "Border/border right",
                "Border/border top", "Border/border bottom", "Border/Pane Arrow L", "Border/Pane Arrow R",
                "Border/Pane Name R");
            At("Border/Inv_Border_Corner TL", -3.15f, -2.26f);
            At("Border/Inv_Border_Corner TR", 11.25f, -2.26f);
            At("Border/Inv_Border_Corner (1)", -3.15f, -13.42f);
            At("Border/Inv_Border_Corner (2)", 11.25f, -13.42f);
            At("Border/Inv_Border_Top", 4.05f, -0.75f).localScale = new Vector3(0.7f, 0.7f, 0.7f);
            At("Border/Inv_Border_Bottom", 4.05f, -14.91f);
            At("Border/Arrow Left", -5.35f, ArrowY);
            At("Border/Arrow Right", 13.45f, ArrowY);
        }

        bool Has(int page)
        {
            switch (page)
            {
                case Charms: return _player.hasCharm;
                case Journal: return _player.hasJournal;
                case Map: return _player.hasMap;
                default: return true;
            }
        }

        int Next(int from, int step)
        {
            do from = (from + step + Panes.Length) % Panes.Length;
            while (!Has(from));
            return from;
        }

        int Owned()
        {
            int owned = 0;
            for (int i = 0; i < Panes.Length; i++) if (Has(i)) owned |= 1 << i;
            return owned;
        }

        public void Open(int index)
        {
            if (!Has(index)) index = Inventory;
            if (Index >= 0) Pane.SetActive(false);
            Index = index;
            Pane.SetActive(true);
            Label();
        }

        GameObject Pane => Find(Panes[Index]).gameObject;

        void Label()
        {
            _pages = Owned();
            float across = -NameGap;
            for (int i = 0; i < _names.Length; i++)
            {
                _names[i].gameObject.SetActive(Has(i));
                if (!Has(i)) continue;
                _names[i].text = HkText.Get(Names[i]);
                across += _names[i].preferredWidth + NameGap;
            }
            float scale = Mathf.Min(1f, _namesWidth / across);
            float at = _namesCentre - across * scale * 0.5f;
            for (int i = 0; i < _names.Length; i++)
            {
                if (!Has(i)) continue;
                float width = _names[i].preferredWidth * scale;
                Place(_names[i], at + width * 0.5f, scale);
                _names[i].color = Unselected;
                if (i == Index) Place(_title, at + width * 0.5f, scale);
                at += width + NameGap * scale;
            }
            _title.text = _names[Index].text;
            _names[Index].gameObject.SetActive(false);
            bool others = Next(Index, 1) != Index;
            _arrowLeft.SetActive(others);
            _arrowRight.SetActive(others);
        }

        void Place(TmpText name, float x, float scale)
        {
            HkText.Box(name, x, _nameTop, 8f, 1.2f, TmpAlign.Top, false);
            name.transform.localScale = new Vector3(scale, scale, 1f);
        }

        public void Refresh()
        {
            foreach (var condition in _conditions)
                condition.At.SetActive(_player.GetBool(condition.Name) == condition.Wanted);
            Pane.SetActive(false);
            Pane.SetActive(true);
        }

        public int TabAt(Vector2 world)
        {
            Vector2 at = world - (Vector2)_menu.position;
            if (at.y > NameRow)
            {
                int nearest = -1;
                for (int i = 0; i < _names.Length; i++)
                    if (Has(i) && (nearest < 0 || Away(i, at.x) < Away(nearest, at.x))) nearest = i;
                return nearest;
            }
            if (Mathf.Abs(at.y - ArrowY) > ArrowReach) return -1;
            if (at.x < -4.5f) return Next(Index, -1);
            return at.x > 12.6f ? Next(Index, 1) : -1;
        }

        float Away(int page, float x) { return Mathf.Abs(_names[page].transform.localPosition.x - x); }

        public void Tick()
        {
            if (!Ready)
            {
                _frames++;
                if (Ready && Index >= 0) Label();
                return;
            }
            if (Index >= 0 && _pages != Owned()) Label();
            foreach (var prompt in _prompts) prompt.Fit();
        }

        public void Release() { }

        public void Destroy()
        {
            foreach (var material in _materials.Values) UnityEngine.Object.Destroy(material);
            _materials.Clear();
            if (_holder != null) UnityEngine.Object.Destroy(_holder);
        }
    }
}
#endif
