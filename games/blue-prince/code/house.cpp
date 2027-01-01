#include "house.h"
#include "facade.h"
#include "layout.h"
#include "il2cpp-object-internals.h"
#include <algorithm>
#include <iterator>
#include <map>

using namespace game;
using namespace house;
using sketch::Piece;
using sketch::Spot;

#define PAGE "/UI OVERLAY CAM/MENU/Blue Print "
#define INSPECT PAGE "/TEXT/INVENTORY INSPECT"
#define GRID "/__SYSTEM/THE GRID"
#define DRAFT "/__SYSTEM/THE DRAFT"
#define LASTING "/Global Persitent Manager"
#define ENGINES "/__SYSTEM/The Room Engines"
#define PRINCE "/__SYSTEM/FPS Home/FPSController - Prince"

enum { DAY_SIZE = 70 };
struct Kept { Thing thing; Il2CppGCHandle handle; };

#define BASIC "top items/THE BASIC 3"
static const char* const LETTERS[] = { "Boudoir", "Drafting", "Drawing", "Office", "Shelter", "Study", "Underpass" };
static const char* const SIGILS[] = { "Orinda Aries", "Fenn Aries", "Arch Aries", "Eraja", "Corarica", "Mora Jai", "Verra", "Nuance" };
static const char* const ADDITIONS[] = { "West Gate Open", "Gemstone Cavern Open", "Apple Orchard Open", "Grotto Open", "blue tents", "Satellite" };
static const char* const COUNTER[][2] = {
    { "top items/Steps #", "" }, { "top items/THE BASIC 3/Key#", BASIC }, { "top items/THE BASIC 3/Gem#", BASIC }, { "top items/THE BASIC 3/Gold#", BASIC },
    { "top items/DICE/Dice#", "top items/DICE" }, { "Just Allowance/allowance#", "Just Allowance" }, { "Just Stars/Starr#", "Just Stars" },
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

static std::map<std::string, Kept> kept;

Thing house::at(const std::string& path)
{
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

bool house::open() { return inside() || (ask(type("GameObject", "UnityEngine"), "Find", words(PAGE)) && at(PRINCE)); }

bool house::inside()
{
    Thing prince = kept[PRINCE].thing;
    return prince && alive(prince);
}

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
        const Spot at = call<Spot>(call(target, "get_transform"), "get_position");
        return { picture(path), at.x, at.z, (float)get<int32_t>(variable(machine(DRAFT "/PLAN MANAGEMENT"), "intVariables", "PLAN" + name + " - ROTATION AMOUNT"), "value") };
    }
    return {};
}

Player house::player()
{
    Thing where = call(at(PRINCE), "get_transform");
    const Spot now = call<Spot>(where, "get_position"), turned = call<Spot>(where, "get_eulerAngles");
    return { now.x, now.z, turned.y };
}

std::string house::day() { return label(PAGE "/TEXT/DAY NUMBER"); }

Marks house::marks()
{
    Thing lasting = get(machine(LASTING), "variables");
    std::map<std::string, Thing> all;
    for (const char* kind : { "boolVariables", "intVariables", "stringVariables" })
        for (Thing one : array(get(lasting, kind))) all[text(get(one, "name"))] = one;
    const auto yes = [&](const std::string& name) { return get<bool>(all.at(name), "value"); };
    const auto count = [&](const char* name) { return get<int32_t>(all.at(name), "value"); };
    const auto found = [&](const char* const* names, int many, const std::string& before) {
        std::vector<int> which;
        for (int k = 0; k < many; k++)
            if (yes(before + names[k])) which.push_back(k);
        return which;
    };
    Marks now = { text(get(all.at("Blessing"), "value")), "", count("Blessing Days") + 1, (int)found(LETTERS, std::size(LETTERS), "Red Envelope ").size(), count("Chess Power"), 0, yes("CURSE MODE"),
        found(SIGILS, std::size(SIGILS), "Sigil "), found(ADDITIONS, std::size(ADDITIONS), "") };
    if (yes("DARE MODE") && yes("Dare Letter Read")) now.dares = count("Dare Number");
    if (call<bool>(at(PAGE "/EXPERIMENT MENU"), "get_activeSelf"))
        for (const char* one : { "TITLE", "CAUSE", "EFFECT" }) now.experiment += label(std::string(PAGE "/EXPERIMENT MENU/Post It Note/") + one);
    if (!now.experiment.empty()) now.experiment += call<bool>(at(PAGE "/EXPERIMENT MENU/Post It Note/SUCCESS TEXT"), "get_activeSelf") ? "1" : "0";
    return now;
}

