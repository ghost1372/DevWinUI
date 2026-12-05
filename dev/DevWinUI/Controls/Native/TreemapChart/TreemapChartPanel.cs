using System.Diagnostics;

namespace DevWinUI;

public partial class TreemapChartPanel : Panel
{
    private const double FallbackWidth = 400;
    private const double FallbackHeight = 300;

    private readonly Dictionary<TreemapChartTile, Rect> _rects = [];
    private readonly Dictionary<TreemapChartTile, Rect> _targets = [];
    private readonly Dictionary<TreemapChartTile, Rect> _displayed = [];
    private readonly Dictionary<TreemapChartTile, Rect> _origins = [];
    private readonly Stopwatch _stopwatch = new();
    private Size _layoutSize;
    private double _progress;
    private bool _isAnimating;

    public TreemapChartPanel()
    {
        Unloaded += OnPanelUnloaded;
    }

    public TreemapChartLayoutMode LayoutMode
    {
        get { return (TreemapChartLayoutMode)GetValue(LayoutModeProperty); }
        set { SetValue(LayoutModeProperty, value); }
    }

    public static readonly DependencyProperty LayoutModeProperty =
        DependencyProperty.Register(nameof(LayoutMode), typeof(TreemapChartLayoutMode), typeof(TreemapChartPanel), new PropertyMetadata(TreemapChartLayoutMode.Squarified, OnLayoutPropertyChanged));

    public double Spacing
    {
        get { return (double)GetValue(SpacingProperty); }
        set { SetValue(SpacingProperty, value); }
    }

    public static readonly DependencyProperty SpacingProperty =
        DependencyProperty.Register(nameof(Spacing), typeof(double), typeof(TreemapChartPanel), new PropertyMetadata(2d, OnLayoutPropertyChanged));

    public double HeaderHeight
    {
        get { return (double)GetValue(HeaderHeightProperty); }
        set { SetValue(HeaderHeightProperty, value); }
    }

    public static readonly DependencyProperty HeaderHeightProperty =
        DependencyProperty.Register(nameof(HeaderHeight), typeof(double), typeof(TreemapChartPanel), new PropertyMetadata(28d, OnLayoutPropertyChanged));

    public double GroupPadding
    {
        get { return (double)GetValue(GroupPaddingProperty); }
        set { SetValue(GroupPaddingProperty, value); }
    }

    public static readonly DependencyProperty GroupPaddingProperty =
        DependencyProperty.Register(nameof(GroupPadding), typeof(double), typeof(TreemapChartPanel), new PropertyMetadata(4d, OnLayoutPropertyChanged));

    public TimeSpan AnimationDuration
    {
        get { return (TimeSpan)GetValue(AnimationDurationProperty); }
        set { SetValue(AnimationDurationProperty, value); }
    }

    public static readonly DependencyProperty AnimationDurationProperty =
        DependencyProperty.Register(nameof(AnimationDuration), typeof(TimeSpan), typeof(TreemapChartPanel), new PropertyMetadata(TimeSpan.FromMilliseconds(350), OnLayoutPropertyChanged));

    internal TreemapChartNode? Root
    {
        get;
        set
        {
            field = value;
            InvalidateMeasure();
        }
    }

    internal bool TryGetBounds(TreemapChartTile tile, out Rect bounds)
    {
        return _displayed.TryGetValue(tile, out bounds);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var size = new Size(
            double.IsInfinity(availableSize.Width) ? FallbackWidth : Math.Max(0, availableSize.Width),
            double.IsInfinity(availableSize.Height) ? FallbackHeight : Math.Max(0, availableSize.Height));

        ApplyLayout(size);

        foreach (var child in Children)
        {
            if (child is TreemapChartTile tile && _rects.TryGetValue(tile, out var rect))
            {
                child.Measure(new Size(rect.Width, rect.Height));
            }
            else
            {
                child.Measure(new Size(0, 0));
            }
        }

        return size;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (!finalSize.Equals(_layoutSize))
        {
            ApplyLayout(finalSize);
        }

        foreach (var child in Children)
        {
            if (child is TreemapChartTile tile && _rects.TryGetValue(tile, out var rect))
            {
                if (_isAnimating && _origins.TryGetValue(tile, out var origin))
                {
                    rect = Interpolate(origin, rect, _progress);
                }

                _displayed[tile] = rect;
                child.Arrange(rect);
            }
            else
            {
                child.Arrange(new Rect(0, 0, 0, 0));
            }
        }

        return finalSize;
    }

