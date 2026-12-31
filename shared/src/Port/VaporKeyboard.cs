#if UNITY_ANDROID && !UNITY_EDITOR
using System;

public static class VaporKeyboard
{
    static Action<string> _finished;

    public static void Open(string text, int limit, bool secret, Action<string> finished)
    {
        _finished = finished;
        PlayerHost.Tell("openKeyboard", text, limit, secret);
    }

    public static void Close()
    {
        _finished = null;
        PlayerHost.Tell("closeKeyboard");
    }

    public static void Finish(string text)
    {
        var finished = _finished;
        _finished = null;
        finished?.Invoke(text);
    }
}
#endif
