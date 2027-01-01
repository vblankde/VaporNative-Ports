#include <dlfcn.h>
#include <map>
#include <stdint.h>
#include <string>

enum { STATS_RECEIVED = 1101, LEADERBOARD_FOUND = 1104, RESULT_OK = 1 };
struct StatsReceived { uint64_t game; int result; uint64_t player; };
struct LeaderboardFound { uint64_t board; bool found; };
static_assert(sizeof(StatsReceived) == 24 && sizeof(LeaderboardFound) == 16);

template <class T> static T steam(const char* name)
{
    static void* library = dlopen("libsteam_api.so", RTLD_NOW);
    return (T)dlsym(library, name);
}

static bool request_stats(void*)
{
    StatsReceived stats = {};
    stats.game = steam<uint32_t (*)(void*)>("SteamAPI_ISteamUtils_GetAppID")(0);
    stats.result = RESULT_OK;
    stats.player = steam<uint64_t (*)(void*)>("SteamAPI_ISteamUser_GetSteamID")(0);
    steam<void (*)(int, const void*, int)>("VaporSteam_Tell")(STATS_RECEIVED, &stats, sizeof stats);
    return true;
}

static uint64_t find_leaderboard(void*, const char*)
{
    LeaderboardFound none = {};
    return steam<uint64_t (*)(int, const void*, int)>("VaporSteam_Answer")(LEADERBOARD_FOUND, &none, sizeof none);
}

static void show_friends(void*, const char*, uint64_t)
{
    steam<void (*)(void*, const char*)>("SteamAPI_ISteamFriends_ActivateGameOverlay")(0, "");
}

static const char* language(void*) { return "english"; }
static uint64_t no() { return 0; }

void* port_function(const std::string&, const std::string& name)
{
    static const std::map<std::string, void*> own = {
        { "SteamAPI_ISteamUserStats_RequestCurrentStats", (void*)request_stats },
        { "SteamAPI_ISteamUserStats_FindLeaderboard", (void*)find_leaderboard },
        { "SteamAPI_ISteamUserStats_SetStatInt32", (void*)no },
        { "SteamAPI_ISteamUserStats_SetStatFloat", (void*)no },
        { "SteamAPI_ISteamUserStats_ResetAllStats", (void*)no },
        { "SteamAPI_ISteamFriends_ActivateGameOverlayToUser", (void*)show_friends },
        { "SteamAPI_ISteamUtils_IsOverlayEnabled", (void*)no },
        { "SteamAPI_ISteamScreenshots_HookScreenshots", (void*)no },
        { "SteamAPI_ISteamScreenshots_TriggerScreenshot", (void*)no },
        { "SteamAPI_ISteamScreenshots_WriteScreenshot", (void*)no },
        { "SteamAPI_ISteamScreenshots_SetLocation", (void*)no },
        { "SteamAPI_ISteamScreenshots_TagUser", (void*)no },
        { "SteamAPI_ISteamApps_GetCurrentGameLanguage", (void*)language },
    };
    auto found = own.find(name);
    return found == own.end() ? 0 : found->second;
}
