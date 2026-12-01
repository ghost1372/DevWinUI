using Microsoft.UI.Xaml.Automation.Peers;

namespace DevWinUI;

internal sealed partial class DropCapTextLargeAutomationPeer(DropCapTextLarge owner) : FrameworkElementAutomationPeer(owner)
{
    private readonly DropCapTextLarge _owner = owner;

    protected override string GetClassNameCore()
    {
        return nameof(DropCapTextLarge);
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.Text;
    }

    protected override string GetNameCore()
    {
        var name = base.GetNameCore();
        return string.IsNullOrEmpty(name) ? _owner.Text : name;
    }
}
