#pragma once
#include "game.h"

namespace draw
{
struct Point { float x, y; };
struct Area { float x, y, wide, high; };
inline bool inside(Area area, Point at) { return at.x >= area.x && at.y >= area.y && at.x < area.x + area.wide && at.y < area.y + area.high; }
struct Color { float r, g, b, a; };
enum Side { LEFT = 513, CENTER = 514, RIGHT = 516, MIDDLE = 4128 };

void open(game::Thing map);
void refresh();
void settle();
void map(bool on);

game::Thing back();
game::Thing front();
game::Thing group(game::Thing in);
void clear(game::Thing group);
void show(game::Thing group, bool on);
game::Thing picture(game::Thing in, Area at, game::Thing texture, Area part = { 0, 0, 1, 1 });
game::Thing block(game::Thing in, Area at, Color color);
void frame(game::Thing in, Area at, float line, Color color);
game::Thing shape(game::Thing in, Area at, game::Thing original, bool bright = false, float strength = 1);
game::Thing plain(game::Thing in, Area at, game::Thing original);
game::Thing words(game::Thing in, Area at, game::Thing like, float size, const std::string& text, Side side = CENTER);
game::Thing find(const char* picture);
void turn(game::Thing thing, float degrees);
void move(game::Thing thing, Point middle);
}
