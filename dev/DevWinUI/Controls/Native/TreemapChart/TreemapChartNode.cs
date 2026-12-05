namespace DevWinUI;

internal sealed partial class TreemapChartNode
{
    public TreemapChartItem? Item { get; set; }

    public TreemapChartTile? Tile { get; set; }

    public object? GroupKey { get; set; }

    public string? Label { get; set; }

    public double Value { get; set; }

    public double? ColorValue { get; set; }

    public double Percent { get; set; } = double.NaN;

    public double GroupPercent { get; set; } = double.NaN;

    public string? GroupLabel { get; set; }

    public int PaletteIndex { get; set; }

    public int Order { get; set; }

    public int Depth { get; set; }

    public bool IsVirtual { get; set; }

    public bool IsGroup { get; set; }

    public bool CanDrillDown { get; set; }

    public Rect Bounds { get; set; }

    public List<TreemapChartNode>? Children { get; set; }
}
