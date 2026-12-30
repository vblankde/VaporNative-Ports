public enum DsHealthPlace { Top, Bottom, Both }

public static class DsHealthPlaces
{
    public static DsHealthPlace Parse(string value)
    {
        switch (value)
        {
            case "bottom": return DsHealthPlace.Bottom;
            case "both": return DsHealthPlace.Both;
            default: return DsHealthPlace.Top;
        }
    }

    public static bool OnTop(this DsHealthPlace place) { return place != DsHealthPlace.Bottom; }
    public static bool OnBottom(this DsHealthPlace place) { return place != DsHealthPlace.Top; }
}
