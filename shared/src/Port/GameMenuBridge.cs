#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;

public enum ExitAnswer { Saved, NotNow, Failed }

public class GameMenuBridge : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        var bridge = new GameObject("GameMenuBridge");
        DontDestroyOnLoad(bridge);
        bridge.AddComponent<GameMenuBridge>();
    }

    void ReloadSettings(string unused) => PortSettings.Reload();

    void SaveAndClose(string unused) => GameExit.Save(answer =>
    {
        if (answer == ExitAnswer.Saved) Application.Quit();
        else PlayerHost.Tell("closeRefused", answer == ExitAnswer.Failed);
    });

    void KeyboardDone(string text) => VaporKeyboard.Finish(text);

    void KeyboardClosed(string unused) => VaporKeyboard.Finish(null);

    void CloseWithoutSaving(string unused) => Application.Quit();
}
#endif
