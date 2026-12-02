using Microsoft.UI.Xaml.Automation.Peers;

namespace DevWinUI;

public partial class SankeyDiagramAutomationPeer(SankeyDiagram owner) : FrameworkElementAutomationPeer(owner)
{
    protected override string GetClassNameCore()
    {
        return nameof(SankeyDiagram);
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.Group;
    }

    protected override string GetNameCore()
    {
        var name = base.GetNameCore();
        return string.IsNullOrEmpty(name) ? ((SankeyDiagram)Owner).Title ?? string.Empty : name;
    }
}
