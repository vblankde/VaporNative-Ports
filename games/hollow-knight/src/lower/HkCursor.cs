#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;

namespace HollowKnightPatches.Lower
{
    sealed class HkCursor
    {
        const float CentreX = -0.03f, CentreY = 0.06f;

        readonly Transform _root;
        readonly Transform _tl, _tr, _br, _bl, _back;

        public HkCursor(Transform root)
        {
            _root = root;
            _tl = root.Find("TL");
            _tr = root.Find("TR");
            _br = root.Find("BR");
            _bl = root.Find("BL");
            _back = root.Find("Back");
            foreach (Transform part in root) part.gameObject.SetActive(true);
        }

        public float Scale => _root.lossyScale.x;

        public void Hide() { _root.gameObject.SetActive(false); }

        public void Show(Bounds world)
        {
            _root.gameObject.SetActive(true);
            _root.position = new Vector3(world.center.x, world.center.y, _root.position.z);
            Vector2 size = new Vector2(world.size.x / _root.lossyScale.x, world.size.y / _root.lossyScale.y);
            Vector2 half = size * 0.5f;
            Put(_tl, CentreX - half.x, CentreY + half.y);
            Put(_tr, CentreX + half.x, CentreY + half.y);
            Put(_br, CentreX + half.x, CentreY - half.y);
            Put(_bl, CentreX - half.x, CentreY - half.y);
            _back.localScale = new Vector3(size.x, size.y, 1f);
        }

        static void Put(Transform part, float x, float y)
        {
            part.localPosition = new Vector3(x, y, part.localPosition.z);
        }
    }
}
#endif
