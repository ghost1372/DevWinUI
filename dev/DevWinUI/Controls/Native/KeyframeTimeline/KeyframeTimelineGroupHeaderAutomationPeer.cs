using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;

namespace DevWinUI;

internal sealed partial class KeyframeTimelineGroupHeaderAutomationPeer(KeyframeTimelineGroupHeader owner) : FrameworkElementAutomationPeer(owner), IExpandCollapseProvider
{
    private readonly KeyframeTimelineGroupHeader _owner = owner;

    public ExpandCollapseState ExpandCollapseState =>
        _owner.Group.IsExpanded ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed;

    public void Expand()
    {
        EnsureEnabled();
        _owner.Group.IsExpanded = true;
    }

    public void Collapse()
    {
        EnsureEnabled();
        _owner.Group.IsExpanded = false;
    }

    protected override object? GetPatternCore(PatternInterface patternInterface) => patternInterface switch
    {
        PatternInterface.ExpandCollapse => this,
        _ => base.GetPatternCore(patternInterface),
    };

    protected override string GetClassNameCore() => nameof(KeyframeTimelineGroupHeader);

    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;

    protected override string GetNameCore()
    {
        var name = base.GetNameCore();
        return string.IsNullOrEmpty(name) ? _owner.Group.Name : name;
    }

    private void EnsureEnabled()
    {
        if (!IsEnabled())
        {
            throw new ElementNotEnabledException();
        }
    }
}
