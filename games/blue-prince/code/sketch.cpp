#include "sketch.h"
#include "house.h"
#include "json.h"
#include "layout.h"
#include "pictures.h"
#include <algorithm>
#include <functional>

using namespace game;
using namespace json;
using namespace sketch;

enum { PRINTABLE = 32, LAST_LETTER = 0x17f, CORNERS = 4, HEADER = 16, WHOLE = 4096 };
struct Point { float x, y; };
struct Bounds { Spot center, half; };
struct Rect { int32_t x, y, width, height; };
struct Metrics { float width, height, left, top, advance; };
struct Color { float r, g, b, a; };
typedef std::function<Point(Spot)> Flat;

static Thing unity(const char* name) { return type_of(type(name, "UnityEngine")); }

static std::string picture_of(Thing asset) { return quoted(pictures::of(array(get(asset, "m_AtlasTextures"))[0], WHOLE)); }

static std::string depth(Thing asset) { return number((float)get<int32_t>(asset, "m_AtlasPadding") + 1); }

static float weight(Thing label)
{
    Thing look = call(label, "get_fontSharedMaterial");
    const auto value = [&](const char* name) { return call<float>(look, "GetFloat", words(name)); };
    return (value("_WeightNormal") / 4 + value("_FaceDilate")) * value("_ScaleRatioA") / 2;
}

std::string sketch::font(const std::string& path)
{
    Thing label = house::part(path, "TMP_Text", "TMPro"), asset = call(label, "get_font"), face = il2cpp_field_get_value_object(field(il2cpp_object_get_class(asset), "m_FaceInfo"), asset);
    std::vector<std::string> letters;
    for (Thing one : list(call(asset, "get_characterTable")))
    {
        const uint32_t letter = get<uint32_t>(one, "m_Unicode");
        if (letter < PRINTABLE || letter > LAST_LETTER) continue;
        Thing glyph = call(one, "get_glyph");
        const Rect at = get<Rect>(glyph, "m_GlyphRect");
        const Metrics size = get<Metrics>(glyph, "m_Metrics");
        letters.push_back(row({ std::to_string(letter), std::to_string(at.x), std::to_string(at.y), std::to_string(at.width), std::to_string(at.height), number(size.left), number(size.top), number(size.advance) }));
    }
    return object({ { "picture", picture_of(asset) }, { "depth", depth(asset) }, { "weight", number(weight(label)) }, { "size", number(get<float>(face, "m_PointSize") / get<float>(face, "m_Scale")) },
        { "top", number(get<float>(face, "m_AscentLine")) }, { "bottom", number(get<float>(face, "m_DescentLine")) }, { "letters", row(letters) } });
}

static std::string shade(const Color& one)
{
    char text[16];
    const auto part = [](float value) { return (int)(std::min(1.0f, std::max(0.0f, value)) * 255); };
    snprintf(text, sizeof text, "#%02x%02x%02x", part(one.r), part(one.g), part(one.b));
    return quoted(text);
}

static std::string drawn(const std::string& picture, Thing mesh, Flat flat, const std::string& tint = "")
{
    const Bounds size = call<Bounds>(mesh, "get_bounds");
    const float right = size.center.x - size.half.x, left = size.center.x + size.half.x, top = size.center.z - size.half.z, bottom = size.center.z + size.half.z;
    std::vector<std::string> all = { quoted(picture) };
    for (const Spot corner : { Spot{ left, size.center.y, top }, Spot{ right, size.center.y, top }, Spot{ left, size.center.y, bottom } })
    {
        const Point at = flat(corner);
        all.push_back(number(at.x));
        all.push_back(number(at.y));
    }
    if (!tint.empty()) all.push_back(tint);
    return row(all);
}

std::string sketch::building(const std::vector<Piece>& pieces)
{
    std::vector<std::string> all;
    for (const Piece& one : pieces)
        all.push_back(drawn(pictures::shape(one.mesh, one.texture, "house " + text(call(one.mesh, "get_name"))), one.mesh, [&](Spot at) -> Point {
            const Spot seen = call<Spot>(one.place, "TransformPoint", at);
            return { seen.x, -seen.y };
        }));
    return object({ { "pictures", row(all) } });
}

static bool written(Thing part) { return !strncmp(il2cpp_class_get_name(il2cpp_object_get_class(part)), "TextMeshPro", 11); }

static std::string color(Thing words) { return shade(call<Color>(words, "get_color")); }

template <typename T>
static T inside(const char* holder, Il2CppClass* kind, const char* name) { return *(const T*)(holder + il2cpp_field_get_offset(field(kind, name)) - HEADER); }

