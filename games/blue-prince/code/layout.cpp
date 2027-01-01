#include "layout.h"
#include <cctype>
#include <cmath>
#include <map>

using namespace layout;

static const float ROOM_SIZE = 10, TILE_ONE = 15, FRONT_DOOR = 4;
static const std::map<std::string, const char*> OTHER_NAMES = {
    { "CAR KEY", "CAR KEYS" }, { "KEY 46", "SANCTUM KEY" }, { "KEY 8", "KEY EIGHT" }, { "KEY OF A", "KEY OF ARIES" },
    { "LOCK PICK", "LOCK PICK KIT" }, { "LUCKY RABBITS FOOT", "RABBITS FOOT" }, { "MAGNIFYING GLASS", "MAG GLASS" },
    { "POWERED ELECTRO MAGNET", "ELECTRO MAGNET" }, { "SALT", "SALT SHAKER" }, { "SLEEPING MASK", "SLEEP MASK" },
    { "VAULT KEY 149", "SAFE DEPOSIT KEY 149" }, { "VAULT KEY 233", "SAFE DEPOSIT KEY 233" },
    { "VAULT KEY 304", "SAFE DEPOSIT KEY 304" }, { "VAULT KEY 370", "SAFE DEPOSIT KEY 370" }, { "WIND-UP KEY", "WINDUP KEY" },
};

static int number(int column, int row) { return column >= 0 && column < COLUMNS && row >= 0 && row < ROWS ? row * COLUMNS + column : NONE; }

int layout::tile_at(float east, float north)
{
    const int column = (int)lroundf((east - TILE_ONE) / ROOM_SIZE), row = (int)lroundf((north - TILE_ONE) / ROOM_SIZE);
    return number(column, row == -1 && column == COLUMNS / 2 && north > FRONT_DOOR ? 0 : row);
}

std::string layout::item_name(const std::string& icon)
{
    std::string name;
    for (char c : icon)
        if (c != '\'') name += toupper((unsigned char)c);
    const size_t end = name.find(" ICON");
    if (end != std::string::npos) name.erase(end);
    const auto other = OTHER_NAMES.find(name);
    return other == OTHER_NAMES.end() ? name : other->second;
}

static bool has(const std::string& text, const char* part) { return text.find(part) != std::string::npos; }

bool layout::described(const std::string& part, const std::string& words)
{
    if (part.empty() || words.empty()) return has(part, "Icon") || has(part, "icon");
    const bool number = isdigit((unsigned char)part[0]) && isdigit((unsigned char)words[0]);
    return number || ((part.rfind("Description", 0) == 0 || part.rfind("New Description", 0) == 0) && words.size() > 1);
}

std::string layout::closer(const std::string& words)
{
    std::string all;
    size_t breaks = 0;
    for (const char c : words)
    {
        if (c == '\n')
        {
            breaks++;
            continue;
        }
        if (!all.empty()) all.append(breaks < 2 ? breaks : 2, '\n');
        breaks = 0;
        all += c;
    }
    return all;
}

bool layout::decorative(const std::string& part) { return part.rfind("shadow", 0) == 0 || part.rfind("BackDrop", 0) == 0 || part.rfind("FRAME TEMPLATE", 0) == 0; }

bool layout::dare_shown(const std::string& part, int dares)
{
    const bool one = part.rfind("DARE ", 0) == 0 || part.rfind("list ", 0) == 0;
    return !one || !isdigit((unsigned char)part.back()) || part.back() - '0' <= dares;
}

Curse layout::curse(const std::string& blessing, bool always)
{
    if (blessing == "Curse" || (always && blessing.size() < 2)) return CURSED;
    return always ? CURSED_TOO : NO_CURSE;
}

std::string layout::room_name(const std::string& listed) { return listed.find("QUARTERS") == std::string::npos ? listed : "SERVANT'S QUARTERS"; }
