namespace DevWinUI;

public sealed partial class KeyframeTimelineMovingEventArgs : EventArgs
{
    internal KeyframeTimelineMovingEventArgs(KeyframeTimelineKeyframe keyframe, KeyframeTimelineTrack track, double oldTime, double newTime)
    {
        Keyframe = keyframe;
        Track = track;
        OldTime = oldTime;
        NewTime = newTime;
    }

    public KeyframeTimelineKeyframe Keyframe { get; }

    public KeyframeTimelineTrack Track { get; }

    public double OldTime { get; }

    public double NewTime { get; set; }

    public bool Cancel { get; set; }
}
