#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using Splatform;
using UnityEngine;

public static class ValheimStart
{
    const string SteamNumber = "892970";

    static void Bootstrap()
    {
        PlatformManager.SetDistributionPlatform(new LauncherPlatform());
        TurnOffPlayFab();
        StartSteam();
        ServerAnswers.Watch();
        VideoEnd.Watch();
        TextBoxKeyboard.Watch();
    }

    static void TurnOffPlayFab() => PlayerPrefs.SetInt("ShouldTryAutoLogin", 0);

    static void StartSteam()
    {
        Environment.SetEnvironmentVariable("SteamAppId", SteamNumber);
        SteamManager.Initialize();
    }
}
#endif
