namespace DevWinUI;

public sealed partial class KeyframeTimelineMovedEventArgs : EventArgs
{
    internal KeyframeTimelineMovedEventArgs(KeyframeTimelineKeyframe keyframe, KeyframeTimelineTrack track, double oldTime, double newTime)
    {
        Keyframe = keyframe;
        Track = track;
        OldTime = oldTime;
        NewTime = newTime;
    }

    public KeyframeTimelineKeyframe Keyframe { get; }

    public KeyframeTimelineTrack Track { get; }

    public double OldTime { get; }

    public double NewTime { get; }
}
