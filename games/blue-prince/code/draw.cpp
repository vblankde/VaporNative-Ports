#include "draw.h"
#include "layout.h"
#include "second.h"
#include <algorithm>
#include <cmath>
#include <map>

using namespace game;
using namespace draw;

enum { LAYER = 31, SOLID = 2, DEPTH_ONLY = 3, SCREEN_CAMERA = 1, PICTURES = 3 };
enum { BACK, MAP, FRONT, CAMERAS };
typedef Spot Place;
struct Margins { float left, top, right, bottom; };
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
    call<void>(box, "set_localEulerAngles", Place { 90, 180, 0 });
    call<void>(box, "set_localScale", Place { scale, scale, scale });
    call<void>(box, "set_anchoredPosition", Point { at.x + at.wide / 2 + size.center.x * scale, -at.y - at.high / 2 + size.center.z * scale });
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

static Turned turned_back(Turned by, Turned q)
{
    return { by.w * q.x - by.x * q.w - by.y * q.z + by.z * q.y, by.w * q.y + by.x * q.z - by.y * q.w - by.z * q.x,
             by.w * q.z - by.x * q.y + by.y * q.x - by.z * q.w, by.w * q.w + by.x * q.x + by.y * q.y + by.z * q.z };
}

static Point seen(Turned q, Spot at)
{
    const float x = 2 * (q.y * at.z - q.z * at.y), y = 2 * (q.z * at.x - q.x * at.z), z = 2 * (q.x * at.y - q.y * at.x);
    return { at.x + q.w * x + q.y * z - q.z * y, at.y + q.w * y + q.z * x - q.x * z };
}

static void add(Thing in, const Piece& one, int32_t order)
{
    Thing filter = object("Piece", in, unity("MeshFilter")), owner = call(filter, "get_gameObject"), box = call(owner, "get_transform");
    call<void>(filter, "set_sharedMesh", one.mesh);
    Thing renderer = call(owner, "AddComponent", unity("MeshRenderer"));
    call<void>(renderer, "set_sharedMaterial", one.material);
    call<void>(renderer, "set_sortingOrder", order);
    call<void>(box, "set_localPosition", Spot { one.at.x, one.at.y, 0 });
    call<void>(box, "set_localRotation", one.turned);
    call<void>(box, "set_localScale", one.size);
}

struct Edges
{
    float left = INFINITY, right = -INFINITY, bottom = INFINITY, top = -INFINITY;
    void take(Point at)
    {
        left = std::min(left, at.x), right = std::max(right, at.x);
        bottom = std::min(bottom, at.y), top = std::max(top, at.y);
    }
    float fit(Area in, float largest) const { return std::min({ largest, in.wide / (right - left), in.high / (top - bottom) }); }
};

static Thing holder(Thing in) { return place(object("Holder", in, unity("RectTransform")), { 0, 0, 0, 0 }); }

static void settle(Thing holder, Point middle, float scale)
{
    call<void>(holder, "set_localScale", Spot { scale, scale, 1 });
    draw::move(holder, middle);
}

void draw::model(Thing in, Area at, float largest, const std::vector<Piece>& pieces)
{
    Thing all = holder(in);
    Edges edges;
    for (const Piece& one : pieces)
    {
        const Bounds size = call<Bounds>(one.mesh, "get_bounds");
        for (const float side : { -1.0f, 1.0f })
        {
            const Point corner = seen(one.turned, { (size.center.x + side * size.half.x) * one.size.x, (size.center.y + side * size.half.y) * one.size.y, (size.center.z + side * size.half.z) * one.size.z });
            edges.take({ one.at.x + corner.x, one.at.y + corner.y });
        }
    }
    const float scale = edges.fit(at, largest), middle = (edges.left + edges.right) / 2;
    for (size_t k = 0; k < pieces.size(); k++)
    {
        Piece one = pieces[k];
        one.at = { one.at.x - middle, one.at.y - edges.bottom, 0 };
        add(all, one, (int32_t)k + 1);
    }
    settle(all, { at.x + at.wide / 2, at.y + at.high }, scale);
}

void draw::copy(Thing in, Area at, float size, Spot eye, const std::vector<Thing>& parts)
{
    const auto written = [](Thing one) { return !strncmp(il2cpp_class_get_name(il2cpp_object_get_class(one)), "TextMeshPro", 11); };
    const auto first = std::find_if(parts.begin(), parts.end(), written);
    if (first == parts.end()) return;
    Thing all = holder(in), from = call(*first, "get_transform");
    const float unit = 10 * size / call<float>(*first, "get_fontSize"), one = call<Spot>(from, "get_lossyScale").x;
    const Turned facing = call<Turned>(from, "get_rotation");
    const Spot seen_from = call<Spot>(from, "InverseTransformPoint", eye);
    const bool with_signs = !std::all_of(parts.begin(), parts.end(), written);
    Edges edges;
    for (Thing part : parts)
    {
        Thing where = call(part, "get_transform");
        const Spot place = call<Spot>(from, "InverseTransformPoint", call<Spot>(where, "get_position")), scale = call<Spot>(where, "get_lossyScale");
        const float nearer = seen_from.z / (seen_from.z - place.z), ratio = scale.x / one * unit * nearer;
        const Spot spot = { seen_from.x + (place.x - seen_from.x) * nearer, seen_from.y + (place.y - seen_from.y) * nearer, 0 };
        if (!written(part))
        {
            Thing drawn = call(call(part, "get_gameObject"), "GetComponent", unity("MeshRenderer"));
            add(all, { call(part, "get_sharedMesh"), call(drawn, "get_sharedMaterial"), { spot.x * unit, spot.y * unit, 0 }, { ratio, scale.y / scale.x * ratio, scale.z / scale.x * ratio }, turned_back(facing, call<Turned>(where, "get_rotation")) }, 1);
            continue;
        }
        const Area whole = call<Area>(where, "get_rect");
        const Margins margins = call<Margins>(part, "get_margin");
        const Area box = { whole.x + margins.left, whole.y + margins.bottom, whole.wide - margins.left - margins.right, whole.high - margins.top - margins.bottom };
        const float x = spot.x * unit + box.x * ratio, y = -spot.y * unit - (box.y + box.high) * ratio, wide = box.wide * ratio, high = box.high * ratio;
        const std::string told = layout::sized(text(call(part, "get_text")), ratio / 10);
        Thing made = words(all, { x, y, wide, high }, part, call<float>(part, "get_fontSize") * ratio / 10, with_signs ? told : layout::closer(told), (Side)call<int32_t>(part, "get_alignment"));
        for (const char* kind : { "lineSpacing", "wordSpacing", "characterSpacing", "paragraphSpacing" })
            call<void>(made, (std::string("set_") + kind).c_str(), call<float>(part, (std::string("get_") + kind).c_str()));
        call<void>(made, "set_fontStyle", call<int32_t>(part, "get_fontStyle"));
        call<void>(made, "ForceMeshUpdate", false, false);
        const Bounds shown = call<Bounds>(made, "get_textBounds");
        for (const float side : { -1.0f, 1.0f }) edges.take({ x + wide / 2 + shown.center.x + side * shown.half.x, -y - high / 2 + shown.center.y + side * shown.half.y });
    }
    const float scale = edges.fit(at, 1);
    settle(all, { at.x + at.wide / 2 - (edges.left + edges.right) / 2 * scale, at.y + at.high / 2 + (edges.bottom + edges.top) / 2 * scale }, scale);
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
