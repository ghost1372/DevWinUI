namespace DevWinUI;

public sealed partial class KeyframeTimelineEasingChange
{
    internal KeyframeTimelineEasingChange(KeyframeTimelineKeyframe keyframe, KeyframeTimelineEasing oldEasing, KeyframeTimelineEasing newEasing)
    {
        Keyframe = keyframe;
        OldEasing = oldEasing;
        NewEasing = newEasing;
    }

    public KeyframeTimelineKeyframe Keyframe { get; }

    public KeyframeTimelineEasing OldEasing { get; }

    public KeyframeTimelineEasing NewEasing { get; }
}
