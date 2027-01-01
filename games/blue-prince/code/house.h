#pragma once
#include "game.h"
#include "layout.h"
#include "sketch.h"

namespace house
{
enum { COLUMNS = layout::COLUMNS, ROWS = layout::ROWS, TILES = COLUMNS * ROWS, COUNTERS = 7, FIRST_ROOM = 10, EMPTY = 166 };
struct Player { float x, z, facing; };
struct Counter { bool shown; std::string number; };
struct Marks
{
    std::string blessing, experiment;
    int days, letters, chess, dares;
    bool cursed;
    std::vector<int> sigils, additions;
};
struct Plan { game::Thing picture; float x, z, turned; };

game::Thing at(const std::string& path);
game::Thing part(const std::string& path, const char* kind, const char* space = "UnityEngine");
bool open();
bool inside();
game::Thing shaped(const std::string& path, const char* mesh);
game::Thing room(int tile);
game::Thing outer_room();
Plan plan();
Player player();
std::string day();
Counter counter(int which);
Marks marks();
std::vector<game::Thing> parts(const std::string& path, bool boxes = false);
std::vector<game::Thing> items();
sketch::Spot eye();
sketch::Spot lens();
std::vector<game::Thing> about(game::Thing item);
bool known(int number);
game::Thing plan_of(int number);
int days();
int recorded(int day, int place);
std::string name_in_history(int day);
game::Thing plan_in_history(int place);
std::vector<sketch::Piece> building(int day);
}
