namespace VaporNative.DualScreen
{
    public sealed class DrawOnChange
    {
        readonly int _frames;
        int _left;

        public DrawOnChange(int frames)
        {
            _frames = frames;
            _left = frames;
        }

        public void Changed() => _left = _frames;

        public bool Next()
        {
            if (_left == 0) return false;
            _left--;
            return true;
        }
    }
}
