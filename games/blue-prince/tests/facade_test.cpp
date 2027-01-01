#include "../code/facade.h"
#include "check.h"

using namespace facade;

int main()
{
    const Day plain = { 12, 0, 0, 0, false, false };
    CHECK(std::string(size(0)) == "Abandoned project");
    CHECK(std::string(size(4)) == "Abandoned project");
    CHECK(std::string(size(5)) == "Bungalow");
    CHECK(std::string(size(10)) == "Bungalow");
    CHECK(std::string(size(11)) == "Cottage");
    CHECK(std::string(size(20)) == "Cottage");
    CHECK(std::string(size(21)) == "Villa");
    CHECK(std::string(size(31)) == "Manor");
    CHECK(std::string(size(40)) == "Manor");
    CHECK(std::string(size(41)) == "CHATAEU");
    CHECK(std::string(size(46)) == "CHATAEU");

    CHECK(shown("Brick Module", true, plain));
    CHECK(!shown("Observatory V", false, plain));
    CHECK(!shown("Dovecote (1)", false, plain));
    CHECK(!shown("RED ITEMS (2)", false, plain));
    CHECK(shown("West Wing Subtract (2)", true, plain));

    const Day west = { 12, 0, 6, 0, false, false };
    CHECK(!shown("West Wing Subtract (2)", true, west));
    CHECK(shown("West Wing Add (2)", false, west));
    CHECK(shown("East Wing Subtract (2)", true, west));
    CHECK(!shown("East Wing Add (2)", false, west));

    CHECK(shown("RED ITEMS 3 (1)", false, { 41, 27, 0, 0, false, false }));
    CHECK(shown("RED ITEMS", false, { 25, 0, 28, 0, false, false }));
    CHECK(shown("RED ITEMS", false, { 25, 0, 0, 33, false, false }));
    CHECK(shown("GREEN ITEM", false, { 12, 5, 0, 0, false, false }));
    CHECK(shown("GREEN ITEMS", false, { 31, 5, 0, 0, false, false }));
    CHECK(shown("Castle - B", false, { 6, 0, 35, 0, false, false }));
    CHECK(shown("Hotel Sign Villa", false, { 25, 0, 17, 0, false, false }));
    CHECK(shown("Smoke Manor", false, { 35, 0, 23, 0, false, false }));
    CHECK(shown("Architects Chataeu", false, { 45, 24, 0, 0, false, false }));
    CHECK(shown("GEAR ITEMS (1)", false, { 35, 0, 31, 0, false, false }));
    CHECK(shown("Dovecote", false, { 12, 0, 0, 0, true, false }));
    CHECK(!shown("Dovecote", false, { 12, 0, 0, 0, false, true }));
    CHECK(shown("Observatory C", false, { 12, 0, 0, 0, false, true }));

    CHECK(around_the_page("31"));
    CHECK(!around_the_page("13"));
    CHECK(!around_the_page("Manor"));

    CHECK(swapped("StandardEntrance", plain).empty());
    CHECK(swapped("StandardEntrance", { 12, 27, 0, 0, false, false }) == "Entrance - Red");
    CHECK(swapped("StandardEntrance", { 12, 5, 0, 0, false, false }) == "Entrance - Green");
    CHECK(swapped("StandardEntrance", { 12, 32, 0, 0, false, false }) == "Entrance - Perplexing");
    CHECK(swapped("Blue Side", { 12, 5, 0, 0, false, false }) == "Green Side Module");
    CHECK(swapped("Blue Side (1)", { 12, 5, 0, 0, false, false }).empty());
    CHECK(swapped("Clock Tower c", { 41, 0, 0, 0, true, false }) == "DoveCote");
    CHECK(swapped("Clock Tower (1)", { 41, 0, 0, 0, true, false }).empty());

    CHECK(name("", "Abandoned", "") == "Abandoned");
    CHECK(name("Abandoned", "Project", "") == "Abandoned Project");
    CHECK(name("Red", "Hotel", "of the Dead") == "Red Hotel of the Dead");
    CHECK(is("Dovecote N", "dovecote"));
    CHECK(is("FLOORPLAN_Observatory_90", "observatory"));
    CHECK(!is("Pantry", "observatory"));

    return finished();
}
