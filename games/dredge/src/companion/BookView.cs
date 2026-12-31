using System;

public sealed class BookView
{
    public int At { get; private set; }
    public int Count { get; private set; }

    public bool HasBefore => At > 0;
    public bool HasAfter => At + 2 < Count;

    public void Fit(int count)
    {
        Count = count;
        Open(At);
    }

    public void Open(int index) => At = Math.Max(0, Math.Min(index, Count - 1)) / 2 * 2;

    public bool Turn(int sheets)
    {
        int before = At;
        Open(At + 2 * sheets);
        return At != before;
    }
}
