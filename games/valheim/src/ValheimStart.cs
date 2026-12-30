#if UNITY_ANDROID && !UNITY_EDITOR
using Splatform;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ValheimStart
{
    const uint SteamNumber = 892970;

    static void Bootstrap()
    {
        PlatformManager.SetDistributionPlatform(new LauncherPlatform());
        TurnOffPlayFab();
        StandInForSteam();
        SceneManager.sceneLoaded += (scene, mode) => LeaveOutVideos();
    }

    static void LeaveOutVideos()
    {
        if (CinematicsManager.s_instance != null) CinematicsManager.s_instance.m_videos.Clear();
    }

    static void TurnOffPlayFab() => PlayerPrefs.SetInt("ShouldTryAutoLogin", 0);

    static void StandInForSteam()
    {
        var holder = new GameObject("SteamManager");
        holder.SetActive(false);
        Object.DontDestroyOnLoad(holder);
        var steam = holder.AddComponent<SteamManager>();
        SteamManager.APP_ID = SteamNumber;
        DsPrivate.Set(steam, "m_bInitialized", true);
        DsPrivate.SetStatic(typeof(SteamManager), "s_instance", steam);
    }
}
#endif
