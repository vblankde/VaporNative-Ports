using Xunit;

public sealed class FrameRateTests
{
    [Fact]
    public void Frames_the_screen_showed_count_not_the_ones_the_game_made() =>
        Assert.Equal(60f, FrameRate.PerSecond(90, 1000, 1060, 1f));

    [Fact]
    public void The_rate_is_per_second_when_the_last_look_was_longer_ago() =>
        Assert.Equal(40f, FrameRate.PerSecond(90, 1000, 1080, 2f));

    [Theory]
    [InlineData(-1, -1)]
    [InlineData(-1, 500)]
    [InlineData(500, 500)]
    [InlineData(500, 3)]
    public void The_games_own_frames_count_while_the_screen_reports_nothing(int before, int now) =>
        Assert.Equal(58f, FrameRate.PerSecond(58, before, now, 1f));
}
