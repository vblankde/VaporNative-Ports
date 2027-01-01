#include "translated.h"

static const int32_t ANDROID_INPUT = 7;
void o_422090(S*);

void g_422090(S* s)
{
    const uint64_t manager = s->r[1];
    o_422090(s);
    *(int32_t*)(manager + 0x40) = ANDROID_INPUT;
}
