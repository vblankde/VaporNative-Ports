#if UNITY_ANDROID && !UNITY_EDITOR
using System.IO;
using Splatform;
using Steamworks;
using UnityEngine;

public sealed class LauncherPlatform : IDistributionPlatform
{
    const string Nobody = "76561197960265729";

    public Platform Platform { get; } = new Platform("Steam");

    public ILocalUser LocalUser { get; private set; }

    public IHardwareInfoProvider HardwareInfoProvider { get; } = new Computer();

    public IUIProvider UIProvider { get; } = new NoUI();

    public IPrivilegeProvider PrivilegeProvider { get; } = new AllPrivilegesGranted();

    public IRelationsProvider RelationsProvider { get; private set; }

    public ISaveDataProvider SaveDataProvider { get; private set; }

    public IAchievementManager AchievementManager { get; private set; }

    public void InitializeAsync(PlatformConfiguration platformConfiguration, AsyncOperationCompletedHandler completedHandler)
    {
        LocalUser = new LauncherUser(new PlatformUserID(Platform, SteamNumber()));
        RelationsProvider = new SteamFriendList(Platform);
        SaveDataProvider = new CloudFolder(Path.Combine(Application.persistentDataPath, "valheim"));
        if (SteamAchievements.Load()) AchievementManager = new SteamOnline();
        completedHandler(true);
    }

    public void Dispose() { }

    static string SteamNumber()
    {
        var account = PortSettings.GetString("account", "");
        return account.Length > 0 ? account : Nobody;
    }

    sealed class Computer : IHardwareInfoProvider
    {
        public HardwareInfo HardwareInfo { get; } = new HardwareInfo { m_category = HardwareCategory.Computer };
    }

    sealed class LauncherUser : ILocalUser
    {
        public LauncherUser(PlatformUserID id) => PlatformUserID = id;

        public string DisplayName => SteamFriends.GetPersonaName();

        public PlatformUserID PlatformUserID { get; }

        public bool IsSignedIn => true;

        public event SignedInHandler SignedIn { add => value(); remove { } }
    }
}
#endif
