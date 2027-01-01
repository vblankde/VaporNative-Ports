#include "il2cpp-config.h"
#include "il2cpp-class-internals.h"
#include "il2cpp-object-internals.h"
#include "codegen/il2cpp-codegen.h"
#include "gc/GCHandle.h"
#include "gc/GarbageCollector.h"
#include "gc/gc_wrapper.h"
#include "icalls/mscorlib/System.Threading/NativeEventCalls.h"
#include "icalls/mscorlib/System.Threading/Thread.h"
#include "icalls/mscorlib/System.Threading/WaitHandle.h"
#include "os/Environment.h"
#include "os/Event.h"
#include "os/File.h"
#include "os/Locale.h"
#include "os/Thread.h"
#include "utils/Memory.h"
#include "utils/StringUtils.h"
#include "vm/Exception.h"
#include "vm/Path.h"
#include "vm/Thread.h"
#include <algorithm>
#include <cerrno>
#include <climits>
#include <linux/futex.h>
#include <new>
#include <sched.h>
#include <string>
#include <sys/syscall.h>
#include <time.h>
#include <unistd.h>

using namespace il2cpp;
struct S { uint64_t r[16]; };
enum { RAX = 0, RCX = 1, RDX = 2, RSP = 4, R8 = 8, R9 = 9 };
#define A(T, reg) ((T)s->r[reg])
extern "C" uint8_t* guest;
extern "C" void die(const char* why, unsigned long at);
void* windows_function(const std::string& module, const std::string& name);
extern "C" void GC_dirty_inner(const void*);
extern "C" void current_folder(S* s);
bool ves_icall_System_Threading_ThreadPool_InitializeVMTp(bool*);
void add_display();
void start_before_copying();

struct Text
{
    union { char near[16]; char* far; };
    uint64_t size, room;
    const char* begin() const { return room < 16 ? near : far; }
};
struct Outcome
{
    uint64_t value;
    int32_t code;
    Text message;
    int32_t result;
};
static_assert(sizeof(Outcome) == 0x38, "the game reads this layout");

static char* text_room(size_t size)
{
    if (size < 0x1000) return (char*)operator new(size);
    char* all = (char*)operator new(size + 0x27);
    char* at = (char*)(((uintptr_t)all + 0x27) & ~(uintptr_t)0x1f);
    ((char**)at)[-1] = all;
    return at;
}
static void drop(Text* t)
{
    if (t->room >= 16) operator delete(t->room + 1 < 0x1000 ? t->far : ((char**)t->far)[-1]);
}
static void put(Text* t, const std::string& from)
{
    t->size = from.size();
    t->room = std::max<uint64_t>(15, from.size() | 15);
    char* to = t->near;
    if (t->room > 15) to = t->far = text_room(t->room + 1);
    memcpy(to, from.c_str(), from.size() + 1);
}
static std::string windows_path(std::string path)
{
    std::replace(path.begin(), path.end(), '/', '\\');
    return "C:" + path;
}
static std::string own_path(std::string path)
{
    std::replace(path.begin(), path.end(), '\\', '/');
    return path.size() > 1 && path[1] == ':' ? path.substr(2) : path;
}
static uint64_t outcome(S* s, Il2CppGCHandle handle)
{
    Outcome* to = A(Outcome*, RCX);
    to->value = (uint64_t)handle;
    to->code = to->result = 0;
    put(&to->message, "");
    return s->r[RCX];
}
static uint64_t event_of(uint64_t safe_handle) { return *(uint64_t*)(safe_handle + 0x10); }

