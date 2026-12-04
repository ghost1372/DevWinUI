using Microsoft.UI.Xaml.Automation.Peers;

namespace DevWinUI;

public partial class SplitFlapDisplayAutomationPeer(SplitFlapDisplay owner) : FrameworkElementAutomationPeer(owner)
{
    protected override string GetClassNameCore()
    {
        return nameof(SplitFlapDisplay);
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.Text;
    }

    protected override string GetNameCore()
    {
        var name = base.GetNameCore();
        return string.IsNullOrEmpty(name) ? ((SplitFlapDisplay)Owner).Text : name;
    }
}
