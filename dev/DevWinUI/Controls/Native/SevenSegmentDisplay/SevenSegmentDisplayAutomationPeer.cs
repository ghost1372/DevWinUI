using Microsoft.UI.Xaml.Automation.Peers;

namespace DevWinUI;

public partial class SevenSegmentDisplay
{
    private sealed partial class SevenSegmentDisplayAutomationPeer(SevenSegmentDisplay owner) : FrameworkElementAutomationPeer(owner)
    {
        protected override string GetClassNameCore()
        {
            return nameof(SevenSegmentDisplay);
        }

        protected override AutomationControlType GetAutomationControlTypeCore()
        {
            return AutomationControlType.Text;
        }

        protected override bool IsContentElementCore()
        {
            return true;
        }

        protected override bool IsControlElementCore()
        {
            return true;
        }

        protected override string GetNameCore()
        {
            var name = base.GetNameCore();
            return string.IsNullOrEmpty(name) ? owner.Text ?? string.Empty : name;
        }
    }
}
