#include "translated.h"
#include "game.h"
#include <chrono>

using namespace game;

void keep_graphics()
{
    static std::chrono::steady_clock::time_point next;
    static int32_t full = 0;
    const auto now = std::chrono::steady_clock::now();
    if (now < next) return;
    next = now + std::chrono::seconds(1);
    Il2CppClass* quality = type("QualitySettings", "UnityEngine");
    const int32_t smooth = ask<int32_t>(quality, "get_antiAliasing");
    if (setting("graphics") == "light")
    {
        if (!smooth) return;
        full = smooth;
        ask<void>(quality, "set_antiAliasing", (int32_t)0);
    }
    else if (full)
    {
        if (!smooth) ask<void>(quality, "set_antiAliasing", full);
        full = 0;
    }
}
