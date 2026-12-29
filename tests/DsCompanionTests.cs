using Xunit;

namespace SharedPatches.Tests;

public sealed class DsCompanionTests
{
    readonly DsCompanion _companion = new();

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Both_sticks_switch_once_however_long_they_are_held(bool configured)
    {
        Assert.Equal(configured, _companion.On(configured));
        Assert.True(_companion.Poll(true, configured));
        Assert.False(_companion.Poll(true, configured));
        Assert.Equal(!configured, _companion.On(configured));
        Assert.False(_companion.Poll(false, configured));
        Assert.True(_companion.Poll(true, configured));
        Assert.Equal(configured, _companion.On(configured));
    }

    [Fact]
    public void The_choice_outlives_a_reload_of_the_configuration()
    {
        _companion.Poll(true, true);
        Assert.False(_companion.On(true));
        Assert.False(_companion.On(false));
    }
}
