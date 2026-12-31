#if UNITY_ANDROID && !UNITY_EDITOR
using System.Collections.Generic;
using System.Threading.Tasks;

public sealed class SteamOnline : IAchievementStrategy
{
    public Task Init(List<AchievementData> achievements) => Task.CompletedTask;

    public bool GetAchievement(AchievementData achievement) => SteamAchievements.IsUnlocked(achievement.steamId);

    public void SetAchievement(AchievementData achievement, bool earned)
    {
        if (earned) SteamAchievements.Unlock(achievement.steamId);
    }
}
#endif
