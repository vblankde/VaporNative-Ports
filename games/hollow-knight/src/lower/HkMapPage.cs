#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TmpText = TMProOld.TextMeshPro;

namespace HollowKnightPatches.Lower
{
    sealed class HkMapPage : IHkPage
    {
        enum View { Undecided, Full, Area, Markers }

        static readonly Rect Window = Rect.MinMaxRect(-4.6f, -14.2f, 12.7f, -1.7f);
        static readonly Rect FullWindow = Rect.MinMaxRect(-4.1f, -13.9f, 12.2f, -1.9f);
        const string World = "Map/World Map/", Wide = World + "Wide Map/";
        const float PinchIn = 1.15f;
        const float KeyGap = 2.7f, ResetGap = 6.8f;
        static readonly Color Dim = new Color(0.36f, 0.36f, 0.36f, 1f);

        sealed class Zone
        {
            public string Id, Owned;
            public SpriteRenderer Shape;
            public Color Colour;
            public TmpText Name;
        }

        static readonly Dictionary<string, Vector2> Compass = new Dictionary<string, Vector2>
        {
            { "ABYSS", new Vector2(5.9f, -11.87f) }, { "ABYSS_DEEP", new Vector2(5.88f, -13.29f) },
            { "GREEN_PATH", new Vector2(-0.12f, -6f) }, { "CITY", new Vector2(5.09f, -8.19f) },
            { "CLIFFS", new Vector2(0.07f, -4.07f) }, { "COLOSSEUM", new Vector2(10.24f, -7.18f) },
            { "CROSSROADS", new Vector2(2.51f, -5.65f) }, { "DEEPNEST", new Vector2(-0.6f, -10.69f) },
            { "FOG_CANYON", new Vector2(0.56f, -7.58f) }, { "HIVE", new Vector2(10.09f, -11.3f) },
            { "WATERWAYS", new Vector2(5.93f, -10.6f) }, { "TOWN", new Vector2(2.86f, -4.49f) },
            { "WASTES", new Vector2(2.58f, -9.18f) }, { "MINES", new Vector2(6.5f, -4.54f) },
            { "OUTSKIRTS", new Vector2(11.91f, -9.69f) }, { "RESTING_GROUNDS", new Vector2(9.46f, -5.51f) },
            { "ROYAL_GARDENS", new Vector2(-0.95f, -8.09f) }, { "TRAM_LOWER", new Vector2(3.74f, -11.59f) },
            { "TRAM_UPPER", new Vector2(5.76f, -6.25f) },
        };

        readonly HkMenuCopy _copy;
        readonly PlayerData _player = PlayerData.instance;
        readonly HkMapView _view;
        readonly HkMarkerPicker _picker;
        readonly RawImage _raw;
        readonly GameObject _area;
        readonly Rect _panel;
        readonly List<Zone> _zones = new List<Zone>();
        readonly Transform _wide, _compass, _flames;
        readonly Vector3 _wideScale;
        readonly DsMenuPrompt _markers, _zoomOut, _cancel, _reset, _pins;
        readonly HkMapKey _key;
        readonly DsMapArrows _arrows;
        View _shown;
        string _here;
        float _nextWide;
        float _pinch = 1f;

