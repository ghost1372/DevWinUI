namespace DevWinUI;

public sealed partial class SunburstChartHierarchy
{
    private double Weight(int level)
    {
        var weights = RingWeights;
        if (weights is null || weights.Count == 0)
        {
            return 1;
        }

        var value = level < weights.Count ? weights[level] : weights[weights.Count - 1];
        return double.IsFinite(value) && value > 0 ? value : 1;
    }

    private double Cum(int level)
    {
        double sum = 0;
        for (var i = 0; i < level; i++)
        {
            sum += Weight(i);
        }

        return sum;
    }

    private static double ScaleOf(SunburstNode node)
    {
        return double.IsFinite(node.RadialScale) && node.RadialScale > 0 ? node.RadialScale : 1;
    }

    private double Extent(SunburstNode node, int level)
    {
        var end = Cum(level) + Weight(level) * ScaleOf(node);

        if (node.Children is not null)
        {
            foreach (var child in node.Children)
            {
                if (child is not null && GetTotal(child) > 0)
                {
                    end = Math.Max(end, Extent(child, level + 1));
                }
            }
        }

        return end;
    }

    private double GetTotal(SunburstNode node)
    {
        if (_totals.TryGetValue(node, out var cached))
        {
            return cached;
        }

        double total = 0;
        if (node.Children is not null)
        {
            foreach (var child in node.Children)
            {
                if (child is not null)
                {
                    total += GetTotal(child);
                }
            }
        }

        if (total <= 0)
        {
            total = double.IsFinite(node.Value) && node.Value > 0 ? node.Value : 0;
        }

        _totals[node] = total;
        return total;
    }

    private bool HasDrawableChildren(SunburstNode node)
    {
        if (node.Children is null)
        {
            return false;
        }

        foreach (var child in node.Children)
        {
            if (child is not null && GetTotal(child) > 0)
            {
                return true;
            }
        }

        return false;
    }

    private void ResolveFill(Brush brush, int absLevel, out Brush fill, out Brush labelForeground)
    {
        fill = brush;
        labelForeground = Foreground;

        if (brush is not SolidColorBrush solid)
        {
            return;
        }

        var color = solid.Color;
        var tint = Math.Min(absLevel * Math.Max(LevelTintStep, 0), MaxTint);

        if (tint > 0 && _tintColor.HasValue)
        {
            color = Blend(color, _tintColor.Value, tint);
            fill = new SolidColorBrush(color);
        }

        labelForeground = IsLight(color) ? (_labelDarkBrush ?? Foreground) : (_labelLightBrush ?? Foreground);
    }

    private static Color Blend(Color color, Color target, double amount)
    {
        return Color.FromArgb(
            color.A,
            (byte)Math.Round(color.R + (target.R - color.R) * amount),
            (byte)Math.Round(color.G + (target.G - color.G) * amount),
            (byte)Math.Round(color.B + (target.B - color.B) * amount));
    }

    private static bool IsLight(Color color)
    {
        var luminance = (0.299 * color.R + 0.587 * color.G + 0.114 * color.B) / 255;
        return luminance > LightLuminanceThreshold;
    }

    private static Point Polar(Point c, double r, double degrees)
    {
        var rad = degrees * Math.PI / 180;
        return new Point(c.X + r * Math.Cos(rad), c.Y + r * Math.Sin(rad));
    }

    private static List<SunburstNode>? FindPath(IEnumerable<SunburstNode> roots, SunburstNode target)
    {
        foreach (var root in roots)
        {
            if (root is null)
            {
                continue;
            }

            List<SunburstNode> path = [];
            if (Search(root, target, path))
            {
                return path;
            }
        }

        return null;
    }

    private static bool Search(SunburstNode node, SunburstNode target, List<SunburstNode> path)
    {
        path.Add(node);

        if (ReferenceEquals(node, target))
        {
            return true;
        }

        if (node.Children is not null)
        {
            foreach (var child in node.Children)
            {
                if (child is not null && Search(child, target, path))
                {
                    return true;
                }
            }
        }

        path.RemoveAt(path.Count - 1);
        return false;
    }
}
