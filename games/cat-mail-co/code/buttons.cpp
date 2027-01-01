#include "buttons.h"
#include "game.h"
#include "translated.h"

void o_1c13090(S*);
void o_2566d90(S*);
void o_64df50(S*);
void o_673bc0(S*);

static bool as_on_xbox()
{
    static const bool chosen = game::setting("controls") == "xbox";
    return chosen;
}

static std::string layout(int south, int east, int west, int north)
{
    auto button = [](const char* name, int bit) { return "{\"name\": \"" + std::string(name) + "\", \"bit\": " + std::to_string(bit) + "}"; };
    return "{\"name\": \"Buttons\", \"extend\": \"AndroidPad\", \"controls\": [" + button("buttonSouth", south) + ", " + button("buttonEast", east)
        + ", " + button("buttonWest", west) + ", " + button("buttonNorth", north) + "]}";
}

static std::string swapped(std::string text)
{
    static const char* const pairs[][2] = { { "buttonSouth", "buttonEast" }, { "buttonEast", "buttonSouth" }, { "buttonWest", "buttonNorth" }, { "buttonNorth", "buttonWest" } };
    for (auto& pair : pairs)
    {
        const size_t at = text.find(pair[0]);
        if (at != std::string::npos) return text.replace(at, strlen(pair[0]), pair[1]);
    }
    return text;
}

static game::Thing dots(const std::string& button)
{
    for (game::Thing one : game::array(game::property(game::property(game::only("InputManager"), "GenericControllerDevice"), "LinkedInputData")))
        if (game::text(game::property(one, "Name")) == "<Gamepad>/" + button) return game::property(one, "InputSprite");
    return 0;
}

static std::string played_by_place(const std::string& actions)
{
    static const std::string button = "<Gamepad>/button", action = "\"action\"";
    std::string moved;
    size_t done = 0;
    for (size_t at; (at = actions.find(button, done)) != std::string::npos;)
    {
        const size_t end = actions.find('"', at);
        const size_t start = actions.find('"', actions.find(action, end) + action.size()) + 1;
        const std::string name = actions.substr(start, actions.find('"', start) - start);
        const std::string path = actions.substr(at, end - at);
        moved += actions.substr(done, at - done) + (name == "Back" || name == "ContinueCinematic" ? path : swapped(path));
        done = end;
    }
    return moved + actions.substr(done);
}

void buttons::update()
{
    static bool done;
    if (done || !as_on_xbox()) return;
    done = true;
    game::ask<void>(game::type("InputSystem", "UnityEngine.InputSystem"), "RegisterLayoutOverride", game::words(layout(97, 96, 100, 99)), game::words("Buttons"));
}

void g_1c13090(S* s)
{
    if (!as_on_xbox()) s->r[1] = (uint64_t)game::words(played_by_place(game::text((game::Thing)s->r[1])));
    o_1c13090(s);
}

void g_673bc0(S* s)
{
    if (s->r[2] && !as_on_xbox()) s->r[2] = (uint64_t)game::words(swapped(game::text((game::Thing)s->r[2])));
    o_673bc0(s);
}

void g_2566d90(S* s)
{
    game::Thing image = (game::Thing)s->r[1];
    game::Thing sprite = game::get(image, "m_Sprite");
    const std::string name = game::alive(sprite) ? game::text(game::call(sprite, "get_name")) : "";
    const char* button = name == "Xbox-ButtonB-Filled@8x" ? "buttonEast" : name == "Xbox-ButtonY-Filled@8x" ? "buttonNorth" : 0;
    if (button) game::call<void>(image, "set_overrideSprite", as_on_xbox() ? dots(button) : 0);
    o_2566d90(s);
}

void g_64df50(S* s)
{
    game::Thing label = (game::Thing)s->r[2];
    o_64df50(s);
    if (as_on_xbox()) game::call<void>(label, "set_text", game::words(swapped(game::text(game::call(label, "get_text")))));
}
