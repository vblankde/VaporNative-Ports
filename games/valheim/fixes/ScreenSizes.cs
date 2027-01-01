using System.Linq;
using UnityEngine;

public static class ScreenSizes
{
    public static Resolution[] All()
    {
        int width = PlayerPrefs.GetInt("VaporScreenWidth", Screen.width);
        int height = PlayerPrefs.GetInt("VaporScreenHeight", Screen.height);
        var rate = Screen.currentResolution.refreshRateRatio;
        return SizeRules.Heights(height)
            .Select(chosen => new Resolution { width = SizeRules.Width(width, height, chosen), height = chosen, refreshRateRatio = rate })
            .ToArray();
    }

    public static void Choose(int width, int height, FullScreenMode mode, RefreshRate rate)
    {
        PlayerPrefs.SetInt("VaporChosenHeight", height);
        PlayerPrefs.Save();
        Screen.SetResolution(width, height, mode, rate);
    }
}
