#include "layout.h"
#include <cstdlib>
#include <cctype>
#include <cmath>
#include <map>

using namespace layout;

static const float ROOM_SIZE = 10, TILE_ONE = 15;
static const std::map<std::string, const char*> OTHER_NAMES = {
    { "CAR KEY", "CAR KEYS" }, { "KEY 46", "SANCTUM KEY" }, { "KEY 8", "KEY EIGHT" }, { "KEY OF A", "KEY OF ARIES" },
    { "LOCK PICK", "LOCK PICK KIT" }, { "LUCKY RABBITS FOOT", "RABBITS FOOT" }, { "MAGNIFYING GLASS", "MAG GLASS" },
    { "POWERED ELECTRO MAGNET", "ELECTRO MAGNET" }, { "SALT", "SALT SHAKER" }, { "SLEEPING MASK", "SLEEP MASK" },
    { "VAULT KEY 149", "SAFE DEPOSIT KEY 149" }, { "VAULT KEY 233", "SAFE DEPOSIT KEY 233" },
    { "VAULT KEY 304", "SAFE DEPOSIT KEY 304" }, { "VAULT KEY 370", "SAFE DEPOSIT KEY 370" }, { "WIND-UP KEY", "WINDUP KEY" },
};

static int number(int column, int row) { return column >= 0 && column < COLUMNS && row >= 0 && row < ROWS ? row * COLUMNS + column : NONE; }

int layout::tile_at(float east, float north) { return number((int)lroundf((east - TILE_ONE) / ROOM_SIZE), (int)lroundf((north - TILE_ONE) / ROOM_SIZE)); }

int layout::tile_tapped(Box map, Spot at) { return number((int)floorf((at.x - map.x) * COLUMNS / map.wide), ROWS - 1 - (int)floorf((at.y - map.y) * ROWS / map.high)); }

Grid layout::grid(int count, float wide, float high)
{
    int across = 2;
    while (across * across < count) across++;
    return { across, wide / across, high / across };
}

int layout::item_tapped(Box box, int count, Spot at)
{
    const int across = grid(count, 1, 1).across;
    const int column = (int)floorf((at.x - box.x) * across / box.wide), row = (int)floorf((at.y - box.y) * across / box.high);
    const bool inside = column >= 0 && column < across && row >= 0 && row < across;
    return inside && row * across + column < count ? row * across + column : NONE;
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

std::string layout::sized(const std::string& words, float factor)
{
    static const std::string TAG = "<size=";
    std::string all;
    size_t from = 0;
    for (size_t at; (at = words.find(TAG, from)) != std::string::npos;)
    {
        at += TAG.size();
        char* end = 0;
        const float size = strtof(words.c_str() + at, &end);
        all += words.substr(from, at - from);
        from = at;
        if (*end != '>') continue;
        all += std::to_string(size * factor);
        from = end - words.c_str();
    }
    return all + words.substr(from);
}

std::string layout::room_name(const std::string& listed) { return listed.find("QUARTERS") == std::string::npos ? listed : "SERVANT'S QUARTERS"; }
