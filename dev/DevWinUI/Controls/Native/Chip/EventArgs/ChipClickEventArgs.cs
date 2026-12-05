namespace DevWinUI;

public sealed class ChipClickEventArgs : EventArgs
{
    internal ChipClickEventArgs(Chip chip, object? item)
    {
        Chip = chip;
        Item = item;
    }

    public Chip Chip { get; }

    public object? Item { get; }
}
