#include "second.h"
#include "game.h"
#include "codegen/il2cpp-codegen.h"
#include <dlfcn.h>
#include <deque>
#include <jni.h>

using namespace game;

enum { STAND_IN = 16, STEADY = 10, SETTLE = 90, UNKNOWN = 60, HEADER = 4, STRIDE = 5 };
enum Step { WAITING, ASKED, ATTACHING, READY };
static Step step;
static jobject activity;
static std::deque<second::Touch> touches;

static JNIEnv* java()
{
    static JavaVM* machine;
    jsize count;
    if (!machine) ((jint (*)(JavaVM**, jsize, jsize*))dlsym(dlopen("libnativehelper.so", RTLD_NOW), "JNI_GetCreatedJavaVMs"))(&machine, 1, &count);
    JNIEnv* env;
    machine->AttachCurrentThread(&env, 0);
    return env;
}

static void find_activity(JNIEnv* env)
{
    jclass threads = env->FindClass("android/app/ActivityThread");
    jobject app = env->CallStaticObjectMethod(threads, env->GetStaticMethodID(threads, "currentApplication", "()Landroid/app/Application;"));
    jobject loader = env->CallObjectMethod(app, env->GetMethodID(env->GetObjectClass(app), "getClassLoader", "()Ljava/lang/ClassLoader;"));
    jmethodID load = env->GetMethodID(env->GetObjectClass(loader), "loadClass", "(Ljava/lang/String;)Ljava/lang/Class;");
    jclass player = (jclass)env->CallObjectMethod(loader, load, env->NewStringUTF("com.unity3d.player.UnityPlayer"));
    activity = env->NewGlobalRef(env->GetStaticObjectField(player, env->GetStaticFieldID(player, "currentActivity", "Landroid/app/Activity;")));
}

static Thing display()
{
    Thing all = 0;
    il2cpp_field_static_get_value(field(type("Display", "UnityEngine"), "displays"), &all);
    const std::vector<Thing> found = array(all);
    return found.size() > second::INDEX ? found[second::INDEX] : 0;
}

static void activate(Thing screen)
{
    struct { uint32_t frames, seconds; } rate = { 60, 1 };
    static const auto switch_on = (void (*)(void*, int32_t, int32_t, void*))il2cpp_codegen_resolve_icall("UnityEngine.Display::ActivateDisplayImpl_Injected(System.IntPtr,System.Int32,System.Int32,UnityEngine.RefreshRate&)");
    JNIEnv* env = java();
    env->PushLocalFrame(16);
    if (!activity) find_activity(env);
    env->CallVoidMethod(activity, env->GetMethodID(env->GetObjectClass(activity), "setSecondaryDisplayEnabled", "(Z)V"), true);
    env->PopLocalFrame(0);
    switch_on(get<void*>(screen, "nativeDisplay"), 0, 0, &rate);
}

bool second::connected()
{
    static int frames, waited;
    Thing screen = display();
    if (!screen) return step = WAITING, false;
    if (step == WAITING)
    {
        activate(screen);
        step = ASKED;
        frames = 0;
    }
    else if (step == ASKED && ++frames == SETTLE)
    {
        call<void>(screen, "get_colorBuffer");
        step = ATTACHING;
        frames = waited = 0;
    }
    else if (step == ATTACHING)
    {
        const int32_t width = call<int32_t>(screen, "get_renderingWidth");
        waited++;
        frames = width > STAND_IN ? frames + 1 : 0;
        if (frames == STEADY || (!width && waited == UNKNOWN)) step = READY;
    }
    return step == READY;
}

bool second::touched(Touch& touch)
{
    if (touches.empty())
    {
        JNIEnv* env = java();
        env->PushLocalFrame(4);
        jdoubleArray batch = (jdoubleArray)env->CallObjectMethod(activity, env->GetMethodID(env->GetObjectClass(activity), "pollSecondaryDisplayTouches", "()[D"));
        const jsize length = env->GetArrayLength(batch);
        std::vector<double> all(length);
        env->GetDoubleArrayRegion(batch, 0, length, all.data());
        env->PopLocalFrame(0);
        for (jsize k = HEADER; k + STRIDE <= length; k += STRIDE)
            touches.push_back({ (int)all[k], (int)all[k + 1], (float)all[k + 2] * WIDE, (float)all[k + 3] * HIGH });
    }
    if (touches.empty()) return false;
    touch = touches.front();
    touches.pop_front();
    return true;
}
