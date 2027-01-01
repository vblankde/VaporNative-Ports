#include "days.h"
#include "house.h"

using namespace game;
using namespace draw;

#define PAGE "/UI OVERLAY CAM/END OF DAY | HISTORY"

enum { FIRST_COUNT = 4, COUNTS = 4, EMPTY = 166 };
static const Color DUSK = { .1f, .14f, .2f, .5f }, LINE = { .85f, .9f, .95f, .8f }, DASH = { .8f, .9f, 1, .55f };
static const float CELL = 102, LEFT_EDGE = 676, TOP = 104, GAP = 2;
static const float LARGEST = 83;
static const Area HOUSE = { 36, 90, 580, 280 };
static const Area EARLIER = { 720, 24, 80, 60 }, LATER = { 1060, 24, 80, 60 }, TITLE = { 800, 14, 260, 80 };
static const char* const NAMES[] = { "Total Rooms:", "Rank Reached:", "Steps Taken:", "Items Found:" };
static Thing under, changing;
static int day;
static bool stale;

static Thing like(const char* path) { return house::part(std::string(PAGE) + path, "TMP_Text", "TMPro"); }

void days::open()
{
    under = group(draw::back());
    picture(under, { 0, 0, 1240, 1080 }, draw::find("blueprintatlas"), { .5402f, .2982f, .2881f, .139f });
    block(under, { 0, 0, 1240, 1080 }, DUSK);
    block(under, { 0, 493, 652, 2 }, LINE);
    block(under, { 0, 784, 652, 2 }, LINE);
    changing = group(draw::front());
}

void days::show(bool on)
{
    draw::show(under, on);
    draw::show(changing, on);
    if (on) day = house::days() - 1;
    stale = on;
}

static void room(int place, Area at)
{
    const int plan = house::recorded(day, place);
    picture(changing, at, house::plan_in_history(plan));
    if (plan == EMPTY) frame(changing, at, 1.5f, DASH);
}

void days::update()
{
    if (!stale) return;
    stale = false;
    draw::clear(changing);
    words(changing, TITLE, like("/House History Only/Day Number HH"), 62, day ? "Day " + std::to_string(day + 1) : "Day One");
    if (day) words(changing, EARLIER, like("/House History Only/<<"), 62, "<<");
    words(changing, LATER, like("/House History Only/>>"), 62, ">>");
    for (int k = 0; k < house::TILES; k++)
        room(house::FIRST_ROOM + k, { LEFT_EDGE + k % house::COLUMNS * CELL + GAP, TOP + (house::ROWS - 1 - k / house::COLUMNS) * CELL + GAP, CELL - 2 * GAP, CELL - 2 * GAP });
    model(changing, HOUSE, LARGEST, house::building(day));
    words(changing, { 60, 380, 520, 70 }, like("/TEXT/Mt. Holly"), 50, "MT. HOLLY");
    words(changing, { 20, 438, 600, 50 }, like("/TEXT/Subtitle"), 42, house::name_in_history(day));
    for (int k = 0; k < COUNTS; k++)
    {
        words(changing, { 60, 526 + k * 45.0f, 310, 44 }, like("/TEXT/Stats Anchor/Stats positionable"), 30, NAMES[k], RIGHT);
        words(changing, { 400, 526 + k * 45.0f, 120, 44 }, like("/TEXT/Stats Anchor/Stats positionable/Data - Total Rooms"), 36, std::to_string(house::recorded(day, FIRST_COUNT + k)), LEFT);
    }
    draw::refresh();
}

Page days::tapped(Point at)
{
    if (inside(LATER, at) && ++day == house::days()) return Page::BLUEPRINT;
    if (inside(EARLIER, at) && day) day--;
    stale = true;
    return Page::DAYS;
}
