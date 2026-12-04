namespace DevWinUI;

public sealed partial class AlignmentPickerAnchorCellChangedEventArgs : EventArgs
{
    internal AlignmentPickerAnchorCellChangedEventArgs(AnchorCell oldCell, AnchorCell newCell)
    {
        OldCell = oldCell;
        NewCell = newCell;
    }

    public AnchorCell OldCell { get; }

    public AnchorCell NewCell { get; }
}
