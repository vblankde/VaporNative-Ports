#pragma once

namespace second
{
enum { WIDE = 1240, HIGH = 1080, INDEX = 1 };
struct Touch { int finger, phase; float x, y; };

bool connected();
bool touched(Touch& touch);
}
