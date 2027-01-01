#pragma once
#include <cstdint>

struct Resolution { int32_t width, height; uint32_t rate, per; };

Resolution panel();
