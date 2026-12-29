#if UNITY_ANDROID && !UNITY_EDITOR
public sealed class SteamOnline : DesktopOnlineSubsystem
{
    public override bool AreAchievementsFetched => true;

    public override bool? IsAchievementUnlocked(string achievementId) => SteamAchievements.IsUnlocked(achievementId);

    public override void PushAchievementUnlock(string achievementId) => SteamAchievements.Unlock(achievementId);

    public override void ResetAchievements() { }
}
#endif
