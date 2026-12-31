public static class FrameRate
{
    public static float PerSecond(int made, int shownBefore, int shown, float seconds)
    {
        bool known = shownBefore >= 0 && shown > shownBefore;
        return (known ? shown - shownBefore : made) / seconds;
    }
}
