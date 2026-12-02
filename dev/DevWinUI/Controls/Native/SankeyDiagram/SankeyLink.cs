namespace DevWinUI;

public sealed partial class SankeyLink
{
    public SankeyLink() { }

    public SankeyLink(string source, string target, double value)
    {
        Source = source;
        Target = target;
        Value = value;
    }

    public string Source { get; set; } = string.Empty;

    public string Target { get; set; } = string.Empty;

    public double Value { get; set; }

    public Color Color { get; set; }
}
