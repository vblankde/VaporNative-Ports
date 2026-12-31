using Xunit;

namespace SharedPatches.Tests;

public sealed class VideoRulesTests
{
    [Theory]
    [InlineData(3821)]
    [InlineData(3820)]
    [InlineData(3822)]
    public void A_video_on_its_last_pictures_has_ended(long picture) =>
        Assert.True(VideoRules.HasEnded(true, false, picture, 3822));

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(3819)]
    public void A_video_that_has_more_to_show_goes_on(long picture) =>
        Assert.False(VideoRules.HasEnded(true, false, picture, 3822));

    [Fact]
    public void A_video_that_repeats_never_ends() => Assert.False(VideoRules.HasEnded(true, true, 3821, 3822));

    [Fact]
    public void A_video_that_already_stopped_is_left_alone() => Assert.False(VideoRules.HasEnded(false, false, 3821, 3822));

    [Fact]
    public void Without_a_video_nothing_ends() => Assert.False(VideoRules.HasEnded(true, false, 0, 0));
}
