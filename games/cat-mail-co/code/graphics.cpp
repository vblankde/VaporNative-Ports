#include "graphics.h"
#include "translated.h"
#include "game.h"
#include <chrono>

using namespace game;

void o_23aa4e0(S*);

enum { LIGHT = 0, NOT_CHOSEN = -1 };

static int32_t chosen_by_game = NOT_CHOSEN;
static bool light;

static bool wants_light() { return setting("graphics") == "light"; }

void g_23aa4e0(S* s)
{
    chosen_by_game = (int32_t)s->r[1];
    light = wants_light();
    if (light) s->r[1] = LIGHT;
    o_23aa4e0(s);
}

static void switch_profile(Thing settings)
{
    Il2CppClass* quality = type("QualitySettings", "UnityEngine");
    ask<void>(quality, "SetQualityLevel", chosen_by_game, true);
    Thing profile = ask(quality, "get_renderPipeline");
    set(settings, "_renderPipeline", profile);
    set(settings, "_shadowDistanceBaseValue", call<float>(profile, "get_shadowDistance"));
    call<void>(settings, "SetUpscalingFilterActive", call<bool>(settings, "get_UpscalingFilter"));
    call<void>(profile, "set_msaaSampleCount", call<int32_t>(settings, "get_AntiAliasing"));
    call<void>(settings, "UpdateVSync");
}

void graphics::update()
{
    static std::chrono::steady_clock::time_point next;
    const auto now = std::chrono::steady_clock::now();
    if (chosen_by_game == NOT_CHOSEN || now < next) return;
    next = now + std::chrono::seconds(1);
    if (wants_light() == light) return;
    if (Thing settings = only("SettingsManager")) switch_profile(settings);
}
