#pragma once
#include <cstdio>

static int failed;

static void check(bool right, const char* what)
{
    if (right) return;
    failed++;
    printf("FAILED %s\n", what);
}

static int finished()
{
    printf("%d failed\n", failed);
    return failed != 0;
}

#define CHECK(what) check(what, #what)
