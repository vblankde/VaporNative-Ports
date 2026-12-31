using System.IO;
using UnityEngine;

public static class SaveFiles
{
    const string Removed = ".removed";

    public static string Folder() => Path.Combine(Application.persistentDataPath, "dredge");

    public static void SetAside(string file)
    {
        if (!File.Exists(file)) return;
        string aside = file + Removed;
        if (File.Exists(aside)) File.Delete(aside);
        File.Move(file, aside);
    }
}
