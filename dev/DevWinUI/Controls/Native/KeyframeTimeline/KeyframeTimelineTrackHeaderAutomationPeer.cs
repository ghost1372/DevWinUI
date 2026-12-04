using Microsoft.UI.Xaml.Automation.Peers;

namespace DevWinUI;

internal sealed partial class KeyframeTimelineTrackHeaderAutomationPeer(KeyframeTimelineTrackHeader owner) : FrameworkElementAutomationPeer(owner)
{
    private readonly KeyframeTimelineTrackHeader _owner = owner;

    protected override string GetClassNameCore() => nameof(KeyframeTimelineTrackHeader);

    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;

    protected override string GetNameCore()
    {
        var name = base.GetNameCore();
        return string.IsNullOrEmpty(name) ? _owner.Track.Name : name;
    }
}
