#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;

public static class SteamAchievements
{
    static HashSet<string> _unlocked;

    public static bool Load()
    {
        string unlocked = PlayerHost.Ask("unlockedAchievements");
        if (unlocked == null) return false;
        _unlocked = new HashSet<string>(unlocked.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries), StringComparer.Ordinal);
        Debug.Log("[Achievements] " + _unlocked.Count + " unlocked");
        return true;
    }

    public static bool IsUnlocked(string name) => _unlocked.Contains(name);

    public static void Unlock(string name)
    {
        if (_unlocked.Add(name)) PlayerHost.Tell("unlockAchievement", name);
    }

    public static void Progress(string name, int value) => PlayerHost.Tell("achievementProgress", name, value);
}
#endif
