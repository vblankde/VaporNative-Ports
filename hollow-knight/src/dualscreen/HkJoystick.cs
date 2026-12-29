using UnityEngine;

static class HkJoystick
{
    static KeyCode joyBase = KeyCode.Joystick1Button0;
    static int joySlot = 1;
    static float nextJoyPoll;

    internal static void Tick()
    {
        if (Time.unscaledTime < nextJoyPoll) return;
        nextJoyPoll = Time.unscaledTime + 2f;
        string[] names = Input.GetJoystickNames();
        int slot = 1;
        for (int i = 0; i < names.Length; i++)
        {
            if (string.IsNullOrEmpty(names[i])) continue;
            slot = i + 1;
            break;
        }
        if (slot == joySlot) return;
        joySlot = slot;
        joyBase = (KeyCode)((int)KeyCode.Joystick1Button0 + (slot - 1) * 20);
    }

    internal static KeyCode Button(int index)
    {
        return (KeyCode)((int)joyBase + index);
    }
}
