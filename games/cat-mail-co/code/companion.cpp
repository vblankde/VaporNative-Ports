#include "game.h"
#include "page.h"
#include "pictures.h"
#include "stick.h"
#include <chrono>
#include <cmath>

using namespace game;

enum { DAY, NIGHT = 3 };
enum { CATEGORIES = 4 };
struct Way { float x, y; };

static std::string quoted(const std::string& text)
{
    std::string to = "\"";
    for (char c : text)
        if (c == '"' || c == '\\') (to += '\\') += c;
        else if ((unsigned char)c >= ' ') to += c;
    return to + "\"";
}

static std::string translated(const char* term)
{
    Thing nothing = 0;
    return text(ask(type("LocalizationManager", "I2.Loc"), "GetTranslation", words(term), true, (int32_t)0, true, false, nothing, nothing, false));
}

static std::string all_words()
{
    static const char* const terms[][2] = {
        { "tab0", "Interfaces/StampCategory/Destination" }, { "tab1", "Interfaces/StampCategory/Weight" },
        { "tab2", "Interfaces/StampCategory/Constraint" }, { "tab3", "Interfaces/StampCategory/Decorative" },
        { "chart", "InWorld/HowToWeightAParcel" }, { "here", "InWorld/Here" },
        { "turn", "Inputs/InputReminder/Stamping/RotateStamp" }, { "parcel", "Inputs/InputReminder/Stamping/RotateParcel" },
        { "remove", "Inputs/InputReminder/Stamping/EnterDeleteMode" }, { "stop", "Inputs/InputReminder/StampingDeleteMode/ExitDeleteMode" },
        { "CatsIsland", "Destinations/CatsIsland" }, { "FoggyMountains", "Destinations/FoggyMountains" },
        { "SunnyShores", "Destinations/SunnyShores" }, { "PortWindy", "Destinations/PortWindy" }, { "Hazelton", "Destinations/Hazelton" },
        { "CrescentBay", "Destinations/CrescentBay" }, { "TropicalDunes", "Destinations/TropicalDunes" },
    };
    std::string all;
    for (auto& term : terms) all += (all.empty() ? "" : ",") + quoted(term[0]) + ":" + quoted(translated(term[1]));
    return "{" + all + "}";
}

static void cut_pictures()
{
    pictures::font("Grandstander-clean", "font");
    pictures::cut("t_WorldsAndStampsMaps_BC", "map", 76, 514, 895, 1458);
    pictures::cut("t_WorldsAndStampsMaps_BC", "wood", 60, 120, 1000, 100);
    pictures::cut("t_WorldsAndStampsMaps_BC", "chart", 1075, 643, 940, 1166);
    pictures::cut("sp_UI_Elements_02", "panel", 664, 296, 912, 884);
    pictures::cut("sp_UI_Elements_02", "tab", 163, 399, 332, 86);
    pictures::cut("sp_UI_Elements_02", "tabon", 162, 592, 200, 86);
    pictures::cut("sp_UI_Elements_02", "btn", 162, 505, 334, 72);
    pictures::cut("sp_UI_Elements_02", "green", 156, 758, 234, 84);
    pictures::cut("sp_UI_Elements_02", "paw", 94, 636, 54, 54);
    pictures::cut("t_TimeWheel_BC", "wheel", 7, 7, 242, 242);
    pictures::cut("sp_Stamps&Stickers_Decoration", "pink", 1796, 1854, 246, 112);
    pictures::cut("sp_Stamps&Stickers_Decoration", "orange", 1030, 1846, 240, 104);
}

static Thing stamp_menu()
{
    Thing screens = only("InterfaceManager");
    Thing menu = screens ? property(screens, "StampSelectionInterface") : 0;
    return alive(menu) ? menu : 0;
}

static Thing inventory()
{
    Thing players = only("PlayerManager");
    Thing player = players ? property(players, "LocalPlayerEntity") : 0;
    Thing found = alive(player) ? property(player, "PlayerInventory") : 0;
    return alive(found) ? found : 0;
}

static std::vector<Thing> unlocked(int32_t category)
{
    static const std::vector<const char*> kinds[CATEGORIES] = { { "Destinations" }, { "Weights" }, { "BehaviorConstraints", "Constraints" }, { "Decoratives" } };
    std::vector<Thing> found;
    Thing all = only("EntityPropertiesManager");
    for (const char* kind : kinds[category])
        for (Thing one : array(property(all, kind)))
            if (call<bool>(one, "get_IsCurrentlyUnlocked")) found.push_back(one);
    return found;
}

static std::string picture(Thing stamp) { return pictures::of(property(stamp, "StampPreviewSprite")); }

static std::string place(Thing destination)
{
    const std::string term = text(call(only("EntityPropertiesManager"), "GetRegionTerm", property<int32_t>(destination, "Region")));
    return term.substr(term.rfind('/') + 1);
}

