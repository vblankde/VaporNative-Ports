#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;
using UnityEngine.SceneManagement;

public static class QuitButton
{
    public static void Watch()
    {
        SceneManager.sceneLoaded += (scene, mode) => TakeOver();
        TakeOver();
    }

    static void TakeOver()
    {
        foreach (var original in Object.FindObjectsOfType<QuitGameButton>(true))
        {
            DsPrivate.Get<BasicButtonWrapper>(original, "button").OnClick = Application.Quit;
            Object.DestroyImmediate(original);
        }
    }
}
#endif
