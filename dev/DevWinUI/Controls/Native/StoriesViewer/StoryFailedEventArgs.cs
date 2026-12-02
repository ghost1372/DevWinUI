namespace DevWinUI;

public sealed partial class StoryFailedEventArgs : EventArgs
{
    public StoryFailedEventArgs(int index, StoryItem item, string? message)
    {
        Index = index;
        Item = item;
        Message = message;
    }

    public int Index { get; }

    public StoryItem Item { get; }

    public string? Message { get; }
}
