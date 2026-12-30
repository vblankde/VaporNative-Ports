#if UNITY_ANDROID && !UNITY_EDITOR
using TeamCherry.Localization;
using UnityEngine;
using PinState = MapPin.PinVisibilityStates;

public sealed class DsPinView
{
    readonly LocalisedString _showKey, _hideKey, _hidePins;
    readonly AudioEvent _toggle;

    public DsPinView(InventoryMapManager map)
    {
        _showKey = DsPrivate.Get<LocalisedString>(map, "keyShowText");
        _hideKey = DsPrivate.Get<LocalisedString>(map, "keyHideText");
        _hidePins = DsPrivate.Get<LocalisedString>(map, "pinHideText");
        _toggle = DsPrivate.Get<AudioEvent>(map, "keyToggleAudio");
    }

    public bool Any => PlayerData.instance.HasAnyPin;
    public bool KeyShown => MapPin.CurrentState == PinState.PinsAndKey;

    public string NextLabel
    {
        get
        {
            switch (MapPin.GetNextState(MapPin.CurrentState))
            {
                case PinState.PinsAndKey: return _showKey;
                case PinState.Pins: return _hideKey;
                default: return _hidePins;
            }
        }
    }

    public void Next(Vector2 at)
    {
        MapPin.CycleState();
        _toggle.SpawnAndPlayOneShot(GlobalSettings.Audio.DefaultUIAudioSourcePrefab, at);
    }
}
#endif
