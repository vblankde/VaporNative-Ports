using Xunit;

public sealed class ValheimCompanionTests
{
    static MapView Map(float zoom = 0.1f) => new MapView(0.01f, 1f, zoom) { Aspect = 1.25f };

    [Fact]
    public void The_map_stays_on_the_player_until_it_is_moved()
    {
        var map = Map();
        map.Follow(0.4f, 0.6f);
        Assert.Equal((0.4f, 0.6f), (map.X, map.Y));
        map.Pan(0.2f, 0f);
        map.Follow(0.9f, 0.9f);
        Assert.False(map.Following);
        Assert.Equal(0.375f, map.X, 4);
        map.Return();
        map.Follow(0.9f, 0.9f);
        Assert.Equal((0.9f, 0.9f), (map.X, map.Y));
    }

    [Fact]
    public void Dragging_moves_the_land_with_the_finger()
    {
        var map = Map();
        float before = map.Across(0.5f), up = map.Up(0.5f);
        map.Pan(0.1f, -0.2f);
        Assert.Equal(before + 0.1f, map.Across(0.5f), 4);
        Assert.Equal(up - 0.2f, map.Up(0.5f), 4);
    }

    [Fact]
    public void Pinching_keeps_the_place_under_the_fingers()
    {
        var map = Map();
        map.Pan(0.05f, 0f);
        float x = map.Left + 0.8f * map.Width, y = map.Bottom + 0.3f * map.Height;
        map.ZoomAt(0.8f, 0.3f, 2f);
        Assert.Equal(0.05f, map.Zoom, 4);
        Assert.Equal(0.8f, map.Across(x), 3);
        Assert.Equal(0.3f, map.Up(y), 3);
    }

    [Fact]
    public void Pinching_while_following_stays_on_the_player()
    {
        var map = Map();
        map.Follow(0.3f, 0.3f);
        map.ZoomAt(0.9f, 0.9f, 2f);
        Assert.True(map.Following);
        Assert.Equal((0.3f, 0.3f), (map.X, map.Y));
    }

    [Theory]
    [InlineData(1000f, 0.01f)]
    [InlineData(0.0001f, 1f)]
    public void Zooming_stops_where_the_game_stops(float scale, float zoom)
    {
        var map = Map();
        map.ZoomAt(0.5f, 0.5f, scale);
        Assert.Equal(zoom, map.Zoom, 4);
    }

    [Fact]
    public void The_map_never_leaves_the_world()
    {
        var map = Map(1f);
        map.Pan(-9f, 9f);
        Assert.Equal((1f, 0f), (map.X, map.Y));
    }

    [Fact]
    public void Only_places_in_view_are_shown()
    {
        var map = Map();
        Assert.True(map.Shows(0.56f, 0.54f));
        Assert.False(map.Shows(0.5f, 0.56f));
        Assert.False(map.Shows(0.57f, 0.5f));
    }

    [Fact]
    public void An_item_text_is_split_into_what_it_is_and_two_columns_of_facts()
    {
        var text = ItemText.Split("A crude axe.\nOld.\n\nOne-handed\nWeight: 2\n\nQuality: 1");
        Assert.Equal("A crude axe.\nOld.", text.Description);
        Assert.Equal("One-handed\nWeight: 2", text.First);
        Assert.Equal("Quality: 1", text.Second);
    }

    [Theory]
    [InlineData("Wood.", "Wood.")]
    [InlineData("", "")]
    public void An_item_without_facts_has_only_a_description(string all, string description)
    {
        var text = ItemText.Split(all);
        Assert.Equal((description, "", ""), (text.Description, text.First, text.Second));
    }
}
