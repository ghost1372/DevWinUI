using Microsoft.UI.Xaml.Shapes;
using System.Diagnostics;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace DevWinUI;

public sealed partial class StreamGraph
{
    private const double AxisHeight = 26;
    private const int HiddenPoints = 3;

    private readonly Stopwatch _clock = new();
    private readonly Stopwatch _pushWatch = Stopwatch.StartNew();
    private readonly Stopwatch _frameWatch = new();
    private readonly List<Line> _gridLines = [];
    private readonly List<TextBlock> _tickLabels = [];

    private List<Layer> _layers = [];
    private Layer? _hover;
    private Point? _ptr;
    private Rect _plot;
    private double _min;
    private double _range = 1;

    private TimeSpan _animDuration;
    private bool _animating;
    private bool _morphing;
    private bool _rebuildQueued;
    private bool _introPlayed;

    private double _lastFrame;
    private double _lastPush = -1;
    private double _interval = 0.25;
    private double _phase;
    private double _pendingAdvance;
    private bool _liveSnap;
    private int _firstAbs;
    private List<string>? _liveLabels;
    private bool _labelsSettling;

    private int[] _orderCache = [];
    private StreamGraphSeries[] _orderRefs = [];
    private StreamGraphOrder _orderMode;

    private sealed partial class Layer
    {
        public StreamGraphSeries Series = null!;
        public Brush Source = null!;
        public bool IsLight;
        public double[] Values = [];

        public double[] Lo = [];
        public double[] Hi = [];
        public double[] FromLo = [];
        public double[] FromHi = [];
        public double[] TgtLo = [];
        public double[] TgtHi = [];

        public Path Path = null!;
        public PathFigure Figure = null!;
        public PolyBezierSegment Upper = null!;
        public LineSegment Join = null!;
        public PolyBezierSegment Lower = null!;

        public Brush? FillSource;
        public Brush? FillHighlight;
        public Brush? FillShade;
        public bool FillGradient;
        public double FillHighlightAmount;
        public double FillShadeAmount;
        public double FillBottomOpacity;

        public TextBlock Label = null!;
        public string? LabelText;
        public double LabelW;
        public double LabelH;
        public double LabelAbs = double.NaN;
        public double LabelAlpha = 1;
        public bool LabelShown;
        public bool LabelDone;
        public double Emphasis = 1;
    }

    private bool Live
    {
        get { return MaxPoints >= 3; }
    }

    /// <summary>
    /// Appends one sample to every series (values[i] goes to Series[i]) and, in live mode, drops the oldest
    /// point so the window slides. Call on the UI thread. Several pushes in one dispatcher turn are coalesced.
    /// A label, when given, is appended to <see cref="XLabels"/>.
    /// </summary>
    public void Push(IReadOnlyList<double> values, string? label = null)
    {
        var list = Series;
        if (list == null || list.Count == 0 || values == null)
        {
            return;
        }

        var cap = Live ? MaxPoints + HiddenPoints : int.MaxValue;
        var dropped = 0;
        var newLength = 0;

        for (var i = 0; i < list.Count; i++)
        {
            var series = list[i];
            var value = i < values.Count ? values[i] : 0;
            var old = series.Values ?? [];

            var keep = Math.Min(old.Length, cap - 1);
            var next = new double[keep + 1];
            Array.Copy(old, old.Length - keep, next, 0, keep);
            next[keep] = value;
            series.Values = next;

            if (i == 0)
            {
                dropped = old.Length - keep;
                newLength = next.Length;
            }
        }

        _firstAbs += dropped;
        if (label != null)
        {
            AppendLabel(label, newLength);
        }

        var now = _pushWatch.Elapsed.TotalSeconds;
        if (_lastPush >= 0)
        {
            _interval = Math.Clamp(_interval * 0.7 + (now - _lastPush) * 0.3, 0.03, 5.0);
        }

        _lastPush = now;

        _liveSnap = true;
        if (Live)
        {
            _pendingAdvance += 1;
        }

        RequestRebuild();
    }

    public void Push(params double[] values)
    {
        Push((IReadOnlyList<double>)values, null);
    }

    private void AppendLabel(string label, int n)
    {
        if (_liveLabels == null || !ReferenceEquals(XLabels, _liveLabels))
        {
            _liveLabels = XLabels != null ? [.. XLabels] : [];
            XLabels = _liveLabels;
        }

        while (_liveLabels.Count > n - 1)
        {
            _liveLabels.RemoveAt(0);
        }

        while (_liveLabels.Count < n - 1)
        {
            _liveLabels.Insert(0, string.Empty);
        }

        _liveLabels.Add(label);
    }

    private string? LabelAt(int t, int n)
    {
        var labels = XLabels;
        if (labels == null)
        {
            return null;
        }

        var i = labels.Count >= n ? labels.Count - n + t : t;
        return i >= 0 && i < labels.Count ? labels[i] : null;
    }

