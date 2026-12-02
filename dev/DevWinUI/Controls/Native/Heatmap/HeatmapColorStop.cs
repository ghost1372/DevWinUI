namespace DevWinUI;

internal sealed partial class HeatmapColorStop(double offset, Color color)
{
    public double Offset { get; } = Math.Clamp(offset, 0d, 1d);

    public Color Color { get; } = color;
}
