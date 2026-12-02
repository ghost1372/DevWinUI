namespace DevWinUI;

public sealed partial class StoriesSelectionChangedEventArgs : EventArgs
{
    public StoriesSelectionChangedEventArgs(int oldIndex, int newIndex, StoryItem? oldItem, StoryItem? newItem)
    {
        OldIndex = oldIndex;
        NewIndex = newIndex;
        OldItem = oldItem;
        NewItem = newItem;
    }

    public int OldIndex { get; }

    public int NewIndex { get; }

    public StoryItem? OldItem { get; }

    public StoryItem? NewItem { get; }
}
