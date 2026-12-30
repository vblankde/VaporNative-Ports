#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using GlobalEnums;

public static class GameExit
{
    public static void Save(Action<ExitAnswer> done)
    {
        var game = GameManager.UnsafeInstance;
        if (game == null || game.IsMenuScene() || !HasSaveOpen(game.GameState))
        {
            done(ExitAnswer.Saved);
            return;
        }
        if (!CanSave(game))
        {
            done(ExitAnswer.NotNow);
            return;
        }
        Action<bool> saved = worked => done(worked ? ExitAnswer.Saved : ExitAnswer.Failed);
        game.StartCoroutine(game.ReturnToMainMenu(true, saved));
    }

    static bool HasSaveOpen(GameState state) =>
        state != GameState.INACTIVE && state != GameState.MAIN_MENU && state != GameState.PRIMER;

    static bool CanSave(GameManager game) =>
        (game.GameState == GameState.PLAYING || game.GameState == GameState.PAUSED) &&
        game.inputHandler.PauseAllowed && !game.playerData.disablePause && !game.playerData.disableSaveQuit;
}
#endif
