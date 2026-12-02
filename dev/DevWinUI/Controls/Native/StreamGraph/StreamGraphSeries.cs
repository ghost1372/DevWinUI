namespace DevWinUI;

public sealed partial class StreamGraphSeries
{
    public string Name { get; set; } = string.Empty;

    public double[] Values { get; set; } = [];

    public Brush? Fill { get; set; }
}

