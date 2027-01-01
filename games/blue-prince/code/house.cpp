#include "house.h"
#include "il2cpp-object-internals.h"
#include <map>

using namespace game;
using namespace house;

#define PAGE "/UI OVERLAY CAM/MENU/Blue Print "
#define GRID "/__SYSTEM/THE GRID"
#define DRAFT "/__SYSTEM/THE DRAFT"
#define LASTING "/Global Persitent Manager"
#define ENGINES "/__SYSTEM/The Room Engines"
#define PRINCE "/__SYSTEM/FPS Home/FPSController - Prince"

enum { DAY_SIZE = 70 };
struct Place { float x, y, z; };
struct Kept { Thing thing; Il2CppGCHandle handle; };

static const char* const COUNTER[] = { "Steps #", "THE BASIC 3/Key#", "THE BASIC 3/Gem#", "THE BASIC 3/Gold#" };
static const std::map<std::string, const char*> OTHER_NAMES = {
    { "CAR KEY", "CAR KEYS" }, { "KEY 46", "SANCTUM KEY" }, { "KEY 8", "KEY EIGHT" }, { "KEY OF A", "KEY OF ARIES" },
    { "LOCK PICK", "LOCK PICK KIT" }, { "LUCKY RABBITS FOOT", "RABBITS FOOT" }, { "MAGNIFYING GLASS", "MAG GLASS" },
    { "POWERED ELECTRO MAGNET", "ELECTRO MAGNET" }, { "SALT", "SALT SHAKER" }, { "SLEEPING MASK", "SLEEP MASK" },
    { "VAULT KEY 149", "SAFE DEPOSIT KEY 149" }, { "VAULT KEY 233", "SAFE DEPOSIT KEY 233" },
    { "VAULT KEY 304", "SAFE DEPOSIT KEY 304" }, { "VAULT KEY 370", "SAFE DEPOSIT KEY 370" },
};

static Thing find(const std::string& path)
{
    for (size_t end = path.size(); end != std::string::npos && end; end = path.rfind('/', end - 1))
        if (Thing found = ask(type("GameObject", "UnityEngine"), "Find", words(path.substr(0, end))))
        {
            Thing place = call(found, "get_transform");
            if (end < path.size()) place = call(place, "Find", words(path.substr(end + 1)));
            return alive(place) ? call(place, "get_gameObject") : 0;
        }
    return 0;
}

Thing house::at(const std::string& path)
{
    static std::map<std::string, Kept> kept;
    Kept& one = kept[path];
    if (one.thing && alive(one.thing)) return one.thing;
    if (one.thing) il2cpp_gchandle_free(one.handle);
    one = { find(path), 0 };
    if (one.thing) one.handle = il2cpp_gchandle_new(one.thing, false);
    return one.thing;
}

Thing house::part(const std::string& path, const char* kind, const char* space) { return call(at(path), "GetComponent", type_of(type(kind, space))); }

static bool on(const std::string& path)
{
    Thing thing = at(path);
    return thing && call<bool>(thing, "get_activeInHierarchy");
}

static Thing picture(const std::string& path) { return call(call(part(path, "MeshRenderer"), "get_sharedMaterial"), "get_mainTexture"); }

Thing house::shaped(const std::string& path, const char* mesh)
{
    for (Thing one : array(call(at(path), "GetComponentsInChildren", type_of(type("MeshFilter", "UnityEngine")), true)))
        if (Thing shape = call(one, "get_sharedMesh"); alive(shape) && text(call(shape, "get_name")) == mesh) return call(one, "get_gameObject");
    return 0;
}

static std::string label(const std::string& path) { return text(call(part(path, "TMP_Text", "TMPro"), "get_text")); }

static std::string tile(int number)
{
    const std::string name = std::to_string(number + 1);
    return GRID "/Tile " + name + "/Map Tile " + name;
}

bool house::open() { return ask(type("GameObject", "UnityEngine"), "Find", words(PAGE)) && at(PRINCE); }

Thing house::map() { return part("/UI OVERLAY CAM/Map HOlder/Map Camera", "Camera"); }

Thing house::room(int number) { return number >= 0 && number < TILES && on(tile(number)) ? picture(tile(number)) : 0; }

Thing house::outer_room() { return on(PAGE "/Tile Hovers/OUTER ROOM") ? picture(PAGE "/Tile Hovers/OUTER ROOM") : 0; }

static Thing machine(const std::string& path, const char* name = "FSM")
{
    for (Thing one : array(call(at(path), "GetComponents", type_of(type("PlayMakerFSM", "")))))
        if (Thing found = get(one, "fsm"); text(get(found, "name")) == name) return found;
    return 0;
}

static Thing variable(Thing machine, const char* kind, const std::string& name)
{
    for (Thing one : array(get(get(machine, "variables"), kind)))
        if (text(get(one, "name")) == name) return one;
    return 0;
}

