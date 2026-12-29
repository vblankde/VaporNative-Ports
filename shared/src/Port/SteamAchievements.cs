#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

public static class SteamAchievements
{
    static HashSet<string> _unlocked;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        string unlocked = PlayerHost.Ask("unlockedAchievements");
        if (unlocked == null) return;
        _unlocked = new HashSet<string>(unlocked.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries), StringComparer.Ordinal);
        typeof(DesktopPlatform).GetField("onlineSubsystem", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(Platform.Current, new SteamOnline());
        Debug.Log("[Achievements] " + _unlocked.Count + " unlocked");
    }

    public static bool IsUnlocked(string name) => _unlocked.Contains(name);

    public static void Unlock(string name)
    {
        if (_unlocked.Add(name)) PlayerHost.Tell("unlockAchievement", name);
    }

    public static void Progress(string name, int value) => PlayerHost.Tell("achievementProgress", name, value);
}
#endif