static void letters(Thing words, Flat flat, std::vector<std::string>& all)
{
    Thing about = call(words, "get_textInfo"), meshes = get(about, "meshInfo");
    Il2CppClass* kind = il2cpp_class_get_element_class(il2cpp_object_get_class(meshes));
    const size_t step = il2cpp_array_element_size(il2cpp_object_get_class(meshes));
    for (int32_t k = 0; k < get<int32_t>(about, "materialCount"); k++)
    {
        const char* one = (char*)meshes + il2cpp_array_object_header_size() + k * step;
        Thing corners = inside<Thing>(one, kind, "vertices"), sheet = inside<Thing>(one, kind, "uvs0");
        const size_t wide = il2cpp_array_element_size(il2cpp_object_get_class(sheet));
        const Spot* corner = (Spot*)((char*)corners + il2cpp_array_object_header_size());
        const char* part = (char*)sheet + il2cpp_array_object_header_size();
        std::vector<std::string> glyphs;
        for (int32_t at = 0; at + CORNERS <= inside<int32_t>(one, kind, "vertexCount"); at += CORNERS)
        {
            const Point low = flat(corner[at]), high = flat(corner[at + 2]);
            const Point from = *(Point*)(part + at * wide), to = *(Point*)(part + (at + 2) * wide);
            if (from.x == to.x || low.x == high.x) continue;
            glyphs.push_back(row({ number(from.x), number(to.y), number(to.x), number(from.y), number(low.x), number(high.y), number(high.x), number(low.y) }));
        }
        Thing material = inside<Thing>(one, kind, "material"), asset = call(words, "get_font");
        if (glyphs.empty() || !material || !alive(material)) continue;
        all.push_back(object({ { "picture", quoted(pictures::of(call(material, "get_mainTexture"), WHOLE)) }, { "depth", depth(asset) }, { "color", color(words) }, { "glyphs", row(glyphs) } }));
    }
}

static Thing copied(Thing words)
{
    Thing copy = ask(type("Object", "UnityEngine"), "Internal_CloneSingle", words);
    call<void>(call(copy, "get_gameObject"), "SetActive", true);
    return copy;
}

std::string sketch::item(const std::vector<Thing>& parts, Spot eye)
{
    const auto first = std::find_if(parts.begin(), parts.end(), written);
    if (first == parts.end()) return "{}";
    Thing from = call(*first, "get_transform");
    const Spot seen_from = call<Spot>(from, "InverseTransformPoint", eye);
    const bool with_signs = !std::all_of(parts.begin(), parts.end(), written);
    std::vector<std::string> signs, texts;
    for (Thing part : parts)
    {
        Thing where = call(part, "get_transform");
        const Flat flat = [&](Spot at) -> Point {
            const Spot place = call<Spot>(from, "InverseTransformPoint", call<Spot>(where, "TransformPoint", at));
            const float nearer = seen_from.z / (seen_from.z - place.z);
            return { seen_from.x + (place.x - seen_from.x) * nearer, -seen_from.y - (place.y - seen_from.y) * nearer };
        };
        if (!written(part))
        {
            Thing mesh = call(part, "get_sharedMesh"), material = call(call(part, "GetComponent", unity("MeshRenderer")), "get_sharedMaterial");
            signs.push_back(drawn(pictures::shape(mesh, call(material, "get_mainTexture"), "sign " + text(call(mesh, "get_name"))), mesh, flat));
            continue;
        }
        Thing copy = copied(part);
        if (!with_signs) call<void>(copy, "set_text", words(layout::closer(text(call(part, "get_text")))));
        call<void>(copy, "ForceMeshUpdate", true, true);
        letters(copy, flat, texts);
        ask<void>(type("Object", "UnityEngine"), "DestroyImmediate", call(copy, "get_gameObject"));
    }
    return object({ { "size", number(call<float>(*first, "get_fontSize") / 10) }, { "pictures", row(signs) }, { "texts", row(texts) } });
}

static bool has(Thing material, const char* name) { return call<bool>(material, "HasProperty", ask<int32_t>(type("Shader", "UnityEngine"), "PropertyToID", words(name))); }

Thing sketch::sheet(Thing material)
{
    Thing found = has(material, "_MainTex") ? call(material, "GetTexture", words("_MainTex")) : 0;
    return found && alive(found) ? found : 0;
}

std::string sketch::view(const std::vector<Thing>& parts, Spot eye, const std::map<std::string, std::string>& changed)
{
    std::vector<std::pair<float, std::string>> shapes;
    std::vector<std::string> texts;
    for (Thing part : parts)
    {
        Thing where = call(part, "get_transform");
        const Flat flat = [&](Spot at) -> Point {
            const Spot place = call<Spot>(where, "TransformPoint", at);
            return { (place.x - eye.x) / (place.z - eye.z), (eye.y - place.y) / (place.z - eye.z) };
        };
        if (!written(part))
        {
            Thing mesh = call(part, "get_sharedMesh"), material = call(call(part, "GetComponent", unity("MeshRenderer")), "get_sharedMaterial"), texture = sheet(material);
            const Spot middle = call<Spot>(where, "TransformPoint", call<Bounds>(mesh, "get_bounds").center);
            const std::string tint = has(material, "_Color") ? shade(call<Color>(material, "GetColor", words("_Color"))) : quoted("#ffffff");
            shapes.push_back({ middle.z, drawn(texture ? pictures::shape(mesh, texture, "mark " + text(call(mesh, "get_name"))) : "", mesh, flat, tint) });
            continue;
        }
        Thing copy = copied(part);
        const auto other = changed.find(text(call(call(part, "get_gameObject"), "get_name")));
        if (other != changed.end()) call<void>(copy, "set_text", words(other->second));
        call<void>(copy, "ForceMeshUpdate", true, true);
        letters(copy, flat, texts);
        ask<void>(type("Object", "UnityEngine"), "DestroyImmediate", call(copy, "get_gameObject"));
    }
    std::stable_sort(shapes.begin(), shapes.end(), [](const auto& a, const auto& b) { return a.first > b.first; });
    std::vector<std::string> signs;
    for (const auto& one : shapes) signs.push_back(one.second);
    return object({ { "pictures", row(signs) }, { "texts", row(texts) } });
}