Plan house::plan()
{
    for (int k = 1; k <= 3; k++)
    {
        const std::string name = std::to_string(k), path = DRAFT "/anchor/DRAFT UI/DRAFT PLAN " + name;
        if (!on(path) || text(get(machine(path), "activeStateName")) != "Hover") continue;
        Thing target = get(variable(machine("/__SYSTEM/THE GRID", "GRID DATA"), "gameObjectVariables", "TargetTile-Gameobject"), "value");
        if (!target || !alive(target)) return {};
        const Place at = call<Place>(call(target, "get_transform"), "get_position");
        return { picture(path), at.x, at.z, (float)get<int32_t>(variable(machine(DRAFT "/PLAN MANAGEMENT"), "intVariables", "PLAN" + name + " - ROTATION AMOUNT"), "value") };
    }
    return {};
}

static std::string mark(const void* thing) { return std::to_string((uintptr_t)thing) + " "; }

std::string house::looks()
{
    std::string all = day() + mark(outer_room());
    for (int k = 0; k < TILES; k++) all += mark(room(k));
    for (int k = 0; k < COUNTERS; k++) all += counter(k) + " ";
    for (Thing item : items()) all += mark(item);
    return all;
}

Player house::player()
{
    Thing where = call(at(PRINCE), "get_transform");
    const Place now = call<Place>(where, "get_position"), turned = call<Place>(where, "get_eulerAngles");
    return { now.x, now.z, turned.y };
}

std::string house::day() { return label(PAGE "/TEXT/DAY NUMBER"); }

std::string house::counter(int which) { return label(std::string(PAGE "/Standard Items/top items/") + COUNTER[which]); }

static Thing proxy(const std::string& path, const char* kind, const char* name)
{
    for (Thing one : array(call(at(path), "GetComponents", type_of(type(kind)))))
        if (text(get(one, "referenceName")) == name) return one;
    return 0;
}

static std::vector<Thing> listed(const std::string& path, const char* name) { return list(call(proxy(path, "PlayMakerArrayListProxy", name), "get_arrayList")); }

std::vector<Thing> house::items()
{
    std::vector<Thing> found;
    for (Thing one : listed(PAGE "/Inventory", "Inventory Icons"))
        if (one && alive(one)) found.push_back(one);
    return found;
}

std::string house::about(Thing item)
{
    std::string name;
    for (char c : text(call(item, "get_name")))
        if (c != '\'') name += toupper(c);
    const size_t icon = name.find(" ICON");
    if (icon != std::string::npos) name.erase(icon);
    const auto other = OTHER_NAMES.find(name);
    if (other != OTHER_NAMES.end()) name = other->second;
    Thing box = at(PAGE "/TEXT/INVENTORY INSPECT/Inventory Descriptions/" + name);
    if (!box) return "";
    for (Thing words : array(call(box, "GetComponentsInChildren", type_of(type("TMP_Text", "TMPro")), true)))
        if (text(call(words, "get_name")).rfind("Description", 0) == 0) return text(call(words, "get_text"));
    return "";
}

static Thing name_of(int number)
{
    const std::vector<Thing> names = listed(ENGINES, "Directory");
    return number < (int)names.size() ? names[number] : 0;
}

bool house::known(int number)
{
    Thing name = name_of(number);
    Thing drafted = name ? call(call(proxy(LASTING, "PlayMakerHashTableProxy", "RoomRecords"), "get_hashTable"), "get_Item", name) : 0;
    return from<int32_t>(drafted) > 0;
}

Thing house::plan_of(int number)
{
    std::string name = text(name_of(number));
    if (name.find("QUARTERS") != std::string::npos) name = "SERVANT'S QUARTERS";
    return get(variable(machine(ENGINES "/" + name), "textureVariables", "NORTH"), "value");
}

#define HISTORY "/UI OVERLAY CAM/END OF DAY | HISTORY"
enum { PREFIX = 1, HOUSE, SUFFIX, TOTAL_ROOMS };

static std::vector<Thing> history() { return array(call(variable(machine(LASTING), "arrayVariables", "History Data"), "get_Values")); }

int house::days() { return (int)history().size() / DAY_SIZE; }

int house::recorded(int day, int place) { return *(int32_t*)il2cpp_object_unbox(history()[day * DAY_SIZE + place]); }

static Thing stored(const char* from, const char* name, const char* kind, int place) { return list(get(proxy(std::string(HISTORY) + from, "PlayMakerArrayListProxy", name), kind))[place]; }

Thing house::plan_in_history(int place) { return stored("/Generic Arrays nStuff/Floorplan Textures", "Floorplan Textures", "preFillTextureList", place); }

std::string house::name_in_history(int day)
{
    const int rooms = recorded(day, TOTAL_ROOMS), prefix = recorded(day, PREFIX), house = recorded(day, HOUSE), suffix = recorded(day, SUFFIX);
    const auto word = [&](const char* list, int chosen) { return text(chosen ? stored("", list, "preFillStringList", chosen) : stored("/Generic Arrays nStuff/Default Names", list, "preFillStringList", rooms)); };
    std::string name;
    for (const std::string& part : { word("PREFIX NAMES", prefix), word("HOUSE NAMES", house), suffix ? word("SUFFIX NAMES", suffix) : std::string() })
        if (!part.empty()) name += (name.empty() ? "" : " ") + part;
    return name;
}