extern "C"
{
void text_empty(S* s) { put(A(Text*, RCX), ""); s->r[RAX] = s->r[RCX]; }
void text_locale(S* s)
{
    const std::string locale = os::Locale::GetLocale();
    put(A(Text*, RCX), locale.empty() ? "en-US" : locale);
    s->r[RAX] = s->r[RCX];
}
void text_temp_folder(S* s) { put(A(Text*, RCX), windows_path(vm::Path::GetTempPath()) + "\\"); s->r[RAX] = s->r[RCX]; }
void text_system_version(S* s) { die("the version of Windows was asked for", 0x305a90); }
void text_from_wide(S* s)
{
    const Il2CppChar* from = A(const Il2CppChar*, RDX);
    Text* to = A(Text*, R9);
    const std::string all = std::string(to->begin(), to->size) + utils::StringUtils::Utf16ToUtf8(from, (int)(A(const Il2CppChar*, R8) - from));
    drop(to);
    put(to, all);
    *A(uint64_t*, RCX) = (uint64_t)to;
    s->r[RAX] = s->r[RCX];
}
void text_from_wide_up_to(S* s)
{
    const Il2CppChar* from = A(const Il2CppChar*, RDX);
    const int32_t limit = A(int32_t, R8);
    int32_t size = 0;
    while (from[size] && size != limit) size++;
    put(A(Text*, RCX), utils::StringUtils::Utf16ToUtf8(from, size));
    s->r[RAX] = s->r[RCX];
}

void handle_new(S* s) { s->r[RAX] = (uint64_t)(A(int32_t, RCX) < 2 ? gc::GCHandle::NewWeakref(A(Il2CppObject*, RDX), false).Get() : gc::GCHandle::New(A(Il2CppObject*, RDX), A(int32_t, RCX) == 3)); }
void handle_new_weak(S* s) { s->r[RAX] = outcome(s, gc::GCHandle::NewWeakref(A(Il2CppObject*, RDX), false).Get()); }
void handle_change(S* s) { s->r[RAX] = outcome(s, gc::GCHandle::GetTargetHandle(A(Il2CppObject*, RDX), A(Il2CppGCHandle, R8), A(int32_t, R9)).Get()); }
void handles_return(S* s)
{
    struct List { Il2CppObject object; Il2CppArray* items; int32_t size, version; };
    struct Pool { Il2CppObject object; List* list; int32_t used; };
    Pool* pool = A(Pool*, RCX);
    const Il2CppGCHandle* handles = (const Il2CppGCHandle*)(pool->list->items + 1);
    for (int32_t k = 0; k < pool->used; k++) gc::GCHandle::GetTargetHandle(0, handles[k], -1);
    pool->used = 0;
}
void gc_memory(S* s) { s->r[RAX] = (uint64_t)(s->r[RDX] ? GC_malloc(s->r[RCX]) : GC_malloc_atomic(s->r[RCX])); }

void event_make(S* s) { new (A(void*, RCX)) os::Event(A(bool, RDX), A(bool, R8)); s->r[RAX] = s->r[RCX]; }
void event_set(S* s) { s->r[RAX] = A(os::Event*, RCX)->Set(); }
void event_reset(S* s) { s->r[RAX] = icalls::mscorlib::System::Threading::NativeEventCalls::ResetEvent_internal(event_of(s->r[RCX])); }
void wait_one(S* s)
{
    intptr_t handle = event_of(s->r[RCX]);
    s->r[RAX] = (uint32_t)icalls::mscorlib::System::Threading::WaitHandle::Wait_internal(&handle, 1, false, A(int32_t, RDX));
}
void thread_make(S* s) { new (A(void*, RCX)) os::Thread(); s->r[RAX] = s->r[RCX]; }
void thread_join(S* s) { icalls::mscorlib::System::Threading::Thread::JoinInternal(A(Il2CppThread*, RCX), -1); }
void thread_sleep(S* s) { os::Thread::Sleep(A(uint32_t, RDX), A(bool, R8)); s->r[RAX] = (uint32_t)-2; }
void thread_pool_ready(S*) { bool track; ves_icall_System_Threading_ThreadPool_InitializeVMTp(&track); }

void raise_error(S* s) { vm::Exception::Raise(A(Il2CppException*, RCX)); }
void file_open(S* s)
{
    const Text* path = A(const Text*, RCX);
    const uint64_t* more = (const uint64_t*)(s->r[RSP] + 0x28);
    s->r[RAX] = (uint64_t)os::File::Open(own_path(std::string(path->begin(), path->size)), A(int, RDX), A(int, R8), A(int, R9), (int)more[0], (int*)more[1]);
}
}

