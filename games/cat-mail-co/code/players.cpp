#include "translated.h"
#include "game.h"

void o_6d38b0(S*);

void g_6d38b0(S* s)
{
    game::call<bool>(game::get(game::only("NetworkedEntityManager"), "_networkedEntitiesServerSideDictionary"), "Remove", (uint32_t)s->r[2]);
    o_6d38b0(s);
}
