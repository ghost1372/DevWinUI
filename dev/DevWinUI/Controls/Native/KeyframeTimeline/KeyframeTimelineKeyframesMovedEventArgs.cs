namespace DevWinUI;

public sealed partial class KeyframeTimelineKeyframesMovedEventArgs : EventArgs
{
    internal KeyframeTimelineKeyframesMovedEventArgs(IReadOnlyList<KeyframeTimelineMovedEventArgs> moves)
    {
        Moves = moves;
    }

    public IReadOnlyList<KeyframeTimelineMovedEventArgs> Moves { get; }
}
