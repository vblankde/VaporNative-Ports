#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using GUIFramework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

public sealed class TextBoxKeyboard : MonoBehaviour
{
    GuiInputField _box;
    GuiInputField _before;
    bool _open;

    public static void Watch()
    {
        var holder = new GameObject("TextBoxKeyboard");
        DontDestroyOnLoad(holder);
        holder.AddComponent<TextBoxKeyboard>();
    }

    void Update()
    {
        if (!_open) Look();
        else if (_box == null || !_box.isActiveAndEnabled)
        {
            VaporKeyboard.Close();
            Finish(null);
        }
    }

    void LateUpdate()
    {
        if (_open || DsPrivate.Static<int>(typeof(UIGamePad), "m_lastInteractFrame") != Time.frameCount) return;
        foreach (var button in FindObjectsByType<UIGamePad>(FindObjectsSortMode.None))
            if (button.TryGetComponent<GuiInputField>(out var box) && !box.isFocused && button.ButtonPressed())
                box.ActivateInputField();
    }

    void Look()
    {
        ShowMapName();
        var focused = Focused();
        if (TypingRules.Opens(focused, _before)) Open(focused);
        _before = focused;
    }

    static void ShowMapName()
    {
        var map = Minimap.instance;
        if (map == null || DsPrivate.Get<Minimap.PinData>(map, "m_namePin") == null) return;
        var box = map.m_nameInput;
        if (box.gameObject.activeSelf) return;
        box.gameObject.SetActive(true);
        box.ActivateInputField();
    }

    static GuiInputField Focused()
    {
        var events = EventSystem.current;
        if (events == null || events.currentSelectedGameObject == null) return null;
        var box = events.currentSelectedGameObject.GetComponent<GuiInputField>();
        return box != null && box.isFocused && !box.readOnly ? box : null;
    }

    void Open(GuiInputField box)
    {
        _box = box;
        _open = true;
        DsPrivate.Call(box, "UpdateVirtualKeyboardState", true);
        VaporKeyboard.Open(box.text, box.characterLimit, box.contentType == TMP_InputField.ContentType.Password, Finish);
    }

    void Finish(string text)
    {
        var box = _box;
        _box = null;
        _open = false;
        if (box == null) ZInput.VirtualKeyboardOpen = false;
        else
        {
            box.DeactivateInputField();
            if (text == null) box.VirtualKeyboardStateChange?.Invoke(VirtualKeyboardState.Cancel);
            else DsPrivate.Call(box, "OnVirtualKeyboardTextSubmitted", text);
            DsPrivate.Call(box, "OnVirtualKeyboardClosed", true);
        }
        DsPrivate.Static<Action>(typeof(ZInput), "OnInputLayoutChanged")?.Invoke();
    }
}
#endif
