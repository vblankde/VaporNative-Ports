#include "rooms.h"
#include "house.h"

using namespace game;
using namespace draw;

#define PAGE "/UI OVERLAY CAM/PAUSE/DIRECTORY"

struct Chapter { const char* title; int first, rooms; };
enum { ACROSS = 3, CHAPTERS = 10, OUTER_ROOMS = CHAPTERS - 1 };
static const Chapter LIST[CHAPTERS] = {
    { "PANEL 1", 1, 12 }, { "PANEL 2", 13, 12 }, { "PANEL 3", 25, 12 }, { "PANEL 4", 37, 10 }, { "PANEL 5", 47, 8 },
    { "PANEL 6", 55, 8 }, { "PANEL 7", 63, 8 }, { "PANEL 8", 71, 8 }, { "PANEL 9", 79, 8 }, { "PANEL 12", 103, 8 },
};
static const Color NIGHT = { .03f, .04f, .055f, 1 }, EDGE = { .06f, .09f, .12f, 1 }, STRIP = { .6f, .68f, .73f, 1 }, LIT = { .85f, .95f, 1, 1 };
static const Area PLAQUE = { 24, 60, 440, 960 };
static Thing under, changing;
static int chapter;
static bool stale;

static Thing like(const std::string& path) { return house::part(PAGE + path, "TMP_Text", "TMPro"); }

static Area strip(int row) { return { 54, 240 + row * 57.8f, 377, 38 }; }
static Area card(int k) { return { 490 + k % ACROSS * 246.0f, 54 + k / ACROSS * 246.0f, 234, 234 }; }
static const Area LEAVE = { 54, 924, 377, 38 };

static bool listed(int which)
{
    if (which != OUTER_ROOMS) return true;
    for (int k = 0; k < LIST[which].rooms; k++)
        if (house::known(LIST[which].first + k)) return true;
    return false;
}

static void line(Area at, const char* panel, bool lit)
{
    block(changing, at, lit ? LIT : STRIP);
    Thing like = ::like(std::string("/directory/Panels/") + panel + "/TEXT");
    words(changing, { at.x + 14, at.y, at.wide - 60, at.high }, like, 30, text(call(like, "get_text")), LEFT);
    if (lit) words(changing, { at.x + at.wide - 46, at.y, 40, at.high }, ::like("/directory/Panels/PANEL 1/arrow"), 64, "0", MIDDLE);
}

static void room(int k)
{
    const int number = LIST[chapter].first + k;
    if (house::known(number))
    {
        picture(changing, card(k), house::plan_of(number));
        return;
    }
    block(changing, card(k), NIGHT);
    frame(changing, card(k), 17, EDGE);
    if (number > 46) return;
    const std::string digits = std::to_string(number);
    words(changing, card(k), like("/Slots/EMPTY SLOTS/8/TEXT"), 62, std::string(3 - digits.size(), '0') + digits);
}

void rooms::open()
{
    under = group(draw::back());
    block(under, { 0, 0, 1240, 1080 }, NIGHT);
    Thing sign = group(under);
    plain(sign, { (1240 - PLAQUE.high) / 2, (1080 - PLAQUE.wide) / 2, PLAQUE.high, PLAQUE.wide }, house::shaped(PAGE "/directory", "DIRECTORY"));
    turn(sign, -90);
    draw::move(sign, { PLAQUE.x + PLAQUE.wide / 2, PLAQUE.y + PLAQUE.high / 2 });
    changing = group(draw::front());
}

void rooms::show(bool on)
{
    draw::show(under, on);
    draw::show(changing, on);
    stale = on;
}

void rooms::update()
{
    if (!stale) return;
    stale = false;
    draw::clear(changing);
    call<void>(words(changing, { 54, 132, 377, 30 }, like("/directory/Mt Holly"), 19, "MOUNT HOLLY"), "set_characterSpacing", 50.0f);
    words(changing, { 44, 152, 397, 66 }, like("/directory/DIRECTORY"), 50, "DIRECTORY");
    for (int row = 0; row < CHAPTERS; row++)
        if (listed(row)) line(strip(row), LIST[row].title, row == chapter);
    line(LEAVE, "EXIT PANEL", false);
    for (int k = 0; k < LIST[chapter].rooms; k++) room(k);
    draw::refresh();
}

Page rooms::tapped(Point at)
{
    if (inside(LEAVE, at)) return Page::BLUEPRINT;
    for (int row = 0; row < CHAPTERS; row++)
        if (inside(strip(row), at) && listed(row) && row != chapter)
        {
            chapter = row;
            stale = true;
        }
    return Page::ROOMS;
}
