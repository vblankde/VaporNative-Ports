#include "translated.h"
#include "house.h"
#include "json.h"
#include "layout.h"
#include "page.h"
#include "pictures.h"
#include "sketch.h"
#include <chrono>
#include <cmath>
#include <deque>

using namespace game;
using namespace json;

#define PAGE "/UI OVERLAY CAM/MENU/Blue Print "
#define DIRECTORY "/UI OVERLAY CAM/PAUSE/DIRECTORY/directory"
#define HISTORY "/UI OVERLAY CAM/END OF DAY | HISTORY"

enum { LOOK = 12, MARKS = 60, ARROW = 50, CHAPTERS = 10, OUTER_ROOMS = CHAPTERS - 1, COUNTS = 4, FIRST_COUNT = 4, PLAQUE = 960, ICON = 132 };
struct Chapter { const char* title; int first, rooms; };
static const Chapter LIST[CHAPTERS] = {
    { "PANEL 1", 1, 12 }, { "PANEL 2", 13, 12 }, { "PANEL 3", 25, 12 }, { "PANEL 4", 37, 10 }, { "PANEL 5", 47, 8 },
    { "PANEL 6", 55, 8 }, { "PANEL 7", 63, 8 }, { "PANEL 8", 71, 8 }, { "PANEL 9", 79, 8 }, { "PANEL 12", 103, 8 },
};

struct Label { const char* font; const char* path; };
static const Label LABELS[] = {
    { "title", PAGE "/TEXT/BLUEPRINT" }, { "note", PAGE "/TEXT/BLUEPRINT/Mount Holly Estate" }, { "day", PAGE "/TEXT/DAY NUMBER" },
    { "back", PAGE "/TEXT/<< (main menu)/Shortcut/Button Shortcut (history_menu)/<< (main menu)_1" }, { "sign", PAGE "/Arrow" },
    { "button", PAGE "/TEXT/MoonStars/TEXT - call it a day" }, { "counter", PAGE "/Standard Items/top items/Steps #" },
    { "serif", DIRECTORY "/Mt Holly" }, { "modern", DIRECTORY "/DIRECTORY" }, { "data", HISTORY "/TEXT/Stats Anchor/Stats positionable/Data - Total Rooms" },
};

void o_1f68620(S*);
void keep_pace();
void keep_graphics();

static std::deque<std::string> answers;

static std::string picture(Thing texture) { return quoted(texture && alive(texture) ? pictures::of(texture) : ""); }

static std::string item_picture(Thing item)
{
    Thing mesh = call(call(item, "GetComponent", type_of(type("MeshFilter", "UnityEngine"))), "get_sharedMesh");
    Thing material = call(call(item, "GetComponent", type_of(type("MeshRenderer", "UnityEngine"))), "get_sharedMaterial");
    return quoted(pictures::shape(mesh, call(material, "get_mainTexture"), "item " + layout::item_name(text(call(item, "get_name")))));
}

static void cut_pictures()
{
    pictures::cut("blueprintatlas", "sheet", 11.4f, 1046.3f, 1100.5f, 1000.5f);
    pictures::cut("blueprintatlas", "edge", 1741.8f, 1046.3f, 48.2f, 1000.5f);
    pictures::cut("blueprintatlas", "paper", 1058.2f, 1240.9f, 489.1f, 71.9f);
    pictures::cut("blueprintatlas", "box", 1060, 1490, 650, 285);
    pictures::cut("blueprintatlas", "thin", 925, 1805, 540, 105);
    pictures::cut("blueprintatlas", "dusk", 1106.3f, 1152.6f, 590, 284.7f);
    pictures::cut("ui-atlas", "counter0", 2.7f, 15.2f, 129.4f, 129.4f);
    pictures::cut("ui-atlas", "counter1", 123.5f, 22.7f, 102.6f, 102.6f);
    pictures::cut("ui-atlas", "counter2", 236.1f, 22.7f, 102.6f, 102.6f);
    pictures::cut("ui-atlas", "counter3", 343, 25.2f, 102.6f, 102.6f);
    pictures::cut("ui-atlas", "counter4", 1229.4f, .6f, 132.1f, 132.1f);
    pictures::cut("ui-atlas", "counter6", 578.2f, 11.1f, 129.4f, 129.4f);
}

static bool loaded()
{
    for (const Label& one : LABELS)
        if (!house::at(one.path)) return false;
    return true;
}

