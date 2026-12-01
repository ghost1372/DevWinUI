using Microsoft.UI.Xaml.Automation;

namespace DevWinUI;

public sealed partial class SunburstChartHierarchy
{
    public void Refresh()
    {
        if (_canvas is null)
        {
            return;
        }

        StopAnimation();

        if (_watchDirty && IsLoaded)
        {
            WatchTree();
        }

        _canvas.Children.Clear();
        _segments.Clear();
        _topSegments.Clear();
        _byNode.Clear();
        _labels.Clear();
        _totals.Clear();
        _zoomActive = false;
        _grandTotal = 0;

        CaptureThemeBrushes();

        var topLevel = ItemsSource?.Where(n => n is not null && GetTotal(n) > 0).ToList();
        if (topLevel is null || topLevel.Count == 0)
        {
            UpdateCenterHole();
            UpdateCenter();
            return;
        }

        var roots = topLevel;
        var absStart = 0;
        Brush? zoomBrush = null;
        var zoomed = ZoomedItem;

        if (zoomed is not null)
        {
            var chain = FindPath(topLevel, zoomed);
            var kids = chain is null ? null : zoomed.Children?.Where(c => c is not null && GetTotal(c) > 0).ToList();

            if (chain is not null && kids is { Count: > 0 })
            {
                roots = kids;
                absStart = chain.Count;
                _zoomActive = true;

                var brush = _palette[topLevel.IndexOf(chain[0]) % _palette.Count];
                foreach (var node in chain)
                {
                    if (node.Fill is not null)
                    {
                        brush = node.Fill;
                    }
                }

                zoomBrush = brush;
            }
        }

        var margin = ShowLabels && LabelPlacement == SunburstLabelPlacement.OutsideLeaves ? Math.Max(0, OuterLabelMargin) : 0;
        var radius = Math.Min(_canvas.ActualWidth, _canvas.ActualHeight) / 2 - margin;
        if (radius <= 0)
        {
            UpdateCenterHole();
            UpdateCenter();
            return;
        }

        var animate = _animateNext && IsAnimationEnabled && AnimationDuration > TimeSpan.Zero;
        _animateNext = false;

        _inner = Math.Max(0, Math.Min(InnerRadius, radius * 0.9));
        _center = new Point(_canvas.ActualWidth / 2, _canvas.ActualHeight / 2);
        _startAngle = StartAngle;

        var units = Math.Max(roots.Max(r => Extent(r, 0)), 1e-6);
        _unit = (radius - _inner) / units;
        _grandTotal = roots.Sum(GetTotal);

        var angle = _startAngle;
        for (var i = 0; i < roots.Count; i++)
        {
            var sweep = 360 * GetTotal(roots[i]) / _grandTotal;
            var baseBrush = zoomBrush ?? _palette[i % _palette.Count];
            DrawNode(roots[i], 0, absStart, angle, sweep, baseBrush, null);
            angle += sweep;
        }

        if (HoveredItem is not null && !_byNode.ContainsKey(HoveredItem))
        {
            HoveredItem = null;
        }

        UpdateCenterHole();
        UpdateCenter();

        if (animate)
        {
            StartAnimation(AnimationDuration.TotalMilliseconds);
        }
        else
        {
            ApplyProgress(1);
        }
    }

    private void CaptureThemeBrushes()
    {
        var custom = Palette;
        if (custom is { Count: > 0 })
        {
            _palette = custom;
        }
        else
        {
            List<Brush> themed = [];
            if (_paletteHost is not null)
            {
                foreach (var child in _paletteHost.Children)
                {
                    if (child is Border { Background: { } brush })
                    {
                        themed.Add(brush);
                    }
                }
            }

            if (themed.Count == 0)
            {
                themed.Add(Foreground);
            }

            _palette = themed;
        }

        _tintColor = null;
        if (_tintSource?.Background is SolidColorBrush tint)
        {
            _tintColor = tint.Color;
        }

        _labelDarkBrush = _labelDarkSource?.Background;
        _labelLightBrush = _labelLightSource?.Background;
        _outlineFillBrush = _outlineFillSource?.Background;
    }

