using Microsoft.UI.Xaml.Shapes;
using System.Globalization;

namespace DevWinUI;

public sealed partial class StreamGraph
{
    private bool HasAxisLabels
    {
        get { return XLabels is { Count: > 0 } || (AxisMode == StreamGraphAxisMode.Fixed && FixedLabelFormatter != null); }
    }

    private double CurrentAxisHeight
    {
        get { return ShowAxis && HasAxisLabels ? AxisHeight : 0; }
    }

    private bool Mirrored
    {
        get { return Live && ScrollDirection == StreamGraphScrollDirection.LeftToRight; }
    }

    private double Dx(int n, double w)
    {
        if (n < 2)
        {
            return w;
        }

        if (!Live)
        {
            return w / (n - 1);
        }

        return w / Math.Max(1, Math.Max(MaxPoints, n - HiddenPoints) - 2);
    }

    private double XOf(double t, int n, double dx, double w)
    {
        var r = w + (t - (n - 1) + _phase) * dx;
        return Mirrored ? w - r : r;
    }

    private static void Extend(Layer layer, double ft, int n, ref double min, ref double max)
    {
        var i = Math.Clamp((int)Math.Floor(ft), 0, n - 2);
        var f = Math.Clamp(ft - i, 0, 1);
        var lo = layer.Lo[i] + (layer.Lo[i + 1] - layer.Lo[i]) * f;
        var hi = layer.Hi[i] + (layer.Hi[i + 1] - layer.Hi[i]) * f;
        if (lo < min)
        {
            min = lo;
        }

        if (hi > max)
        {
            max = hi;
        }
    }

    private double Smooth()
    {
        return double.IsNaN(Smoothness) ? 0 : Math.Clamp(Smoothness, 0, 1);
    }

    private double ToY(double value)
    {
        return _plot.Top + (_min + _range - value) / _range * _plot.Height;
    }

    private void Render()
    {
        var w = _overlayCanvas.ActualWidth;
        var h = _overlayCanvas.ActualHeight;
        if (_layers.Count == 0 || w <= 0 || h <= 0)
        {
            return;
        }

        _plot = new Rect(0, 0, w, Math.Max(1, h - CurrentAxisHeight));
        _labelsSettling = false;

        var n = _layers[0].Lo.Length;
        var dx = Dx(n, w);

        var ta = Math.Max(0, (n - 1) - _phase - w / dx);
        var tb = Math.Min(n - 1, (n - 1) - _phase);
        if (tb < ta)
        {
            tb = ta;
        }

        var min = double.MaxValue;
        var max = double.MinValue;
        foreach (var layer in _layers)
        {
            Extend(layer, ta, n, ref min, ref max);
            Extend(layer, tb, n, ref min, ref max);
            for (var t = (int)Math.Ceiling(ta); t <= (int)Math.Floor(tb); t++)
            {
                if (layer.Lo[t] < min)
                {
                    min = layer.Lo[t];
                }

                if (layer.Hi[t] > max)
                {
                    max = layer.Hi[t];
                }
            }
        }

        if (min > max)
        {
            min = 0;
            max = 1;
        }

        _min = min;
        _range = max - min > 1e-9 ? max - min : 1;

        var s = Smooth();
        var curve = CurveType;
        var third = Mirrored ? -dx / 3 : dx / 3;

        foreach (var layer in _layers)
        {
            var upper = layer.Upper.Points;
            var lower = layer.Lower.Points;
            upper.Clear();
            lower.Clear();

            for (var t = 0; t < n - 1; t++)
            {
                SegmentSlopes(layer.Hi, t, s, curve, out var m0, out var m1);
                var x0 = XOf(t, n, dx, w);
                var x1 = XOf(t + 1, n, dx, w);
                upper.Add(new Point(x0 + third, ToY(layer.Hi[t] + m0 / 3)));
                upper.Add(new Point(x1 - third, ToY(layer.Hi[t + 1] - m1 / 3)));
                upper.Add(new Point(x1, ToY(layer.Hi[t + 1])));
            }

            for (var t = n - 2; t >= 0; t--)
            {
                SegmentSlopes(layer.Lo, t, s, curve, out var m0, out var m1);
                var x0 = XOf(t, n, dx, w);
                var x1 = XOf(t + 1, n, dx, w);
                lower.Add(new Point(x1 - third, ToY(layer.Lo[t + 1] - m1 / 3)));
                lower.Add(new Point(x0 + third, ToY(layer.Lo[t] + m0 / 3)));
                lower.Add(new Point(x0, ToY(layer.Lo[t])));
            }

            layer.Figure.StartPoint = new Point(XOf(0, n, dx, w), ToY(layer.Hi[0]));
            layer.Join.Point = new Point(XOf(n - 1, n, dx, w), ToY(layer.Lo[n - 1]));

            PositionLabel(layer, n, dx);
        }

        if (_labelsSettling && !_animating && IsLoaded)
        {
            EnsureLoop();
        }
    }

