using System;

public struct ChangeCheck
{
    int _now, _before;
    bool _known;

    public void Add(int value) => _now = unchecked(_now * 31 + value);
    public void Add(bool value) => Add(value ? 1 : 0);
    public void Add(object value) => Add(value == null ? 0 : value.GetHashCode());
    public void Add(float value, float step) => Add((int)Math.Floor(value / step + 0.5f));

    public bool Changed()
    {
        bool changed = !_known || _now != _before;
        _before = _now;
        _now = 0;
        _known = true;
        return changed;
    }

    public void Forget()
    {
        _now = 0;
        _known = false;
    }
}
