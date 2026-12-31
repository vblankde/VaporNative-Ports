#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;

public sealed class VhList
{
    readonly RectTransform _view;
    readonly ListScroll _scroll = new ListScroll();
    bool _held;

    public VhList(Transform parent, Rect place)
    {
        _view = VhParts.Box("List", parent, place);
        _view.gameObject.AddComponent<RectMask2D>();
        Contents = VhParts.Box("Contents", _view, new Rect(Vector2.zero, place.size));
    }

    public RectTransform Contents { get; }

    public void Fit(float length)
    {
        _scroll.Fit(_view.rect.height, length);
        Follow();
    }

    public void Return()
    {
        _scroll.Return();
        Follow();
    }

    public bool Holds(Transform root, Vector2 point) => VhParts.Contains(_view, root, point);

    public void Touch(DsGesture gesture, Transform root, Vector2 point)
    {
        switch (gesture.Type)
        {
            case DsGestureType.Down:
                _held = Holds(root, point);
                if (_held) _scroll.Hold();
                break;
            case DsGestureType.Drag:
                if (_held) _scroll.Move(gesture.Delta.y);
                break;
            case DsGestureType.Fling:
                if (_held) _scroll.Fling(gesture.Delta.y);
                break;
        }
        Follow();
    }

    public void Step(float seconds)
    {
        _scroll.Step(seconds);
        Follow();
    }

    void Follow()
    {
        if (Mathf.Abs(Contents.anchoredPosition.y - _scroll.Offset) < 0.5f) return;
        Contents.anchoredPosition = new Vector2(0f, _scroll.Offset);
        VhParts.Changed();
    }
}
#endif
