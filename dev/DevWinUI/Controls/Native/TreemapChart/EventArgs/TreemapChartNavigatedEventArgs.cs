namespace DevWinUI;

public partial class TreemapChartNavigatedEventArgs(TreemapChartItem? root) : EventArgs
{
    public TreemapChartItem? Root { get; } = root;
}
