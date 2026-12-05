namespace DevWinUI;

public partial class TreemapChartSelectionChangedEventArgs(IReadOnlyList<TreemapChartItem> addedItems, IReadOnlyList<TreemapChartItem> removedItems) : EventArgs
{
    public IReadOnlyList<TreemapChartItem> AddedItems { get; } = addedItems;

    public IReadOnlyList<TreemapChartItem> RemovedItems { get; } = removedItems;
}
