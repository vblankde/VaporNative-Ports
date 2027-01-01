#pragma once
#include <string>

namespace layout
{
enum { NONE = -1, COLUMNS = 5, ROWS = 9 };

enum Curse { NO_CURSE, CURSED, CURSED_TOO };

int tile_at(float east, float north);
std::string item_name(const std::string& icon);
bool described(const std::string& part, const std::string& words);
std::string closer(const std::string& words);
bool decorative(const std::string& part);
bool dare_shown(const std::string& part, int dares);
Curse curse(const std::string& blessing, bool always);
std::string room_name(const std::string& listed);
}
