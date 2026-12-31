#if UNITY_ANDROID && !UNITY_EDITOR
using System.Linq;
using Splatform;
using Steamworks;
using UnityEngine;

public sealed class SteamFriendList : IRelationsProvider
{
    readonly Platform steam;

    public SteamFriendList(Platform steam) => this.steam = steam;

    public event RelationsChangedHandler RelationsChanged { add { } remove { } }

    public PlatformUserID[] GetFriends() =>
        Enumerable.Range(0, SteamFriends.GetFriendCount(EFriendFlags.k_EFriendFlagImmediate))
            .Select(index => SteamFriends.GetFriendByIndex(index, EFriendFlags.k_EFriendFlagImmediate).m_SteamID.ToString())
            .Select(number => new PlatformUserID(steam, number))
            .ToArray();

    public bool IsFriend(PlatformUserID userId) => GetFriends().Contains(userId);

    public bool IsBlocked(PlatformUserID userId) => false;

    public bool TryGetUserProfile(PlatformUserID userId, out IUserProfile profile)
    {
        profile = null;
        if (!userId.IsValid || userId.m_platform != steam || !userId.TryParseAsUInt64(out var number)) return false;
        var name = new CSteamID(number) == SteamUser.GetSteamID()
            ? SteamFriends.GetPersonaName()
            : SteamFriends.GetFriendPersonaName(new CSteamID(number));
        profile = new Profile(userId, name);
        return true;
    }

    public void GetUserProfileAsync(PlatformUserID userId, GetUserProfileCompletedHandler completedHandler, GetUserProfileFailedHandler failedHandler)
    {
        if (TryGetUserProfile(userId, out var profile)) completedHandler?.Invoke(profile);
        else failedHandler?.Invoke(userId, userId.IsValid && userId.m_platform != steam
            ? GetUserProfileFailReason.DifferentPlatformsNotAvailable
            : GetUserProfileFailReason.InvalidID);
    }

    sealed class Profile : IUserProfile
    {
        public Profile(PlatformUserID id, string name)
        {
            PlatformUserID = id;
            DisplayName = name;
        }

        public string DisplayName { get; }

        public PlatformUserID PlatformUserID { get; }

        public Texture2D ProfilePicture => null;

        public event ProfilePictureUpdatedHandler ProfilePictureUpdated { add { } remove { } }

        public event ProfileDataUpdatedHandler ProfileDataUpdated { add { } remove { } }

        public void RequestProfilePictureAsync(uint requestedResolutionPerAxis) { }

        public PermissionResult CheckPermission(Permission permission) => PermissionResult.Granted;
    }
}
#endif
