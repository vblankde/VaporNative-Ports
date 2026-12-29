#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using UnityEngine;

public static class PlayerHost
{
    public static void Tell(string method, params object[] values) => Use(activity => { activity.Call(method, values); return 0; });

    public static string Ask(string method) => Use(activity => activity.Call<string>(method));

    static T Use<T>(Func<AndroidJavaObject, T> work)
    {
        using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
        using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            return work(activity);
    }
}
#endif
