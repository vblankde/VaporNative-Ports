#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;

public sealed class DrList
{
    readonly RectTransform _shown;
    readonly ListScroll _scroll = new ListScroll();

    bool _touched;

    public DrList(string name, Transform parent, Rect place)
    {
        _shown = DrParts.Box(name, parent, place);
        _shown.gameObject.AddComponent<RectMask2D>();
        Contents = DrParts.Box("Contents", _shown, new Rect(Vector2.zero, place.size));
    }

    public RectTransform Contents { get; }

    public void Fit(float height) => _scroll.Fit(_shown.rect.height, height);

    public void Return() => _scroll.Return();

    public bool Touch(DsGesture gesture, Transform root, Vector2 point)
    {
        switch (gesture.Type)
        {
            case DsGestureType.Down:
                _touched = DrParts.Contains(_shown, root, point);
                if (_touched) _scroll.Hold();
                break;
            case DsGestureType.Drag:
                if (_touched) _scroll.Move(gesture.Delta.y);
                break;
            case DsGestureType.Fling:
                if (_touched) _scroll.Fling(gesture.Delta.y);
                break;
        }
        return _touched && gesture.Type == DsGestureType.Tap;
    }

    public void Step()
    {
        _scroll.Step(Time.unscaledDeltaTime);
        Contents.anchoredPosition = new Vector2(0f, _scroll.Offset);
    }
}
#endif
