namespace DevWinUI;

public sealed partial class MultiSelectComboBoxItemExpandedEventArgs : EventArgs
{
    internal MultiSelectComboBoxItemExpandedEventArgs(object item, bool isExpanded)
    {
        Item = item;
        IsExpanded = isExpanded;
    }

    public object Item { get; }

    public bool IsExpanded { get; }
}
