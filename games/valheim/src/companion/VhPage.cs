#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;

public abstract class VhPage
{
    protected readonly RectTransform Page;

    protected VhPage(string name, Transform root, Rect place) => Page = VhParts.Box(name, root, place);

    public virtual float Interval => 0.1f;

    public virtual void Show(bool shown) => VhParts.Show(Page.gameObject, shown);
    public abstract void Touch(DsGesture gesture, Vector2 point, Player player);
    public abstract void Refresh(Player player);
    public virtual void Step(float seconds) { }
    public virtual void Dispose() { }
}
#endif
