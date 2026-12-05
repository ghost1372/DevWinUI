namespace DevWinUI;

public partial class TreemapChartPalette : ObservableCollection<Brush>
{
    public TreemapChartPalette()
    {
    }

    public TreemapChartPalette(IEnumerable<Brush> brushes)
        : base(brushes)
    {
    }
}
