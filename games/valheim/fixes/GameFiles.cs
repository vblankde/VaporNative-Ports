using System.IO;
using UnityEngine;

public static class GameFiles
{
    static string _folder;

    public static string Folder()
    {
        if (_folder == null)
        {
            string written = Path.Combine(Application.persistentDataPath, "profiles/valheim/content-path.txt");
            _folder = Path.GetDirectoryName(File.ReadAllText(written).Trim());
        }
        return _folder;
    }

    public static RuntimePlatform Platform() => RuntimePlatform.LinuxPlayer;

    public static long FreeSpace(string path)
    {
        using (var space = new AndroidJavaObject("android.os.StatFs", Application.persistentDataPath))
            return space.Call<long>("getAvailableBytes");
    }
}
