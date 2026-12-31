#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;

public sealed class VideoEnd : MonoBehaviour
{
    public static void Watch()
    {
        var holder = new GameObject("VideoEnd");
        DontDestroyOnLoad(holder);
        holder.AddComponent<VideoEnd>();
    }

    void Update()
    {
        if (CinematicsManager.s_instance == null) return;
        var player = CinematicsManager.s_instance.m_videoPlayer;
        if (!VideoRules.HasEnded(player.isPlaying, player.isLooping, player.frame, (long)player.frameCount)) return;
        Debug.Log($"video: ended at picture {player.frame} of {player.frameCount}");
        player.Pause();
    }
}
#endif
