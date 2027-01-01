#include "../code/json.h"
#include "check.h"
#include <cmath>

using namespace json;

int main()
{
    CHECK(quoted("KEY \"8\" \\ one\ntwo\v") == "\"KEY \\\"8\\\" \\\\ one\\ntwo\"");
    CHECK(number(1) == "1");
    CHECK(number(-.25f) == "-0.25");
    CHECK(number(-.00001f) == "0");
    CHECK(number(1200) == "1200");
    CHECK(number(INFINITY) == "0");
    CHECK(row({}) == "[]");
    CHECK(row({ "1", "[2]" }) == "[1,[2]]");
    CHECK(object({ { "a", "1" }, { "b", quoted("x") } }) == "{\"a\":1,\"b\":\"x\"}");
    return finished();
}
