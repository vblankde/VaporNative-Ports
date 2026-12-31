#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using System.Runtime.InteropServices;
using Steamworks;
using UnityEngine;

public sealed class ServerAnswers : MonoBehaviour
{
    const int AtOnce = 100;

    enum Kind { Found = 1, ListDone, Answered, Silent }

    [StructLayout(LayoutKind.Sequential)]
    struct Answer
    {
        public int Kind;
        public int Index;
        public IntPtr Listener;
        public IntPtr Request;
        public IntPtr Server;
    }

    [DllImport("steam_api")]
    [return: MarshalAs(UnmanagedType.I1)]
    static extern bool VaporNative_NextServerAnswer(out Answer answer);

    public static void Watch()
    {
        var holder = new GameObject("ServerAnswers");
        DontDestroyOnLoad(holder);
        holder.AddComponent<ServerAnswers>();
    }

    void Update()
    {
        for (int count = 0; count < AtOnce && VaporNative_NextServerAnswer(out var answer); count++) Pass(answer);
    }

    static void Pass(Answer answer)
    {
        var request = new HServerListRequest(answer.Request);
        switch ((Kind)answer.Kind)
        {
            case Kind.Found:
                DsPrivate.Call(ZSteamMatchmaking.instance, "OnServerResponded", request, answer.Index);
                break;
            case Kind.ListDone:
                DsPrivate.Call(ZSteamMatchmaking.instance, "OnRefreshComplete", request, EMatchMakingServerResponse.eServerResponded);
                break;
            case Kind.Answered:
                DsPrivate.Call(ZSteamMatchmaking.instance, "OnPingRespond", Marshal.PtrToStructure<gameserveritem_t>(answer.Server));
                break;
            case Kind.Silent:
                DsPrivate.Call(ZSteamMatchmaking.instance, "OnPingFailed");
                break;
        }
    }
}
#endif
