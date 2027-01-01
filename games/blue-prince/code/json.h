#pragma once
#include <string>
#include <vector>

namespace json
{
std::string quoted(const std::string& text);
std::string number(float value);
std::string row(const std::vector<std::string>& values);
std::string object(const std::vector<std::pair<const char*, std::string>>& values);
}
