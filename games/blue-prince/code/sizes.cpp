#include "translated.h"
#include "game.h"
#include "panel.h"
#include <algorithm>

using namespace game;

enum { LEAST_RATE = 60 };
static const int32_t HEIGHTS[] = { 540, 720, 810, 900, 1080, 1440 };

Resolution panel()
{
    static const auto measure = (void (*)(void*, int32_t*, int32_t*))il2cpp_resolve_icall("UnityEngine.Display::GetSystemExtImpl(System.IntPtr,System.Int32&,System.Int32&)");
    Resolution mode = ask<Resolution>(type("Screen", "UnityEngine"), "get_currentResolution");
    Thing displays = 0;
    il2cpp_field_static_get_value(field(type("Display", "UnityEngine"), "displays"), &displays);
    measure(get<void*>(array(displays)[0], "nativeDisplay"), &mode.width, &mode.height);
    if (mode.width < mode.height) std::swap(mode.width, mode.height);
    return mode;
}

void g_2985420(S* s)
{
    static const Resolution whole = panel();
    std::vector<Resolution> sizes;
    for (const int32_t high : HEIGHTS)
        if (high < whole.height) sizes.push_back({ whole.width * high / whole.height, high, whole.rate, whole.per });
    sizes.push_back(whole);
    Il2CppArray* all = il2cpp_array_new(type("Resolution", "UnityEngine"), sizes.size());
    memcpy((char*)all + il2cpp_array_object_header_size(), sizes.data(), sizes.size() * sizeof(Resolution));
    s->r[0] = (uint64_t)all;
}

void keep_pace()
{
    static const auto limit = (int32_t (*)())il2cpp_resolve_icall("UnityEngine.Application::get_targetFrameRate()");
    static const auto set_limit = (void (*)(int32_t))il2cpp_resolve_icall("UnityEngine.Application::set_targetFrameRate(System.Int32)");
    if (limit() > 0) return;
    const Resolution mode = panel();
    set_limit(std::max<int32_t>(LEAST_RATE, mode.per ? (mode.rate + mode.per / 2) / mode.per : 0));
}