    private static void OnLayoutPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((TreemapChartPanel)d).InvalidateMeasure();
    }

    private void OnPanelUnloaded(object sender, RoutedEventArgs e)
    {
        StopAnimation();
    }

    private void OnRendering(object? sender, object e)
    {
        var duration = AnimationDuration.TotalMilliseconds;
        var position = duration > 0 ? Math.Min(1, _stopwatch.Elapsed.TotalMilliseconds / duration) : 1;

        _progress = 1 - Math.Pow(1 - position, 3);

        if (position >= 1)
        {
            StopAnimation();
        }

        InvalidateArrange();
    }

    private void ApplyLayout(Size size)
    {
        var sizeChanged = !size.Equals(_layoutSize);

        _layoutSize = size;
        _rects.Clear();

        if (Root is not null)
        {
            LayoutChildren(Root, new Rect(0, 0, size.Width, size.Height), 0);
        }

        UpdateAnimation(sizeChanged);
    }

    private void UpdateAnimation(bool snap)
    {
        var changed = _targets.Count != _rects.Count;

        if (!changed)
        {
            foreach (var pair in _rects)
            {
                if (!_targets.TryGetValue(pair.Key, out var previous) || !AreClose(previous, pair.Value))
                {
                    changed = true;
                    break;
                }
            }
        }

        if (!changed)
        {
            return;
        }

        _targets.Clear();

        foreach (var pair in _rects)
        {
            _targets[pair.Key] = pair.Value;
        }

        List<TreemapChartTile>? stale = null;

        foreach (var tile in _displayed.Keys)
        {
            if (!_rects.ContainsKey(tile))
            {
                stale ??= [];
                stale.Add(tile);
            }
        }

        if (stale is not null)
        {
            foreach (var tile in stale)
            {
                _displayed.Remove(tile);
            }
        }

        _origins.Clear();

        if (snap || AnimationDuration <= TimeSpan.Zero)
        {
            StopAnimation();
            return;
        }

        foreach (var pair in _rects)
        {
            if (_displayed.TryGetValue(pair.Key, out var current) && !AreClose(current, pair.Value))
            {
                _origins[pair.Key] = current;
            }
        }

        if (_origins.Count == 0)
        {
            StopAnimation();
            return;
        }

        _progress = 0;
        _stopwatch.Restart();

        if (!_isAnimating)
        {
            _isAnimating = true;
            CompositionTarget.Rendering += OnRendering;
        }
    }

    private void StopAnimation()
    {
        if (_isAnimating)
        {
            CompositionTarget.Rendering -= OnRendering;
            _isAnimating = false;
        }

        _stopwatch.Reset();
        _origins.Clear();
    }

    private static bool AreClose(Rect left, Rect right)
    {
        return Math.Abs(left.X - right.X) < 0.01
            && Math.Abs(left.Y - right.Y) < 0.01
            && Math.Abs(left.Width - right.Width) < 0.01
            && Math.Abs(left.Height - right.Height) < 0.01;
    }

    private static Rect Interpolate(Rect from, Rect to, double progress)
    {
        return new Rect(
            from.X + (to.X - from.X) * progress,
            from.Y + (to.Y - from.Y) * progress,
            Math.Max(0, from.Width + (to.Width - from.Width) * progress),
            Math.Max(0, from.Height + (to.Height - from.Height) * progress));
    }

    private void LayoutChildren(TreemapChartNode parent, Rect bounds, int depth)
    {
        var nodes = parent.Children;

        if (nodes is null || nodes.Count == 0)
        {
            return;
        }

        List<TreemapChartNode> positive = [];
        double total = 0;

        foreach (var node in nodes)
        {
            if (node.Value > 0)
            {
                positive.Add(node);
                total += node.Value;
            }
            else
            {
                AssignEmpty(node);
            }
        }

        if (positive.Count == 0)
        {
            return;
        }

        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            foreach (var node in positive)
            {
                AssignEmpty(node);
            }

            return;
        }

        switch (LayoutMode)
        {
            case TreemapChartLayoutMode.SliceAndDice:
                SliceAndDice(positive, bounds, depth, total);
                break;
            case TreemapChartLayoutMode.Strip:
                Strip(positive, bounds, total);
                break;
            case TreemapChartLayoutMode.Binary:
                Binary(positive, 0, positive.Count, bounds);
                break;
            default:
                Squarify(positive, bounds, total);
                break;
        }

        foreach (var node in positive)
        {
            Place(node, depth);
        }
    }

    private void Place(TreemapChartNode node, int depth)
    {
        if (node.IsVirtual)
        {
            LayoutChildren(node, node.Bounds, depth + 1);
            return;
        }

        var visual = Deflate(node.Bounds, Math.Max(0, Spacing) / 2);

        if (node.Tile is not null)
        {
            _rects[node.Tile] = Sanitize(visual);
        }

        if (node.IsGroup)
        {
            LayoutChildren(node, GetContentBounds(visual), depth + 1);
        }
    }

    private void AssignEmpty(TreemapChartNode node)
    {
        node.Bounds = new Rect(0, 0, 0, 0);

        if (node.Tile is not null)
        {
            _rects[node.Tile] = new Rect(0, 0, 0, 0);
        }

        if (node.Children is not null)
        {
            foreach (var child in node.Children)
            {
                AssignEmpty(child);
            }
        }
    }

    private Rect GetContentBounds(Rect visual)
    {
        var padding = Math.Max(0, GroupPadding);
        var header = Math.Max(0, HeaderHeight);
        var top = header > 0 ? header : padding;

        return new Rect(
            visual.X + padding,
            visual.Y + top,
            Math.Max(0, visual.Width - padding * 2),
            Math.Max(0, visual.Height - top - padding));
    }

    private static Rect Deflate(Rect rect, double amount)
    {
        return new Rect(
            rect.X + amount,
            rect.Y + amount,
            Math.Max(0, rect.Width - amount * 2),
            Math.Max(0, rect.Height - amount * 2));
    }

    private static Rect Sanitize(Rect rect)
    {
        if (!double.IsFinite(rect.X) || !double.IsFinite(rect.Y) || !double.IsFinite(rect.Width) || !double.IsFinite(rect.Height))
        {
            return new Rect(0, 0, 0, 0);
        }

        return new Rect(rect.X, rect.Y, Math.Max(0, rect.Width), Math.Max(0, rect.Height));
    }

    private static void Squarify(List<TreemapChartNode> nodes, Rect bounds, double total)
    {
        var scale = bounds.Width * bounds.Height / total;
        var remaining = bounds;
        var start = 0;

        while (start < nodes.Count)
        {
            var side = Math.Min(remaining.Width, remaining.Height);

            if (side <= 0)
            {
                for (var i = start; i < nodes.Count; i++)
                {
                    nodes[i].Bounds = new Rect(remaining.X, remaining.Y, 0, 0);
                }

                return;
            }

            double rowArea = 0;
            var rowMin = double.PositiveInfinity;
            double rowMax = 0;
            var best = double.PositiveInfinity;
            var end = start;

            while (end < nodes.Count)
            {
                var area = nodes[end].Value * scale;
                var candidateArea = rowArea + area;
                var candidateMin = Math.Min(rowMin, area);
                var candidateMax = Math.Max(rowMax, area);
                var worst = WorstRatio(candidateMax, candidateMin, candidateArea, side);

                if (end > start && worst > best)
                {
                    break;
                }

                best = worst;
                rowArea = candidateArea;
                rowMin = candidateMin;
                rowMax = candidateMax;
                end++;
            }

            remaining = LayoutRow(nodes, start, end, rowArea, scale, remaining);
            start = end;
        }
    }

    private static double WorstRatio(double maxArea, double minArea, double rowArea, double side)
    {
        var sideSquared = side * side;
        var rowSquared = rowArea * rowArea;
        return Math.Max(sideSquared * maxArea / rowSquared, rowSquared / (sideSquared * minArea));
    }

    private static Rect LayoutRow(List<TreemapChartNode> nodes, int start, int end, double rowArea, double scale, Rect rect)
    {
        if (rect.Width >= rect.Height)
        {
            var width = rowArea / rect.Height;
            var y = rect.Y;

            for (var i = start; i < end; i++)
            {
                var height = nodes[i].Value * scale / width;
                nodes[i].Bounds = new Rect(rect.X, y, width, height);
                y += height;
            }

            return new Rect(rect.X + width, rect.Y, Math.Max(0, rect.Width - width), rect.Height);
        }
        else
        {
            var height = rowArea / rect.Width;
            var x = rect.X;

            for (var i = start; i < end; i++)
            {
                var width = nodes[i].Value * scale / height;
                nodes[i].Bounds = new Rect(x, rect.Y, width, height);
                x += width;
            }

            return new Rect(rect.X, rect.Y + height, rect.Width, Math.Max(0, rect.Height - height));
        }
    }

    private static void SliceAndDice(List<TreemapChartNode> nodes, Rect bounds, int depth, double total)
    {
        var horizontal = depth % 2 == 0;
        double offset = 0;

        foreach (var node in nodes)
        {
            var fraction = node.Value / total;

            if (horizontal)
            {
                var width = bounds.Width * fraction;
                node.Bounds = new Rect(bounds.X + offset, bounds.Y, width, bounds.Height);
                offset += width;
            }
            else
            {
                var height = bounds.Height * fraction;
                node.Bounds = new Rect(bounds.X, bounds.Y + offset, bounds.Width, height);
                offset += height;
            }
        }
    }

    private static void Strip(List<TreemapChartNode> nodes, Rect bounds, double total)
    {
        var scale = bounds.Width * bounds.Height / total;
        var remaining = bounds;
        var start = 0;

        while (start < nodes.Count)
        {
            if (remaining.Width <= 0 || remaining.Height <= 0)
            {
                for (var i = start; i < nodes.Count; i++)
                {
                    nodes[i].Bounds = new Rect(remaining.X, remaining.Y, 0, 0);
                }

                return;
            }

            double rowArea = 0;
            var bestAverage = double.PositiveInfinity;
            var end = start;

            while (end < nodes.Count)
            {
                var candidateArea = rowArea + nodes[end].Value * scale;
                var rowHeight = candidateArea / remaining.Width;
                var average = AverageAspectRatio(nodes, start, end, scale, rowHeight);

                if (end > start && average > bestAverage)
                {
                    break;
                }

                bestAverage = average;
                rowArea = candidateArea;
                end++;
            }

            var height = rowArea / remaining.Width;
            var x = remaining.X;

            for (var i = start; i < end; i++)
            {
                var width = nodes[i].Value * scale / height;
                nodes[i].Bounds = new Rect(x, remaining.Y, width, height);
                x += width;
            }

            remaining = new Rect(remaining.X, remaining.Y + height, remaining.Width, Math.Max(0, remaining.Height - height));
            start = end;
        }
    }

    private static double AverageAspectRatio(List<TreemapChartNode> nodes, int start, int end, double scale, double rowHeight)
    {
        double sum = 0;

        for (var i = start; i <= end; i++)
        {
            var width = nodes[i].Value * scale / rowHeight;
            sum += Math.Max(width / rowHeight, rowHeight / width);
        }

        return sum / (end - start + 1);
    }

    private static void Binary(List<TreemapChartNode> nodes, int start, int end, Rect bounds)
    {
        if (end - start == 1)
        {
            nodes[start].Bounds = bounds;
            return;
        }

        double total = 0;

        for (var i = start; i < end; i++)
        {
            total += nodes[i].Value;
        }

        var split = FindSplit(nodes, start, end, total);
        double first = 0;

        for (var i = start; i < split; i++)
        {
            first += nodes[i].Value;
        }

        var fraction = first / total;

        if (bounds.Width >= bounds.Height)
        {
            var width = bounds.Width * fraction;
            Binary(nodes, start, split, new Rect(bounds.X, bounds.Y, width, bounds.Height));
            Binary(nodes, split, end, new Rect(bounds.X + width, bounds.Y, Math.Max(0, bounds.Width - width), bounds.Height));
        }
        else
        {
            var height = bounds.Height * fraction;
            Binary(nodes, start, split, new Rect(bounds.X, bounds.Y, bounds.Width, height));
            Binary(nodes, split, end, new Rect(bounds.X, bounds.Y + height, bounds.Width, Math.Max(0, bounds.Height - height)));
        }
    }

    private static int FindSplit(List<TreemapChartNode> nodes, int start, int end, double total)
    {
        var half = total / 2;
        double accumulated = 0;
        var split = start + 1;

        for (var i = start; i < end - 1; i++)
        {
            accumulated += nodes[i].Value;
            split = i + 1;

            if (accumulated >= half)
            {
                break;
            }
        }

        if (split - 1 > start)
        {
            var without = accumulated - nodes[split - 1].Value;

            if (Math.Abs(half - without) < Math.Abs(accumulated - half))
            {
                split--;
            }
        }

        return split;
    }
}
