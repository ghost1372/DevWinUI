using Microsoft.UI.Xaml.Automation.Peers;

namespace DevWinUI;

public sealed partial class SunburstChartHierarchyAutomationPeer(SunburstChartHierarchy owner) : FrameworkElementAutomationPeer(owner)
{
    protected override string GetClassNameCore()
    {
        return nameof(SunburstChartHierarchy);
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.Custom;
    }

    protected override string GetLocalizedControlTypeCore()
    {
        return Strings.SunburstChart_ControlType.GetLocalized();
    }

    protected override string GetNameCore()
    {
        var name = base.GetNameCore();
        if (string.IsNullOrEmpty(name))
        {
            name = Strings.SunburstChart_Name.GetLocalized();
        }

        var selection = ((SunburstChartHierarchy)Owner).DescribeSelection();
        return selection is null ? name : Strings.SunburstChart_SelectionFormat.GetLocalized(name, selection);
    }
}
