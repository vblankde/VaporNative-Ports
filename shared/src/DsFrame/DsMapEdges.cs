#if UNITY_ANDROID && !UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

public sealed class DsMapEdges
{
    const float Interval = 0.2f;
    const float Margin = 0.02f;

    readonly List<SpriteRenderer> _rooms = new List<SpriteRenderer>();
    float _next;

    public bool Left { get; private set; }
    public bool Right { get; private set; }
    public bool Up { get; private set; }
    public bool Down { get; private set; }

    public void Measure(GameObject map, Camera camera, Vector2 pan, Vector2 reach)
    {
        if (Time.unscaledTime < _next) return;
        _next = Time.unscaledTime + Interval;
        Left = Right = Up = Down = false;
        map.GetComponentsInChildren(false, _rooms);
        foreach (var room in _rooms)
        {
            if (!room.enabled || room.sprite == null) continue;
            Bounds bounds = room.bounds;
            Vector3 min = camera.WorldToViewportPoint(bounds.min), max = camera.WorldToViewportPoint(bounds.max);
            if (min.z < camera.nearClipPlane || min.z > camera.farClipPlane) continue;
            Left |= min.x < -Margin;
            Right |= max.x > 1f + Margin;
            Down |= min.y < -Margin;
            Up |= max.y > 1f + Margin;
        }
        const float slack = 0.01f;
        Left &= pan.x > slack - reach.x;
        Right &= pan.x < reach.x - slack;
        Down &= pan.y > slack - reach.y;
        Up &= pan.y < reach.y - slack;
    }
}
#endif
