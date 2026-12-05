namespace DevWinUI;

[Bindable]
public partial class TreemapChartToolTipInfo
{
    public TreemapChartItem? Item { get; set; }

    public string? Label { get; set; }

    public double Value { get; set; }

    public string? ValueText { get; set; }

    public double Percent { get; set; } = double.NaN;

    public string? PercentText { get; set; }

    public string? GroupLabel { get; set; }

    public double GroupPercent { get; set; } = double.NaN;

    public string? GroupPercentText { get; set; }

    public double ColorValue { get; set; } = double.NaN;

    public string? ColorValueText { get; set; }

    public bool IsGroup { get; set; }
}
