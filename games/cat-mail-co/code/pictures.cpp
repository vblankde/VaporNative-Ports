#include "pictures.h"
#include "page.h"
#include <algorithm>
#include <deque>
#include <fcntl.h>
#include <set>
#include <sys/mman.h>
#include <sys/stat.h>
#include <unistd.h>

using namespace game;

struct Vector { float x, y; };
struct Area { float x, y, width, height; };
struct Job { std::string name, texture; Thing sprite; Area area; };

enum { BEFORE_A_FONT = 512 };
static std::deque<Job> waiting;
static std::set<std::string> known;

static std::string path(const std::string& name) { return page::folder() + "/" + name + ".png"; }

static bool is_new(const std::string& name) { return known.insert(path(name)).second && access(path(name).c_str(), F_OK); }

std::string pictures::of(Thing sprite)
{
    std::string name = text(call(sprite, "get_name"));
    for (char& c : name) if (!isalnum((unsigned char)c)) c = '_';
    if (is_new(name)) waiting.push_back({ name, "", sprite, {} });
    return name;
}

void pictures::cut(const char* texture, const char* name, int x, int y, int width, int height)
{
    if (is_new(name)) waiting.push_back({ name, texture, 0, { (float)x, (float)y, (float)width, (float)height } });
}

static Thing texture_named(const std::string& name)
{
    for (Thing one : array(ask(type("Resources", "UnityEngine"), "FindObjectsOfTypeAll", type_of(type("Texture2D", "UnityEngine")))))
        if (text(call(one, "get_name")) == name) return one;
    return 0;
}

static void keep(const std::string& path, const void* bytes, size_t size)
{
    const std::string part = path + ".part";
    FILE* file = fopen(part.c_str(), "wb");
    fwrite(bytes, 1, size, file);
    fclose(file);
    rename(part.c_str(), path.c_str());
}

void pictures::font(const char* called, const char* name)
{
    const std::string path = page::folder() + "/" + name + ".ttf";
    if (!known.insert(path).second || !access(path.c_str(), F_OK)) return;
    const int file = open(game::archive().c_str(), O_RDONLY);
    struct stat about;
    fstat(file, &about);
    const char* all = (const char*)mmap(0, about.st_size, PROT_READ, MAP_PRIVATE, file, 0);
    const char* end = all + about.st_size;
    static const char start[] = { 0, 1, 0, 0, 0 };
    for (const char* at = all; (at = (const char*)memmem(at, end - at, start, sizeof start)); at++)
    {
        if (at - all < BEFORE_A_FONT || end - at < BEFORE_A_FONT) continue;
        const uint32_t size = *(const uint32_t*)(at - 4);
        if (size < BEFORE_A_FONT || size > end - at) continue;
        if (!memmem(at, BEFORE_A_FONT, "glyf", 4) || !memmem(at - BEFORE_A_FONT, BEFORE_A_FONT, called, strlen(called))) continue;
        keep(path, at, size);
        break;
    }
    munmap((void*)all, about.st_size);
    close(file);
}

static void write(const std::string& name, Thing texture, Area area)
{
    const float wide = (float)call<int32_t>(texture, "get_width"), high = (float)call<int32_t>(texture, "get_height");
    int32_t width = (int32_t)area.width, height = (int32_t)area.height;
    Il2CppClass* graphics = type("Graphics", "UnityEngine");
    Il2CppClass* target = type("RenderTexture", "UnityEngine");
    Thing canvas = make(target, width, height, (int32_t)0);
    Thing before = ask(target, "get_active");
    ask<void>(graphics, "Blit", texture, canvas, Vector{ area.width / wide, area.height / high }, Vector{ area.x / wide, area.y / high });
    ask<void>(target, "set_active", canvas);
    Thing copy = make(type("Texture2D", "UnityEngine"), width, height);
    call<void>(copy, "ReadPixels", Area{ 0, 0, area.width, area.height }, (int32_t)0, (int32_t)0);
    ask<void>(target, "set_active", before);
    Thing png = ask(type("ImageConversion", "UnityEngine"), "EncodeToPNG", copy);
    Il2CppClass* object = type("Object", "UnityEngine");
    ask<void>(object, "Destroy", canvas);
    ask<void>(object, "Destroy", copy);
    keep(path(name), (char*)png + il2cpp_array_object_header_size(), il2cpp_array_length((Il2CppArray*)png));
}

bool pictures::working()
{
    if (waiting.empty()) return false;
    Job job = waiting.front();
    waiting.pop_front();
    if (job.sprite)
    {
        write(job.name, call(job.sprite, "get_texture"), call<Area>(job.sprite, "get_textureRect"));
        return true;
    }
    Thing texture = texture_named(job.texture);
    if (texture)
    {
        job.area.y = (float)call<int32_t>(texture, "get_height") - job.area.y - job.area.height;
        write(job.name, texture, job.area);
    }
    return true;
}
