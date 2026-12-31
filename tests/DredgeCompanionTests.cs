using System;
using Xunit;

public class DredgeCompanionTests
{
    static ChartView View(float zoom = 1f) => new ChartView(0.5f, 4f, 0.4f, zoom);

    static void At(ChartView view, float x, float y)
    {
        Assert.Equal(x, view.X, 4);
        Assert.Equal(y, view.Y, 4);
    }

    [Fact]
    public void FollowsTheBoatUntilTheMapIsDragged()
    {
        var view = View(2f);
        view.Follow(0.6f, 0.4f);
        At(view, 0.6f, 0.4f);
        view.Pan(0.1f, -0.1f);
        At(view, 0.55f, 0.45f);
        view.Follow(0.7f, 0.7f);
        At(view, 0.55f, 0.45f);
        view.Return();
        view.Follow(0.7f, 0.7f);
        At(view, 0.7f, 0.7f);
    }

    [Fact]
    public void KeepsTheMapWithinItsCircle()
    {
        var view = View();
        view.Follow(5f, 0.5f);
        At(view, 0.9f, 0.5f);
        view.Follow(0.5f, -3f);
        At(view, 0.5f, 0.1f);
    }

    [Fact]
    public void ZoomStaysWithinTheGamesLimits()
    {
        var view = View();
        view.ZoomAt(0f, 0f, 100f);
        Assert.Equal(4f, view.Zoom);
        view.ZoomAt(0f, 0f, 0.001f);
        Assert.Equal(0.5f, view.Zoom);
        Assert.Equal(4f, View(9f).Zoom);
    }

    [Fact]
    public void PinchingKeepsThePlaceUnderTheFingers()
    {
        var view = View();
        view.Pan(0f, 0f);
        float under = view.X + 0.2f / view.Zoom;
        view.ZoomAt(0.2f, 0f, 2f);
        Assert.Equal(under, view.X + 0.2f / view.Zoom, 4);
    }

    [Fact]
    public void PinchingWhileFollowingKeepsTheBoatInTheMiddle()
    {
        var view = View();
        view.Follow(0.6f, 0.6f);
        view.ZoomAt(0.3f, 0.3f, 2f);
        At(view, 0.6f, 0.6f);
        Assert.True(view.Following);
    }

    static ListScroll List(float shown = 100f, float contents = 300f)
    {
        var list = new ListScroll();
        list.Fit(shown, contents);
        return list;
    }

    [Fact]
    public void ListStopsAtBothEnds()
    {
        var list = List();
        list.Move(-50f);
        Assert.Equal(0f, list.Offset);
        list.Move(5000f);
        Assert.Equal(200f, list.Offset);
    }

    [Fact]
    public void ListThatFitsDoesNotMove()
    {
        var list = List(300f, 100f);
        list.Move(50f);
        Assert.Equal(0f, list.Offset);
    }

    [Fact]
    public void ListKeepsItsPlaceUntilItGetsTooShort()
    {
        var list = List();
        list.Move(150f);
        list.Fit(100f, 400f);
        Assert.Equal(150f, list.Offset);
        list.Fit(100f, 180f);
        Assert.Equal(80f, list.Offset);
    }

    [Fact]
    public void FlungListSlowsDownAndStops()
    {
        var list = List(100f, 100000f);
        list.Fling(1000f);
        list.Step(0.1f);
        float first = list.Offset;
        list.Step(0.1f);
        Assert.InRange(list.Offset - first, 1f, first - 1f);
        for (int i = 0; i < 100; i++) list.Step(0.1f);
        float end = list.Offset;
        list.Step(0.1f);
        Assert.Equal(end, list.Offset);
    }

    [Fact]
    public void TouchingAFlungListHoldsIt()
    {
        var list = List();
        list.Fling(500f);
        list.Step(0.1f);
        list.Hold();
        float held = list.Offset;
        list.Step(0.1f);
        Assert.Equal(held, list.Offset);
    }
}
