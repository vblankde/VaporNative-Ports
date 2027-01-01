#include "blueprint.h"
#include "house.h"
#include "second.h"
#include <algorithm>
#include <cmath>

using namespace game;
using namespace draw;

#define PAGE "/UI OVERLAY CAM/MENU/Blue Print "

enum { NONE = -1, ENTRANCE = 2 };
static const Color LINE = { .87f, .91f, .94f, 1 }, THIN = { .73f, .81f, .89f, 1 }, WHITE = { 1, 1, 1, 1 }, SHADE = { .05f, .17f, .35f, .5f };
static const float ATLAS = 2048, CELL = 104.3f, GRID_LEFT = 115, GRID_TOP = 67, ROOM_SIZE = 10, FORWARD = 90, TILE_ONE = 15, FADED = .45f;
static const Area CARD = { 702, 152, 308, 308 }, BOX = { 702, 536, 466, 278 }, TEXT = { 722, 814, 426, 92 }, OUTER = { 722, 928, 92, 92 }, ROOMS = { 930, 934, 238, 82 }, BACK = { 1018, 72, 56, 50 }, DAY = { 1010, 50, 190, 90 };
static const Area ICONS[] = { { .0013f, .9294f, .0632f, .0632f }, { .0603f, .9388f, .0501f, .0501f }, { .1153f, .9388f, .0501f, .0501f }, { .1675f, .9376f, .0501f, .0501f } };
static Thing under, over, changing, moving, arrow;
static std::string shown;
static int chosen_room = NONE, chosen_item = NONE;

static Thing like(const char* path) { return house::part(std::string(PAGE) + path, "TMP_Text", "TMPro"); }

static Area cut(float x, float y, float wide, float high) { return { x / ATLAS, 1 - (y + high) / ATLAS, wide / ATLAS, high / ATLAS }; }

static Area sheet(Area page)
{
    const float scale = 1.0795f;
    return cut((page.x + 12.3f) / scale, (page.y + 1129.5f) / scale, page.wide / scale, page.high / scale);
}

static Area square(int tile)
{
    return { GRID_LEFT + tile % house::COLUMNS * CELL, GRID_TOP + (house::ROWS - 1 - tile / house::COLUMNS) * CELL, CELL, CELL };
}

static int tile_at(float x, float z)
{
    const int column = (int)lroundf((x - TILE_ONE) / ROOM_SIZE), row = (int)lroundf((z - TILE_ONE) / ROOM_SIZE);
    return column >= 0 && column < house::COLUMNS && row >= 0 && row < house::ROWS ? row * house::COLUMNS + column : NONE;
}

static void box(Thing in, Area at, float line, Color color)
{
    block(in, { at.x + 5, at.y + 7, at.wide, at.high }, SHADE);
    picture(in, at, draw::find("blueprintatlas"), line > 2 ? cut(1060, 1490, 650, 285) : cut(925, 1805, 540, 105));
    frame(in, at, line, color);
}

void blueprint::open()
{
    Thing atlas = draw::find("blueprintatlas");
    under = group(draw::back());
    over = group(draw::front());
    picture(under, { 0, 0, 1188, 1080 }, atlas, sheet({ 0, 0, 1188, 1080 }));
    picture(under, { 1188, 0, 52, 1080 }, atlas, sheet({ 1868, 0, 52, 1080 }));
    const float period = 77.6f;
    for (float y = 59; y < 1021; y += period)
    {
        const float high = std::min(period, 1021 - y);
        picture(under, { 660, y, 528, high }, atlas, sheet({ 1130, 210 + period - high, 528, high }));
    }
    block(over, { 683, 59, 2, 962 }, THIN);
    Thing estate = words(over, { 690, 61, 330, 30 }, like("/TEXT/BLUEPRINT/Mount Holly Estate"), 19, "MOUNT HOLLY ESTATE");
    call<void>(estate, "set_characterSpacing", 34.0f);
    words(over, { 690, 80, 330, 54 }, like("/TEXT/BLUEPRINT"), 47, "BLUEPRINT");
    words(over, BACK, like("/TEXT/<< (main menu)/Shortcut/Button Shortcut (history_menu)/<< (main menu)_1"), 62, "<<");
    words(over, { 704, 484, 330, 46 }, like("/TEXT/INVENTORY text"), 42, "INVENTORY", LEFT);
    box(over, BOX, 3, LINE);
    box(over, TEXT, 2, THIN);
    box(over, ROOMS, 3, LINE);
    words(over, ROOMS, like("/TEXT/MoonStars/TEXT - call it a day"), 23, "ROOM\nDIRECTORY");
    changing = group(draw::front());
    moving = group(draw::front());
    arrow = words(moving, { 0, 0, 60, 60 }, like("/Arrow"), 84, "9", MIDDLE);
    call<void>(arrow, "set_color", Color { .92f, 1, 0, 1 });
}

