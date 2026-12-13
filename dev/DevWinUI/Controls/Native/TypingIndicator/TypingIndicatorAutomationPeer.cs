using Microsoft.UI.Xaml.Automation.Peers;

namespace DevWinUI;

public sealed partial class TypingIndicatorAutomationPeer : FrameworkElementAutomationPeer
{
    public TypingIndicatorAutomationPeer(TypingIndicator owner)
        : base(owner)
    {
    }

    protected override string GetClassNameCore()
    {
        return nameof(TypingIndicator);
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.Custom;
    }

    protected override string GetLocalizedControlTypeCore()
    {
        return Strings.TypingIndicator_ControlType.GetLocalized();
    }

    protected override string GetNameCore()
    {
        string name = base.GetNameCore();
        if (!string.IsNullOrEmpty(name))
        {
            return name;
        }

        string text = ((TypingIndicator)Owner).Text;
        return string.IsNullOrEmpty(text) ? "Typing" : text;
    }
}
