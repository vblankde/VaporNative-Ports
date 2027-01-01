#pragma once
#include "draw.h"

enum class Page { BLUEPRINT, ROOMS, DAYS };

namespace blueprint
{
void open();
void show(bool on);
void update();
Page tapped(draw::Point at);
}
