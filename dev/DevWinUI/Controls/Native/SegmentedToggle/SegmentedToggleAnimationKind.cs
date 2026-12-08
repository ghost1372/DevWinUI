namespace DevWinUI;

public enum SegmentedToggleAnimationKind
{
    /// <summary>No animation; the indicator jumps to the new item.</summary>
    None,
    /// <summary>Plain slide of the indicator, no extra effect.</summary>
    Slide,
    /// <summary>Indicator stretches towards the target and snaps back (used when jumping 2+ items).</summary>
    Elastic,
    /// <summary>Indicator overshoots the target and settles with a spring.</summary>
    Bounce,
    /// <summary>Indicator slides and briefly scales up before settling.</summary>
    Pulse,
    /// <summary>Indicator does not slide; it fades in at the new item.</summary>
    Fade
}
