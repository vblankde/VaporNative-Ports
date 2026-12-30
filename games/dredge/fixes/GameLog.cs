using UnityEngine;

public static class GameLog
{
    static readonly ILogger Own = new Logger(Debug.unityLogger.logHandler);

    public static ILogger Logger() => Own;
}