    private void RequestRebuild()
    {
        if (_rebuildQueued)
        {
            return;
        }

        var queue = DispatcherQueue;
        if (queue == null)
        {
            Rebuild(animate: true);
            return;
        }

        _rebuildQueued = true;
        if (!queue.TryEnqueue(() =>
        {
            if (_rebuildQueued)
            {
                Rebuild(animate: true);
            }
        }))
        {
            _rebuildQueued = false;
            Rebuild(animate: true);
        }
    }

    private Brush FillFor(int slot)
    {
        var brushes = Palette?.Brushes;
        return brushes is { Count: > 0 } ? brushes[slot % brushes.Count] : Foreground;
    }

    private void Rebuild(bool animate)
    {
        _rebuildQueued = false;

        var liveSnap = _liveSnap;
        _liveSnap = false;
        if (liveSnap)
        {
            animate = false;
        }

        var list = new List<StreamGraphSeries>();
        var slots = new List<int>();
        var source = Series;
        if (source != null)
        {
            for (var s = 0; s < source.Count; s++)
            {
                if (source[s] is { } item && item.Values is { Length: >= 2 })
                {
                    list.Add(item);
                    slots.Add(s);
                }
            }
        }

        var old = _layers;

        if (list.Count == 0)
        {
            StopAnimation();
            _layers = [];
            ClearHover();
            SyncChildren();
            RenderAxis();
            return;
        }

        var n = list.Min(s => s.Values.Length);
        if (Live)
        {
            n = Math.Min(n, MaxPoints + HiddenPoints);
        }

        var m = list.Count;

        var v = list.Select(s => s.Values.Skip(s.Values.Length - n)
                                         .Select(x => double.IsFinite(x) ? Math.Max(0, x) : 0).ToArray()).ToArray();

        int[] order;
        if (Live && _orderRefs.Length == m && _orderMode == LayerOrder && list.SequenceEqual(_orderRefs))
        {
            order = _orderCache;
        }
        else
        {
            order = GetOrder(v);
            _orderCache = order;
            _orderRefs = [.. list];
            _orderMode = LayerOrder;
        }

        var g = ComputeBaseline(v, order, n);

        var lo = new double[m][];
        var hi = new double[m][];
        var run = (double[])g.Clone();
        for (var k = 0; k < m; k++)
        {
            var i = order[k];
            lo[k] = (double[])run.Clone();
            for (var t = 0; t < n; t++)
            {
                run[t] += v[i][t];
            }

            hi[k] = (double[])run.Clone();
        }

        var matched = new Layer?[m];
        var pool = new List<Layer>(old);
        for (var k = 0; k < m; k++)
        {
            var j = pool.FindIndex(o => ReferenceEquals(o.Series, list[order[k]]));
            if (j >= 0)
            {
                matched[k] = pool[j];
                pool.RemoveAt(j);
            }
        }

        for (var k = 0; k < m; k++)
        {
            if (matched[k] != null || string.IsNullOrEmpty(list[order[k]].Name))
            {
                continue;
            }

            var name = list[order[k]].Name;
            var j = pool.FindIndex(o => o.Series.Name == name);
            if (j >= 0)
            {
                matched[k] = pool[j];
                pool.RemoveAt(j);
            }
        }

        for (var k = 0; k < m && pool.Count > 0; k++)
        {
            if (matched[k] != null)
            {
                continue;
            }

            matched[k] = pool[0];
            pool.RemoveAt(0);
        }

        var animateNow = animate
            && IsLoaded
            && (old.Count > 0 || (AnimateIntro && !_introPlayed))
            && AnimationDuration > TimeSpan.Zero;

        var next = new List<Layer>(m);

        for (var k = 0; k < m; k++)
        {
            var i = order[k];
            var layer = matched[k] ?? NewLayer();
            var sameShape = layer.Lo.Length == n;

            layer.Series = list[i];
            layer.Source = list[i].Fill ?? FillFor(slots[i]);
            layer.Values = v[i];
            layer.TgtLo = lo[k];
            layer.TgtHi = hi[k];

            if (!animateNow)
            {
                layer.Lo = (double[])lo[k].Clone();
                layer.Hi = (double[])hi[k].Clone();
            }
            else if (!sameShape)
            {
                CollapseToCentre(layer);
            }

            layer.FromLo = (double[])layer.Lo.Clone();
            layer.FromHi = (double[])layer.Hi.Clone();
            next.Add(layer);
        }

        _layers = next;
        if (_hover != null && !next.Contains(_hover))
        {
            ClearHover();
        }

        if (!Live)
        {
            _phase = 0;
        }
        else if (liveSnap && AnimationDuration > TimeSpan.Zero)
        {
            _phase = Math.Min(_phase + _pendingAdvance, 2.5);
        }
        else if (liveSnap)
        {
            _phase = 0;
        }

        _pendingAdvance = 0;

        if (animateNow)
        {
            StartAnimation();
        }
        else
        {
            _morphing = false;
            if (_phase > 0)
            {
                EnsureLoop();
            }
            else
            {
                StopAnimation();
            }
        }

        if (IsLoaded)
        {
            _introPlayed = true;
        }

        SyncChildren();
        ApplyStyle();
        RenderAxis();
        Render();
        RefreshHover();
    }

