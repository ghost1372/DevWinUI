using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;

namespace DevWinUI;

public partial class BottomSheetHandleAutomationPeer : FrameworkElementAutomationPeer, IInvokeProvider
{
    private readonly BottomSheetHandle _owner;

    public BottomSheetHandleAutomationPeer(BottomSheetHandle owner) : base(owner)
    {
        _owner = owner;
    }

    public void Invoke()
    {
        if (_owner.IsEnabled)
        {
            _owner.Invoke();
        }
    }

    protected override string GetClassNameCore()
    {
        return nameof(BottomSheetHandle);
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.Button;
    }

    protected override object GetPatternCore(PatternInterface patternInterface)
    {
        return patternInterface == PatternInterface.Invoke ? this : base.GetPatternCore(patternInterface);
    }
}
