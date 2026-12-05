namespace DevWinUI;

public sealed class ChipSubmittedEventArgs : EventArgs
{
    internal ChipSubmittedEventArgs(string text)
    {
        Text = text;
        Item = text;
    }

    public string Text { get; }

    public object Item { get; set; }

    public bool Cancel { get; set; }

    public bool Handled { get; set; }
}
