#include <cstdint>
#include <cstdlib>
#include <dlfcn.h>
#include <sys/mman.h>
#include <unistd.h>

using Copy = void (*)(char* device, void* from, void* to, int x, int y, int width, int height);
using Start = void (*)(char* device, int kind, bool primary);

static const uintptr_t SEND_MESSAGE = 0x9b994c, COPY_SCREEN = 0x112af04, START_COMMANDS = 0x112621c, COPY_ENTRY = 0x1949420, COMMANDS = 0x6d80;
static const int DRAWING = 2;
static char* unity;

static void copy_screen(char* device, void* from, void* to, int x, int y, int width, int height)
{
    if (!*(void**)(device + COMMANDS)) ((Start)(unity + START_COMMANDS))(device, DRAWING, true);
    ((Copy)(unity + COPY_SCREEN))(device, from, to, x, y, width, height);
}

void start_before_copying()
{
    unity = (char*)dlsym(dlopen("libunity.so", RTLD_NOLOAD | RTLD_NOW), "UnitySendMessage") - SEND_MESSAGE;
    void** entry = (void**)(unity + COPY_ENTRY);
    if (*entry != unity + COPY_SCREEN) abort();
    const uintptr_t page = getpagesize(), start = (uintptr_t)entry & ~(page - 1);
    mprotect((void*)start, page, PROT_READ | PROT_WRITE);
    *entry = (void*)copy_screen;
    mprotect((void*)start, page, PROT_READ);
}