        public HkMapPage(RectTransform root, HkMenuCopy copy, Func<Vector2, Vector2> toLayout)
        {
            _copy = copy;
            Vector2 origin = copy.Menu.position;
            Vector2 a = toLayout(origin + new Vector2(Window.xMin, Window.yMax));
            Vector2 b = toLayout(origin + new Vector2(Window.xMax, Window.yMin));
            _panel = Rect.MinMaxRect(a.x, a.y, b.x, b.y);

            var area = DsWidgets.Rect(root, "map");
            DsWidgets.Place(area, _panel);
            _area = area.gameObject;
            var render = DsWidgets.Rect(area, "render");
            DsWidgets.Stretch(render);
            _raw = render.gameObject.AddComponent<RawImage>();
            _raw.raycastTarget = false;
            var fade = DsWidgets.Icon(area, "edge-fade", DsTheme.EdgeFade, Color.white);
            fade.type = Image.Type.Sliced;
            fade.useSpriteMesh = false;
            fade.preserveAspect = false;
            DsWidgets.Stretch(fade.rectTransform);
            _area.SetActive(false);
            _view = new HkMapView(area);
            _view.SetViewport(_panel.width, _panel.height);

            _arrows = new DsMapArrows(copy.Find(World + "Pan Arrows"), new Vector2(4.05f, -7.2f),
                Rect.MinMaxRect(-4.3f, -13.95f, 12.4f, -2.05f));
            copy.Off(World + "Cursor", World + "Area Name", "Map/Marker Change Action");
            _wide = copy.Find(World + "Wide Map");
            _wideScale = _wide.localScale;
            _compass = copy.Find(Wide + "Compass Icon");
            _flames = copy.Find(Wide + "Flame Pins");
            Add("Town", "TOWN", "hasMap");
            Add("Crossroads", "CROSSROADS", "mapCrossroads");
            Add("Greenpath", "GREEN_PATH", "mapGreenpath");
            Add("Fog Canyon", "FOG_CANYON", "mapFogCanyon");
            Add("Fungal Wastes", "WASTES", "mapFungalWastes");
            Add("City", "CITY", "mapCity");
            Add("Mines", "MINES", "mapMines");
            Add("Resting Grounds", "RESTING_GROUNDS", "mapRestingGrounds");
            Add("Cliffs", "CLIFFS", "mapCliffs");
            Add("Deepnest", "DEEPNEST", "mapDeepnest");
            Add("Waterways", "WATERWAYS", "mapWaterways");
            Add("Royal Gardens", "ROYAL_GARDENS", "mapRoyalGardens");
            Add("Ancient Basin", "ABYSS", "mapAbyss");
            Add("Outskirts", "OUTSKIRTS", "mapOutskirts");
            Add("Hive", "HIVE", "visitedHive");

            _picker = new HkMarkerPicker(copy);
            _key = new HkMapKey(copy);
            var reset = UnityEngine.Object.Instantiate(copy.Find(World + "Confirm Action"), copy.Find("Map/World Map"));
            var pins = UnityEngine.Object.Instantiate(reset, reset.parent);
            _markers = Prompt(copy.Find(World + "Map Marker Action"), "CTRL_MARKERS", HkMenuCopy.LeftPrompt, false);
            _zoomOut = Prompt(copy.Find(World + "Confirm Action"), "CTRL_ZOOM_OUT", HkMenuCopy.RightPrompt, true);
            _cancel = Prompt(copy.Find(World + "Map Markers/Marker Cancel Action"), "CTRL_CANCEL", HkMenuCopy.RightPrompt, true);
            _reset = Prompt(reset, null, HkMenuCopy.RightPrompt + new Vector2(-ResetGap, 0f), true);
            _pins = Prompt(pins, "CTRL_HIDE_KEY", HkMenuCopy.RightPrompt + new Vector2(-KeyGap, 0f), true);
            Buttons();
        }

        void Add(string name, string id, string owned)
        {
            var at = _copy.Find(Wide + name);
            var words = at.Find("Area Name").GetComponent<TmpText>();
            var native = _copy.Native.Find(Wide + name + "/Area Name").GetComponent<SetTextMeshProGameText>();
            words.text = HkText.Get(native.convName, native.sheetName);
            words.gameObject.SetActive(true);
            var shape = at.GetComponent<SpriteRenderer>();
            _zones.Add(new Zone { Id = id, Owned = owned, Shape = shape, Colour = shape.color, Name = words });
        }

        DsMenuPrompt Prompt(Transform at, string key, Vector2 place, bool right)
        {
            at.Find("ActionButtonIcon").gameObject.SetActive(false);
            at.Find("Backboard").gameObject.SetActive(false);
            var words = at.Find("Text").GetComponent<TmpText>();
            words.text = key != null ? HkText.Get(key) : "Reset";
            return _copy.Prompt(at, words, place, right);
        }

        public void Destroy()
        {
            _view.Dispose();
            UnityEngine.Object.Destroy(_area);
        }

        public void Open()
        {
            _shown = View.Undecided;
            _view.Focus = null;
            _view.ResetView();
            _wide.gameObject.SetActive(false);
            _view.Show();
            _raw.texture = _view.Texture;
        }

        public void Close()
        {
            _picker.Close();
            _key.Show(false);
            _view.Hide();
            _area.SetActive(false);
            _shown = View.Undecided;
        }

        public void Suspend()
        {
            _view.Suspend();
            _area.SetActive(false);
        }

        public void Cancel() { _view.StopMotion(); }

