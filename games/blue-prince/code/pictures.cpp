#include "pictures.h"
#include "page.h"
#include <algorithm>
#include <deque>
#include <map>
#include <set>
#include <unistd.h>

using namespace game;

enum { LAYER = 31, SOLID = 2 };
static const float AWAY = -5000, NEARBY = 10;
struct Point { float x, y; };
struct Spot { float x, y, z; };
struct Area { float x, y, width, height; };
struct Bounds { Spot center, half; };
struct Color { float r, g, b, a; };
struct Job { std::string name; Thing texture, mesh; std::string from; Area part; int32_t width, height; };

static std::deque<Job> waiting;
static std::set<std::string> known;

template <typename T>
static T engine(const char* name) { return (T)il2cpp_resolve_icall(name); }

static void* native(Thing thing) { return get<void*>(thing, "m_CachedPtr"); }

static std::string path(const std::string& name) { return page::folder() + "/" + name + ".png"; }

static bool is_new(const std::string& name) { return known.insert(path(name)).second && access(path(name).c_str(), F_OK); }

static std::string plain(std::string name)
{
    for (char& c : name) if (!isalnum((unsigned char)c) && c != '-') c = '_';
    return name;
}

static Thing keep(Thing thing)
{
    il2cpp_gchandle_new(thing, false);
    return thing;
}

static Point size(Thing texture) { return { (float)call<int32_t>(texture, "get_width"), (float)call<int32_t>(texture, "get_height") }; }

std::string pictures::of(Thing texture, int largest)
{
    const std::string name = plain(text(call(texture, "get_name")));
    if (!is_new(name)) return name;
    const Point whole = size(texture);
    const float scale = std::min(1.0f, largest / std::max(whole.x, whole.y));
    waiting.push_back({ name, texture, 0, "", { 0, 0, whole.x, whole.y }, (int32_t)(whole.x * scale), (int32_t)(whole.y * scale) });
    return name;
}

std::string pictures::shape(Thing mesh, Thing texture, const std::string& called, int largest)
{
    const std::string name = plain(called);
    if (!is_new(name)) return name;
    const Spot half = call<Bounds>(mesh, "get_bounds").half;
    const float scale = largest / std::max(half.x, half.z);
    waiting.push_back({ name, texture, mesh, "", {}, std::max<int32_t>(1, half.x * scale), std::max<int32_t>(1, half.z * scale) });
    return name;
}

void pictures::cut(const char* texture, const char* name, float x, float y, float width, float height)
{
    if (is_new(name)) waiting.push_back({ name, 0, 0, texture, { x, y, width, height }, (int32_t)width, (int32_t)height });
}

static Thing texture_named(const std::string& name)
{
    static std::map<std::string, Thing> found;
    Thing& one = found[name];
    if (one && alive(one)) return one;
    for (Thing texture : array(ask(type("Resources", "UnityEngine"), "FindObjectsOfTypeAll", type_of(type("Texture2D", "UnityEngine")))))
        if (text(call(texture, "get_name")) == name) return one = keep(texture);
    return one = 0;
}

static void copy(Thing texture, Area part, Thing canvas)
{
    static const auto blit = engine<void (*)(void*, void*, Point*, Point*)>("UnityEngine.Graphics::Blit4_Injected(System.IntPtr,System.IntPtr,UnityEngine.Vector2&,UnityEngine.Vector2&)");
    const Point whole = size(texture);
    Point scale = { part.width / whole.x, part.height / whole.y }, offset = { part.x / whole.x, 1 - (part.y + part.height) / whole.y };
    blit(native(texture), native(canvas), &scale, &offset);
}

static Thing unity(const char* name) { return type_of(type(name, "UnityEngine")); }

static Thing with(const char* part)
{
    Thing object = make(type("GameObject", "UnityEngine"), words("Bottom screen"));
    ask<void>(type("Object", "UnityEngine"), "DontDestroyOnLoad", object);
    call<void>(object, "set_layer", (int32_t)LAYER);
    return keep(call(object, "AddComponent", unity(part)));
}

