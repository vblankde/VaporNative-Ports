/// <summary>
/// The pages of the lower screen, switched while the game runs: L3 and R3 together.
/// Off leaves the health display alone in its band and the rest of the panel black; the display itself
/// keeps running. The choice lasts until the game is closed, over what the configuration says.
/// </summary>
public sealed class DsCompanion
{
    bool? _chosen;
    bool _held;

    public bool On(bool configured) { return _chosen ?? configured; }

    /// <summary>Call every frame. True on the frame both sticks are pressed in, which switched it.</summary>
    public bool Poll(bool bothSticks, bool configured)
    {
        bool pressed = bothSticks && !_held;
        _held = bothSticks;
        if (pressed) _chosen = !On(configured);
        return pressed;
    }
}
