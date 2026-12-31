using System;

public static class SteamClient
{
    public static void KeepNothing<T>(T structure, IntPtr place, bool deleteOld) { }

    public static void KeepOurPlatform(object platform) { }

    public static void IgnoreWarnings(object hook) { }
}
