#pragma once
#include "game.h"

namespace pictures
{
std::string of(game::Thing sprite);
void cut(const char* texture, const char* name, int x, int y, int width, int height);
void font(const char* called, const char* name);
bool working();
}
