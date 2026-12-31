#if UNITY_ANDROID && !UNITY_EDITOR
using System;

public static class GameExit
{
    public static void Save(Action<ExitAnswer> done)
    {
        if (Game.instance == null || ZNet.instance == null)
        {
            done(ExitAnswer.Saved);
            return;
        }
        if (!ZNet.instance.EnoughDiskSpaceAvailable(out _))
        {
            done(ExitAnswer.Failed);
            return;
        }
        Game.instance.Logout();
        done(ExitAnswer.Saved);
    }
}
#endif
