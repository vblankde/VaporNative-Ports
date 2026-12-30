#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;

public sealed class DsMapArrows
{
    readonly GameObject _left, _right, _up, _down;

    public DsMapArrows(Transform arrows, Vector2 centre, Rect inside)
    {
        arrows.gameObject.SetActive(true);
        _left = Place(arrows, "Arrow L", new Vector2(inside.xMin, centre.y));
        _right = Place(arrows, "Arrow R", new Vector2(inside.xMax, centre.y));
        _up = Place(arrows, "Arrow U", new Vector2(centre.x, inside.yMax));
        _down = Place(arrows, "Arrow D", new Vector2(centre.x, inside.yMin));
    }

    static GameObject Place(Transform arrows, string name, Vector2 at)
    {
        var arrow = arrows.Find(name);
        arrow.localPosition = new Vector3(at.x, at.y, arrow.localPosition.z);
        arrow.gameObject.SetActive(false);
        return arrow.gameObject;
    }

    public void Show(bool shown, DsMapEdges edges)
    {
        _left.SetActive(shown && edges.Left);
        _right.SetActive(shown && edges.Right);
        _up.SetActive(shown && edges.Up);
        _down.SetActive(shown && edges.Down);
    }
}
#endif
