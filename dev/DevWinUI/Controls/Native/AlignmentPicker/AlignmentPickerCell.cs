using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace DevWinUI;

public readonly partial record struct AnchorCell(int Row, int Column);

public partial class AlignmentPickerCell : ToggleButton
{
    public AlignmentPickerCell()
    {
        DefaultStyleKey = typeof(AlignmentPickerCell);

        Checked += OnIsCheckedChanged;
        Unchecked += OnIsCheckedChanged;
    }

    public int Row { get; internal set; }

    public int Column { get; internal set; }

    internal AlignmentPicker? Owner { get; set; }

    protected override void OnToggle()
    {
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new AlignmentPickerCellAutomationPeer(this);
    }

    private void OnIsCheckedChanged(object sender, RoutedEventArgs e)
    {
        if (FrameworkElementAutomationPeer.FromElement(this) is AlignmentPickerCellAutomationPeer peer)
        {
            peer.RaiseSelectionEvents(IsChecked == true);
        }
    }
}
