using System;
using System.IO;
using UnityEngine;

public static class SteamClient
{
    const ulong Nobody = 76561197960265729;

    static ulong _account;

    public static void Available() { }

    public static void KeepNothing<T>(T structure, IntPtr place, bool deleteOld) { }

    public static void KeepOurPlatform(object platform) { }

    public static bool IsSteamDeck() => false;

    public static bool IsBigPicture() => false;

    public static string PersonaName() => "Player";

    public static int DlcCount() => 0;

    public static ulong SteamId(IntPtr user) => Account();

    public static ulong Account()
    {
        if (_account != 0) return _account;
        foreach (string line in File.ReadAllLines(Path.Combine(Application.persistentDataPath, "game-settings.txt")))
        {
            if (line.StartsWith("account=", StringComparison.Ordinal)) ulong.TryParse(line.Substring(8), out _account);
        }
        if (_account == 0) _account = Nobody;
        return _account;
    }
}
