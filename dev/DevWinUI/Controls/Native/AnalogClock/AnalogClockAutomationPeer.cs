using Microsoft.UI.Xaml.Automation.Peers;

namespace DevWinUI;

public partial class AnalogClockAutomationPeer(AnalogClock owner) : FrameworkElementAutomationPeer(owner)
{
    protected override string GetClassNameCore()
    {
        return nameof(AnalogClock);
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.Custom;
    }

    protected override string GetLocalizedControlTypeCore()
    {
        return "clock";
    }

    protected override string GetNameCore()
    {
        var name = base.GetNameCore();
        return string.IsNullOrEmpty(name) ? ((AnalogClock)Owner).GetAccessibleName() : name;
    }
}
