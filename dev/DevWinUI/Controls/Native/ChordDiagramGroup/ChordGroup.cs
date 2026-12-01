namespace DevWinUI;

public partial class ChordGroup
{
    public string Id { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public Brush? Fill { get; set; }
    public double? GapAfter { get; set; }
    public double? BarValue { get; set; }
    public IList<double?>? RingValues { get; set; }
}
