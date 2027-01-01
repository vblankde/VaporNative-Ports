#include "cursor.h"

using namespace game;

struct Spot { float x, y; };
struct Place { float x, y, z; };

enum { GAMEPAD = 1, OVER_THE_SCREEN = 0, ABOVE_ALL = 30000 };
static const float DRAWN_FOR = 1080;

static Thing add(Thing object, const char* name, const char* space) { return call(object, "AddComponent", type_of(type(name, space))); }

static Thing drawn()
{
    Il2CppClass* object = type("GameObject", "UnityEngine");
    Thing screen = make(object, words("Cursor")), picture = make(object, words("Picture"));
    Thing canvas = add(screen, "Canvas", "UnityEngine");
    call<void>(canvas, "set_renderMode", (int32_t)OVER_THE_SCREEN);
    call<void>(canvas, "set_sortingOrder", (int32_t)ABOVE_ALL);
    Thing image = add(picture, "RawImage", "UnityEngine.UI");
    Thing texture = property(only("CursorManager"), "StampDeleteModeSpriteCursor");
    call<void>(image, "set_texture", texture);
    call<void>(image, "set_raycastTarget", false);
    Thing place = call(picture, "get_transform");
    call<void>(place, "SetParent", call(screen, "get_transform"), false);
    const float scale = ask<int32_t>(type("Screen", "UnityEngine"), "get_height") / DRAWN_FOR;
    call<void>(place, "set_sizeDelta", Spot { call<int32_t>(texture, "get_width") * scale, call<int32_t>(texture, "get_height") * scale });
    return place;
}

void cursor::update(Thing player)
{
    static decltype(il2cpp_gchandle_new(0, false)) held = 0;
    static Thing owner;
    Thing place = held ? il2cpp_gchandle_get_target(held) : 0;
    const bool shown = property<bool>(player, "IsInStampingMode") && property<bool>(player, "IsInStampDeleteMode")
        && property<int32_t>(only("InputManager"), "CurrentControlScheme") == GAMEPAD;
    if (!shown && player != owner) return;
    owner = player;
    if (!alive(place))
    {
        if (!shown) return;
        if (held) il2cpp_gchandle_free(held);
        place = drawn();
        held = il2cpp_gchandle_new(place, false);
    }
    call<void>(call(place, "get_gameObject"), "SetActive", shown);
    if (!shown) return;
    const Place aimed = get<Place>(player, "_lastMousePosition");
    const Spot spot = { aimed.x, aimed.y };
    call<void>(place, "set_anchorMin", spot);
    call<void>(place, "set_anchorMax", spot);
}
