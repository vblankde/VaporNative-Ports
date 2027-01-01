#include "facade.h"
#include <cctype>

using namespace facade;

enum { GREEN = 5, WEST, EAST, MENAGERIE = 9, HOTEL = 17, BANQUET = 23, ARCHITECTS, RED = 27, RED_TOO, COGS = 31, PERPLEXING, RED_AGAIN, CASTLE = 35 };
struct Size { int below; const char* group; };
struct Change { int name; const char* part; bool on; };

static const Size SIZES[] = { { 5, "Abandoned project" }, { 11, "Bungalow" }, { 21, "Cottage" }, { 31, "Villa" }, { 41, "Manor" } };
static const Change CHANGES[] = {
    { GREEN, "GREEN ITEM", true }, { WEST, "West Wing Subtract", false }, { WEST, "West Wing Add", true },
    { EAST, "East Wing Subtract", false }, { EAST, "East Wing Add", true }, { MENAGERIE, "Dovecote", true },
    { HOTEL, "Hotel Sign", true }, { BANQUET, "Smoke", true }, { ARCHITECTS, "Architects", true },
    { RED, "RED ITEMS", true }, { RED_TOO, "RED ITEMS", true }, { RED_AGAIN, "RED ITEMS", true },
    { COGS, "GEAR ITEMS", true }, { CASTLE, "Castle", true },
};

static bool starts(const std::string& text, const char* with) { return text.rfind(with, 0) == 0; }

static bool has(const Day& day, int name) { return day.prefix == name || day.house == name || day.suffix == name; }

static bool red(const Day& day) { return has(day, RED) || has(day, RED_TOO) || has(day, RED_AGAIN); }

bool facade::is(const std::string& picture, const std::string& room)
{
    std::string plain;
    for (char c : picture)
        if (isalpha((unsigned char)c)) plain += tolower((unsigned char)c);
    return plain.find(room) != std::string::npos;
}

const char* facade::size(int rooms)
{
    for (const Size& one : SIZES)
        if (rooms < one.below) return one.group;
    return "CHATAEU";
}

bool facade::around_the_page(const std::string& group) { return group == std::to_string(COGS); }

bool facade::shown(const std::string& part, bool usually, const Day& day)
{
    for (const Change& one : CHANGES)
        if (starts(part, one.part) && has(day, one.name)) return one.on;
    if (day.dovecote && starts(part, "Dovecote")) return true;
    if (day.observatory && starts(part, "Observatory")) return true;
    return usually;
}

std::string facade::swapped(const std::string& part, const Day& day)
{
    if (part == "Blue Side") return red(day) ? "red Side Module" : has(day, GREEN) ? "Green Side Module" : "";
    if (part == "Clock Tower c" || part == "Clock Tower m" || part == "Clock Tower v") return day.dovecote || has(day, MENAGERIE) ? "DoveCote" : "";
    if (part != "StandardEntrance") return "";
    return has(day, PERPLEXING) ? "Entrance - Perplexing" : red(day) ? "Entrance - Red" : has(day, GREEN) ? "Entrance - Green" : "";
}

std::string facade::name(const std::string& prefix, const std::string& house, const std::string& suffix)
{
    std::string all;
    for (const std::string& part : { prefix, house, suffix })
        if (!part.empty()) all += (all.empty() ? "" : " ") + part;
    return all;
}