static int32_t file_result(int error)
{
    errno = error;
    return !error;
}
static int32_t close_file(os::FileHandle* file)
{
    static const auto close_other = (int32_t (*)(void*))windows_function("kernel32", "CloseHandle");
    if (close_other(file)) return 1;
    int error = 0;
    os::File::Close(file, &error);
    return file_result(error);
}
static int32_t file_size(os::FileHandle* file, int64_t* size)
{
    int error = 0;
    *size = os::File::GetLength(file, &error);
    return file_result(error);
}
static int32_t move_in_file(os::FileHandle* file, int64_t distance, int64_t* place, uint32_t from)
{
    int error = 0;
    const int64_t now = os::File::Seek(file, distance, from, &error);
    if (place) *place = now;
    return file_result(error);
}
static int32_t read_file(os::FileHandle* file, char* to, uint32_t size, uint32_t* got, void*)
{
    int error = 0;
    *got = (uint32_t)os::File::Read(file, to, (int)size, &error);
    return file_result(error);
}
static uint32_t file_kind(os::FileHandle* file) { return os::File::GetFileType(file); }
static uint32_t last_error() { return errno; }

enum Slot : uint32_t { NO_SLOT, THREAD, THREAD_DATA, SYSTEM_THREAD };
static void* thread_slot(uint32_t slot)
{
    alignas(16) static char system_thread[0x100];
    if (slot == SYSTEM_THREAD) return system_thread;
    Il2CppThread* now = vm::Thread::Current();
    if (!now || slot == THREAD) return now;
    return now->GetInternalThread()->static_data;
}
static int64_t thread_number() { return gettid(); }
static void futex_wait(int32_t* at, int32_t expected, uint32_t milliseconds)
{
    const timespec limit = { milliseconds / 1000, (long)(milliseconds % 1000) * 1000000 };
    syscall(SYS_futex, at, FUTEX_WAIT_PRIVATE, expected, milliseconds == UINT_MAX ? 0 : &limit, 0, 0);
}
static void futex_wake(int32_t* at, uint32_t count, int32_t) { syscall(SYS_futex, at, FUTEX_WAKE_PRIVATE, std::min<uint32_t>(count, INT_MAX), 0, 0, 0); }
static int32_t give_way() { return !sched_yield(); }

static uint64_t ticks(clockid_t clock)
{
    timespec now;
    clock_gettime(clock, &now);
    return now.tv_sec * 10000000ull + now.tv_nsec / 100;
}
static int32_t counter(uint64_t* now) { *now = ticks(CLOCK_MONOTONIC); return 1; }
static int32_t counter_speed(uint64_t* speed) { *speed = 10000000; return 1; }
static void file_time(uint64_t* now) { *now = ticks(CLOCK_REALTIME) + 116444736000000000ull; }
static void system_info(void* to)
{
    struct { uint16_t kind, reserved; uint32_t page; uint64_t low, high, active; uint32_t count, type, step; uint16_t level, revision; } info = {};
    info.kind = 9;
    info.page = 4096;
    info.low = 0x10000;
    info.high = 0x7ffffffeffff;
    info.count = os::Environment::GetProcessorCount();
    info.active = (1ull << info.count) - 1;
    info.type = 8664;
    info.step = 0x10000;
    memcpy(to, &info, 0x30);
}
static int32_t host_name(char* to, int32_t size) { return gethostname(to, size); }
static void* some_memory(uint32_t flags, size_t size) { return flags & 0x40 ? calloc(1, size) : malloc(size); }
static void* let_go(void* memory) { free(memory); return 0; }
static uint64_t nothing_there() { return 0; }

static const RuntimeMethod* method_at(uint32_t at) { return *(const RuntimeMethod**)(guest + at); }

extern "C" void find_type(S* s) { s->r[RAX] = (uint64_t)il2cpp_codegen_get_type(A(String_t*, RCX), method_at(0x3983000), A(const RuntimeMethod*, R8)); }

extern "C" void find_type_or_throw(S* s) { s->r[RAX] = (uint64_t)il2cpp_codegen_get_type(A(String_t*, RCX), A(bool, RDX), method_at(0x397fc10), A(const RuntimeMethod*, R9)); }