        public void Tick(float dt)
        {
            string here = HkMapView.CurrentZone();
            if (_shown == View.Undecided)
            {
                _here = here;
                Show(HkMapView.HasMapForCurrentZone() ? View.Area : View.Full);
            }
            if (_shown == View.Full)
            {
                _view.Suspend();
                if (Time.unscaledTime >= _nextWide || here != _here) { _here = here; PlaceWide(); }
            }
            else
            {
                if (here != _here)
                {
                    _here = here;
                    if (_view.Focus == null && !HkMapView.HasMapForCurrentZone()) { Show(View.Full); return; }
                }
                _area.SetActive(true);
                _raw.enabled = _view.Tick(dt);
                _raw.texture = _view.Texture;
            }
            Buttons();
        }

        void Show(View view)
        {
            _shown = view;
            bool full = view == View.Full;
            _area.SetActive(!full);
            _wide.gameObject.SetActive(full);
            if (full) PlaceWide();
            if (view == View.Markers) _picker.Open((Vector2)_copy.Menu.position + Window.center);
            else _picker.Close();
            Buttons();
        }

        void Buttons()
        {
            _markers.Show(_shown == View.Area && HkMapView.AnyMarkerUnlocked());
            _zoomOut.Show(_shown == View.Area);
            _reset.Show(_shown == View.Area && (_view.ViewMoved || _view.Focus != null) && !_view.Resetting);
            _cancel.Show(_shown == View.Markers);
            bool key = _shown == View.Area && _key.Any;
            _pins.Show(key);
            if (key) _pins.Label(_key.NextLabel);
            _key.Show(key);
            _view.ShowPins(_key.PinsShown);
            _arrows.Show(_shown == View.Area, _view.Edges);
        }

        bool Owned(Zone zone)
        {
            return _player.GetBool(zone.Owned) && (zone.Id != "HIVE" || _player.mapOutskirts);
        }

        static bool Same(string zone, string other)
        {
            return zone == other || zone != "HIVE" && other != "HIVE" &&
                   HkMapView.ResolveMapArea(zone) == HkMapView.ResolveMapArea(other);
        }

        static string CompassZone(string zone)
        {
            switch (zone)
            {
                case "ACID_LAKE": case "NOEYES_TEMPLE": return "GREEN_PATH";
                case "SHAMAN_TEMPLE": case "FINAL_BOSS": return "CROSSROADS";
                case "DISTANT_VILLAGE": case "RUINED_TRAMWAY": return "DEEPNEST";
                case "ISMAS_GROVE": return "WATERWAYS";
                case "KINGS_PASS": return "TOWN";
                case "KINGS_STATION": case "LOVE_TOWER": case "LURIENS_TOWER":
                case "ROYAL_QUARTER": case "SOUL_SOCIETY": return "CITY";
                case "MANTIS_VILLAGE": case "QUEENS_STATION": return "WASTES";
                case "MONOMON_ARCHIVE": return "FOG_CANYON";
                case "PALACE_GROUNDS": return "ABYSS";
                case "WYRMSKIN": return "OUTSKIRTS";
                default: return zone;
            }
        }

        void PlaceWide()
        {
            _nextWide = Time.unscaledTime + 1f;
            foreach (var zone in _zones)
            {
                zone.Shape.gameObject.SetActive(Owned(zone));
                zone.Name.color = Same(zone.Id, _here) ? Color.white : Dim;
                zone.Shape.color = zone.Colour * zone.Name.color;
            }
            Vector2 compass;
            bool tracked = Compass.TryGetValue(CompassZone(_here), out compass) && _player.equippedCharm_2;
            _compass.gameObject.SetActive(tracked);
            if (tracked) _compass.localPosition = new Vector3(compass.x, compass.y, _compass.localPosition.z);
            _copy.Find(Wide + "Pin_Teacher").gameObject.SetActive(_player.hasPinGuardian && !_player.monomonDefeated);
            _copy.Find(Wide + "Pin_Watcher").gameObject.SetActive(_player.hasPinGuardian && !_player.lurienDefeated);
            _copy.Find(Wide + "Pin_Beast").gameObject.SetActive(_player.hasPinGuardian && !_player.hegemolDefeated);
            _copy.Find(Wide + "Pin_BlackEgg").gameObject.SetActive(_player.hasPinBlackEgg);
            _flames.gameObject.SetActive(false);
            foreach (Transform pin in _flames) pin.gameObject.SetActive(true);
            _flames.gameObject.SetActive(_player.equippedCharm_40);
            FitWide();
        }

