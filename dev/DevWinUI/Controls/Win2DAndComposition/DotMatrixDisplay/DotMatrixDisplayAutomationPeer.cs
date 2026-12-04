using Microsoft.UI.Xaml.Automation.Peers;

namespace DevWinUI;

public sealed partial class DotMatrixDisplayAutomationPeer(DotMatrixDisplay owner) : FrameworkElementAutomationPeer(owner)
{
    protected override string GetClassNameCore() => nameof(DotMatrixDisplay);

    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Text;

    protected override string GetNameCore()
    {
        var name = base.GetNameCore();
        return string.IsNullOrEmpty(name) ? ((DotMatrixDisplay)Owner).PlainText : name;
    }
}
