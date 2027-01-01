#pragma once
#include <string>

namespace layout
{
enum { NONE = -1, COLUMNS = 5, ROWS = 9 };

int tile_at(float east, float north);
std::string item_name(const std::string& icon);
bool described(const std::string& part, const std::string& words);
std::string closer(const std::string& words);
std::string room_name(const std::string& listed);
}
