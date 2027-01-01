#include "buttons.h"
#include "game.h"

static const float CHECK_EVERY = 1;

static std::string layout(int south, int east, int west, int north)
{
    auto button = [](const char* name, int bit) { return "{\"name\": \"" + std::string(name) + "\", \"bit\": " + std::to_string(bit) + "}"; };
    return "{\"name\": \"Buttons\", \"extend\": \"AndroidPad\", \"controls\": [" + button("buttonSouth", south) + ", " + button("buttonEast", east)
        + ", " + button("buttonWest", west) + ", " + button("buttonNorth", north) + "]}";
}

void buttons::update()
{
    static float next;
    static std::string used = "xbox";
    const float now = game::ask<float>(game::type("Time", "UnityEngine"), "get_unscaledTime");
    if (now < next) return;
    next = now + CHECK_EVERY;
    const std::string wanted = game::setting("controls");
    if (wanted == used) return;
    used = wanted;
    const std::string json = wanted == "switch" ? layout(97, 96, 100, 99) : layout(96, 97, 99, 100);
    game::ask<void>(game::type("InputSystem", "UnityEngine.InputSystem"), "RegisterLayoutOverride", game::words(json), game::words("Buttons"));
}
