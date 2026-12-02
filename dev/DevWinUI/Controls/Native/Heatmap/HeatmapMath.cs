namespace DevWinUI;

internal static partial class HeatmapMath
{
    public static double Normalize(double value, double minimum, double maximum, double midpoint, int steps, double[]? thresholds = null)
    {
        if (thresholds is { Length: > 0 })
        {
            return (double)BucketIndex(value, thresholds) / thresholds.Length;
        }

        if (!(maximum > minimum))
        {
            return 0;
        }

        double t;
        if (!double.IsNaN(midpoint) && midpoint > minimum && midpoint < maximum)
        {
            t = value <= midpoint
                ? 0.5 * (value - minimum) / (midpoint - minimum)
                : 0.5 + 0.5 * (value - midpoint) / (maximum - midpoint);
        }
        else
        {
            t = (value - minimum) / (maximum - minimum);
        }

        t = Math.Clamp(t, 0d, 1d);

        if (steps > 1)
        {
            var bucket = Math.Min((int)Math.Floor(t * steps), steps - 1);
            t = (double)bucket / (steps - 1);
        }

        return t;
    }

    public static int BucketIndex(double value, double[] thresholds)
    {
        var low = 0;
        var high = thresholds.Length;

        while (low < high)
        {
            var middle = (low + high) / 2;
            if (thresholds[middle] <= value)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return low;
    }

    public static double RelativeLuminance(Color color)
    {
        return 0.2126 * Linearize(color.R) + 0.7152 * Linearize(color.G) + 0.0722 * Linearize(color.B);
    }

    public static double ContrastRatio(double first, double second)
    {
        var lighter = Math.Max(first, second);
        var darker = Math.Min(first, second);
        return (lighter + 0.05) / (darker + 0.05);
    }

    public static bool TryGetColor(Brush? brush, out Color color)
    {
        if (brush is SolidColorBrush solid)
        {
            color = solid.Color;
            return true;
        }

        color = default;
        return false;
    }

    private static double Linearize(byte channel)
    {
        var value = channel / 255d;
        return value <= 0.03928 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
    }
}