extern "C" void find_type_any_case(S* s)
{
    const RuntimeMethod* caller = *(const RuntimeMethod**)(s->r[RSP] + 0x28);
    s->r[RAX] = (uint64_t)il2cpp_codegen_get_type(A(String_t*, RCX), A(bool, RDX), A(bool, R8), method_at(0x395e1f8), caller);
}

extern "C" void folder_here(S* s)
{
    int32_t problem;
    s->r[RCX] = (uint64_t)&problem;
    current_folder(s);
}

static const int CHANGED_WORDS = 1 << 15, PAGE_BITS = 12;
static GC_on_collection_event_proc next_event;

static void pass_on_changes(GC_EventType event)
{
    if (event == GC_EVENT_POST_STOP_WORLD)
    {
        uint64_t* changed = (uint64_t*)(guest + 0x3b9f320);
        for (uint64_t word = 0; word < CHANGED_WORDS; word++)
        {
            for (uint64_t left = changed[word]; left; left &= left - 1)
                GC_dirty_inner((void*)((word * 64 + __builtin_ctzll(left)) << PAGE_BITS));
            changed[word] = 0;
        }
    }
    next_event(event);
}

extern "C" void game_loaded()
{
    gc::GarbageCollector::Initialize();
    next_event = GC_get_on_collection_event();
    GC_set_on_collection_event(pass_on_changes);
    *(int32_t*)(guest + 0x3b40f0c) = 1;
    static uint32_t slots[] = { THREAD, THREAD_DATA, SYSTEM_THREAD };
    alignas(16) static uint64_t open_searches[32], open_sockets[32], assembly_names[32];
    for (int k = 0; k < 3; k++) open_sockets[k] = (uint64_t)open_sockets;
    open_sockets[3] = 0x101;
    const struct { uint32_t at; const void* value; } values[] = {
        { 0x2e89088, (void*)close_file }, { 0x2e89118, windows_function("kernel32", "FindClose") }, { 0x2e890a0, (void*)give_way }, { 0x2e89138, (void*)system_info }, { 0x2e89190, (void*)read_file },
        { 0x2e891a0, (void*)file_size }, { 0x2e891b0, (void*)nothing_there }, { 0x2e89230, (void*)move_in_file }, { 0x2e89260, (void*)file_kind },
        { 0x2e89290, (void*)some_memory }, { 0x2e892c0, (void*)nothing_there }, { 0x2e892d0, (void*)counter_speed }, { 0x2e892e0, (void*)file_time },
        { 0x2e892e8, (void*)counter }, { 0x2e89490, (void*)thread_slot }, { 0x2e89548, (void*)let_go }, { 0x2e89550, (void*)last_error },
        { 0x2e896a8, (void*)host_name }, { 0x2e89780, (void*)futex_wait }, { 0x2e897b8, (void*)futex_wake }, { 0x2e897c0, (void*)thread_number },
        { 0x2e89818, (void*)free }, { 0x2e89828, (void*)malloc },
        { 0x3b3ca30, (void*)utils::Memory::Malloc }, { 0x3b3ca38, (void*)utils::Memory::AlignedMalloc }, { 0x3b3ca40, (void*)utils::Memory::Free },
        { 0x3b3ca48, (void*)utils::Memory::AlignedFree }, { 0x3b3ca50, (void*)utils::Memory::Calloc }, { 0x3b3ca58, (void*)utils::Memory::Realloc },
        { 0x3b3fa90, &slots[0] }, { 0x3b3fa98, &slots[1] }, { 0x3b40688, &slots[2] }, { 0x3b3fbe0, &slots[2] },
        { 0x3b40638, open_searches }, { 0x3b402f0, open_sockets }, { 0x3b40478, assembly_names },
    };
    for (const auto& one : values) *(const void**)(guest + one.at) = one.value;
    os::EventHandle event(0);
    memcpy(guest + 0x35b0bf8, *(void***)&event, 8 * sizeof(void*));
    add_display();
    start_before_copying();
}
