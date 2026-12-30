using Xunit;

public sealed class LogoRulesTests
{
    [Fact]
    public void The_logo_ends_on_its_last_pictures()
    {
        var rules = new LogoRules(patience: 9f);

        Assert.False(rules.HasEnded(picture: 100, pictures: 180, seconds: 0.02f));
        Assert.True(rules.HasEnded(picture: 178, pictures: 180, seconds: 0.02f));
    }

    [Fact]
    public void A_logo_that_cannot_play_does_not_hold_the_game_up()
    {
        var rules = new LogoRules(patience: 9f);

        Assert.False(rules.HasEnded(picture: -1, pictures: 0, seconds: 8f));
        Assert.True(rules.HasEnded(picture: -1, pictures: 0, seconds: 1f));
    }
}
