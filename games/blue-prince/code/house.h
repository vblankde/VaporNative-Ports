#pragma once
#include "game.h"

namespace house
{
enum { COLUMNS = 5, ROWS = 9, TILES = COLUMNS * ROWS, COUNTERS = 4 };
struct Player { float x, z, facing; };
struct Plan { game::Thing picture; float x, z, turned; };

game::Thing at(const std::string& path);
game::Thing part(const std::string& path, const char* kind, const char* space = "UnityEngine");
bool open();
game::Thing shaped(const std::string& path, const char* mesh);
game::Thing map();
game::Thing room(int tile);
game::Thing outer_room();
Plan plan();
std::string looks();
Player player();
std::string day();
std::string counter(int which);
std::vector<game::Thing> items();
std::string about(game::Thing item);
bool known(int number);
game::Thing plan_of(int number);
int days();
int recorded(int day, int place);
std::string name_in_history(int day);
game::Thing plan_in_history(int place);
}
