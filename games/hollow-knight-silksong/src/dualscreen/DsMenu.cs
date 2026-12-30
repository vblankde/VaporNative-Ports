#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;

public sealed class DsMenu : DsGameMenu
{
    DsMenuCopy _copy;
    DsMenuTouch _touch;
    DsMenuMap _map;

    public DsMenu(RectTransform root) : base(root, DsMenuCopy.Ids, 1 << 5 | 1 << 6, -45f,
        new Vector2(520f, 192f), 0.8f) { }

    protected override IDsMenuCopy CreateCopy()
    {
        _copy = DsMenuCopy.TryCreate(HealthInCorner);
        if (_copy == null) return null;
        _touch = new DsMenuTouch(_copy);
        _copy.Yielding += CancelTouch;
        _map = new DsMenuMap(Root, _copy, ToLayout, UnitsPerPixel);
        return _copy;
    }

    protected override void Opened(int before, int index)
    {
        if (before == DsMenuCopy.Map) _map.Close();
        if (index == DsMenuCopy.Map) _map.Open();
    }

    protected override void TickPage(int index, float dt)
    {
        _touch.Tick(dt);
        if (index == DsMenuCopy.Map) _map.Tick();
    }

    protected override void PageGesture(int index, DsGesture gesture, Vector2 layoutPoint, Vector2 world)
    {
        if (index == DsMenuCopy.Map) _map.OnGesture(gesture, layoutPoint, world);
        else _touch.OnGesture(gesture, world, UnitsPerPixel);
    }

    protected override void CancelPage() { _touch.Cancel(); }
    protected override void SuspendPage() { _map.Suspend(); }
    protected override void DropPages() { _map.Destroy(); }
}
#endif
