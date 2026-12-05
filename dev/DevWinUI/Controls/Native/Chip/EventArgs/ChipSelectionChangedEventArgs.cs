namespace DevWinUI;

public sealed class ChipSelectionChangedEventArgs : EventArgs
{
    internal ChipSelectionChangedEventArgs(IReadOnlyList<object> addedItems, IReadOnlyList<object> removedItems)
    {
        AddedItems = addedItems;
        RemovedItems = removedItems;
    }

    public IReadOnlyList<object> AddedItems { get; }

    public IReadOnlyList<object> RemovedItems { get; }
}
