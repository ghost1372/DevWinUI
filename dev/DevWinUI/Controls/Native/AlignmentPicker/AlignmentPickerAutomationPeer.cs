using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;

namespace DevWinUI;

public partial class AlignmentPickerAutomationPeer(AlignmentPicker owner) : FrameworkElementAutomationPeer(owner), ISelectionProvider
{
    public bool CanSelectMultiple
    {
        get { return false; }
    }

    public bool IsSelectionRequired
    {
        get { return true; }
    }

    private AlignmentPicker Picker
    {
        get { return (AlignmentPicker)Owner; }
    }

    public IRawElementProviderSimple[] GetSelection()
    {
        if (Picker.SelectedCell is { } cell && CreatePeerForElement(cell) is { } peer)
        {
            return [ProviderFromPeer(peer)];
        }

        return [];
    }

    protected override object GetPatternCore(PatternInterface patternInterface)
    {
        return patternInterface == PatternInterface.Selection ? this : base.GetPatternCore(patternInterface);
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.Group;
    }

    protected override string GetClassNameCore()
    {
        return nameof(AlignmentPicker);
    }
}

public partial class AlignmentPickerCellAutomationPeer(AlignmentPickerCell owner) : FrameworkElementAutomationPeer(owner), ISelectionItemProvider
{
    public bool IsSelected
    {
        get { return Cell.IsChecked == true; }
    }

    public IRawElementProviderSimple? SelectionContainer
    {
        get
        {
            if (Cell.Owner is { } picker && CreatePeerForElement(picker) is { } peer)
            {
                return ProviderFromPeer(peer);
            }

            return null;
        }
    }

    private AlignmentPickerCell Cell
    {
        get { return (AlignmentPickerCell)Owner; }
    }

    public void AddToSelection()
    {
        if (!IsSelected)
        {
            throw new InvalidOperationException();
        }
    }

    public void RemoveFromSelection()
    {
        if (IsSelected)
        {
            throw new InvalidOperationException();
        }
    }

    public void Select()
    {
        if (Cell.IsEnabled && Cell.Owner is { } picker)
        {
            picker.SelectCell(Cell.Row, Cell.Column);
        }
    }

    internal void RaiseSelectionEvents(bool isSelected)
    {
        if (ListenerExists(AutomationEvents.PropertyChanged))
        {
            RaisePropertyChangedEvent(SelectionItemPatternIdentifiers.IsSelectedProperty, !isSelected, isSelected);
        }

        if (isSelected && ListenerExists(AutomationEvents.SelectionItemPatternOnElementSelected))
        {
            RaiseAutomationEvent(AutomationEvents.SelectionItemPatternOnElementSelected);
        }
    }

    protected override object GetPatternCore(PatternInterface patternInterface)
    {
        return patternInterface == PatternInterface.SelectionItem ? this : base.GetPatternCore(patternInterface);
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.RadioButton;
    }

    protected override string GetClassNameCore()
    {
        return nameof(AlignmentPickerCell);
    }
}
