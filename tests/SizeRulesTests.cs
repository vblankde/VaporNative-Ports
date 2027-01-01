using Xunit;

public class SizeRulesTests
{
    [Fact]
    public void A_1080p_screen_offers_common_sizes() =>
        Assert.Equal(new[] { 540, 720, 810, 900, 1080 }, SizeRules.Heights(1080));

    [Theory]
    [InlineData(1920, 1080, 1080, 1920)]
    [InlineData(1920, 1080, 900, 1600)]
    [InlineData(1920, 1080, 720, 1280)]
    [InlineData(2340, 1080, 810, 1754)]
    public void The_width_keeps_the_shape_of_the_screen(int width, int height, int chosen, int expected) =>
        Assert.Equal(expected, SizeRules.Width(width, height, chosen));
}
