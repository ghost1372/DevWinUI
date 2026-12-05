namespace DevWinUI;

public sealed class ChipRemoveRequestedEventArgs : EventArgs
{
    internal ChipRemoveRequestedEventArgs(Chip chip, object? item)
    {
        Chip = chip;
        Item = item;
    }

    public Chip Chip { get; }

    public object? Item { get; }
}