        void FitWide()
        {
            _wide.localScale = _wideScale;
            var shapes = _zones.Where(zone => zone.Shape.gameObject.activeSelf).Select(zone => zone.Shape).ToArray();
            if (shapes.Length == 0) return;
            Bounds bounds = shapes[0].bounds;
            foreach (var shape in shapes) bounds.Encapsulate(shape.bounds);
            float fit = Mathf.Min(1f, FullWindow.width / bounds.size.x, FullWindow.height / bounds.size.y);
            Vector2 centre = (Vector2)_copy.Menu.position + FullWindow.center;
            Vector2 off = ((Vector2)bounds.center - (Vector2)_wide.position) * fit;
            _wide.localScale = new Vector3(_wideScale.x * fit, _wideScale.y * fit, _wideScale.z);
            _wide.position = new Vector3(centre.x - off.x, centre.y - off.y, _wide.position.z);
        }

        public void OnGesture(DsGesture g, Vector2 layoutPoint, Vector2 world, float unitsPerPixel)
        {
            if (_shown == View.Undecided) return;
            if (g.Type == DsGestureType.Tap && Button(world)) return;
            if (_shown == View.Full) { FullGesture(g, world); return; }

            if (g.Type == DsGestureType.Down) _view.StopMotion();
            if (_shown == View.Markers && g.Type == DsGestureType.Tap)
            {
                if (!_picker.Tap(world) && _panel.Contains(layoutPoint)) Mark(layoutPoint, world);
                return;
            }
            if (!_panel.Contains(layoutPoint)) return;
            if (g.Type == DsGestureType.Drag) _view.Pan(g.Delta);
            else if (g.Type == DsGestureType.Fling) _view.Fling(g.Delta);
            else if (g.Type == DsGestureType.Pinch) _view.Zoom(g.Scale, ToViewport(layoutPoint));
        }

        bool Button(Vector2 world)
        {
            if (_markers.Hit(world)) Show(View.Markers);
            else if (_cancel.Hit(world)) Show(View.Area);
            else if (_zoomOut.Hit(world)) Show(View.Full);
            else if (_reset.Hit(world)) Reset();
            else if (_pins.Hit(world)) _key.Next();
            else return false;
            return true;
        }

        void Reset()
        {
            bool away = _view.Focus != null;
            _view.Focus = null;
            if (!away) { _view.ResetAnimated(); return; }
            _view.ResetView();
            Show(HkMapView.HasMapForCurrentZone() ? View.Area : View.Full);
        }

        void FullGesture(DsGesture g, Vector2 world)
        {
            if (g.Type == DsGestureType.Down) { _pinch = 1f; return; }
            if (g.Type == DsGestureType.Pinch)
            {
                _pinch *= g.Scale;
                if (_pinch < PinchIn) return;
            }
            else if (g.Type != DsGestureType.Tap) return;

            var zone = ZoneAt(world);
            if (zone == null) return;
            _pinch = 1f;
            _view.Focus = Same(zone.Id, _here) ? null : zone.Id;
            _view.ResetView();
            Show(View.Area);
        }

        Zone ZoneAt(Vector2 world)
        {
            Zone best = null;
            float smallest = float.MaxValue;
            foreach (var zone in _zones)
            {
                if (!zone.Shape.gameObject.activeInHierarchy) continue;
                Bounds bounds = zone.Shape.bounds;
                float size = bounds.size.x * bounds.size.y;
                if (size >= smallest || !bounds.Contains(new Vector3(world.x, world.y, bounds.center.z))) continue;
                smallest = size;
                best = zone;
            }
            return best;
        }

        void Mark(Vector2 layoutPoint, Vector2 world)
        {
            _picker.MovePin(world);
            Vector3 at;
            if (!_view.ViewportToWorld(ToViewport(layoutPoint), out at)) return;
            switch (_view.PlaceOrRemoveMarker(at, _picker.Selected))
            {
                case HkMapView.MarkerChange.Placed: _picker.Placed(true); break;
                case HkMapView.MarkerChange.Removed: _picker.Placed(false); break;
                default: _picker.Failed(); break;
            }
        }

        Vector2 ToViewport(Vector2 layoutPoint)
        {
            return new Vector2((layoutPoint.x - _panel.x) / _panel.width, 1f - (layoutPoint.y - _panel.y) / _panel.height);
        }
    }
}
#endif
