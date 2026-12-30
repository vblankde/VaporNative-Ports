#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;

public sealed class DredgeStart : MonoBehaviour
{
    static void Bootstrap()
    {
        Application.targetFrameRate = Screen.currentResolution.refreshRate;
        StandInForSteam();
        var holder = new GameObject("DredgeStart");
        DontDestroyOnLoad(holder);
        holder.AddComponent<DredgeStart>();
    }

    static void StandInForSteam()
    {
        var holder = new GameObject("SteamManager");
        holder.SetActive(false);
        DontDestroyOnLoad(holder);
        DsPrivate.SetStatic(typeof(SteamManager), "s_instance", holder.AddComponent<SteamManager>());
    }

    void Update()
    {
        if (GameManager.Instance == null) return;
        Debug.unityLogger.logEnabled = true;
        var achievements = GameManager.Instance.AchievementManager;
        if (achievements == null || DsPrivate.Get<IAchievementStrategy>(achievements, "achievementStrategy") == null) return;
        if (SteamAchievements.Load()) DsPrivate.Set(achievements, "achievementStrategy", new SteamOnline());
        Destroy(gameObject);
    }
}
#endif
