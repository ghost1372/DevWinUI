using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;

namespace DevWinUI;

public sealed partial class SpeedDialAutomationPeer(SpeedDial owner) : FrameworkElementAutomationPeer(owner), IExpandCollapseProvider
{
    private SpeedDial Dial => (SpeedDial)Owner;

    public ExpandCollapseState ExpandCollapseState =>
        Dial.IsOpen ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed;

    public void Expand()
    {
        if (!Dial.IsEnabled)
        {
            throw new ElementNotEnabledException();
        }

        Dial.Open();
    }

    public void Collapse()
    {
        if (!Dial.IsEnabled)
        {
            throw new ElementNotEnabledException();
        }

        Dial.Close();
    }

    protected override string GetClassNameCore() => nameof(SpeedDial);

    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Group;

    protected override string GetNameCore()
    {
        var name = base.GetNameCore();
        return string.IsNullOrEmpty(name) ? Dial.MainLabel : name;
    }

    protected override object GetPatternCore(PatternInterface patternInterface)
    {
        return patternInterface == PatternInterface.ExpandCollapse
            ? this
            : base.GetPatternCore(patternInterface);
    }

    internal void RaiseExpandCollapseChanged(bool wasOpen, bool isOpen)
    {
        RaisePropertyChangedEvent(
            ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty,
            wasOpen ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed,
            isOpen ? ExpandCollapseState.Expanded : ExpandCollapseState.Collapsed);
    }
}
