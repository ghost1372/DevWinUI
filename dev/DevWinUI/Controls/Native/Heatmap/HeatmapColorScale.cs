namespace DevWinUI;

public sealed partial class HeatmapColorScale
{
    private const int LutSize = 256;

    private readonly Color[] _lut = new Color[LutSize];

    private HeatmapColorScale(HeatmapColorStop[] stops)
    {
        for (var i = 0; i < LutSize; i++)
        {
            _lut[i] = Interpolate(stops, (double)i / (LutSize - 1));
        }
    }

    public static HeatmapColorScale? FromBrush(Brush? brush)
    {
        switch (brush)
        {
            case LinearGradientBrush gradient when gradient.GradientStops.Count > 0:
                var stops = gradient.GradientStops
                    .Select(s => new HeatmapColorStop(s.Offset, s.Color))
                    .OrderBy(s => s.Offset)
                    .ToArray();
                return new HeatmapColorScale(stops);

            case SolidColorBrush solid:
                return new HeatmapColorScale(
                [
                    new HeatmapColorStop(0d, solid.Color),
                    new HeatmapColorStop(1d, solid.Color)
                ]);

            default:
                return null;
        }
    }

    public Color GetColor(double t)
    {
        if (double.IsNaN(t))
        {
            t = 0;
        }

        var index = (int)Math.Round(Math.Clamp(t, 0d, 1d) * (LutSize - 1));
        return _lut[index];
    }

    private static Color Interpolate(HeatmapColorStop[] stops, double t)
    {
        if (t <= stops[0].Offset)
        {
            return stops[0].Color;
        }

        for (var i = 1; i < stops.Length; i++)
        {
            var upper = stops[i];
            if (t > upper.Offset)
            {
                continue;
            }

            var lower = stops[i - 1];
            var span = upper.Offset - lower.Offset;
            var local = span <= 0 ? 1 : (t - lower.Offset) / span;
            return Lerp(lower.Color, upper.Color, local);
        }

        return stops[^1].Color;
    }

    private static Color Lerp(Color a, Color b, double t)
    {
        return Color.FromArgb(
            (byte)Math.Round(a.A + (b.A - a.A) * t),
            (byte)Math.Round(a.R + (b.R - a.R) * t),
            (byte)Math.Round(a.G + (b.G - a.G) * t),
            (byte)Math.Round(a.B + (b.B - a.B) * t));
    }
}