    private void DrawNode(SunburstNode node, int level, int absLevel, double start, double sweep, Brush baseBrush, Segment? parent)
    {
        if (_canvas is null)
        {
            return;
        }

        var brush = node.Fill ?? baseBrush;

        var nodeTotal = GetTotal(node);
        var r0 = _inner + Cum(level) * _unit;
        var r1 = _inner + (Cum(level) + Weight(level) * ScaleOf(node)) * _unit - RingGap;
        var spacing = Math.Min(Math.Max(SegmentSpacing, 0), sweep / 2);
        var s = start + spacing / 2;
        var sw = sweep - spacing;

        Segment? segment = null;

        if (sw > 0.01 && r1 > r0)
        {
            var outlined = OutlineFromLevel >= 0 && absLevel >= OutlineFromLevel;

            Brush? fill;
            Brush? stroke;
            double thickness;
            Brush labelForeground;

            if (outlined)
            {
                fill = _outlineFillBrush;
                stroke = brush;
                thickness = OutlineThickness;
                labelForeground = Foreground;
            }
            else
            {
                ResolveFill(brush, absLevel, out var resolved, out labelForeground);
                fill = resolved;
                stroke = SegmentStroke;
                thickness = SegmentStroke is not null ? SegmentStrokeThickness : 0;
            }

            SunburstSegment visual = new()
            {
                Node = node,
                Background = fill,
                BorderBrush = stroke,
                StrokeThickness = thickness,
            };

            var tip = $"{node.Label}: {nodeTotal:0.##} ({nodeTotal / _grandTotal:P1})";
            ToolTipService.SetToolTip(visual, tip);
            AutomationProperties.SetName(visual, tip);

            visual.PointerEntered += OnSegmentPointerEntered;
            visual.PointerExited += OnSegmentPointerExited;
            visual.Tapped += OnSegmentTapped;
            visual.DoubleTapped += OnSegmentDoubleTapped;

            segment = new Segment(node, visual, parent, r0, r1, s, sw);
            ApplySelectionStyle(segment);

            _canvas.Children.Add(visual);
            _segments.Add(segment);
            _byNode[node] = segment;

            if (parent is not null)
            {
                parent.Children.Add(segment);
            }
            else
            {
                _topSegments.Add(segment);
            }

            if (ShowLabels)
            {
                AddLabel(segment, nodeTotal, labelForeground);
            }
        }

        if (node.Children is null || node.Children.Count == 0)
        {
            return;
        }

        var childStart = start;
        foreach (var child in node.Children)
        {
            if (child is null)
            {
                continue;
            }

            var childTotal = GetTotal(child);
            if (childTotal <= 0)
            {
                continue;
            }

            var childSweep = sweep * childTotal / nodeTotal;
            DrawNode(child, level + 1, absLevel + 1, childStart, childSweep, brush, segment ?? parent);
            childStart += childSweep;
        }
    }

    private void UpdateCenterHole()
    {
        if (_centerHole is not null)
        {
            var diameter = _inner > 0.5 ? _inner * 2 : 0;
            _centerHole.Width = diameter;
            _centerHole.Height = diameter;
        }

        VisualStateManager.GoToState(this, _zoomActive ? ZoomedStateName : OverviewStateName, true);
    }

    private void UpdateCenter()
    {
        if (_centerHost is null)
        {
            return;
        }

        _centerHost.MaxWidth = Math.Max(0, _inner * 1.6);

        var content = CenterContent ?? (_zoomActive ? ZoomedItem?.Label : null);

        if (content is string text)
        {
            content = new TextBlock
            {
                Text = text,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            };
        }

        _centerHost.Content = content;
    }

    private void StartAnimation(double durationMs)
    {
        _durationMs = Math.Max(durationMs, 1);
        _stopwatch.Restart();
        _animating = true;
        CompositionTarget.Rendering += OnRendering;
        ApplyProgress(0);
    }

    private void StopAnimation()
    {
        if (!_animating)
        {
            return;
        }

        CompositionTarget.Rendering -= OnRendering;
        _animating = false;
    }

    private void OnRendering(object? sender, object e)
    {
        var p = Math.Min(1, _stopwatch.Elapsed.TotalMilliseconds / _durationMs);
        ApplyProgress(p);

        if (p >= 1)
        {
            StopAnimation();
        }
    }

    private void ApplyProgress(double p)
    {
        var eased = 1 - Math.Pow(1 - p, 3);

        foreach (var segment in _segments)
        {
            var start = _startAngle + (segment.Start - _startAngle) * eased;
            var sweep = Math.Max(segment.Sweep * eased, 0.0001);
            segment.Visual.Data = CreateArc(_center, segment.R0, segment.R1, start, sweep);
        }

        var labelOpacity = p >= 1 ? 1 : Math.Max(0, (p - 0.6) / 0.4);
        foreach (var label in _labels)
        {
            label.Opacity = labelOpacity;
        }
    }

    private static Geometry CreateArc(Point c, double r0, double r1, double start, double sweep)
    {
        sweep = Math.Min(sweep, 359.99);
        var large = sweep > 180;

        PathFigure figure = new() { StartPoint = Polar(c, r1, start), IsClosed = true };
        figure.Segments.Add(new ArcSegment
        {
            Point = Polar(c, r1, start + sweep),
            Size = new Size(r1, r1),
            SweepDirection = SweepDirection.Clockwise,
            IsLargeArc = large,
        });
        figure.Segments.Add(new LineSegment { Point = Polar(c, r0, start + sweep) });

        if (r0 > 0.5)
        {
            figure.Segments.Add(new ArcSegment
            {
                Point = Polar(c, r0, start),
                Size = new Size(r0, r0),
                SweepDirection = SweepDirection.Counterclockwise,
                IsLargeArc = large,
            });
        }

        PathGeometry geometry = new();
        geometry.Figures.Add(figure);
        return geometry;
    }
}
