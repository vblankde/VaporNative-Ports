#include "../code/layout.h"
#include "check.h"

using namespace layout;

int main()
{
    CHECK(tile_at(35, 15) == 2);
    CHECK(tile_at(15, 15) == 0);
    CHECK(tile_at(55, 95) == 44);
    CHECK(tile_at(30.1f, 24) == 7);
    CHECK(tile_at(35, 6.5f) == 2);
    CHECK(tile_at(35, 3) == NONE);
    CHECK(tile_at(25, 6.5f) == NONE);
    CHECK(tile_at(65, 15) == NONE);
    CHECK(tile_at(35, 105) == NONE);

    CHECK(item_name("Shovel Icon(Clone)001") == "SHOVEL");
    CHECK(item_name("Lucky Rabbit's Foot Icon(Clone)001") == "RABBITS FOOT");
    CHECK(item_name("Key 46 Icon") == "SANCTUM KEY");
    CHECK(item_name("Salt Shaker Icon") == "SALT SHAKER");
    CHECK(item_name("Wind-Up Key Icon") == "WINDUP KEY");
    CHECK(room_name("PANTRY") == "PANTRY");
    CHECK(room_name("SERVANTS QUARTERS") == "SERVANT'S QUARTERS");

    CHECK(described("Description (2)", "Looks like it could be useful for digging"));
    CHECK(described("New Description (1)", "You will not lose"));
    CHECK(described("Gold Icon (1)", ""));
    CHECK(described("gold icon", ""));
    CHECK(described("10 (3)", "1"));
    CHECK(!described("Description (5)", "j"));
    CHECK(!described("nonDescription (3)", "are more common today"));
    CHECK(!described("First Letter (4)", "C"));
    CHECK(!described("Prescription (2)", "A SMALL"));
    CHECK(!described("OUT_Shovel", ""));

    CHECK(closer("\n\nOnce\nper day\n\n\n\nTomorrow\n") == "Once\nper day\n\nTomorrow");
    CHECK(closer("Once per day") == "Once per day");
    CHECK(closer("").empty());

    CHECK(decorative("shadow (1)"));
    CHECK(decorative("BackDrop (2)"));
    CHECK(decorative("FRAME TEMPLATE (2)"));
    CHECK(!decorative("Monk Art"));

    CHECK(dare_shown("DARE 6", 6));
    CHECK(!dare_shown("DARE 7", 6));
    CHECK(!dare_shown("list 8", 7));
    CHECK(dare_shown("DARE LIST", 1));
    CHECK(dare_shown("Intro Text", 1));

    CHECK(curse("Curse", false) == CURSED);
    CHECK(curse(" ", true) == CURSED);
    CHECK(curse("", true) == CURSED);
    CHECK(curse("Monk", true) == CURSED_TOO);
    CHECK(curse("Monk", false) == NO_CURSE);
    CHECK(curse(" ", false) == NO_CURSE);
    return finished();
}
