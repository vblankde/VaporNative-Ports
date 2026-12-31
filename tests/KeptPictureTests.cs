using System.Collections;
using SsShellContracts;
using SsShellContracts.Engine;
using Xunit;

[Collection("SS production shell")]
public sealed class KeptPictureTests
{
    static (DirectDisplayPresentation, Camera) Start()
    {
        var presentation = new DirectDisplayPresentation(
            new GameObject("Holder").transform, 1, 3, 6, 1240, 1080, (_, fallback) => fallback);
        Run(presentation.Bringup());
        presentation.SetVisible(true);
        presentation.KeepPicture();
        return (presentation, FixtureAccess.Field<Camera>(presentation, "_copyCamera"));
    }

    static void Run(IEnumerator steps)
    {
        while (steps.MoveNext()) Time.realtimeSinceStartup += Time.unscaledDeltaTime;
    }

    [Fact]
    public void Nothing_is_drawn_or_copied_once_the_panel_has_the_picture()
    {
        var (presentation, copy) = Start();
        for (int frame = 0; frame < 20; frame++) presentation.DrawWhenChanged(false);
        Assert.False(presentation.Camera.enabled);
        Assert.False(copy.enabled);

        presentation.DrawWhenChanged(true);
        Assert.True(presentation.Camera.enabled);
        Assert.True(copy.enabled);
        presentation.Dispose();
    }

    [Fact]
    public void A_change_is_copied_after_it_is_drawn_until_every_panel_picture_has_it()
    {
        var (presentation, copy) = Start();
        for (int frame = 0; frame < 20; frame++) presentation.DrawWhenChanged(false);
        int drawn = 0, copied = 0;
        for (int frame = 0; frame < 20; frame++)
        {
            presentation.DrawWhenChanged(frame == 0);
            if (presentation.Camera.enabled) drawn++;
            if (copy.enabled) copied++;
        }
        Assert.InRange(drawn, 1, 3);
        Assert.True(copied >= drawn + 3);
        presentation.Dispose();
    }

    [Fact]
    public void The_copy_belongs_to_the_second_screen_and_goes_with_it()
    {
        var (presentation, copy) = Start();
        Assert.Equal(presentation.Camera.targetDisplay, copy.targetDisplay);
        Assert.Same(presentation.Camera.targetTexture, copy.Buffers.Single().Source);
        presentation.Dispose();
        Assert.True(copy.Buffers.Single().Released);
    }
}
