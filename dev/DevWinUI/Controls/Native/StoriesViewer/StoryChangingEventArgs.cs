namespace DevWinUI;

public sealed partial class StoryChangingEventArgs : EventArgs
{
    public StoryChangingEventArgs(int currentIndex, int newIndex, StoryItem? currentItem, StoryItem? newItem, bool isAutomatic)
    {
        CurrentIndex = currentIndex;
        NewIndex = newIndex;
        CurrentItem = currentItem;
        NewItem = newItem;
        IsAutomatic = isAutomatic;
    }

    public int CurrentIndex { get; }

    public int NewIndex { get; }

    public StoryItem? CurrentItem { get; }

    public StoryItem? NewItem { get; }

    public bool IsAutomatic { get; }

    public bool Cancel { get; set; }
}
