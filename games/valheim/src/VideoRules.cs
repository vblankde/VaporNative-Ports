public static class VideoRules
{
    const long LastPictures = 2;

    public static bool HasEnded(bool playing, bool repeats, long picture, long pictures) =>
        playing && !repeats && pictures > LastPictures && picture >= pictures - LastPictures;
}
