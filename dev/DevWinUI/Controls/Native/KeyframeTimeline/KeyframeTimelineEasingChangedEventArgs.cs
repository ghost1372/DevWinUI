namespace DevWinUI;

public sealed partial class KeyframeTimelineEasingChangedEventArgs : EventArgs
{
    internal KeyframeTimelineEasingChangedEventArgs(IReadOnlyList<KeyframeTimelineEasingChange> changes)
    {
        Changes = changes;
    }

    public IReadOnlyList<KeyframeTimelineEasingChange> Changes { get; }
}