static void gather(Thing place, bool boxes, std::vector<Thing>& all)
{
    Thing object = call(place, "get_gameObject"), words = call(object, "GetComponent", type_of(type("TMP_Text", "TMPro"))), mesh = call(object, "GetComponent", type_of(type("MeshFilter", "UnityEngine")));
    if (words && alive(words)) all.push_back(words);
    else if (mesh && alive(mesh) && alive(call(mesh, "get_sharedMesh")))
    {
        Thing material = call(call(object, "GetComponent", type_of(type("MeshRenderer", "UnityEngine"))), "get_sharedMaterial");
        if (sketch::sheet(material) || (boxes && text(call(material, "get_name")).rfind("Outline", 0) == 0)) all.push_back(mesh);
    }
    if (words && alive(words)) return;
    for (int32_t k = 0; k < call<int32_t>(place, "get_childCount"); k++)
    {
        Thing part = call(place, "GetChild", k);
        Thing owner = call(part, "get_gameObject");
        if (call<bool>(owner, "get_activeSelf") && !layout::decorative(text(call(owner, "get_name")))) gather(part, boxes, all);
    }
}

std::vector<Thing> house::parts(const std::string& path, bool boxes)
{
    std::vector<Thing> all;
    if (Thing object = at(path)) gather(call(object, "get_transform"), boxes, all);
    return all;
}

Counter house::counter(int which)
{
    const std::string shelf = PAGE "/Standard Items/", holder = COUNTER[which][1];
    if (!holder.empty() && !on(shelf + holder)) return { false, "" };
    return { true, label(shelf + COUNTER[which][0]) };
}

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

static void read(Thing place, std::vector<Thing>& all)
{
    for (int32_t k = 0; k < call<int32_t>(place, "get_childCount"); k++)
    {
        Thing part = call(place, "GetChild", k), object = call(part, "get_gameObject");
        if (!call<bool>(object, "get_activeSelf")) continue;
        Thing words = call(object, "GetComponent", type_of(type("TMP_Text", "TMPro"))), mesh = call(object, "GetComponent", type_of(type("MeshFilter", "UnityEngine")));
        const bool written = words && alive(words);
        if ((written || (mesh && alive(mesh))) && layout::described(text(call(object, "get_name")), written ? text(call(words, "get_text")) : "")) all.push_back(written ? words : mesh);
        read(part, all);
    }
}

Spot house::eye() { return call<Spot>(call(at(INSPECT), "get_transform"), "get_position"); }

Spot house::lens() { return call<Spot>(call(at("/UI OVERLAY CAM"), "get_transform"), "get_position"); }

std::vector<Thing> house::about(Thing item)
{
    std::vector<Thing> all;
    if (Thing box = at(INSPECT "/Inventory Descriptions/" + layout::item_name(text(call(item, "get_name"))))) read(call(box, "get_transform"), all);
    return all;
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
    return get(variable(machine(ENGINES "/" + layout::room_name(text(name_of(number)))), "textureVariables", "NORTH"), "value");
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
    return facade::name(word("PREFIX NAMES", prefix), word("HOUSE NAMES", house), suffix ? word("SUFFIX NAMES", suffix) : std::string());
}

static Thing mesh_named(const std::string& name)
{
    for (Thing one : array(ask(type("Resources", "UnityEngine"), "FindObjectsOfTypeAll", type_of(type("Mesh", "UnityEngine")))))
        if (text(call(one, "get_name")) == name) return one;
    return 0;
}

static void collect(Thing place, const facade::Day& day, std::vector<Piece>& all)
{
    Thing owner = call(place, "get_gameObject"), holder = call(owner, "GetComponent", type_of(type("MeshFilter", "UnityEngine")));
    if (holder && alive(holder))
    {
        const std::string other = facade::swapped(text(call(owner, "get_name")), day);
        Thing mesh = other.empty() ? call(holder, "get_sharedMesh") : mesh_named(other), drawn = call(owner, "GetComponent", type_of(type("MeshRenderer", "UnityEngine")));
        if (alive(mesh) && call<bool>(drawn, "get_enabled")) all.push_back({ mesh, call(call(drawn, "get_sharedMaterial"), "get_mainTexture"), place });
    }
    for (int32_t k = 0; k < call<int32_t>(place, "get_childCount"); k++)
    {
        Thing part = call(place, "GetChild", k), object = call(part, "get_gameObject");
        if (facade::shown(text(call(object, "get_name")), call<bool>(object, "get_activeSelf"), day)) collect(part, day, all);
    }
}

std::vector<Piece> house::building(int day)
{
    facade::Day one = { recorded(day, TOTAL_ROOMS), recorded(day, PREFIX), recorded(day, HOUSE), recorded(day, SUFFIX) };
    for (int k = 0; k < TILES; k++)
    {
        const std::string name = text(call(plan_in_history(recorded(day, FIRST_ROOM + k)), "get_name"));
        one.dovecote |= facade::is(name, "dovecote");
        one.observatory |= facade::is(name, "observatory");
    }
    std::vector<Piece> all;
    for (const std::string& group : { std::string("StandardEntrance"), std::string(facade::size(one.rooms)), std::to_string(one.prefix), std::to_string(one.house), std::to_string(one.suffix) })
        if (Thing place = facade::around_the_page(group) ? 0 : at(HISTORY "/House Graphics/" + group)) collect(call(place, "get_transform"), one, all);
    std::stable_sort(all.begin(), all.end(), [](const Piece& a, const Piece& b) { return call<Spot>(a.place, "get_position").z > call<Spot>(b.place, "get_position").z; });
    return all;
}