    private void PositionLabel(Layer layer, int n, double dx)
    {
        var label = layer.Label;
        var name = layer.Series.Name;
        if (!ShowLayerLabels || string.IsNullOrEmpty(name))
        {
            label.Visibility = Visibility.Collapsed;
            ResetLabel(layer);
            return;
        }

        label.Visibility = Visibility.Visible;
        if (layer.LabelText != name)
        {
            label.Text = name;
            label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            layer.LabelW = label.DesiredSize.Width;
            layer.LabelH = label.DesiredSize.Height;
            layer.LabelText = name;
        }

        var w = _plot.Width;
        var half = layer.LabelW / 2;
        var win = (int)Math.Ceiling((layer.LabelW + 16) / dx) + 1;
        if (win > n)
        {
            label.Visibility = Visibility.Collapsed;
            layer.LabelAbs = double.NaN;
            layer.LabelAlpha = 0;
            return;
        }

        var pxPerUnit = _plot.Height / _range;
        var need = layer.LabelH + 6;
        var live = Live;
        var margin = live ? layer.LabelW * 0.35 + 2 : 2;

        double Thick(double c)
        {
            var start = (int)Math.Round(c - (win - 1) / 2.0);
            var worst = double.MaxValue;
            for (var t = start; t < start + win; t++)
            {
                var ti = Math.Clamp(t, 0, n - 1);
                var thickness = layer.Hi[ti] - layer.Lo[ti];
                if (thickness < worst)
                {
                    worst = thickness;
                }
            }

            return worst;
        }

        double Pick(out double score)
        {
            var bestC = double.NaN;
            double bestRank = -1;
            score = -1;
            for (var start = 0; start + win <= n; start++)
            {
                var c = start + (win - 1) / 2.0;
                var xc = XOf(c, n, dx, w);
                if (xc - half < margin || xc + half > w - margin)
                {
                    continue;
                }

                var thickness = Thick(c);
                var rank = thickness;
                if (live)
                {
                    var away = Mirrored ? (w - xc) / w : xc / w;
                    rank = thickness * (0.6 + 0.4 * away);
                }

                if (rank > bestRank)
                {
                    bestRank = rank;
                    bestC = c;
                    score = thickness;
                }
            }

            return bestC;
        }

        void Place(double c)
        {
            var i0 = Math.Clamp((int)Math.Floor(c), 0, n - 2);
            var f = Math.Clamp(c - i0, 0, 1);
            var mid = ((layer.Lo[i0] + layer.Hi[i0]) * (1 - f) + (layer.Lo[i0 + 1] + layer.Hi[i0 + 1]) * f) / 2;
            Canvas.SetLeft(label, XOf(c, n, dx, w) - half);
            Canvas.SetTop(label, ToY(mid) - layer.LabelH / 2);
        }

        if (!live)
        {
            layer.LabelAlpha = 1;
            layer.LabelShown = false;
            layer.LabelDone = false;
            var bestC = Pick(out var best);
            var chosen = bestC;
            var chosenScore = best;

            if (!double.IsNaN(layer.LabelAbs))
            {
                var current = layer.LabelAbs - _firstAbs;
                var xCurrent = XOf(current, n, dx, w);
                var s0 = (int)Math.Round(current - (win - 1) / 2.0);
                var visible = s0 >= 0 && s0 + win <= n && xCurrent - half >= 2 && xCurrent + half <= w - 2;
                var currentScore = visible ? Thick(current) : -1;
                if (currentScore * pxPerUnit >= need && currentScore >= best * 0.85)
                {
                    chosen = current;
                    chosenScore = currentScore;
                }
            }

            if (double.IsNaN(chosen) || chosenScore * pxPerUnit < need)
            {
                label.Visibility = Visibility.Collapsed;
                layer.LabelAbs = double.NaN;
                return;
            }

            layer.LabelAbs = chosen + _firstAbs;
            Place(chosen);
            label.Opacity = layer.Emphasis;
            return;
        }

        var mode = LiveLabelMode;

        if (mode == StreamGraphLabelMode.Once && layer.LabelDone)
        {
            label.Visibility = Visibility.Collapsed;
            return;
        }

        var haveAnchor = !double.IsNaN(layer.LabelAbs);
        var c0 = haveAnchor ? layer.LabelAbs - _firstAbs : double.NaN;
        var x0 = haveAnchor ? XOf(c0, n, dx, w) : 0;
        var gone = !haveAnchor || c0 < 0 || c0 > n - 1 || x0 + half < 0 || x0 - half > w;

        double target = 0;
        if (!gone)
        {
            double thickOk = Thick(c0) * pxPerUnit >= need ? 1 : 0;
            var edgeGap = Math.Min(x0 - half, w - x0 - half);
            var fade = Math.Clamp((edgeGap + 0.6 * layer.LabelW) / (0.6 * layer.LabelW + 8), 0, 1);
            target = thickOk * fade;
        }

        var relocate = gone || (layer.LabelAlpha < 0.05 && target < 0.05);

        if (relocate && mode == StreamGraphLabelMode.Once && layer.LabelShown)
        {
            if (gone)
            {
                layer.LabelDone = true;
                layer.LabelAbs = double.NaN;
                layer.LabelAlpha = 0;
                label.Visibility = Visibility.Collapsed;
                return;
            }

            relocate = false;
        }

        if (relocate)
        {
            var c = Pick(out var score);
            if (double.IsNaN(c) || score * pxPerUnit < need)
            {
                label.Visibility = Visibility.Collapsed;
                layer.LabelAbs = double.NaN;
                layer.LabelAlpha = 0;
                return;
            }

            layer.LabelAbs = c + _firstAbs;
            layer.LabelAlpha = 0;
            c0 = c;
            target = 1;
        }

        layer.LabelAlpha += (target - layer.LabelAlpha) * 0.2;
        if (layer.LabelAlpha >= 0.5)
        {
            layer.LabelShown = true;
        }

        if (Math.Abs(target - layer.LabelAlpha) > 0.01)
        {
            _labelsSettling = true;
        }

        Place(c0);
        label.Opacity = layer.Emphasis * layer.LabelAlpha;
        label.Visibility = layer.LabelAlpha > 0.01 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void RenderAxis()
    {
        var w = _overlayCanvas.ActualWidth;
        var h = _overlayCanvas.ActualHeight;
        var n = _layers.Count > 0 ? _layers[0].Lo.Length : 0;
        var labels = XLabels;
        var fixedMode = AxisMode == StreamGraphAxisMode.Fixed;
        var formatter = FixedLabelFormatter;

        var showLabels = ShowAxis && HasAxisLabels && n >= 2 && w > 0 && h > AxisHeight;
        var showGrid = ShowGrid && n >= 2 && w > 0 && h > 0;

        var gridUsed = 0;
        var labelsUsed = 0;
        if (showLabels || showGrid)
        {
            var plotHeight = Math.Max(1, h - (showLabels ? AxisHeight : 0));
            var dx = Dx(n, w);
            var fontSize = AxisFontSize;

            var maxLength = 0;
            if (showLabels && labels != null)
            {
                foreach (var text in labels)
                {
                    if (text != null && text.Length > maxLength)
                    {
                        maxLength = text.Length;
                    }
                }
            }

            var labelWidth = !showLabels ? 64
                              : fixedMode && formatter != null ? 72
                              : Math.Max(28, maxLength * fontSize * 0.6 + 18);
            var step = Math.Max(1, (int)Math.Ceiling(labelWidth / dx));

            void Tick(double x, string text)
            {
                if (showGrid)
                {
                    var line = ObtainGridLine(gridUsed++);
                    line.X1 = line.X2 = x;
                    line.Y1 = 0;
                    line.Y2 = plotHeight;
                    Assign(line, Shape.StrokeProperty, GridStroke);
                    line.Visibility = Visibility.Visible;
                }

                if (!showLabels)
                {
                    return;
                }

                var block = ObtainTickLabel(labelsUsed);
                block.Visibility = Visibility.Visible;
                if (block.FontSize != fontSize)
                {
                    block.FontSize = fontSize;
                    block.Tag = null;
                }

                if (block.Tag == null || block.Text != text)
                {
                    block.Text = text;
                    block.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                    block.Tag = block.DesiredSize.Width;
                }

                var textWidth = block.Tag is double measured ? measured : 0;
                Assign(block, TextBlock.ForegroundProperty, Foreground);

                var left = x - textWidth / 2;
                if (Live && !fixedMode)
                {
                    if (left < 0 || left + textWidth > w)
                    {
                        block.Visibility = Visibility.Collapsed;
                        return;
                    }
                }
                else
                {
                    left = Math.Clamp(left, 0, Math.Max(0, w - textWidth));
                }

                Canvas.SetLeft(block, left);
                Canvas.SetTop(block, plotHeight + 6);
                labelsUsed++;
            }

            if (fixedMode)
            {
                for (var j = 0; j < 512; j++)
                {
                    var age = (double)j * step;
                    var x = Mirrored ? age * dx : w - age * dx;
                    if (x < -0.5 || x > w + 0.5)
                    {
                        break;
                    }

                    string text;
                    if (formatter != null)
                    {
                        try
                        {
                            text = formatter(age) ?? string.Empty;
                        }
                        catch (Exception)
                        {
                            text = string.Empty;
                        }
                    }
                    else
                    {
                        var index = Math.Clamp((int)Math.Round((n - 1) - age), 0, n - 1);
                        text = LabelAt(index, n) ?? string.Empty;
                    }

                    Tick(x, text);
                }
            }
            else
            {
                for (var t = 0; t < n; t++)
                {
                    if ((_firstAbs + t) % step != 0)
                    {
                        continue;
                    }

                    var x = XOf(t, n, dx, w);
                    if (x < -0.5 || x > w + 0.5)
                    {
                        continue;
                    }

                    Tick(x, LabelAt(t, n) ?? string.Empty);
                }
            }
        }

        for (var i = gridUsed; i < _gridLines.Count; i++)
        {
            _gridLines[i].Visibility = Visibility.Collapsed;
        }

        for (var i = labelsUsed; i < _tickLabels.Count; i++)
        {
            _tickLabels[i].Visibility = Visibility.Collapsed;
        }
    }

    private Line ObtainGridLine(int index)
    {
        while (_gridLines.Count <= index)
        {
            var line = new Line { StrokeThickness = 1, IsHitTestVisible = false };
            _gridLines.Add(line);
            _axisCanvas.Children.Add(line);
        }

        return _gridLines[index];
    }

    private TextBlock ObtainTickLabel(int index)
    {
        while (_tickLabels.Count <= index)
        {
            var block = new TextBlock { IsHitTestVisible = false };
            _tickLabels.Add(block);
            _axisCanvas.Children.Add(block);
        }

        return _tickLabels[index];
    }

    private static double Slope(double[] y, int i, StreamGraphCurve curve)
    {
        var n = y.Length;
        if (i == 0)
        {
            return y[1] - y[0];
        }

        if (i == n - 1)
        {
            return y[n - 1] - y[n - 2];
        }

        var d0 = y[i] - y[i - 1];
        var d1 = y[i + 1] - y[i];

        if (curve == StreamGraphCurve.CatmullRom)
        {
            return (d0 + d1) / 2;
        }

        var p = (d0 + d1) / 2;
        return (Math.Sign(d0) + Math.Sign(d1)) * Math.Min(Math.Min(Math.Abs(d0), Math.Abs(d1)), 0.5 * Math.Abs(p));
    }

    private static void SegmentSlopes(double[] y, int t, double s, StreamGraphCurve curve, out double m0, out double m1)
    {
        var secant = y[t + 1] - y[t];
        m0 = secant + (Slope(y, t, curve) - secant) * s;
        m1 = secant + (Slope(y, t + 1, curve) - secant) * s;
    }

    private static double Eval(double[] y, int t, double f, double s, StreamGraphCurve curve)
    {
        SegmentSlopes(y, t, s, curve, out var m0, out var m1);
        var f2 = f * f;
        var f3 = f2 * f;
        return (2 * f3 - 3 * f2 + 1) * y[t]
             + (f3 - 2 * f2 + f) * m0
             + (-2 * f3 + 3 * f2) * y[t + 1]
             + (f3 - f2) * m1;
    }

    private Layer? HitTest(Point point, out int nearest)
    {
        nearest = 0;
        if (_layers.Count == 0 || _plot.Width <= 0 || _plot.Height <= 0)
        {
            return null;
        }

        var n = _layers[0].Lo.Length;
        var dx = Dx(n, _plot.Width);
        var px = Mirrored ? _plot.Width - point.X : point.X;
        var fx = (px - _plot.Width) / dx + (n - 1) - _phase;
        if (fx < 0 || fx > n - 1 || point.X < 0 || point.X > _plot.Width)
        {
            return null;
        }

        var t = Math.Min((int)Math.Floor(fx), n - 2);
        var f = fx - t;
        nearest = Math.Clamp((int)Math.Round(fx), 0, n - 1);

        var data = _min + _range - (point.Y - _plot.Top) / _plot.Height * _range;
        var s = Smooth();
        var curve = CurveType;

        foreach (var layer in _layers)
        {
            var top = Eval(layer.Hi, t, f, s, curve);
            var bottom = Eval(layer.Lo, t, f, s, curve);
            if (data <= top && data >= bottom)
            {
                return layer;
            }
        }

        return null;
    }

    private void HideOverlay()
    {
        SetTooltipState(visible: false);
    }

    private void UpdateOverlay(Layer? layer, int index, Point point)
    {
        if (layer == null || index < 0 || index >= layer.Values.Length)
        {
            HideOverlay();
            return;
        }

        var n = layer.Values.Length;
        var x = XOf(index, n, Dx(n, _plot.Width), _plot.Width);
        if (x < 0 || x > _plot.Width)
        {
            HideOverlay();
            return;
        }

        _guide.X1 = _guide.X2 = x;
        _guide.Y1 = 0;
        _guide.Y2 = _plot.Height;

        var value = layer.Values[index];
        string valueText;
        try
        {
            valueText = value.ToString(ValueFormat ?? "0.##", CultureInfo.CurrentCulture);
        }
        catch (FormatException)
        {
            valueText = value.ToString(CultureInfo.CurrentCulture);
        }

        double total = 0;
        foreach (var other in _layers)
        {
            if (index < other.Values.Length)
            {
                total += other.Values[index];
            }
        }

        var shareText = string.Empty;
        if (total > 0)
        {
            try
            {
                shareText = string.Format(CultureInfo.CurrentCulture, ShareFormat ?? "{0:P0} of total", value / total);
            }
            catch (FormatException)
            {
                shareText = (value / total).ToString("P0", CultureInfo.CurrentCulture);
            }
        }

        var label = LabelAt(index, n);

        _tooltipDot.Fill = layer.Source;
        _tooltipName.Text = layer.Series.Name;
        _tooltipValue.Text = string.IsNullOrEmpty(label) ? valueText : $"{label}: {valueText}";
        _tooltipShare.Text = shareText;
        _tooltipShare.Visibility = shareText.Length > 0 ? Visibility.Visible : Visibility.Collapsed;

        SetTooltipState(visible: true);

        _tooltip.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var size = _tooltip.DesiredSize;

        var left = x + 14;
        if (left + size.Width > _plot.Width)
        {
            left = x - 14 - size.Width;
        }

        var top = point.Y - size.Height - 14;
        if (top < 0)
        {
            top = point.Y + 18;
        }

        Canvas.SetLeft(_tooltip, Math.Max(0, left));
        Canvas.SetTop(_tooltip, Math.Max(0, Math.Min(top, _plot.Height - size.Height)));
    }
}
