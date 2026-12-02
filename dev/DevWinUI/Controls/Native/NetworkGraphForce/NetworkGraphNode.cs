namespace DevWinUI;

public partial class NetworkGraphNode
{
    public string Id { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public int Group { get; set; }
    public Brush? Fill { get; set; }
    public double X { get; set; }
    public double Y { get; set; }

    internal double VX { get; set; }
    internal double VY { get; set; }
    internal double Radius { get; set; }
    internal int Degree { get; set; }
    internal bool IsPinned { get; set; }
}