static void items()
{
    const std::vector<Thing> all = house::items();
    int across = 2;
    while (across * across < (int)all.size()) across++;
    const float wide = 444.0f / across, high = 260.0f / across;
    for (int k = 0; k < (int)all.size(); k++)
        shape(changing, { BOX.x + 18 + k % across * wide, BOX.y + 12 + k / across * high, wide - 14, high - 12 }, all[k], false, chosen_item == NONE || chosen_item == k ? 1 : FADED);
    if (chosen_item < (int)all.size() && chosen_item != NONE) words(changing, { TEXT.x + 10, TEXT.y, TEXT.wide - 20, TEXT.high }, like("/TEXT/INVENTORY INSPECT/Inventory Descriptions/SHOVEL/Text/GameObject/Description (2)"), 27, house::about(all[chosen_item]));
}

static void build(int here, const house::Plan& plan)
{
    draw::clear(changing);
    const int seen = house::room(chosen_room) ? chosen_room : here, target = plan.picture ? tile_at(plan.x, plan.z) : NONE;
    if (target != NONE)
    {
        turn(picture(changing, square(target), plan.picture), -plan.turned);
        frame(changing, square(target), 5, WHITE);
    }
    if (Thing room = plan.picture ? plan.picture : house::room(seen))
    {
        block(changing, { CARD.x + 5, CARD.y + 7, CARD.wide, CARD.high }, SHADE);
        picture(changing, CARD, room);
    }
    if (!plan.picture && seen == chosen_room && seen != NONE) frame(changing, square(seen), 5, WHITE);
    words(changing, { 1056, 62, 130, 60 }, like("/TEXT/DAY NUMBER"), 42, house::day());
    Thing icons = draw::find("ui-atlas");
    for (int k = 0; k < house::COUNTERS; k++)
    {
        picture(changing, { 1036, 160 + k * 74.0f, 56, 56 }, icons, ICONS[k]);
        words(changing, { 1106, 160 + k * 74.0f, 80, 56 }, like("/Standard Items/top items/Steps #"), 46, house::counter(k), LEFT);
    }
    if (Thing outer = house::outer_room()) picture(changing, OUTER, outer);
    items();
}

static bool move(const house::Player& player)
{
    static house::Player was;
    if (fabsf(player.x - was.x) + fabsf(player.z - was.z) < .2f && fabsf(player.facing - was.facing) < 6) return false;
    was = player;
    const float across = CELL / ROOM_SIZE;
    draw::move(arrow, { GRID_LEFT + CELL / 2 + (player.x - TILE_ONE) * across, GRID_TOP + (house::ROWS - .5f) * CELL - (player.z - TILE_ONE) * across });
    turn(arrow, FORWARD - player.facing);
    return true;
}

void blueprint::show(bool on)
{
    for (Thing part : { under, over, changing, moving }) draw::show(part, on);
    draw::map(on);
    shown.clear();
}

void blueprint::update()
{
    const house::Player player = house::player();
    const house::Plan plan = house::plan();
    static int here = ENTRANCE;
    const int now_at = tile_at(player.x, player.z);
    if (now_at != NONE) here = now_at;
    call<void>(call(arrow, "get_gameObject"), "SetActive", now_at != NONE);
    const std::string now = house::looks() + std::to_string(here) + " " + std::to_string(now_at) + " " + std::to_string(chosen_room) + " " + std::to_string(chosen_item) + " " + std::to_string((uintptr_t)plan.picture) + " " + std::to_string(tile_at(plan.x, plan.z));
    const bool moved = move(player);
    if (now != shown) build(here, plan);
    if (now != shown || moved) draw::refresh();
    shown = now;
}

Page blueprint::tapped(Point at)
{
    if (inside(ROOMS, at)) return Page::ROOMS;
    if (inside(DAY, at) && house::days() > 0) return Page::DAYS;
    const int tile = (house::ROWS - 1 - (int)((at.y - GRID_TOP) / CELL)) * house::COLUMNS + (int)((at.x - GRID_LEFT) / CELL);
    if (inside({ GRID_LEFT, GRID_TOP, house::COLUMNS * CELL, house::ROWS * CELL }, at)) chosen_room = house::room(tile) && tile != chosen_room ? tile : NONE;
    if (!inside(BOX, at)) return Page::BLUEPRINT;
    const int count = (int)house::items().size();
    int across = 2;
    while (across * across < count) across++;
    const int item = (int)((at.y - BOX.y) * across / BOX.high) * across + (int)((at.x - BOX.x) * across / BOX.wide);
    chosen_item = item < count && item != chosen_item ? item : NONE;
    return Page::BLUEPRINT;
}
