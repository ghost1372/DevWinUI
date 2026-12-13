using Microsoft.UI.Xaml.Automation.Peers;

namespace DevWinUI;

public sealed partial class GradientEditorAutomationPeer(GradientEditor owner) : FrameworkElementAutomationPeer(owner)
{
    protected override string GetClassNameCore()
    {
        return nameof(GradientEditor);
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.Custom;
    }

    protected override string GetLocalizedControlTypeCore()
    {
        return Strings.GradientEditor_ControlType.GetLocalized();
    }
}
