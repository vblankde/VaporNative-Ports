#include "translated.h"
#include "game.h"
#include "buttons.h"
#include "graphics.h"
#include <math.h>

void companion();
void o_659540(S*);

void g_47b870(S* s) { s->x[0].d[0] = fmod(s->x[0].d[0], s->x[1].d[0]); }
void g_1f83730(S*) {}

static void keep_a_mouse()
{
    game::Thing none = 0;
    if (!game::ask(game::type("Mouse", "UnityEngine.InputSystem"), "get_current"))
        game::ask(game::type("InputSystem", "UnityEngine.InputSystem"), "AddDevice", game::words("Mouse"), none, none);
}

void g_659540(S* s)
{
    keep_a_mouse();
    buttons::update();
    graphics::update();
    o_659540(s);
    companion();
}
