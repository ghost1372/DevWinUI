namespace DevWinUI;

public sealed partial class MultiSelectComboBoxChipRemovingEventArgs : EventArgs
{
    internal MultiSelectComboBoxChipRemovingEventArgs(string text, IReadOnlyList<object> items)
    {
        Text = text;
        Items = items;
    }

    public string Text { get; }

    public IReadOnlyList<object> Items { get; }

    public bool Cancel { get; set; }
}
