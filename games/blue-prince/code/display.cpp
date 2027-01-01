#include "panel.h"
#include "il2cpp-config.h"
#include "codegen/il2cpp-codegen.h"
#include "vm/InternalCalls.h"
#include "vm/String.h"

using namespace il2cpp;
struct Display { uint64_t handle; Resolution mode; int32_t x, y, width, height; Il2CppString* name; };
static_assert(sizeof(Display) == 0x30, "the game reads this layout");

static void main_display(Display* to)
{
    const Resolution mode = panel();
    *to = { 1, mode, 0, 0, mode.width, mode.height, vm::String::New("Screen") };
}

static void no_monitors(Il2CppObject*) {}

void add_display()
{
    vm::InternalCalls::Add("UnityEngine.Screen::GetMainWindowDisplayInfo_Injected", (Il2CppMethodPointer)main_display);
    vm::InternalCalls::Add("UnityEngine.Screen::GetDisplayLayoutImpl", (Il2CppMethodPointer)no_monitors);
}

void stay_wide()
{
    static const auto allow = (void (*)(int32_t, bool))il2cpp_codegen_resolve_icall("UnityEngine.Screen::SetOrientationEnabled(UnityEngine.EnabledOrientation,System.Boolean)");
    static const auto request = (void (*)(int32_t))il2cpp_codegen_resolve_icall("UnityEngine.Screen::RequestOrientation(UnityEngine.ScreenOrientation)");
    const int32_t upright[] = { 1, 2 }, wide[] = { 4, 8 }, turn_itself = 5;
    for (const int32_t way : upright) allow(way, false);
    for (const int32_t way : wide) allow(way, true);
    request(turn_itself);
}
