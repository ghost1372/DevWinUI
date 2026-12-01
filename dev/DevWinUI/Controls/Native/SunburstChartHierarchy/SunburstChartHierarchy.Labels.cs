namespace DevWinUI;

public sealed partial class SunburstChartHierarchy
{
    private void AddLabel(Segment segment, double nodeTotal, Brush foreground)
    {
        if (_canvas is null)
        {
            return;
        }

        var text = BuildLabelText(segment.Node, nodeTotal / _grandTotal);
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        var block = LabelPlacement == SunburstLabelPlacement.OutsideLeaves && !HasDrawableChildren(segment.Node)
            ? CreateOutsideLabel(text, segment)
            : CreateInsideLabel(text, segment, foreground);

        if (block is not null)
        {
            _labels.Add(block);
            _canvas.Children.Add(block);
        }
    }

    private string BuildLabelText(SunburstNode node, double share)
    {
        var percent = share.ToString("P1");

        return LabelContent switch
        {
            SunburstLabelContent.Percent => percent,
            SunburstLabelContent.LabelAndPercent => string.IsNullOrEmpty(node.Label) ? percent : $"{node.Label} ({percent})",
            SunburstLabelContent.Value => GetTotal(node).ToString("0.##"),
            _ => node.Label,
        };
    }

    private TextBlock? CreateInsideLabel(string text, Segment segment, Brush foreground)
    {
        var thickness = segment.R1 - segment.R0;
        var midRadius = (segment.R0 + segment.R1) / 2;
        var mid = segment.Start + segment.Sweep / 2;
        var chord = 2 * midRadius * Math.Sin(Math.Min(segment.Sweep, 180) * Math.PI / 360);

        if (thickness < 8 || chord < 8)
        {
            return null;
        }

        var maxSize = Math.Max(LabelFontSize, 1);
        var minSize = Math.Min(Math.Max(MinLabelFontSize, 1), maxSize);

        TextBlock block = new()
        {
            Text = text,
            Foreground = foreground,
            IsHitTestVisible = false,
            TextWrapping = TextWrapping.NoWrap,
        };

        double available = 0;
        var alongRing = true;

        for (var size = maxSize; ; size -= 1)
        {
            if (size < minSize)
            {
                size = minSize;
            }

            block.FontSize = size;
            block.MaxWidth = double.PositiveInfinity;
            block.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));

            var w = block.DesiredSize.Width;
            var h = block.DesiredSize.Height;

            var ringAvailable = h <= thickness ? chord * 0.9 : 0;
            var radialAvailable = h <= chord ? thickness * 0.95 : 0;

            alongRing = ringAvailable >= radialAvailable;
            available = Math.Max(ringAvailable, radialAvailable);

            if (available >= w && available > 0)
            {
                alongRing = ringAvailable >= w;
                return PlaceInside(block, midRadius, mid, alongRing);
            }

            if (size <= minSize)
            {
                break;
            }
        }

        if (available < MinTrimmedLabelWidth)
        {
            return null;
        }

        block.TextTrimming = TextTrimming.CharacterEllipsis;
        block.MaxWidth = available;
        block.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        return PlaceInside(block, midRadius, mid, alongRing);
    }

    private TextBlock PlaceInside(TextBlock block, double midRadius, double mid, bool alongRing)
    {
        var w = block.DesiredSize.Width;
        var h = block.DesiredSize.Height;

        var p = Polar(_center, midRadius, mid);
        Canvas.SetLeft(block, p.X - w / 2);
        Canvas.SetTop(block, p.Y - h / 2);
        Canvas.SetZIndex(block, 2);

        block.RenderTransformOrigin = new Point(0.5, 0.5);
        block.RenderTransform = new RotateTransform { Angle = NormalizeUpright(alongRing ? mid + 90 : mid) };
        return block;
    }

    private TextBlock? CreateOutsideLabel(string text, Segment segment)
    {
        var mid = segment.Start + segment.Sweep / 2;
        var arc = segment.R1 * segment.Sweep * Math.PI / 180;

        var maxSize = Math.Max(LabelFontSize, 1);
        var minSize = Math.Min(Math.Max(MinLabelFontSize, 1), maxSize);

        TextBlock block = new()
        {
            Text = text,
            Foreground = Foreground,
            IsHitTestVisible = false,
            TextWrapping = TextWrapping.NoWrap,
            TextTrimming = TextTrimming.CharacterEllipsis,
            MaxWidth = Math.Max(10, OuterLabelMargin - 8),
        };

        for (var size = maxSize; ; size -= 1)
        {
            if (size < minSize)
            {
                size = minSize;
            }

            block.FontSize = size;
            block.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));

            if (block.DesiredSize.Height <= arc)
            {
                break;
            }

            if (size <= minSize)
            {
                return null;
            }
        }

        var p = Polar(_center, segment.R1 + 6, mid);
        var rightSide = Math.Cos(mid * Math.PI / 180) >= 0;

        Canvas.SetLeft(block, rightSide ? p.X : p.X - block.DesiredSize.Width);
        Canvas.SetTop(block, p.Y - block.DesiredSize.Height / 2);
        Canvas.SetZIndex(block, 2);
        return block;
    }

    private static double NormalizeUpright(double degrees)
    {
        degrees %= 360;
        if (degrees > 180) degrees -= 360;
        if (degrees <= -180) degrees += 360;
        if (degrees > 90) degrees -= 180;
        else if (degrees < -90) degrees += 180;
        return degrees;
    }
}
