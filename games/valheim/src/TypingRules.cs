public static class TypingRules
{
    public static bool Opens(object focused, object before) => focused != null && !ReferenceEquals(focused, before);
}
