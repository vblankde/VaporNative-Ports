#include "stick.h"
#include "cursor.h"
#include "translated.h"
#include "game.h"

void o_6cdcc0(S*);
void o_6d6170(S*);
void o_6d6b40(S*);

enum { GAMEPAD = 1, STICKS = 3 };
struct Way { float x, y; };

static const float TUNED_FOR = 60;
static const char* const WAYS[STICKS] = { "<LookValueRaw>k__BackingField", "<LookValue>k__BackingField", "<RotateParcelValueRaw>k__BackingField" };

float stick::pace() { return game::ask<float>(game::type("Time", "UnityEngine"), "get_deltaTime") * TUNED_FOR; }

namespace
{
class Paced
{
public:
    Paced()
    {
        const float pace = stick::pace();
        for (int k = 0; k < STICKS; k++)
        {
            held[k] = game::get<Way>(input, WAYS[k]);
            game::set(input, WAYS[k], Way { held[k].x * pace, held[k].y * pace });
        }
    }
    ~Paced() { for (int k = 0; k < STICKS; k++) game::set(input, WAYS[k], held[k]); }

private:
    game::Thing input = game::only("InputManager");
    Way held[STICKS];
};
}

static void at_any_frame_rate(void (*original)(S*), S* s)
{
    game::Thing input = game::only("InputManager");
    if (!input || game::property<int32_t>(input, "CurrentControlScheme") != GAMEPAD) return original(s);
    Paced paced;
    original(s);
}

void g_6cdcc0(S* s) { at_any_frame_rate(o_6cdcc0, s); }
void g_6d6170(S* s) { at_any_frame_rate(o_6d6170, s); }
void g_6d6b40(S* s)
{
    game::Thing player = (game::Thing)s->r[1];
    at_any_frame_rate(o_6d6b40, s);
    cursor::update(player);
}
