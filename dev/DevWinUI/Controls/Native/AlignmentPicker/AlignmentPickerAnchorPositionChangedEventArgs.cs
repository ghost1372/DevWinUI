namespace DevWinUI;

public sealed partial class AlignmentPickerAnchorPositionChangedEventArgs : EventArgs
{
    internal AlignmentPickerAnchorPositionChangedEventArgs(AlignmentPickerAnchorPosition oldAnchor, AlignmentPickerAnchorPosition newAnchor)
    {
        OldAnchor = oldAnchor;
        NewAnchor = newAnchor;
    }

    public AlignmentPickerAnchorPosition OldAnchor { get; }

    public AlignmentPickerAnchorPosition NewAnchor { get; }
}
