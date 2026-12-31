#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;

public sealed class DredgeStart : MonoBehaviour
{
    static void Bootstrap()
    {
        Application.targetFrameRate = Screen.currentResolution.refreshRate;
        KeepLandscape();
        var holder = new GameObject("DredgeStart");
        DontDestroyOnLoad(holder);
        holder.AddComponent<DredgeStart>();
        LogoVideo.Watch(holder);
        QuitButton.Watch();
    }

    static void KeepLandscape()
    {
        Screen.autorotateToPortrait = false;
        Screen.autorotateToPortraitUpsideDown = false;
        Screen.autorotateToLandscapeLeft = true;
        Screen.autorotateToLandscapeRight = true;
        Screen.orientation = ScreenOrientation.AutoRotation;
    }

    void Update()
    {
        if (GameManager.Instance == null) return;
        var achievements = GameManager.Instance.AchievementManager;
        if (achievements == null || DsPrivate.Get<IAchievementStrategy>(achievements, "achievementStrategy") == null) return;
        if (SteamAchievements.Load()) DsPrivate.Set(achievements, "achievementStrategy", new SteamOnline());
        Destroy(this);
    }
}
#endif