static std::string setup()
{
    cut_pictures();
    Thing sign = house::shaped(DIRECTORY, "DIRECTORY"), allowance = house::at(PAGE "/Standard Items/Just Allowance/alloance icon");
    const auto cut_out = [](Thing thing, const char* sheet, const char* name, int largest) {
        Thing material = call(call(thing, "GetComponent", type_of(type("MeshRenderer", "UnityEngine"))), "get_sharedMaterial");
        Thing mesh = call(call(thing, "GetComponent", type_of(type("MeshFilter", "UnityEngine"))), "get_sharedMesh");
        pictures::shape(mesh, call(material, "GetTexture", words(sheet)), name, largest);
    };
    cut_out(sign, "_ColorTex", "plaque", PLAQUE);
    cut_out(allowance, "_MainTex", "counter5", ICON);
    std::vector<std::string> titles;
    for (const Chapter& one : LIST) titles.push_back(quoted(text(call(house::part(std::string(DIRECTORY "/Panels/") + one.title + "/TEXT", "TMP_Text", "TMPro"), "get_text"))));
    std::vector<std::pair<const char*, std::string>> fonts;
    for (const Label& one : LABELS) fonts.push_back({ one.font, sketch::font(one.path) });
    return object({ { "titles", row(titles) }, { "fonts", object(fonts) } });
}

static std::string blueprint()
{
    std::vector<std::string> rooms, counters, items;
    for (int k = 0; k < house::TILES; k++) rooms.push_back(picture(house::room(k)));
    for (int k = 0; k < house::COUNTERS; k++)
    {
        const house::Counter one = house::counter(k);
        counters.push_back(one.shown ? quoted(one.number) : "null");
    }
    for (Thing item : house::items()) items.push_back(item_picture(item));
    const house::Plan plan = house::plan();
    return object({ { "day", quoted(house::day()) }, { "days", std::to_string(house::days()) }, { "rooms", row(rooms) }, { "outer", picture(house::outer_room()) }, { "counters", row(counters) }, { "items", row(items) },
        { "plan", plan.picture ? object({ { "picture", picture(plan.picture) }, { "tile", std::to_string(layout::tile_at(plan.x, plan.z)) }, { "turned", number(plan.turned) } }) : "null" } });
}

static const char* const POP_UP = "/UI OVERLAY CAM/BLESSING TEXT POP UP/";
static const char* const SIGILS[] = { "ORINDA ARIES", "FENN ARIES", "ARCH ARIES", "ERAJA", "CORA RICA", "MORA JAI", "VERRA", "NUANCE" };
static const char* const ADDITIONS[] = { "West Path", "Gemstone Cavern", "Apple Orchard", "Blackbridge Grotto", "Blue Tents", "Satellite Dish" };
static const char* const CHESS[] = { "PAWN", "KNIGHT", "BISHOP", "ROOK", "QUEEN", "KING" };

static std::string seen(const std::string& path, bool boxes = false) { return sketch::view(house::parts(PAGE + path, boxes), house::eye()); }

static std::string blessing(const house::Marks& now)
{
    std::vector<Thing> parts = house::parts(PAGE "/BLESSING MENU/Blessing Default");
    for (Thing one : house::parts(PAGE "/BLESSING MENU/The Blessings/" + now.blessing + "/Blessing Title")) parts.push_back(one);
    return sketch::view(parts, house::eye(), { { "TIME NUMBER", std::to_string(now.days) } });
}

static std::string curse(const house::Marks& now)
{
    std::vector<Thing> parts;
    for (Thing one : house::parts(PAGE "/CURSE/Blessing Default (1)", true))
        if (const std::string name = text(call(call(one, "get_gameObject"), "get_name")); name != "Small Box" && name.rfind("TIME", 0)) parts.push_back(one);
    if (now.blessing == "Curse")
        for (Thing one : house::parts(PAGE "/CURSE/Blessing Default (1)/Small Box", true)) parts.push_back(one);
    return sketch::view(parts, house::eye(), { { "TIME NUMBER", std::to_string(now.days) } });
}

static std::string same(const house::Marks& now)
{
    std::string all = now.blessing + "|" + now.experiment;
    for (const int one : { now.days, now.letters, now.chess, now.dares, (int)now.cursed }) all += "|" + std::to_string(one);
    for (const std::vector<int>& some : { now.sigils, now.additions })
    {
        all += "|";
        for (const int one : some) all += std::to_string(one);
    }
    return all;
}

static std::string marked(const house::Marks& now)
{
    const layout::Curse cursed = layout::curse(now.blessing, now.cursed);
    const bool blessed = cursed != layout::CURSED && house::at(POP_UP + now.blessing);
    std::vector<std::string> sigils, additions;
    for (const int one : now.sigils) sigils.push_back(seen(std::string("/SIGILS/sigils container/") + SIGILS[one]));
    for (const int one : now.additions) additions.push_back(seen(std::string("/PERMANENT ADDITIONS/6/") + ADDITIONS[one] + " Icon"));
    return object({ { "letters", std::to_string(now.letters) }, { "letter", now.letters ? seen("/RED ENVELOPES/Envelope 1") : "null" }, { "sigils", row(sigils) }, { "additions", row(additions) }, { "sign", additions.empty() ? "null" : seen("/PERMANENT ADDITIONS/TEXT") },
        { "chess", now.chess >= 1 && now.chess <= 6 ? seen(std::string("/CHESS/") + CHESS[now.chess - 1]) : "null" }, { "blessing", blessed ? blessing(now) : "null" },
        { "curse", cursed == layout::CURSED ? curse(now) : "null" }, { "cursedToo", cursed == layout::CURSED_TOO ? seen("/CURSE mini", true) : "null" },
        { "note", now.experiment.empty() ? "null" : seen("/EXPERIMENT MENU/Post It Note") }, { "dares", now.dares ? seen("/DARES/DARE LIST open/paper/Controller (dare)/Intro Text") : "null" } });
}

