using System;
using System.IO;
using System.Linq;
using Splatform;

public sealed class CloudFolder : ISaveDataProvider, ISaveDataDepot
{
    const int MostFiles = 10000;
    const ulong Room = 10000000000;
    const string Unfinished = ".part";

    readonly string _root;

    public CloudFolder(string root)
    {
        _root = root;
        Directory.CreateDirectory(root);
    }

    public bool IsEnabled => true;

    public bool IsInitialized => true;

    public ulong TotalStorage => Room;

    public SaveDataAccess Access { get; private set; }

    public void InitializeAsync(InitializeSaveDataCompletedHandler completedHandler) => completedHandler?.Invoke(true);

    public bool MountDepot(string depotName, SaveDataAccess access, out ISaveDataDepot mountedDepot)
    {
        Access = access;
        mountedDepot = this;
        return true;
    }

    public bool Unmount(UnmountMode unmountMode)
    {
        Access = SaveDataAccess.None;
        return true;
    }

    public void Dispose() { }

    public bool FileExists(string filePath, out bool result, out bool isFileCorrupt)
    {
        isFileCorrupt = false;
        return FileExists(filePath, out result);
    }

    public bool FileExists(string filePath, out bool result)
    {
        result = File.Exists(Local(filePath));
        return true;
    }

    public bool DeleteFile(string filePath)
    {
        string file = Local(filePath);
        if (!File.Exists(file)) return false;
        File.Delete(file);
        return true;
    }

    public bool MoveFile(string filePath, string newFilePath, CloudStorageFileGrouping newFileGrouping) =>
        CopyFile(filePath, newFilePath, newFileGrouping) && DeleteFile(filePath);

    public bool CopyFile(string sourceFilePath, string destinationFilePath, CloudStorageFileGrouping destinationFileGrouping) =>
        ReadFile(sourceFilePath, out var data) && WriteFile(destinationFilePath, data, destinationFileGrouping);

    public bool ReadFile(string filePath, out byte[] data)
    {
        string file = Local(filePath);
        data = File.Exists(file) ? File.ReadAllBytes(file) : null;
        return data != null && data.Length > 0;
    }

    public bool WriteFile(string filePath, byte[] data, CloudStorageFileGrouping grouping, bool allowOverwrite = false)
    {
        if (data == null || data.Length == 0) return false;
        string file = Local(filePath);
        string part = file + Unfinished;
        Directory.CreateDirectory(Path.GetDirectoryName(file));
        using (var stream = File.Create(part))
        {
            stream.Write(data, 0, data.Length);
            stream.Flush(true);
        }
        if (File.Exists(file)) File.Delete(file);
        File.Move(part, file);
        return true;
    }

    public bool GetFileSize(string filePath, out ulong fileSize)
    {
        var file = new FileInfo(Local(filePath));
        fileSize = file.Exists ? (ulong)file.Length : 0;
        return true;
    }

    public bool GetStorageUsage(out ulong usage)
    {
        usage = Used();
        return true;
    }

    public bool GetFileCount(out uint fileCount)
    {
        fileCount = (uint)Names().Length;
        return true;
    }

    public bool GetStorageCapacity(out ulong capacity)
    {
        capacity = TotalStorage;
        return true;
    }

    public bool GetMaxFileCapacity(out int fileCapacity)
    {
        fileCapacity = MostFiles;
        return true;
    }

    public bool GetRemainingStorageCapacity(out long quota)
    {
        quota = (long)Room - (long)Used();
        return true;
    }

    public bool GetFileLimit(out uint fileLimit)
    {
        fileLimit = MostFiles;
        return true;
    }

    public bool GetLastModifiedTimeStamp(string filePath, out DateTime timeStamp)
    {
        timeStamp = File.GetLastWriteTimeUtc(Local(filePath));
        return true;
    }

    public bool GetAllFilePaths(out string[] allFilePaths)
    {
        allFilePaths = Names();
        return true;
    }

    public bool GetCorruptFiles(out string[] corruptFiles)
    {
        corruptFiles = new string[0];
        return true;
    }

    public string ListAllStorage() => string.Join("\n", Names());

    string Local(string name) => Path.Combine(_root, name.Replace('\\', '/').TrimStart('/'));

    string[] Names() => Directory.GetFiles(_root, "*", SearchOption.AllDirectories)
        .Where(file => !file.EndsWith(Unfinished, StringComparison.Ordinal))
        .Select(file => file.Substring(_root.Length + 1).Replace('\\', '/'))
        .ToArray();

    ulong Used() => (ulong)Names().Sum(name => new FileInfo(Local(name)).Length);
}
