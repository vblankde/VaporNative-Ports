#include "json.h"
#include <cmath>
#include <cstdio>

static std::string joined(const std::vector<std::string>& values)
{
    std::string all;
    for (const std::string& one : values) all += (all.empty() ? "" : ",") + one;
    return all;
}

std::string json::quoted(const std::string& text)
{
    std::string to = "\"";
    for (const char c : text)
        if (c == '"' || c == '\\') (to += '\\') += c;
        else if (c == '\n') to += "\\n";
        else if ((unsigned char)c >= ' ') to += c;
    return to + "\"";
}

std::string json::number(float value)
{
    if (!std::isfinite(value)) return "0";
    char text[32];
    snprintf(text, sizeof text, "%.4f", value);
    std::string to = text;
    to.erase(to.find_last_not_of('0') + 1);
    if (to.back() == '.') to.pop_back();
    return to == "-0" ? "0" : to;
}

std::string json::row(const std::vector<std::string>& values) { return "[" + joined(values) + "]"; }

std::string json::object(const std::vector<std::pair<const char*, std::string>>& values)
{
    std::vector<std::string> all;
    for (const auto& [name, value] : values) all.push_back(quoted(name) + ":" + value);
    return "{" + joined(all) + "}";
}