static std::string dares(const house::Marks& now)
{
    std::vector<Thing> parts;
    for (Thing one : house::parts(now.dares > 4 ? PAGE "/DARES/DARE LIST BIG/5 to 8" : PAGE "/DARES/DARE LIST BIG/JUST 4"))
        if (layout::dare_shown(text(call(call(one, "get_gameObject"), "get_name")), now.dares)) parts.push_back(one);
    return sketch::view(parts, house::eye());
}

static std::string blessing_text(const house::Marks& now) { return sketch::view(house::parts(POP_UP + now.blessing), house::lens()); }

static std::string chapter(int which)
{
    std::vector<std::string> rooms;
    for (int k = 0; k < LIST[which].rooms; k++)
    {
        const int number = LIST[which].first + k;
        rooms.push_back(house::known(number) ? picture(house::plan_of(number)) : "null");
    }
    bool outer = false;
    for (int k = 0; k < LIST[OUTER_ROOMS].rooms; k++) outer |= house::known(LIST[OUTER_ROOMS].first + k);
    return object({ { "chapter", std::to_string(which) }, { "first", std::to_string(LIST[which].first) }, { "outer", outer ? "true" : "false" }, { "rooms", row(rooms) } });
}

static std::string past(int day)
{
    std::vector<std::string> rooms, counts;
    for (int k = 0; k < house::TILES; k++) rooms.push_back(picture(house::plan_in_history(house::recorded(day, house::FIRST_ROOM + k))));
    for (int k = 0; k < COUNTS; k++) counts.push_back(std::to_string(house::recorded(day, FIRST_COUNT + k)));
    return object({ { "day", std::to_string(day) }, { "name", quoted(house::name_in_history(day)) }, { "counts", row(counts) }, { "rooms", row(rooms) }, { "empty", picture(house::plan_in_history(house::EMPTY)) }, { "house", sketch::building(house::building(day)) } });
}

static house::Player was;

static void answer(const std::string& wish, std::string& said, std::string& marks)
{
    int which;
    if (wish == "hello")
    {
        said.clear();
        marks.clear();
        was = {};
        answers = { object({ { "setup", setup() } }) };
    }
    if (sscanf(wish.c_str(), "item %d", &which) == 1)
        if (const std::vector<Thing> all = house::items(); which < (int)all.size()) answers.push_back(object({ { "item", std::to_string(which) }, { "about", sketch::item(house::about(all[which]), house::eye()) } }));
    if (wish == "dares") answers.push_back(object({ { "sheet", object({ { "kind", quoted("dares") }, { "view", dares(house::marks()) } }) } }));
    if (wish == "blessing") answers.push_back(object({ { "sheet", object({ { "kind", quoted("blessing") }, { "view", blessing_text(house::marks()) } }) } }));
    if (sscanf(wish.c_str(), "chapter %d", &which) == 1 && which < CHAPTERS) answers.push_back(object({ { "directory", chapter(which) } }));
    if (sscanf(wish.c_str(), "day %d", &which) == 1 && which < house::days()) answers.push_back(object({ { "past", past(which) } }));
}

static void point()
{
    const house::Player now = house::player();
    if (fabsf(now.x - was.x) + fabsf(now.z - was.z) < .2f && fabsf(now.facing - was.facing) < 6) return;
    was = now;
    page::say(object({ { "me", row({ number(now.x), number(now.z), number(now.facing), std::to_string(layout::tile_at(now.x, now.z)) }) } }));
}

static void companion()
{
    static std::string said, marks;
    static int frame;
    static bool open;
    static std::chrono::steady_clock::time_point next;
    const bool look = ++frame % LOOK == 0;
    if (look)
    {
        keep_pace();
        keep_graphics();
    }
    if (!page::open()) return;
    if (look) open = house::open() && loaded();
    if (!open || !house::inside()) return;
    std::string wish;
    while (page::hear(wish)) answer(wish, said, marks);
    const auto now = std::chrono::steady_clock::now();
    if (now >= next)
    {
        point();
        next = now + std::chrono::milliseconds(ARROW);
    }
    if (pictures::working()) return;
    for (const std::string& one : answers) page::say(one);
    answers.clear();
    if (!look) return;
    if (marks.empty() || frame % MARKS == 0)
    {
        const house::Marks now = house::marks();
        if (const std::string all = same(now); all != marks)
        {
            marks = all;
            answers.push_back(object({ { "marks", marked(now) } }));
        }
    }
    const std::string news = object({ { "blueprint", blueprint() } });
    if (news == said) return;
    said = news;
    answers.push_back(news);
}

void g_1f68620(S* s)
{
    o_1f68620(s);
    companion();
}
