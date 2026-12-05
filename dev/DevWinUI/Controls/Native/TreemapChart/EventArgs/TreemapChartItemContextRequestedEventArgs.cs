using Microsoft.UI.Xaml.Controls.Primitives;

namespace DevWinUI;

public partial class TreemapChartItemContextRequestedEventArgs(TreemapChartItem item, Point position, FlyoutBase? flyout) : EventArgs
{
    public TreemapChartItem Item { get; } = item;

    public Point Position { get; } = position;

    public FlyoutBase? Flyout { get; set; } = flyout;

    public bool Handled { get; set; }
}
