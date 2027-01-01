#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;

public static class ScreenStart
{
    static void Bootstrap()
    {
        using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
        using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
        using var windows = activity.Call<AndroidJavaObject>("getWindowManager");
        using var metrics = windows.Call<AndroidJavaObject>("getCurrentWindowMetrics");
        using var window = metrics.Call<AndroidJavaObject>("getBounds");
        int width = window.Call<int>("width"), height = window.Call<int>("height");
        PlayerPrefs.SetInt("VaporScreenWidth", width);
        PlayerPrefs.SetInt("VaporScreenHeight", height);
        int chosen = Mathf.Min(PlayerPrefs.GetInt("VaporChosenHeight", height), height);
        if (chosen != Screen.height) Screen.SetResolution(WidthFor(width, height, chosen), chosen, true);
    }

    static int WidthFor(int width, int height, int chosen) => width * chosen / height / 2 * 2;
}
#endif
