#if UNITY_ANDROID && !UNITY_EDITOR
using System.Reflection;
using UnityEngine;
using UnityEngine.Video;

public sealed class LogoVideo : MonoBehaviour
{
    const float Patience = 9f;

    static readonly MethodInfo Finished = typeof(VideoPlayer).GetMethod(
        "InvokeLoopPointReachedCallback_Internal", BindingFlags.Static | BindingFlags.NonPublic);

    readonly LogoRules rules = new LogoRules(Patience);
    SplashController splash;

    public static void Watch(GameObject holder) => holder.AddComponent<LogoVideo>();

    void Start() => splash = FindObjectOfType<SplashController>();

    void Update()
    {
        if (splash == null)
        {
            Destroy(this);
            return;
        }
        var player = DsPrivate.Get<VideoPlayer>(splash, "t17Video");
        if (player == null || player.targetCamera == null) return;
        if (!rules.HasEnded(player.frame, (long)player.frameCount, Time.unscaledDeltaTime)) return;
        Debug.Log($"logo: ended at picture {player.frame} of {player.frameCount}");
        Finished.Invoke(null, new object[] { player });
        Destroy(this);
    }
}
#endif
