#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;

namespace HollowKnightPatches.Lower
{
    interface IHkPage
    {
        void Open();
        void Close();
        void Tick(float dt);
        void Cancel();
        void OnGesture(DsGesture gesture, Vector2 layoutPoint, Vector2 world, float unitsPerPixel);
    }

    public sealed class HkMenu : DsGameMenu
    {
        const int MenuLayer = 5;
        const float AboveTheMap = 99.5f;

        HkMenuCopy _copy;
        HkMapPage _map;
        IHkPage[] _pages;

        public HkMenu(RectTransform root) : base(root, HkMenuCopy.Ids, 1 << MenuLayer, AboveTheMap,
            new Vector2(436f, 144f), 0.58f) { }

        protected override IDsMenuCopy CreateCopy()
        {
            _copy = HkMenuCopy.TryCreate(HealthInCorner);
            if (_copy == null) return null;
            _map = new HkMapPage(Root, _copy, ToLayout);
            _pages = new IHkPage[] { new HkInventoryPage(_copy), new HkCharmsPage(_copy), new HkJournalPage(_copy), _map };
            return _copy;
        }

        protected override void Opened(int before, int index)
        {
            if (before >= 0) _pages[before].Close();
            _pages[index].Open();
        }

        protected override void TickPage(int index, float dt) { _pages[index].Tick(dt); }

        protected override void PageGesture(int index, DsGesture gesture, Vector2 layoutPoint, Vector2 world)
        {
            _pages[index].OnGesture(gesture, layoutPoint, world, UnitsPerPixel);
        }

        protected override void CancelPage() { _pages[_copy.Index].Cancel(); }
        protected override void SuspendPage() { _map.Suspend(); }
        protected override void DropPages() { _map.Destroy(); }
    }
}
#endif
