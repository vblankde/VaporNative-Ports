using System;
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

    static DirectDisplayPresentation WithSurface(Func<bool> surfaceReady) => new DirectDisplayPresentation(
        new GameObject("Holder").transform, 1, 3, 6, 1240, 1080, (_, fallback) => fallback,
        () => true, surfaceReady, () => new Vector2(1240, 1080), () => { });

    static int Frames(IEnumerator steps, int most)
    {
        int frames = 0;
        while (frames < most && steps.MoveNext()) frames++;
        return frames;
    }

    [Fact]
    public void Nothing_is_copied_to_the_panel_before_unity_can_draw_into_it()
    {
        var panel = Display.displays[1];
        var presentation = WithSurface(() => true);
        try
        {
            var steps = presentation.Bringup();
            Frames(steps, 120);
            Assert.False(presentation.Ready);

            panel.renderingWidth = 1240;
            panel.renderingHeight = 1080;
            Frames(steps, 15);
            Assert.True(presentation.Ready);
        }
        finally
        {
            panel.renderingWidth = panel.renderingHeight = 0;
            presentation.Dispose();
        }
    }

    [Fact]
    public void Unity_connects_the_panel_without_anything_being_drawn()
    {
        var panel = Display.displays[1];
        int before = panel.Connections;
        var presentation = WithSurface(() => true);
        try
        {
            panel.renderingWidth = panel.renderingHeight = 16;
            var steps = presentation.Bringup();
            for (int frame = 0; frame < 150; frame++)
            {
                steps.MoveNext();
                Assert.False(presentation.Ready);
                Assert.False(presentation.Camera != null && presentation.Camera.enabled);
                Assert.False(presentation.OverlayCamera != null && presentation.OverlayCamera.enabled);
            }
            Assert.Equal(before + 1, panel.Connections);

            panel.renderingWidth = 1240;
            panel.renderingHeight = 1080;
            Frames(steps, 5);
            Assert.False(presentation.Ready);
            Frames(steps, 10);
            Assert.True(presentation.Ready);
        }
        finally
        {
            panel.renderingWidth = panel.renderingHeight = 0;
            presentation.Dispose();
        }
    }

    [Fact]
    public void A_panel_that_keeps_its_stand_in_is_never_drawn_on()
    {
        var panel = Display.displays[1];
        var presentation = WithSurface(() => true);
        try
        {
            panel.renderingWidth = panel.renderingHeight = 16;
            Run(presentation.Bringup());
            Assert.False(presentation.Ready);
            Assert.False(presentation.Camera != null && presentation.Camera.enabled);
        }
        finally
        {
            panel.renderingWidth = panel.renderingHeight = 0;
            presentation.Dispose();
        }
    }

    [Fact]
    public void A_panel_without_a_reported_size_still_comes_up()
    {
        var presentation = WithSurface(() => true);
        Frames(presentation.Bringup(), 1000);
        Assert.True(presentation.Ready);
        presentation.Dispose();
    }

    [Fact]
    public void Time_in_the_menu_does_not_count_as_settling()
    {
        var presentation = new DirectDisplayPresentation(
            new GameObject("Holder").transform, 1, 3, 6, 1240, 1080, (_, fallback) => fallback);
        var steps = presentation.Bringup();
        Frames(steps, 10);
        float frame = Time.unscaledDeltaTime;
        Time.realtimeSinceStartup += 5f;
        Time.unscaledDeltaTime = 5f;
        Frames(steps, 1);
        Time.unscaledDeltaTime = frame;
        Frames(steps, 10);
        Assert.False(presentation.Ready);
        Frames(steps, 1000);
        Assert.True(presentation.Ready);
        presentation.Dispose();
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
