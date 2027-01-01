#pragma once
#include "game.h"

namespace pictures
{
enum { LARGEST = 320 };

std::string of(game::Thing texture, int largest = LARGEST);
std::string shape(game::Thing mesh, game::Thing texture, const std::string& name, int largest = LARGEST);
void cut(const char* texture, const char* name, float x, float y, float width, float height);
bool working();
}
