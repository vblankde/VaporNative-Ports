using System;
using System.Linq;
using UnityEngine;

public static class Pads
{
    const string WithTriggers = "Microsoft X-Box 360 pad";
    const string WithPedals = "Broadcom Bluetooth HID";
    const int LeftTrigger = 17;

    static string[] seen = new string[0];
    static string[] known = new string[0];

    public static string[] Names()
    {
        var names = Input.GetJoystickNames();
        if (names.SequenceEqual(seen)) return known;
        seen = names;
        known = names.Select(name => name.Length == 0 ? name : HasTriggers(name) ? WithTriggers : WithPedals).ToArray();
        Debug.Log($"pads: {string.Join(", ", names)} read as {string.Join(", ", known)}");
        return known;
    }

    public static string Platform(bool uppercase) => uppercase ? "ANDROID" : "Android";

    static bool HasTriggers(string name)
    {
        using (var devices = new AndroidJavaClass("android.view.InputDevice"))
        {
            foreach (var id in devices.CallStatic<int[]>("getDeviceIds"))
            {
                using (var device = devices.CallStatic<AndroidJavaObject>("getDevice", id))
                {
                    if (device == null || device.Call<string>("getName") != name) continue;
                    using (var range = device.Call<AndroidJavaObject>("getMotionRange", LeftTrigger))
                        if (range != null) return true;
                }
            }
        }
        return false;
    }
}
