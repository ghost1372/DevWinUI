namespace DevWinUI;

public partial class TreemapChartItemClickEventArgs(TreemapChartItem? item) : EventArgs
{
    public TreemapChartItem? Item { get; } = item;
}
