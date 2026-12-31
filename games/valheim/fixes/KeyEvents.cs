using UnityEngine;

public static class KeyEvents
{
    static KeyCode _last;

    // TODO remove the log before the merge
    public static void Ignore()
    {
        var now = Event.current;
        if (!now.isKey || now.keyCode == KeyCode.None || now.keyCode == _last) return;
        _last = now.keyCode;
        Debug.Log("input: left out key " + _last);
    }
}
