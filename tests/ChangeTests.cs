using VaporNative.DualScreen;
using Xunit;

public sealed class ChangeTests
{
    [Fact]
    public void Only_the_frames_after_a_change_are_drawn()
    {
        var drawing = new DrawOnChange(2);
        Assert.Equal(new[] { true, true, false, false }, Enumerable.Range(0, 4).Select(_ => drawing.Next()));
        drawing.Changed();
        Assert.Equal(new[] { true, true, false }, Enumerable.Range(0, 3).Select(_ => drawing.Next()));
    }

    [Fact]
    public void A_change_while_drawing_starts_the_count_again()
    {
        var drawing = new DrawOnChange(2);
        drawing.Next();
        drawing.Changed();
        Assert.Equal(new[] { true, true, false }, Enumerable.Range(0, 3).Select(_ => drawing.Next()));
    }

    static bool Look(ref ChangeCheck check, params int[] values)
    {
        foreach (int value in values) check.Add(value);
        return check.Changed();
    }

    [Fact]
    public void The_same_things_in_the_same_order_are_no_change()
    {
        var check = new ChangeCheck();
        Assert.True(Look(ref check, 1, 2));
        Assert.False(Look(ref check, 1, 2));
        Assert.True(Look(ref check, 2, 1));
        Assert.True(Look(ref check, 2));
    }

    [Fact]
    public void Nothing_at_all_still_counts_as_new_the_first_time()
    {
        var check = new ChangeCheck();
        Assert.True(check.Changed());
        Assert.False(check.Changed());
        check.Forget();
        Assert.True(check.Changed());
    }

    [Fact]
    public void Moves_smaller_than_a_step_are_no_change()
    {
        var check = new ChangeCheck();
        check.Add(10f, 1f);
        Assert.True(check.Changed());
        check.Add(10.3f, 1f);
        Assert.False(check.Changed());
        check.Add(11.2f, 1f);
        Assert.True(check.Changed());
    }

    [Fact]
    public void Something_missing_differs_from_something_there()
    {
        var check = new ChangeCheck();
        check.Add((object)null);
        check.Changed();
        check.Add(new object());
        Assert.True(check.Changed());
    }
}
