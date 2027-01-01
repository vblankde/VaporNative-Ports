#include "../code/layout.h"
#include "check.h"

using namespace layout;

int main()
{
    CHECK(tile_at(35, 15) == 2);
    CHECK(tile_at(15, 15) == 0);
    CHECK(tile_at(55, 95) == 44);
    CHECK(tile_at(30.1f, 24) == 7);
    CHECK(tile_at(35, 5) == NONE);
    CHECK(tile_at(65, 15) == NONE);
    CHECK(tile_at(35, 105) == NONE);

    const Box map = { 100, 50, 500, 900 };
    CHECK(tile_tapped(map, { 101, 949 }) == 0);
    CHECK(tile_tapped(map, { 350, 949 }) == 2);
    CHECK(tile_tapped(map, { 599, 51 }) == 44);
    CHECK(tile_tapped(map, { 99, 949 }) == NONE);
    CHECK(tile_tapped(map, { 601, 949 }) == NONE);
    CHECK(tile_tapped(map, { 350, 49 }) == NONE);
    CHECK(tile_tapped(map, { 350, 951 }) == NONE);

    CHECK(grid(0, 400, 200).across == 2);
    CHECK(grid(4, 400, 200).across == 2);
    CHECK(grid(5, 400, 200).across == 3);
    CHECK(grid(9, 400, 200).across == 3);
    CHECK(grid(10, 400, 200).wide == 100);
    CHECK(grid(10, 400, 200).high == 50);

    const Box box = { 700, 500, 400, 200 };
    CHECK(item_tapped(box, 3, { 701, 501 }) == 0);
    CHECK(item_tapped(box, 3, { 901, 501 }) == 1);
    CHECK(item_tapped(box, 3, { 701, 601 }) == 2);
    CHECK(item_tapped(box, 3, { 901, 601 }) == NONE);
    CHECK(item_tapped(box, 0, { 701, 501 }) == NONE);
    CHECK(item_tapped(box, 3, { 699, 501 }) == NONE);
    CHECK(item_tapped(box, 3, { 1100, 501 }) == NONE);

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

    CHECK(sized("a<size=3>b<size=1.5>c</size>", 2) == "a<size=6.000000>b<size=3.000000>c</size>");
    CHECK(sized("<size=80%>half", 2) == "<size=80%>half");
    CHECK(sized("plain", 2) == "plain");
    return finished();
}
