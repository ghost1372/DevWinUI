using Microsoft.UI.Xaml.Automation.Peers;

namespace DevWinUI;

internal sealed partial class ScratchCardAutomationPeer(ScratchCard owner) : FrameworkElementAutomationPeer(owner)
{
    protected override string GetClassNameCore()
    {
        return nameof(ScratchCard);
    }

    protected override string GetNameCore()
    {
        var name = base.GetNameCore();
        return string.IsNullOrEmpty(name) ? owner.GetAutomationName() : name;
    }
}
