using Microsoft.UI.Xaml.Automation.Peers;

namespace DevWinUI;

internal sealed partial class ChordDiagramGroupAutomationPeer(ChordDiagramGroup owner) : FrameworkElementAutomationPeer(owner)
{
    protected override string GetClassNameCore()
    {
        return nameof(ChordDiagramGroup);
    }

    protected override string GetLocalizedControlTypeCore()
    {
        return Strings.ChordDiagramGroup_ControlType.GetLocalized();
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.Group;
    }

    protected override string GetNameCore()
    {
        var name = base.GetNameCore();
        return string.IsNullOrEmpty(name) ? owner.GetSummary() : name;
    }
}
