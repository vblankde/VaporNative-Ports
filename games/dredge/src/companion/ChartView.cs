using System;

public sealed class ChartView
{
    const float Centre = 0.5f;

    readonly float _nearest, _farthest, _reach;

    public ChartView(float farthest, float nearest, float reach, float zoom)
    {
        _farthest = farthest;
        _nearest = nearest;
        _reach = reach;
        Zoom = Limit(zoom);
    }

    public float X { get; private set; } = Centre;
    public float Y { get; private set; } = Centre;
    public float Zoom { get; private set; }
    public bool Following { get; private set; } = true;

    public void Follow(float x, float y)
    {
        if (Following) Look(x, y);
    }

    public void Return() => Following = true;

    public void Pan(float across, float up)
    {
        Following = false;
        Look(X - across / Zoom, Y - up / Zoom);
    }

    public void ZoomAt(float across, float up, float scale)
    {
        float before = Zoom;
        Zoom = Limit(Zoom * scale);
        if (Following) return;
        float kept = 1f / before - 1f / Zoom;
        Look(X + across * kept, Y + up * kept);
    }

    void Look(float x, float y)
    {
        float across = x - Centre, up = y - Centre;
        float distance = (float)Math.Sqrt(across * across + up * up);
        float held = distance > _reach ? _reach / distance : 1f;
        X = Centre + across * held;
        Y = Centre + up * held;
    }

    float Limit(float zoom) => Math.Max(_farthest, Math.Min(_nearest, zoom));
}
