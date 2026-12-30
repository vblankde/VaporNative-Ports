using HollowKnightPatches.Lower;
using Xunit;

public sealed class HkShellPolicyTests
{
    [Theory]
    // companionOn, hudFaded, paused, expected
    [InlineData(true, false, false, true)]
    [InlineData(false, false, false, false)]   // companion display off: pages hidden
    [InlineData(true, true, false, false)]     // cutscene / lore tablet faded the HUD
    [InlineData(true, true, true, true)]       // pause keeps the shell (blank) up
    public void Visibility_follows_companion_and_gameplay_fades(
        bool companionOn, bool hudFaded, bool paused, bool expected)
    {
        Assert.Equal(expected, HkShellPolicy.Visible(companionOn, hudFaded, paused));
    }

    [Fact]
    public void Idle_waits_for_the_grace_period_only_after_gameplay_was_seen()
    {
        Assert.False(HkShellPolicy.Idle(true, true, -1f, 10f, 0.75f));
        Assert.True(HkShellPolicy.Idle(false, false, 9.9f, 10f, 0.75f));   // title before any gameplay
        Assert.False(HkShellPolicy.Idle(false, true, 9.5f, 10f, 0.75f));   // scene load: still in grace
        Assert.True(HkShellPolicy.Idle(false, true, 9.0f, 10f, 0.75f));
    }

    [Theory]
    [InlineData("HUD_frame", false, true)]
    [InlineData("Health 5", false, true)]
    [InlineData("Idle", false, true)]
    [InlineData("Vessel 1", false, true)]
    [InlineData("Geo Text", false, true)]
    [InlineData("White Flash", false, false)]
    [InlineData("Flash", false, false)]
    [InlineData("Orb Full", false, false)]
    [InlineData("Burst Anim", false, false)]
    [InlineData("Limiter Burst", false, false)]
    [InlineData("Low Health Light", false, false)]
    [InlineData("SoulOrb_fill", false, false)]
    [InlineData("Low Health Particles", true, false)]
    public void Effects_never_change_the_hud_size(string name, bool particles, bool expected)
    {
        Assert.Equal(expected, HkShellPolicy.SizesHud(name, particles));
    }

    [Fact]
    public void Hud_anchor_puts_the_hud_top_left_corner_on_the_band_corner()
    {
        // Height-limited HUD (4 wide, 2 tall) in a 4:1 band: half height 1, half width 4.
        HkShellPolicy.HudAnchor(-2f, 1f, 1f, 4f, out float cx, out float cy);
        Assert.Equal(2f, cx, 3);   // view spans -2..6: the HUD's left edge is the view's left edge
        Assert.Equal(0f, cy, 3);
        // Width-limited HUD (4 wide, 1 tall) in a 1:1 band: half height 2, half width 2.
        HkShellPolicy.HudAnchor(-2f, 0.5f, 2f, 2f, out cx, out cy);
        Assert.Equal(0f, cx, 3);
        Assert.Equal(-1.5f, cy, 3); // view spans -3.5..0.5: the HUD's top edge is the view's top edge
    }

    [Fact]
    public void Health_keeps_its_corner_in_bottom_panel_pixels()
    {
        Assert.True(HkShellPolicy.HudBand(1240f, 1080f, 20f, 10f, 400f, 150f, 2480f, 2160f, 6f,
            out float x, out float y, out float w, out float h));
        Assert.Equal(52f, x, 3); Assert.Equal(32f, y, 3);
        Assert.Equal(776f, w, 3); Assert.Equal(288f, h, 3);

        Assert.False(HkShellPolicy.HudBand(0f, 1080f, 0f, 0f, 400f, 150f, 2480f, 2160f, 6f,
            out _, out _, out _, out _));
        Assert.False(HkShellPolicy.HudBand(1240f, 1080f, 0f, 0f, 400f, 0f, 2480f, 2160f, 6f,
            out _, out _, out _, out _));
    }
}
