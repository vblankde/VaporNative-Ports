#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;
using UnityEngine.InputSystem;

// TODO remove before the merge
public static class InputLog
{
    public static void Watch() => ZInput.OnInputLayoutChanged += () =>
    {
        var mouse = Mouse.current;
        var keys = Keyboard.current;
        Debug.Log($"input: controller {ZInput.IsGamepadActive()}, mouse {(mouse == null ? "none" : mouse.delta.ReadValue() + " " + mouse.scroll.ReadValue())}, key {(keys != null && keys.anyKey.isPressed)}");
    };
}
#endif
