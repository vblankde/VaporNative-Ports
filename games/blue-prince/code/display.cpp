#include "il2cpp-config.h"
#include "codegen/il2cpp-codegen.h"
#include "vm/InternalCalls.h"
#include "vm/String.h"
#include <algorithm>

using namespace il2cpp;
struct Resolution { int32_t width, height; uint32_t rate, per; };
struct Display { uint64_t handle; Resolution mode; int32_t x, y, width, height; Il2CppString* name; };
static_assert(sizeof(Display) == 0x30, "the game reads this layout");

static void main_display(Display* to)
{
    static const auto current = (void (*)(Resolution*))il2cpp_codegen_resolve_icall("UnityEngine.Screen::get_currentResolution_Injected(UnityEngine.Resolution&)");
    Resolution mode = {};
    current(&mode);
    if (mode.width < mode.height) std::swap(mode.width, mode.height);
    *to = { 1, mode, 0, 0, mode.width, mode.height, vm::String::New("Screen") };
}

void add_display() { vm::InternalCalls::Add("UnityEngine.Screen::GetMainWindowDisplayInfo_Injected", (Il2CppMethodPointer)main_display); }

void stay_wide()
{
    static const auto allow = (void (*)(int32_t, bool))il2cpp_codegen_resolve_icall("UnityEngine.Screen::SetOrientationEnabled(UnityEngine.EnabledOrientation,System.Boolean)");
    static const auto request = (void (*)(int32_t))il2cpp_codegen_resolve_icall("UnityEngine.Screen::RequestOrientation(UnityEngine.ScreenOrientation)");
    const int32_t upright[] = { 1, 2 }, wide[] = { 4, 8 }, turn_itself = 5;
    for (const int32_t way : upright) allow(way, false);
    for (const int32_t way : wide) allow(way, true);
    request(turn_itself);
}
