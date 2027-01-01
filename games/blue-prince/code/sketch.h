#pragma once
#include "game.h"
#include <map>

namespace sketch
{
struct Spot { float x, y, z; };
struct Piece { game::Thing mesh, texture, place; };

std::string font(const std::string& label);
std::string item(const std::vector<game::Thing>& parts, Spot eye);
std::string view(const std::vector<game::Thing>& parts, Spot eye, const std::map<std::string, std::string>& changed = {});
game::Thing sheet(game::Thing material);
std::string building(const std::vector<Piece>& pieces);
}
