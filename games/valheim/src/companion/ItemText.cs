using System;

public readonly struct ItemText
{
    public readonly string Description, First, Second;

    ItemText(string description, string first, string second)
    {
        Description = description;
        First = first;
        Second = second;
    }

    public static ItemText Split(string text)
    {
        string[] lines = text.Replace("\r", "").Trim('\n').Split('\n');
        int gap = Array.FindIndex(lines, line => line.Trim().Length == 0);
        if (gap < 0) return new ItemText(string.Join("\n", lines), "", "");
        string[] facts = Array.FindAll(lines[(gap + 1)..], line => line.Trim().Length > 0);
        int half = (facts.Length + 1) / 2;
        return new ItemText(
            string.Join("\n", lines[..gap]),
            string.Join("\n", facts[..half]),
            string.Join("\n", facts[half..]));
    }
}
