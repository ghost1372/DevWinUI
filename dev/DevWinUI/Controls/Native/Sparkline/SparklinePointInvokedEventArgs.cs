namespace DevWinUI;

public sealed partial class SparklinePointInvokedEventArgs(int index, double value, string? label) : EventArgs
{
    public int Index { get; } = index;

    public double Value { get; } = value;

    public string? Label { get; } = label;
}
