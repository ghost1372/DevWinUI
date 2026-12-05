namespace DevWinUI;

[Bindable]
public partial class TreemapChartLegendEntry
{
    internal TreemapChartLegendEntry(object key, string? label, int paletteIndex, Brush? fill, bool isVisible)
    {
        Key = key;
        Label = label;
        PaletteIndex = paletteIndex;
        Fill = fill;
        IsVisible = isVisible;
    }

    public object Key { get; }

    public string? Label { get; }

    public int PaletteIndex { get; }

    public Brush? Fill { get; }

    public bool IsVisible { get; }

    public double Value { get; internal set; }

    internal bool IsEquivalentTo(TreemapChartLegendEntry other)
    {
        return Equals(Key, other.Key)
            && string.Equals(Label, other.Label, StringComparison.Ordinal)
            && PaletteIndex == other.PaletteIndex
            && ReferenceEquals(Fill, other.Fill)
            && IsVisible == other.IsVisible
            && Value.Equals(other.Value);
    }
}
