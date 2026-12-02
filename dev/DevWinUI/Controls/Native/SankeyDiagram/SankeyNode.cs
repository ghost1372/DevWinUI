namespace DevWinUI;

public sealed partial class SankeyNode
{
    public string Id { get; set; } = string.Empty;

    public string? Label { get; set; }

    public Color Color { get; set; }

    public int? Column { get; set; }

    public string? Group { get; set; }

    public SankeyLabelPlacement? LabelPlacement { get; set; }
}