static Thing viewer()
{
    Thing camera = with("Camera");
    call<void>(camera, "set_enabled", false);
    call<void>(call(camera, "get_transform"), "set_position", Spot{ 0, AWAY, 0 });
    call<void>(camera, "set_cullingMask", (int32_t)(1u << LAYER));
    call<void>(camera, "set_clearFlags", (int32_t)SOLID);
    call<void>(camera, "set_backgroundColor", Color{ 0, 0, 0, 0 });
    call<void>(camera, "set_orthographic", true);
    call<void>(camera, "set_farClipPlane", 2 * NEARBY);
    call<void>(camera, "set_allowHDR", false);
    call<void>(camera, "set_allowMSAA", false);
    call<void>(camera, "set_useOcclusionCulling", false);
    return camera;
}

static Thing model()
{
    Thing filter = with("MeshFilter"), renderer = call(call(filter, "get_gameObject"), "AddComponent", unity("MeshRenderer"));
    Thing material = il2cpp_object_new(type("Material", "UnityEngine")), shader = ask(type("Shader", "UnityEngine"), "Find", words("Hidden/BlitCopy"));
    engine<void (*)(Thing, void*)>("UnityEngine.Material::CreateWithShader_Injected(UnityEngine.Material,System.IntPtr)")(material, native(shader));
    call<void>(renderer, "set_sharedMaterial", material);
    call<void>(call(filter, "get_transform"), "set_eulerAngles", Spot{ 90, 180, 0 });
    return filter;
}

static void draw(Thing texture, Thing mesh, Thing canvas)
{
    static Thing camera = viewer(), filter = model();
    Thing object = call(filter, "get_gameObject");
    const Bounds size = call<Bounds>(mesh, "get_bounds");
    call<void>(object, "SetActive", true);
    call<void>(filter, "set_sharedMesh", mesh);
    call<void>(call(call(object, "GetComponent", unity("MeshRenderer")), "get_sharedMaterial"), "set_mainTexture", texture);
    call<void>(call(filter, "get_transform"), "set_position", Spot{ size.center.x, AWAY + size.center.z, NEARBY });
    call<void>(camera, "set_orthographicSize", size.half.z);
    call<void>(camera, "set_targetTexture", canvas);
    call<void>(camera, "Render");
    call<void>(camera, "set_targetTexture", (Thing)0);
    call<void>(object, "SetActive", false);
}

static void save(const std::string& path, Thing bytes)
{
    const std::string part = path + ".part";
    FILE* file = fopen(part.c_str(), "wb");
    fwrite((char*)bytes + il2cpp_array_object_header_size(), 1, il2cpp_array_length((Il2CppArray*)bytes), file);
    fclose(file);
    rename(part.c_str(), path.c_str());
}

static void write(const Job& job)
{
    Il2CppClass* target = type("RenderTexture", "UnityEngine"), * object = type("Object", "UnityEngine");
    Thing canvas = make(target, job.width, job.height, (int32_t)0), before = ask(target, "get_active");
    if (job.mesh) draw(job.texture, job.mesh, canvas);
    else copy(job.texture, job.part, canvas);
    ask<void>(target, "set_active", canvas);
    Thing seen = make(type("Texture2D", "UnityEngine"), job.width, job.height);
    call<void>(seen, "ReadPixels", Area{ 0, 0, (float)job.width, (float)job.height }, (int32_t)0, (int32_t)0);
    ask<void>(target, "set_active", before);
    save(path(job.name), ask(type("ImageConversion", "UnityEngine"), "EncodeToPNG", seen));
    ask<void>(object, "Destroy", canvas);
    ask<void>(object, "Destroy", seen);
}

bool pictures::working()
{
    if (waiting.empty()) return false;
    Job job = waiting.front();
    waiting.pop_front();
    if (!job.texture) job.texture = texture_named(job.from);
    if (job.texture && alive(job.texture)) write(job);
    return true;
}