    private static Layer NewLayer()
    {
        var upper = new PolyBezierSegment();
        var join = new LineSegment();
        var lower = new PolyBezierSegment();

        var figure = new PathFigure { IsClosed = true, IsFilled = true };
        figure.Segments.Add(upper);
        figure.Segments.Add(join);
        figure.Segments.Add(lower);

        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);

        return new Layer
        {
            Figure = figure,
            Upper = upper,
            Join = join,
            Lower = lower,
            Path = new Path { Data = geometry, StrokeLineJoin = PenLineJoin.Round, IsHitTestVisible = false },
            Label = new TextBlock
            {
                IsHitTestVisible = false,
                FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                Visibility = Visibility.Collapsed,
                TextWrapping = TextWrapping.NoWrap,
            }
        };
    }

    private void SyncChildren()
    {
        var want = new List<UIElement>(_layers.Count * 2);
        foreach (var layer in _layers)
        {
            want.Add(layer.Path);
        }

        foreach (var layer in _layers)
        {
            want.Add(layer.Label);
        }

        var children = _layerCanvas.Children;
        var same = children.Count == want.Count;
        for (var i = 0; same && i < want.Count; i++)
        {
            same = ReferenceEquals(children[i], want[i]);
        }

        if (same)
        {
            return;
        }

        children.Clear();
        foreach (var element in want)
        {
            children.Add(element);
        }
    }

    private int[] GetOrder(double[][] v)
    {
        var m = v.Length;
        var index = Enumerable.Range(0, m).ToArray();

        switch (LayerOrder)
        {
            case StreamGraphOrder.Descending:
                return [.. index.OrderByDescending(i => v[i].Sum())];

            case StreamGraphOrder.InsideOut:
                var byPeak = index.OrderBy(i => Array.IndexOf(v[i], v[i].Max())).ToArray();
                var tops = new List<int>();
                var bottoms = new List<int>();
                double sumTop = 0;
                double sumBottom = 0;
                foreach (var i in byPeak)
                {
                    var sum = v[i].Sum();
                    if (sumTop < sumBottom)
                    {
                        sumTop += sum;
                        tops.Add(i);
                    }
                    else
                    {
                        sumBottom += sum;
                        bottoms.Add(i);
                    }
                }

                bottoms.Reverse();
                return [.. bottoms.Concat(tops)];

            default:
                return index;
        }
    }

    private double[] ComputeBaseline(double[][] v, int[] order, int n)
    {
        var g = new double[n];

        switch (Baseline)
        {
            case StreamGraphBaseline.Silhouette:
                for (var t = 0; t < n; t++)
                {
                    g[t] = -order.Sum(i => v[i][t]) / 2.0;
                }

                break;

            case StreamGraphBaseline.Wiggle:
                for (var t = 1; t < n; t++)
                {
                    double s1 = 0;
                    double s2 = 0;
                    double cumulative = 0;
                    foreach (var i in order)
                    {
                        var f = v[i][t];
                        var d = f - v[i][t - 1];
                        s2 += (cumulative + d / 2.0) * f;
                        s1 += f;
                        cumulative += d;
                    }

                    g[t] = g[t - 1] - (s1 > 0 ? s2 / s1 : 0);
                }

                break;
        }

        return g;
    }

    private void StartAnimation()
    {
        _animDuration = AnimationDuration;
        _clock.Restart();
        _morphing = true;
        EnsureLoop();
    }

    private void EnsureLoop()
    {
        if (_animating)
        {
            return;
        }

        _animating = true;
        _frameWatch.Restart();
        _lastFrame = 0;
        CompositionTarget.Rendering += OnFrame;
    }

    private void OnFrame(object? sender, object e)
    {
        var now = _frameWatch.Elapsed.TotalSeconds;
        var dt = Math.Min(0.1, now - _lastFrame);
        _lastFrame = now;
        var busy = false;

        if (_morphing)
        {
            var p = Math.Min(1.0, _clock.Elapsed.TotalMilliseconds / Math.Max(1, _animDuration.TotalMilliseconds));
            var k = 1 - Math.Pow(1 - p, 3);

            foreach (var layer in _layers)
            {
                for (var t = 0; t < layer.Lo.Length && t < layer.FromLo.Length; t++)
                {
                    layer.Lo[t] = layer.FromLo[t] + (layer.TgtLo[t] - layer.FromLo[t]) * k;
                    layer.Hi[t] = layer.FromHi[t] + (layer.TgtHi[t] - layer.FromHi[t]) * k;
                }
            }

            if (p >= 1.0)
            {
                _morphing = false;
            }
            else
            {
                busy = true;
            }
        }

        var scrolled = false;
        if (_phase > 0)
        {
            _phase = Math.Max(0, _phase - dt / _interval);
            scrolled = true;
            if (_phase > 0)
            {
                busy = true;
            }
        }

        Render();
        if (_labelsSettling)
        {
            busy = true;
        }

        if (scrolled && AxisMode == StreamGraphAxisMode.Scrolling)
        {
            RenderAxis();
        }

        RefreshHover();
        if (!busy)
        {
            StopAnimation();
        }
    }

    private void StopAnimation()
    {
        _morphing = false;
        if (!_animating)
        {
            return;
        }

        _animating = false;
        CompositionTarget.Rendering -= OnFrame;
    }

    private void RefreshHover()
    {
        if (_ptr is not Point point)
        {
            return;
        }

        var layer = HitTest(point, out var index);
        SetHover(layer);
        UpdateOverlay(layer, index, point);
    }

    private void ApplyStyle()
    {
        foreach (var layer in _layers)
        {
            if (!FillIsCurrent(layer))
            {
                layer.Path.Fill = MakeFill(layer.Source);
                layer.FillSource = layer.Source;
                layer.FillHighlight = GradientHighlight;
                layer.FillShade = GradientShade;
                layer.FillGradient = GradientFill;
                layer.FillHighlightAmount = GradientHighlightAmount;
                layer.FillShadeAmount = GradientShadeAmount;
                layer.FillBottomOpacity = GradientBottomOpacity;
                layer.IsLight = layer.Source is SolidColorBrush solid && Luminance(solid.Color) > 0.62;
            }

            Assign(layer.Path, Shape.StrokeProperty, LayerStroke);
            Assign(layer.Label, TextBlock.ForegroundProperty, layer.IsLight ? LabelDarkForeground : LabelLightForeground);
        }

        ApplyEmphasis();
    }

    private bool FillIsCurrent(Layer layer)
    {
        return ReferenceEquals(layer.FillSource, layer.Source)
            && ReferenceEquals(layer.FillHighlight, GradientHighlight)
            && ReferenceEquals(layer.FillShade, GradientShade)
            && layer.FillGradient == GradientFill
            && layer.FillHighlightAmount == GradientHighlightAmount
            && layer.FillShadeAmount == GradientShadeAmount
            && layer.FillBottomOpacity == GradientBottomOpacity;
    }

    private Brush MakeFill(Brush source)
    {
        if (!GradientFill
            || source is not SolidColorBrush solid
            || GradientHighlight is not SolidColorBrush highlight
            || GradientShade is not SolidColorBrush shade)
        {
            return source;
        }

        var color = solid.Color;
        var top = Mix(color, highlight.Color, Math.Clamp(GradientHighlightAmount, 0, 1));
        var bottom = Mix(color, shade.Color, Math.Clamp(GradientShadeAmount, 0, 1));
        bottom.A = (byte)Math.Round(bottom.A * Math.Clamp(GradientBottomOpacity, 0, 1));

        return new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(0, 1),
            GradientStops =
            {
                new GradientStop { Color = top, Offset = 0 },
                new GradientStop { Color = bottom, Offset = 1 },
            }
        };
    }

    private static double Luminance(Windows.UI.Color color)
    {
        return (0.299 * color.R + 0.587 * color.G + 0.114 * color.B) / 255.0;
    }

    private static Windows.UI.Color Mix(Windows.UI.Color a, Windows.UI.Color b, double t)
    {
        return Windows.UI.Color.FromArgb(
            a.A,
            (byte)Math.Round(a.R + (b.R - a.R) * t),
            (byte)Math.Round(a.G + (b.G - a.G) * t),
            (byte)Math.Round(a.B + (b.B - a.B) * t));
    }

    private void ApplyEmphasis()
    {
        var selected = SelectedSeries;
        var hasSelected = selected != null && _layers.Any(l => ReferenceEquals(l.Series, selected));
        var focus = _hover != null || hasSelected;

        foreach (var layer in _layers)
        {
            var isSelected = hasSelected && ReferenceEquals(layer.Series, selected);
            var full = !focus || isSelected || ReferenceEquals(layer, _hover);
            var opacity = full ? 1.0 : HoverDimOpacity;

            layer.Path.Opacity = opacity;
            layer.Emphasis = opacity;
            layer.Label.Opacity = opacity * layer.LabelAlpha;
            layer.Path.StrokeThickness = LayerStrokeThickness * (isSelected ? 2.5 : 1);
        }
    }
}
