namespace DevWinUI;

public sealed partial class KeyframeTimelineEventArgs : EventArgs
{
    internal KeyframeTimelineEventArgs(KeyframeTimelineKeyframe keyframe, KeyframeTimelineTrack track)
    {
        Keyframe = keyframe;
        Track = track;
    }

    public KeyframeTimelineKeyframe Keyframe { get; }

    public KeyframeTimelineTrack Track { get; }
}
