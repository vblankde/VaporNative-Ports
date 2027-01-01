#include "draw.h"
#include "second.h"
#include <map>

using namespace game;
using namespace draw;

enum { LAYER = 31, SOLID = 2, DEPTH_ONLY = 3, SCREEN_CAMERA = 1, PICTURES = 3 };
enum { BACK, MAP, FRONT, CAMERAS };
struct Place { float x, y, z; };
struct Bounds { Place center, half; };
static const float AWAY = -5000, APART = 100, MAP_MIDDLE = 960;
static Thing cameras[CAMERAS], canvases[CAMERAS];
static int left;
static bool with_map = true;

static Thing keep(Thing thing)
{
    il2cpp_gchandle_new(thing, false);
    return thing;
}

static Thing unity(const char* name) { return type_of(type(name, "UnityEngine")); }

static Thing object(const char* name, Thing in, Thing kind)
{
    Thing made = make(type("GameObject", "UnityEngine"), game::words(name));
    call<void>(made, "set_layer", (int32_t)LAYER);
    Thing part = call(made, "AddComponent", kind);
    if (in) call<void>(call(made, "get_transform"), "SetParent", in, false);
    return part;
}

static Thing place(Thing part, Area at)
{
    Thing box = call(part, "get_transform");
    const Point corner = { 0, 1 };
    call<void>(box, "set_anchorMin", corner);
    call<void>(box, "set_anchorMax", corner);
    call<void>(box, "set_pivot", Point { .5f, .5f });
    call<void>(box, "set_anchoredPosition", Point { at.x + at.wide / 2, -at.y - at.high / 2 });
    call<void>(box, "set_sizeDelta", Point { at.wide, at.high });
    return part;
}

static void canvas(int which)
{
    Thing camera = cameras[which];
    call<void>(call(camera, "get_transform"), "set_position", Place { 0, AWAY + which * APART, 0 });
    call<void>(camera, "set_cullingMask", (int32_t)(1u << LAYER));
    call<void>(camera, "set_orthographic", true);
    call<void>(camera, "set_farClipPlane", 20.0f);
    Thing page = canvases[which] = keep(object("Page", call(camera, "get_transform"), unity("Canvas")));
    call<void>(page, "set_renderMode", (int32_t)SCREEN_CAMERA);
    call<void>(page, "set_worldCamera", camera);
    call<void>(page, "set_planeDistance", 10.0f);
}

static void map_view(Thing map)
{
    Thing camera = cameras[MAP];
    call<void>(camera, "CopyFrom", map);
    Thing from = call(map, "get_transform");
    const Place at = call<Place>(from, "get_position"), right = call<Place>(from, "get_right");
    const float moved = (MAP_MIDDLE - second::WIDE / 2) * 2 * call<float>(map, "get_orthographicSize") / second::HIGH;
    call<void>(call(camera, "get_transform"), "set_position", Place { at.x - right.x * moved, at.y - right.y * moved, at.z - right.z * moved });
    call<void>(camera, "set_rect", Area { 0, 0, 1, 1 });
}

void draw::open(Thing map)
{
    for (int k = 0; k < CAMERAS; k++)
    {
        cameras[k] = keep(object("Bottom screen", 0, unity("Camera")));
        ask<void>(type("Object", "UnityEngine"), "DontDestroyOnLoad", call(cameras[k], "get_gameObject"));
        if (k == MAP) map_view(map);
        else canvas(k);
        call<void>(cameras[k], "set_enabled", false);
        call<void>(cameras[k], "set_targetDisplay", (int32_t)second::INDEX);
        call<void>(cameras[k], "set_depth", (float)(k - 50));
        call<void>(cameras[k], "set_clearFlags", (int32_t)(k == BACK ? SOLID : DEPTH_ONLY));
        call<void>(cameras[k], "set_backgroundColor", Color { 0, 0, 0, 1 });
        call<void>(cameras[k], "set_allowHDR", false);
        call<void>(cameras[k], "set_allowMSAA", false);
        call<void>(cameras[k], "set_useOcclusionCulling", false);
    }
}

void draw::refresh()
{
    for (int k = 0; k < CAMERAS; k++) call<void>(cameras[k], "set_enabled", k != MAP || with_map);
    left = PICTURES;
}

void draw::settle()
{
    if (left && !--left) for (Thing camera : cameras) call<void>(camera, "set_enabled", false);
}

void draw::map(bool on) { with_map = on; }

Thing draw::back() { return call(canvases[BACK], "get_transform"); }
Thing draw::front() { return call(canvases[FRONT], "get_transform"); }

