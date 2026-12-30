#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using UnityEngine;

public readonly struct DsLayout
{
    public readonly float Width, Height, InputHeight;

    public static DsLayout Current
    {
        get
        {
            Vector2 size = DsFrame.LayoutSize;
            return new DsLayout(size.x, size.y, DsFrame.InputHeight);
        }
    }

    public DsLayout(float width, float height, float? inputHeight = null)
    {
        if (float.IsNaN(width) || float.IsInfinity(width) || width <= 0f)
            throw new ArgumentOutOfRangeException(nameof(width));
        if (float.IsNaN(height) || float.IsInfinity(height) || height <= 0f)
            throw new ArgumentOutOfRangeException(nameof(height));

        Width = width;
        Height = height;
        InputHeight = inputHeight ?? height;
        if (float.IsNaN(InputHeight) || float.IsInfinity(InputHeight) || InputHeight <= 0f)
            throw new ArgumentOutOfRangeException(nameof(inputHeight));
    }

    // The input bridge retains its y-up reference height across canvas scaling.
    // The visible frame must instead end at the actual canvas rect's bottom.
    public Vector2 ToLayout(Vector2 panelPoint) => new Vector2(panelPoint.x, InputHeight - panelPoint.y);

    public bool Contains(Vector2 point) => new Rect(0f, 0f, Width, Height).Contains(point);

    public bool MatchesSize(Vector2 size) =>
        Mathf.Abs(Width - size.x) < 0.5f && Mathf.Abs(Height - size.y) < 0.5f;
}
#endif
