namespace DevWinUI;

public sealed class ChipEditCommittingEventArgs : EventArgs
{
    internal ChipEditCommittingEventArgs(Chip chip, object? item, string oldText, string newText)
    {
        Chip = chip;
        Item = item;
        OldText = oldText;
        NewText = newText;
    }

    public Chip Chip { get; }

    public object? Item { get; }

    public string OldText { get; }

    public string NewText { get; set; }

    public bool Cancel { get; set; }

    public bool Handled { get; set; }
}
