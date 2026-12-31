using Xunit;

namespace SharedPatches.Tests;

public sealed class TypingRulesTests
{
    [Fact]
    public void A_box_that_gets_selected_opens_the_keyboard() => Assert.True(TypingRules.Opens(new object(), null));

    [Fact]
    public void Another_box_opens_it_again() => Assert.True(TypingRules.Opens(new object(), new object()));

    [Fact]
    public void A_box_that_stays_selected_does_not_open_it_twice()
    {
        var box = new object();
        Assert.False(TypingRules.Opens(box, box));
    }

    [Fact]
    public void Without_a_box_nothing_opens() => Assert.False(TypingRules.Opens(null, new object()));
}
