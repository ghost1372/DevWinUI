namespace DevWinUI;

public partial class ChordLink
{
    public string Source { get; set; } = string.Empty;
    public string Target { get; set; } = string.Empty;
    public double Value { get; set; }
    public double? TargetValue { get; set; }
    public Brush? Fill { get; set; }
}
