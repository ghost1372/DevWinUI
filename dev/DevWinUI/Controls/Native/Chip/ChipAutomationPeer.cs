using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;

namespace DevWinUI;

public partial class ChipAutomationPeer(Chip owner) : FrameworkElementAutomationPeer(owner), IInvokeProvider, IToggleProvider
{
    private Chip Chip => (Chip)Owner;

    public ToggleState ToggleState => Chip.IsSelected ? ToggleState.On : ToggleState.Off;

    public void Invoke() => Chip.Activate();

    public void Toggle() => Chip.Activate();

    internal void RaiseSelectionChanged(bool isSelected)
    {
        RaisePropertyChangedEvent(
            TogglePatternIdentifiers.ToggleStateProperty,
            isSelected ? ToggleState.Off : ToggleState.On,
            isSelected ? ToggleState.On : ToggleState.Off);
    }

    protected override object GetPatternCore(PatternInterface patternInterface)
    {
        if (patternInterface == PatternInterface.Toggle && Chip.IsSelectable)
        {
            return this;
        }

        if (patternInterface == PatternInterface.Invoke && Chip.IsInteractive && !Chip.IsSelectable)
        {
            return this;
        }

        return base.GetPatternCore(patternInterface);
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return Chip.IsInteractive ? AutomationControlType.Button : AutomationControlType.Group;
    }

    protected override string GetClassNameCore() => nameof(DevWinUI.Chip);

    protected override string GetItemStatusCore() => Chip.AccessibleStatus;

    protected override string GetNameCore()
    {
        var name = AutomationProperties.GetName(Chip);
        return string.IsNullOrEmpty(name) ? Chip.Text : name;
    }
}
