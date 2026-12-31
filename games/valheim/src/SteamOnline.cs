#if UNITY_ANDROID && !UNITY_EDITOR
using Splatform;

public sealed class SteamOnline : IAchievementManager
{
    public bool IsInitialized { get; private set; }

    public void Initialize(InitializeAchievementsCompletedHandler completedHandler)
    {
        IsInitialized = true;
        completedHandler?.Invoke();
    }

    public void Dispose() { }

    public void Unlock(string platformAchievementId, AsyncOperationCompletedHandler completedHandler)
    {
        SteamAchievements.Unlock(platformAchievementId);
        completedHandler?.Invoke(true);
    }

    public void IsUnlocked(string platformAchievementId, AsyncOperationCompletedHandler completedHandler) =>
        completedHandler?.Invoke(SteamAchievements.IsUnlocked(platformAchievementId));

    public void IncrementStatProgress(string statId, uint incrementedProgressValue, AsyncOperationCompletedHandler completedHandler) =>
        completedHandler?.Invoke(false);

    public void SetStatProgress(string statId, uint newProgressValue, AsyncOperationCompletedHandler completedHandler) =>
        completedHandler?.Invoke(false);

    public void GetProgress(string statId, GetStatCompletedHandler completedHandler) => completedHandler?.Invoke(false, 0);

    public bool Synchronize() => true;

    public bool ResetAchievement(string achievementId) => false;

    public bool ResetAllAchievements() => false;
}
#endif
