public sealed class ListScroll
{
    const float Slowing = 4f, Still = 20f;

    float _limit, _speed;

    public float Offset { get; private set; }

    public void Fit(float shown, float contents)
    {
        _limit = contents > shown ? contents - shown : 0f;
        Move(0f);
    }

    public void Hold() => _speed = 0f;

    public void Return()
    {
        Offset = 0f;
        _speed = 0f;
    }

    public void Move(float distance)
    {
        float moved = Offset + distance;
        Offset = moved < 0f ? 0f : moved > _limit ? _limit : moved;
        if (Offset != moved) _speed = 0f;
    }

    public void Fling(float speed) => _speed = speed;

    public void Step(float seconds)
    {
        if (_speed == 0f) return;
        float distance = _speed * seconds, left = 1f - Slowing * seconds;
        _speed = left > 0f ? _speed * left : 0f;
        if (_speed < Still && _speed > -Still) _speed = 0f;
        Move(distance);
    }
}
