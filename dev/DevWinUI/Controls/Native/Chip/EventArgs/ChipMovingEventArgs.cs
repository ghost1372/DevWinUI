namespace DevWinUI;

public sealed class ChipMovingEventArgs : EventArgs
{
    internal ChipMovingEventArgs(object item, ChipGroup source, ChipGroup target, int oldIndex, int newIndex)
    {
        Item = item;
        Source = source;
        Target = target;
        OldIndex = oldIndex;
        NewIndex = newIndex;
    }

    public object Item { get; }

    public ChipGroup Source { get; }

    public ChipGroup Target { get; }

    public int OldIndex { get; }

    public int NewIndex { get; }

    public bool Cancel { get; set; }

    public bool Handled { get; set; }
}
