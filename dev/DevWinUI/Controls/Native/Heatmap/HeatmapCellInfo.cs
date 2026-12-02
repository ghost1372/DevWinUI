namespace DevWinUI;

public sealed partial class HeatmapCellInfo
{
    public int Row { get; init; }

    public int Column { get; init; }

    public string RowHeader { get; init; } = string.Empty;

    public string ColumnHeader { get; init; } = string.Empty;

    public DateTime? Date { get; init; }

    public double Value { get; init; } = double.NaN;

    public string Text { get; init; } = string.Empty;

    public bool HasValue { get; init; }

    public double Intensity { get; init; }

    public Brush? Background { get; init; }
}

internal sealed partial record HeatmapCellContext(int Row, int Column, string RowHeader, string ColumnHeader, DateTime? Date);
