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
        return "sunburst chart";
    }

    protected override string GetNameCore()
    {
        var name = base.GetNameCore();
        if (string.IsNullOrEmpty(name))
        {
            name = "Sunburst chart";
        }

        var selection = ((SunburstChartHierarchy)Owner).DescribeSelection();
        return selection is null ? name : $"{name}, selected {selection}";
    }
}
