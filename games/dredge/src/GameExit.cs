#if UNITY_ANDROID && !UNITY_EDITOR
using System;

public static class GameExit
{
    public static void Save(Action<ExitAnswer> done)
    {
        var game = GameManager.Instance;
        if (game == null || !game.IsPlaying)
        {
            done(ExitAnswer.Saved);
            return;
        }
        if (!game.Player.IsDocked || game.SaveData.ForbidSave)
        {
            done(ExitAnswer.NotNow);
            return;
        }
        game.Save();
        done(ExitAnswer.Saved);
    }
}
#endif
