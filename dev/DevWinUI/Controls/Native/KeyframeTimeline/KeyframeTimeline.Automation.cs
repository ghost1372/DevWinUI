using Microsoft.UI.Xaml.Automation.Peers;

namespace DevWinUI;

public sealed partial class KeyframeTimeline
{
    protected override AutomationPeer OnCreateAutomationPeer() => new KeyframeTimelineAutomationPeer(this);

    internal IReadOnlyList<KeyframeTimelineKeyframeThumb> GetSelectedThumbs()
    {
        var thumbs = new List<KeyframeTimelineKeyframeThumb>(_selected.Count);

        foreach (var keyframe in _selected)
        {
            if (_thumbs.TryGetValue(keyframe, out var thumb))
            {
                thumbs.Add(thumb);
            }
        }

        return thumbs;
    }

    internal void SelectFromAutomation(KeyframeTimelineKeyframe keyframe, bool additive)
    {
        if (!_thumbs.ContainsKey(keyframe))
        {
            return;
        }

        if (!additive)
        {
            SelectOnly(keyframe);
        }
        else if (!keyframe.IsSelected)
        {
            ToggleSelection(keyframe);
        }
    }

    internal void DeselectFromAutomation(KeyframeTimelineKeyframe keyframe)
    {
        if (keyframe.IsSelected)
        {
            ToggleSelection(keyframe);
        }
    }

    private void NotifyPositionAutomation(double oldValue, double newValue)
    {
        if (IsPlaying || !AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged))
        {
            return;
        }

        if (FrameworkElementAutomationPeer.FromElement(this) is KeyframeTimelineAutomationPeer peer)
        {
            peer.RaisePositionChanged(oldValue, newValue);
        }
    }
}
