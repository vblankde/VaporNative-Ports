#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;
using TmpText = TMProOld.TextMeshPro;

public sealed class DsMenuPrompt
{
    const float Reach = 0.45f;

    readonly Transform _root;
    readonly TmpText _text;
    readonly Renderer _shown;
    readonly Vector2 _at;
    readonly bool _right;

    public DsMenuPrompt(Transform root, TmpText text, Vector2 at, bool right)
    {
        _root = root;
        _text = text;
        _shown = text.GetComponent<Renderer>();
        _at = at;
        _right = right;
    }

    public bool Shown => _text != null && _text.gameObject.activeInHierarchy && _shown.enabled;

    Bounds Words
    {
        get
        {
            if (_text.havePropertiesChanged) _text.ForceMeshUpdate();
            Bounds bounds = _text.textBounds;
            Transform at = _text.transform;
            return new Bounds(at.TransformPoint(bounds.center), Vector3.Scale(bounds.size, at.lossyScale));
        }
    }

    public void Show(bool shown)
    {
        if (_root.gameObject.activeSelf != shown) _root.gameObject.SetActive(shown);
    }

    public void Label(string words)
    {
        if (_text.text != words) _text.text = words;
    }

    public void Fit()
    {
        if (!Shown) return;
        Bounds bounds = Words;
        if (bounds.size.x < 0.01f) return;
        Vector2 off = new Vector2(_at.x - (_right ? bounds.max.x : bounds.min.x), _at.y - bounds.center.y);
        if (off.sqrMagnitude > 0.0001f) _root.position += (Vector3)off;
    }

    public bool Hit(Vector2 world)
    {
        if (!Shown) return false;
        Bounds bounds = Words;
        return world.x > bounds.min.x - Reach && world.x < bounds.max.x + Reach &&
               world.y > bounds.min.y - Reach && world.y < bounds.max.y + Reach;
    }
}
#endif