Thing draw::group(Thing in) { return keep(call(place(object("Group", in, unity("RectTransform")), { 0, 0, second::WIDE, second::HIGH }), "get_transform")); }

void draw::show(Thing group, bool on) { call<void>(call(group, "get_gameObject"), "SetActive", on); }

void draw::clear(Thing group)
{
    for (int32_t k = call<int32_t>(group, "get_childCount"); k--;)
        ask<void>(type("Object", "UnityEngine"), "DestroyImmediate", call(call(group, "GetChild", k), "get_gameObject"));
}

Thing draw::picture(Thing in, Area at, Thing texture, Area part)
{
    Thing made = place(object("Picture", in, type_of(type("RawImage", "UnityEngine.UI"))), at);
    call<void>(made, "set_texture", texture);
    call<void>(made, "set_uvRect", part);
    return made;
}

Thing draw::block(Thing in, Area at, Color color)
{
    Thing made = place(object("Block", in, type_of(type("RawImage", "UnityEngine.UI"))), at);
    call<void>(made, "set_color", color);
    return made;
}

void draw::frame(Thing in, Area at, float line, Color color)
{
    block(in, { at.x, at.y, at.wide, line }, color);
    block(in, { at.x, at.y + at.high - line, at.wide, line }, color);
    block(in, { at.x, at.y + line, line, at.high - 2 * line }, color);
    block(in, { at.x + at.wide - line, at.y + line, line, at.high - 2 * line }, color);
}

Thing draw::shape(Thing in, Area at, Thing original, bool bright, float strength)
{
    Thing mesh = call(call(original, "GetComponent", unity("MeshFilter")), "get_sharedMesh");
    Thing box = place(object("Shape", in, unity("RectTransform")), at);
    Thing owner = call(box, "get_gameObject");
    call<void>(call(owner, "AddComponent", unity("MeshFilter")), "set_sharedMesh", mesh);
    Thing renderer = call(owner, "AddComponent", unity("MeshRenderer"));
    call<void>(renderer, "set_sharedMaterial", call(call(original, "GetComponent", unity("MeshRenderer")), "get_sharedMaterial"));
    call<void>(renderer, "set_sortingOrder", (int32_t)1);
    if (bright || strength < 1) call<void>(call(renderer, "get_material"), "set_color", Color { 1, 1, 1, strength });
    const Bounds size = call<Bounds>(mesh, "get_bounds");
    const float scale = std::min(at.wide / size.half.x, at.high / size.half.z) / 2;
    call<void>(box, "set_localEulerAngles", Place { -90, 0, 0 });
    call<void>(box, "set_localScale", Place { scale, scale, scale });
    call<void>(box, "set_anchoredPosition", Point { at.x + at.wide / 2 - size.center.x * scale, -at.y - at.high / 2 - size.center.z * scale });
    return box;
}

Thing draw::plain(Thing in, Area at, Thing original)
{
    Thing made = shape(in, at, original);
    Thing renderer = call(call(made, "get_gameObject"), "GetComponent", unity("MeshRenderer")), source = call(renderer, "get_sharedMaterial");
    call<void>(renderer, "set_sharedMaterial", ask(type("Canvas", "UnityEngine"), "GetDefaultCanvasMaterial"));
    call<void>(call(renderer, "get_material"), "set_mainTexture", call(source, "GetTexture", game::words("_ColorTex")));
    return made;
}

Thing draw::words(Thing in, Area at, Thing like, float size, const std::string& text, Side side)
{
    Thing made = place(object("Words", in, type_of(type("TextMeshProUGUI", "TMPro"))), at);
    call<void>(made, "set_font", call(like, "get_font"));
    call<void>(made, "set_fontSharedMaterial", call(like, "get_fontSharedMaterial"));
    call<void>(made, "set_color", call<Color>(like, "get_color"));
    call<void>(made, "set_fontSize", size);
    call<void>(made, "set_alignment", (int32_t)side);
    call<void>(made, "set_text", game::words(text));
    return made;
}

void draw::turn(Thing thing, float degrees) { call<void>(call(thing, "get_transform"), "set_localEulerAngles", Place { 0, 0, degrees }); }

void draw::move(Thing thing, Point middle) { call<void>(call(thing, "get_transform"), "set_anchoredPosition", Point { middle.x, -middle.y }); }

Thing draw::find(const char* picture)
{
    static std::map<std::string, Thing> found;
    Thing& one = found[picture];
    if (one && alive(one)) return one;
    for (Thing texture : array(ask(type("Resources", "UnityEngine"), "FindObjectsOfTypeAll", unity("Texture2D"))))
        if (text(call(texture, "get_name")) == picture) return one = keep(texture);
    return one = 0;
}
