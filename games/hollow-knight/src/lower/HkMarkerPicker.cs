#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;
using TmpText = TMProOld.TextMeshPro;

namespace HollowKnightPatches.Lower
{
    sealed class HkMarkerPicker
    {
        const float Resting = 0.6f, Chosen = 0.7f;
        const float CursorZ = -3f;
        const float ReachX = 0.75f, ReachUp = 0.9f, ReachDown = 1.9f;
        static readonly Color Spare = Color.white;
        static readonly Color Used = new Color(0.5f, 0.5f, 0.5f, 1f);

        readonly HkMenuCopy _copy;
        readonly Transform _root, _cursor, _pin;
        readonly SpriteRenderer[] _markers = new SpriteRenderer[HkMapView.MarkerTypes];
        readonly TmpText[] _amounts = new TmpText[HkMapView.MarkerTypes];
        readonly MapMarkerMenu _rules;

        public int Selected { get; private set; }

        public HkMarkerPicker(HkMenuCopy copy)
        {
            const string at = "Map/World Map/Map Markers";
            _copy = copy;
            _rules = copy.NativeMarkers;
            _root = copy.Find(at);
            _cursor = copy.Find(at + "/Cursor");
            _pin = copy.Find(at + "/Placement Cursor");
            string[] types = { "b", "r", "y", "w" };
            for (int i = 0; i < types.Length; i++)
            {
                _markers[i] = copy.Find(at + "/Marker_" + types[i]).GetComponent<SpriteRenderer>();
                _amounts[i] = copy.Text(at + "/Marker_" + types[i] + "/Amount " + types[i].ToUpperInvariant());
            }
            copy.Off(at + "/Pane L", at + "/Pane R");
            Close();
        }

        public void Open(Vector2 pin)
        {
            _root.gameObject.SetActive(true);
            _cursor.gameObject.SetActive(true);
            _pin.gameObject.SetActive(true);
            MovePin(pin);
            float x = _rules.xPos_start;
            int first = -1, spare = -1;
            for (int i = 0; i < _markers.Length; i++)
            {
                bool on = HkMapView.MarkerUnlocked(i);
                _markers[i].gameObject.SetActive(on);
                if (!on) continue;
                _markers[i].transform.localPosition = new Vector3(x, _rules.markerY, _rules.markerZ);
                x += _rules.xPos_interval;
                if (first < 0) first = i;
                if (spare < 0 && HkMapView.MarkerSpare(i) > 0) spare = i;
            }
            Refresh();
            Choose(spare >= 0 ? spare : first);
        }

        public void Close() { _root.gameObject.SetActive(false); }

        public void MovePin(Vector2 world)
        {
            _pin.position = new Vector3(world.x, world.y, _pin.position.z);
        }

        void Choose(int type)
        {
            Selected = type;
            for (int i = 0; i < _markers.Length; i++)
            {
                float scale = i == type ? Chosen : Resting;
                _markers[i].transform.localScale = new Vector3(scale, scale, scale);
            }
            _cursor.localPosition = new Vector3(_markers[type].transform.localPosition.x, _rules.markerY, CursorZ);
        }

        public bool Tap(Vector2 world)
        {
            for (int i = 0; i < _markers.Length; i++)
            {
                if (!_markers[i].gameObject.activeSelf) continue;
                Vector2 off = world - (Vector2)_markers[i].transform.position;
                if (Mathf.Abs(off.x) > ReachX || off.y > ReachUp || off.y < -ReachDown) continue;
                if (i != Selected)
                {
                    Choose(i);
                    _copy.Play(_rules.cursorClip);
                }
                return true;
            }
            return false;
        }

        public void Placed(bool added)
        {
            _copy.Play(added ? _rules.placeClip : _rules.removeClip);
            Refresh();
        }

        public void Failed() { _copy.Play(_rules.failureClip); }

        void Refresh()
        {
            for (int i = 0; i < _markers.Length; i++)
            {
                int left = HkMapView.MarkerSpare(i);
                _amounts[i].text = left.ToString();
                _amounts[i].color = _markers[i].color = left > 0 ? Spare : Used;
            }
        }
    }
}
#endif