static int clock_angle(Thing time)
{
    static Thing wheel;
    if (!alive(wheel))
    {
        std::vector<Thing> all = array(ask(type("Object", "UnityEngine"), "FindObjectsOfType", type_of(type("EntityTimeWheel"))));
        if (all.empty()) return 0;
        il2cpp_gchandle_new(wheel = all[0], false);
    }
    const int32_t period = property<int32_t>(time, "CurrentTimePeriod");
    const bool night = period >= NIGHT;
    const float from = property<float>(wheel, night ? "NightStartAngle" : "DayStartAngle"), to = property<float>(wheel, night ? "NightEndAngle" : "DayEndAngle");
    float past = period == DAY || period == NIGHT ? get<float>(time, "_currentShiftTimePercentage") : 1;
    past = past < 0 ? 0 : past > 1 ? 1 : past;
    return (int)lroundf(from + (to - from) * past);
}

static std::string state()
{
    Thing menu = stamp_menu(), player = inventory(), time = only("GameTimeManager");
    if (!menu || !player || !time || !only("EntityPropertiesManager")) return "{\"playing\":false}";
    cut_pictures();
    std::string all, places;
    for (int32_t category = 0; category < CATEGORIES; category++)
    {
        std::string row;
        for (Thing one : unlocked(category))
        {
            row += (row.empty() ? "" : ",") + quoted(picture(property(one, "Stamp")));
            if (category == 0) places += (places.empty() ? "" : ",") + quoted(place(one));
        }
        all += (category ? ",[" : "[") + row + "]";
    }
    const bool stamping = property<bool>(player, "IsInStampingMode");
    Thing picked = property(menu, "CurrentSelectedStampItem");
    return "{\"playing\":true,\"stamping\":" + std::string(stamping ? "true" : "false")
        + ",\"removing\":" + (property<bool>(player, "IsInStampDeleteMode") ? "true" : "false")
        + ",\"picked\":" + quoted(stamping && alive(picked) ? picture(property(picked, "StampData")) : "")
        + ",\"clock\":" + std::to_string(clock_angle(time)) + ",\"places\":[" + places + "],\"stamps\":[" + all + "]}";
}

static void pick(int32_t category, size_t place)
{
    Thing menu = stamp_menu(), player = inventory();
    if (!menu || !player || !property<bool>(player, "IsInStampingMode") || property<bool>(player, "IsInStampDeleteMode")) return;
    std::vector<Thing> all = unlocked(category);
    Thing categories = get(menu, "_stampSelectionCategories");
    if (place >= all.size() || !categories || !call<bool>(categories, "ContainsKey", category)) return;
    for (Thing item : list(get(call(categories, "get_Item", category), "_selectableItems")))
        if (property(item, "StampData") == property(all[place], "Stamp")) call<void>(item, "RequestSelection");
}

static const char* turning;

static bool with_gamepad() { return property<int32_t>(only("InputManager"), "CurrentControlScheme") == 1; }

static void hold_parcel(Thing player, bool held)
{
    if (held && !property<bool>(player, "IsInStampingMode")) return;
    if (!with_gamepad()) call<void>(player, held ? "InputManager_OnInspectItemPerformed" : "InputManager_OnInspectItemCanceled");
}

static void drag_parcel(Thing player, Way way)
{
    if (!property<bool>(player, "IsInStampingMode")) return;
    const bool gamepad = with_gamepad();
    const float pace = gamepad ? stick::pace() : 1;
    if (pace <= 0) return;
    const float speed = gamepad ? property<float>(player, "KBMRotationSpeedMultiplier") / property<float>(player, "GamepadRotationSpeedMultiplier") / pace : 1;
    turning = gamepad ? "<RotateParcelValueRaw>k__BackingField" : "<LookValueRaw>k__BackingField";
    set(only("InputManager"), turning, Way { way.x * speed, -way.y * speed });
}

static void stop_turning()
{
    if (turning) set(only("InputManager"), turning, Way { 0, 0 });
    turning = 0;
}

static void act(const std::string& wish)
{
    Thing player = inventory();
    if (!player) return;
    int category, place;
    if (sscanf(wish.c_str(), "pick %d %d", &category, &place) == 2) pick(category, place);
    if (wish == "turn 1") call<void>(player, "InputManager_OnStampRotateStarted", 1.0f);
    if (wish == "turn 0") call<void>(player, "InputManager_OnStampRotateCanceled");
    if (wish == "parcel 1") hold_parcel(player, true);
    if (wish == "parcel 0") hold_parcel(player, false);
    if (Way way; sscanf(wish.c_str(), "drag %f %f", &way.x, &way.y) == 2) drag_parcel(player, way);
    if (wish == "remove") call<void>(player, "ToggleStampDeleteMode");
}

void companion()
{
    static std::string said, language;
    static std::chrono::steady_clock::time_point next;
    if (!page::open()) return;
    stop_turning();
    std::string wish;
    bool acted = false;
    while (page::hear(wish))
    {
        if (wish == "hello") said.clear(), language.clear();
        else act(wish);
        acted = true;
    }
    const auto now = std::chrono::steady_clock::now();
    if (pictures::working() || (!acted && now < next)) return;
    next = now + std::chrono::milliseconds(100);
    const std::string spoken = text(ask(type("LocalizationManager", "I2.Loc"), "get_CurrentLanguage"));
    const std::string news = state();
    if (pictures::working()) return;
    if (spoken != language) page::say("{\"words\":" + all_words() + "}");
    language = spoken;
    if (news == said) return;
    said = news;
    page::say(said);
}
