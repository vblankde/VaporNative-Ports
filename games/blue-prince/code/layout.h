#pragma once
#include <string>

namespace layout
{
enum { NONE = -1, COLUMNS = 5, ROWS = 9 };
struct Spot { float x, y; };
struct Box { float x, y, wide, high; };
struct Grid { int across; float wide, high; };

int tile_at(float east, float north);
int tile_tapped(Box map, Spot at);
Grid grid(int count, float wide, float high);
int item_tapped(Box box, int count, Spot at);
std::string item_name(const std::string& icon);
bool described(const std::string& part, const std::string& words);
std::string closer(const std::string& words);
std::string sized(const std::string& words, float factor);
std::string room_name(const std::string& listed);
}
