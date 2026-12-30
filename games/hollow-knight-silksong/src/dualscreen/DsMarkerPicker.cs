#if UNITY_ANDROID && !UNITY_EDITOR
using TeamCherry.NestedFadeGroup;
using TeamCherry.SharedUtils;
using UnityEngine;
using TmpText = TMProOld.TextMeshPro;

public sealed class DsMarkerPicker
{
    static readonly Color Spare = Color.white;
    static readonly Color Used = new Color(0.5f, 0.5f, 0.5f, 1f);

    readonly Transform _root;
    readonly NestedFadeGroupBase _fade;
    readonly AudioSource _audio;
    readonly AudioClip _place, _remove, _move;
    readonly RandomAudioClipTable _fail;
    readonly GameObject _cursor, _pin;
    readonly Animator[] _markers;
    readonly TmpText[] _amounts;
    readonly string[] _unlocks;
    readonly float _y;

    public int Selected { get; private set; } = -1;

    public DsMarkerPicker(MapMarkerMenu menu)
    {
        _root = menu.transform;
        _fade = menu.fadeGroup;
        _audio = menu.audioSource;
        _place = menu.placeClip;
        _remove = menu.removeClip;
        _move = menu.cursorClip;
        _fail = menu.failureSound;
        _cursor = menu.cursor;
        _pin = menu.placementCursor;
        _markers = menu.markers;
        _amounts = menu.amounts;
        _unlocks = menu.markerPdBools;
        _y = menu.markerY;
    }

    public bool Any
    {
        get
        {
            for (int i = 0; i < _unlocks.Length; i++) if (Unlocked(i)) return true;
            return false;
        }
    }

    public int Types => _markers.Length;

    bool Unlocked(int type) => PlayerData.instance.GetVariable<bool>(_unlocks[type]);

    public void Open(Vector2 pin)
    {
        _root.gameObject.SetActive(true);
        _fade.AlphaSelf = 1f;
        int first = -1, spare = -1;
        for (int i = 0; i < _markers.Length; i++)
        {
            bool on = Unlocked(i);
            _markers[i].gameObject.SetActive(on);
            if (!on) continue;
            int left;
            DsMarkers.Placed(i, out left);
            if (first < 0) first = i;
            if (spare < 0 && left > 0) spare = i;
        }
        Arrange();
        Refresh();
        _cursor.SetActive(true);
        _pin.SetActive(true);
        MovePin(pin);
        Choose(spare >= 0 ? spare : first, false);
    }

    void Arrange()
    {
        var layout = _markers[0].transform.parent.GetComponent<UnityEngine.UI.LayoutGroup>();
        layout.ForceUpdateLayoutNoCanvas();
    }

    public void Close() { _root.gameObject.SetActive(false); }

    public void MovePin(Vector2 world)
    {
        _pin.transform.position = new Vector3(world.x, world.y, _pin.transform.position.z);
    }

    void Choose(int type, bool sound)
    {
        Selected = type;
        for (int i = 0; i < _markers.Length; i++)
            _markers[i].transform.localScale = i == type ? new Vector3(1.1f, 1.1f, 1f) : Vector3.one;
        _cursor.transform.localPosition =
            new Vector3(_root.InverseTransformPoint(_markers[type].transform.position).x, _y, -3f);
        if (sound) _audio.PlayOneShot(_move);
    }

    public bool Tap(Vector2 world)
    {
        if (Mathf.Abs(world.y - _markers[0].transform.parent.position.y) > 1.3f) return false;
        int best = -1;
        float nearest = 0.8f;
        for (int i = 0; i < _markers.Length; i++)
        {
            if (!_markers[i].gameObject.activeSelf) continue;
            float off = Mathf.Abs(_markers[i].transform.position.x - world.x);
            if (off < nearest) { nearest = off; best = i; }
        }
        if (best >= 0 && best != Selected) Choose(best, true);
        return best >= 0;
    }

    public void Placed(bool added)
    {
        _audio.PlayOneShot(added ? _place : _remove);
        Refresh();
    }

    public void Failed()
    {
        _fail.SpawnAndPlayOneShot(GlobalSettings.Audio.DefaultUIAudioSourcePrefab, _root.position);
        _markers[Selected].SetTrigger("Failed");
    }

    void Refresh()
    {
        for (int i = 0; i < _markers.Length; i++)
        {
            int left;
            DsMarkers.Placed(i, out left);
            _amounts[i].text = left.ToString();
            _amounts[i].color = left > 0 ? Spare : Used;
            var icon = _markers[i].GetComponentInChildren<SpriteRenderer>(true);
            icon.color = left > 0 ? Spare : Used;
        }
    }
}
#endif
