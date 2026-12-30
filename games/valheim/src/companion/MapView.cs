using System;

public sealed class MapView
{
    readonly float _nearest, _farthest;

    public MapView(float nearest, float farthest, float zoom)
    {
        _nearest = nearest;
        _farthest = farthest;
        Zoom = Limit(zoom, nearest, farthest);
    }

    public float X { get; private set; } = 0.5f;
    public float Y { get; private set; } = 0.5f;
    public float Zoom { get; private set; }
    public float Aspect { get; set; } = 1f;
    public bool Following { get; private set; } = true;

    public float Width => Zoom * Aspect;
    public float Height => Zoom;
    public float Left => X - Width / 2f;
    public float Bottom => Y - Height / 2f;

    public void Follow(float x, float y)
    {
        if (Following) Look(x, y);
    }

    public void Return() => Following = true;

    public void Pan(float across, float up)
    {
        Following = false;
        Look(X - across * Width, Y - up * Height);
    }

    public void ZoomAt(float across, float up, float scale)
    {
        float x = Left + across * Width, y = Bottom + up * Height;
        Zoom = Limit(Zoom / scale, _nearest, _farthest);
        if (!Following) Look(x + (0.5f - across) * Width, y + (0.5f - up) * Height);
    }

    public bool Shows(float x, float y) =>
        x > Left && x < Left + Width && y > Bottom && y < Bottom + Height;

    public float Across(float x) => (x - Left) / Width;
    public float Up(float y) => (y - Bottom) / Height;

    void Look(float x, float y)
    {
        X = Limit(x, 0f, 1f);
        Y = Limit(y, 0f, 1f);
    }

    static float Limit(float value, float least, float most) => Math.Max(least, Math.Min(most, value));
}
