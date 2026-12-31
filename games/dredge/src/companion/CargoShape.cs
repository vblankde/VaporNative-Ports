using System;
using System.Collections.Generic;
using System.Linq;

public sealed class CargoShape
{
    readonly List<int> _x = new List<int>(), _y = new List<int>();

    public CargoShape(IEnumerable<int> x, IEnumerable<int> y, int turn)
    {
        foreach (var (left, down) in x.Zip(y, (left, down) => (left, down)))
            switch (turn)
            {
                case 90: Add(down, -left); break;
                case 180: Add(-left, -down); break;
                case 270: Add(-down, left); break;
                default: Add(left, down); break;
            }
    }

    void Add(int x, int y)
    {
        _x.Add(x);
        _y.Add(y);
    }

    public (int X, int Y) RootNear(float middleX, float middleY) =>
        (Nearest(middleX, _x), Nearest(middleY, _y));

    public IEnumerable<(int X, int Y)> RootsNear(float middleX, float middleY, int reach)
    {
        var (rootX, rootY) = RootNear(middleX, middleY);
        float overX = middleX - Middle(_x), overY = middleY - Middle(_y);
        return from x in Enumerable.Range(rootX - reach, 2 * reach + 1)
               from y in Enumerable.Range(rootY - reach, 2 * reach + 1)
               orderby (x - overX) * (x - overX) + (y - overY) * (y - overY)
               select (x, y);
    }

    static float Middle(List<int> cells) => (cells.Min() + cells.Max() + 1) * 0.5f;

    static int Nearest(float middle, List<int> cells) => (int)Math.Floor(middle - Middle(cells) + 0.5f);
}
