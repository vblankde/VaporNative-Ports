#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;
using TmpText = TMProOld.TextMeshPro;

public sealed class DsMenuText
{
    const float Smallest = 0.68f, Step = 0.04f;

    readonly TmpText _text;
    readonly float _height;
    string _seen;
    float _full, _size;

    public DsMenuText(TmpText text, float height)
    {
        _text = text;
        _height = height;
    }

    public void Fit()
    {
        if (!_text.gameObject.activeInHierarchy) return;
        if (_text.fontSize != _size) _full = _text.fontSize;
        else if (_text.text == _seen) return;
        _seen = _text.text;
        for (float scale = 1f; ; scale -= Step)
        {
            _text.fontSize = _full * scale;
            _text.ForceMeshUpdate();
            if (_text.textBounds.size.y <= _height || scale - Step < Smallest) break;
        }
        _size = _text.fontSize;
    }
}
#endif
