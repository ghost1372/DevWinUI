namespace DevWinUI;

public sealed partial class KeyframeTimelineKeyframesEventArgs : EventArgs
{
    internal KeyframeTimelineKeyframesEventArgs(IReadOnlyList<KeyframeTimelineEventArgs> items)
    {
        Items = items;
    }

    public IReadOnlyList<KeyframeTimelineEventArgs> Items { get; }
}
