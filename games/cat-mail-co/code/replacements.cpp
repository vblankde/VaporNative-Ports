#include "translated.h"
#include <math.h>

enum { RCX = 1, RSP = 4, R9 = 9, PLAYER = 1 };
void o_6dc830(S*);
void g_6e0d00(S*);

void g_47b870(S* s) { s->x[0].d[0] = fmod(s->x[0].d[0], s->x[1].d[0]); }
void g_1f83730(S*) {}
void g_6dc830(S* s)
{
    if (!*(uint64_t*)(s->r[RCX] + 0x10)) return o_6dc830(s);
    const uint64_t* excluded = (const uint64_t*)s->r[R9];
    if ((excluded[0] & 1) && excluded[1] == PLAYER) return;
    s->r[R9] = PLAYER;
    *(uint64_t*)(s->r[RSP] + 0x30) = 0;
    g_6e0d00(s);
}
