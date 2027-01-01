#pragma once
#include <string>

namespace facade
{
struct Day { int rooms, prefix, house, suffix; bool dovecote, observatory; };

bool is(const std::string& picture, const std::string& room);
const char* size(int rooms);
bool around_the_page(const std::string& group);
bool shown(const std::string& part, bool usually, const Day& day);
std::string swapped(const std::string& part, const Day& day);
std::string name(const std::string& prefix, const std::string& house, const std::string& suffix);
}
