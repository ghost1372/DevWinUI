using System.Collections.Specialized;
using System.Diagnostics;

namespace DevWinUI;

[TemplatePart(Name = PartCanvas, Type = typeof(Canvas))]
public sealed partial class NetworkGraphForce : Control
{
    private const string PartCanvas = "PART_Canvas";
    private const double AlphaMin = 0.01;
    private const double AlphaDecay = 0.98;
    private const double MaxSpringStrength = 0.5;
    private const double MaxDamping = 0.95;
    private const double MaxSpeed = 50;
    private const double StepSeconds = 1.0 / 60;
    private const double DragThreshold = 3;
    private const double DoubleClickMilliseconds = 400;
    private const double MinZoom = 0.1;
    private const double MaxZoom = 8;
    private const double FitPadding = 24;
    private const double LabelHeight = 16;
    private const int BarnesHutThreshold = 150;
    private const double BarnesHutTheta = 0.9;
    private const int MaxTreeDepth = 32;

    private sealed partial class Link
    {
        public NetworkGraphNode A = null!;
        public NetworkGraphNode B = null!;
        public double Weight;
    }

    private sealed partial class QuadNode
    {
        public readonly QuadNode?[] Children = new QuadNode?[4];
        public double X0;
        public double Y0;
        public double Size;
        public double SumX;
        public double SumY;
        public int Count;
        public bool HasChildren;
        public NetworkGraphNode? Body;

        public void Reset()
        {
            SumX = 0;
            SumY = 0;
            Count = 0;
            HasChildren = false;
            Body = null;
            Array.Clear(Children);
        }
    }

    private readonly List<NetworkGraphNode> _nodes = [];
    private readonly List<Link> _links = [];
    private readonly List<NetworkGraphEdgeItem> _edgeItems = [];
    private readonly Dictionary<NetworkGraphNode, NetworkGraphNodeItem> _nodeItems = [];
    private readonly List<QuadNode> _quadPool = [];
    private readonly Stopwatch _clock = new();

    private Canvas? _canvas;
    private Canvas? _world;
    private CompositeTransform? _transform;
    private int _quadUsed;
    private double _alpha;
    private double _accumulator;
    private bool _running;
    private bool _rebuildQueued;
    private bool _viewTouched;
    private bool _wasUnloaded;
    private bool _panning;
    private bool _panMoved;
    private NetworkGraphNode? _hoveredNode;
    private NetworkGraphNode? _pointerNode;
    private Point _panStart;
    private double _panOriginX;
    private double _panOriginY;
    private NetworkGraphNode? _dragNode;
    private NetworkGraphNode? _lastClickNode;
    private long _lastClickTicks;
    private bool _dragMoved;
    private bool _wasPinned;
    private double _grabX;
    private double _grabY;
    private Point _pressPoint;

    public NetworkGraphForce()
    {
        DefaultStyleKey = typeof(NetworkGraphForce);
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        DetachCanvas();

        _canvas = GetTemplateChild(PartCanvas) as Canvas;

        if (_canvas != null)
        {
            _transform = new CompositeTransform();
            _world = new Canvas { RenderTransform = _transform };
            _canvas.Children.Clear();
            _canvas.Children.Add(_world);
            _canvas.SizeChanged += OnCanvasSizeChanged;
            _canvas.PointerPressed += OnCanvasPointerPressed;
            _canvas.PointerMoved += OnCanvasPointerMoved;
            _canvas.PointerReleased += OnCanvasPointerReleased;
            _canvas.PointerCaptureLost += OnCanvasPointerCaptureLost;
            _canvas.PointerWheelChanged += OnCanvasPointerWheelChanged;
            _canvas.DoubleTapped += OnCanvasDoubleTapped;
        }

        BuildVisuals();
    }

    private void DetachCanvas()
    {
        if (_canvas == null)
        {
            return;
        }

        _canvas.SizeChanged -= OnCanvasSizeChanged;
        _canvas.PointerPressed -= OnCanvasPointerPressed;
        _canvas.PointerMoved -= OnCanvasPointerMoved;
        _canvas.PointerReleased -= OnCanvasPointerReleased;
        _canvas.PointerCaptureLost -= OnCanvasPointerCaptureLost;
        _canvas.PointerWheelChanged -= OnCanvasPointerWheelChanged;
        _canvas.DoubleTapped -= OnCanvasDoubleTapped;
        _canvas = null;
        _world = null;
        _transform = null;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        AttachSources();

        if (_wasUnloaded)
        {
            _wasUnloaded = false;
            QueueRebuild();
        }

        if (_alpha > AlphaMin)
        {
            Start();
        }
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _wasUnloaded = true;
        DetachSources();
        Stop();
        _pointerNode = null;
        SetHovered(null);
    }

    private void AttachSources()
    {
        DetachSources();

        if (Nodes is INotifyCollectionChanged nodes)
        {
            nodes.CollectionChanged += OnSourceCollectionChanged;
        }

        if (Edges is INotifyCollectionChanged edges)
        {
            edges.CollectionChanged += OnSourceCollectionChanged;
        }
    }

    private void DetachSources()
    {
        if (Nodes is INotifyCollectionChanged nodes)
        {
            nodes.CollectionChanged -= OnSourceCollectionChanged;
        }

        if (Edges is INotifyCollectionChanged edges)
        {
            edges.CollectionChanged -= OnSourceCollectionChanged;
        }
    }

    private void OnSourceCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        QueueRebuild();
    }

    private void OnCanvasSizeChanged(object sender, SizeChangedEventArgs e)
    {
        _canvas?.Clip = new RectangleGeometry
        {
            Rect = new Rect(0, 0, e.NewSize.Width, e.NewSize.Height)
        };

        UpdatePositions();

        if (!_viewTouched)
        {
            ZoomToFit();
        }

        Reheat(0.3);
    }

    public void Reheat(double alpha = 1)
    {
        _alpha = Math.Max(_alpha, alpha);
        Start();
    }

    public void ResetLayout()
    {
        if (Nodes != null)
        {
            foreach (var node in Nodes.Where(n => n != null))
            {
                node.X = 0;
                node.Y = 0;
                node.IsPinned = false;
            }
        }

        Rebuild();
    }

    public void SetPinned(NetworkGraphNode node, bool pinned)
    {
        node.IsPinned = pinned;
        RefreshNode(node);
        Reheat(0.3);
    }

    public void UnpinAll()
    {
        foreach (var node in _nodes)
        {
            node.IsPinned = false;
            RefreshNode(node);
        }

        Reheat(0.3);
    }

    public void ZoomToFit()
    {
        _viewTouched = false;

        if (_canvas == null || _transform == null || _nodes.Count == 0)
        {
            return;
        }

        var w = _canvas.ActualWidth;
        var h = _canvas.ActualHeight;
        if (w <= 0 || h <= 0)
        {
            return;
        }

        var minX = double.MaxValue;
        var minY = double.MaxValue;
        var maxX = double.MinValue;
        var maxY = double.MinValue;

        foreach (var node in _nodes)
        {
            minX = Math.Min(minX, node.X - node.Radius);
            maxX = Math.Max(maxX, node.X + node.Radius);
            minY = Math.Min(minY, node.Y - node.Radius);
            maxY = Math.Max(maxY, node.Y + node.Radius + (ShowLabels ? LabelHeight : 0));
        }

        var bw = Math.Max(maxX - minX, 1);
        var bh = Math.Max(maxY - minY, 1);
        var scale = Math.Clamp(Math.Min((w - 2 * FitPadding) / bw, (h - 2 * FitPadding) / bh), MinZoom, 1);
        var centerX = w / 2 + (minX + maxX) / 2;
        var centerY = h / 2 + (minY + maxY) / 2;

        _transform.ScaleX = scale;
        _transform.ScaleY = scale;
        _transform.TranslateX = w / 2 - centerX * scale;
        _transform.TranslateY = h / 2 - centerY * scale;
    }

    private void QueueRebuild()
    {
        if (_rebuildQueued)
        {
            return;
        }

        _rebuildQueued = true;
        DispatcherQueue.TryEnqueue(() =>
        {
            _rebuildQueued = false;
            Rebuild();
        });
    }

    private void Rebuild()
    {
        _nodes.Clear();
        _links.Clear();

        if (Nodes != null)
        {
            _nodes.AddRange(Nodes.Where(n => n != null));
        }

        var index = new Dictionary<string, NetworkGraphNode>();
        foreach (var node in _nodes)
        {
            index[node.Id] = node;
            node.Degree = 0;
            node.VX = 0;
            node.VY = 0;
        }

        var linkIndex = new Dictionary<(string, string), Link>();
        if (Edges != null)
        {
            foreach (var edge in Edges)
            {
                if (edge == null || !index.TryGetValue(edge.Source, out var a) || !index.TryGetValue(edge.Target, out var b) || a == b)
                {
                    continue;
                }

                var key = string.CompareOrdinal(a.Id, b.Id) <= 0 ? (a.Id, b.Id) : (b.Id, a.Id);
                if (linkIndex.TryGetValue(key, out var existing))
                {
                    existing.Weight = Math.Max(existing.Weight, edge.Weight);
                    continue;
                }

                var link = new Link { A = a, B = b, Weight = edge.Weight };
                linkIndex[key] = link;
                _links.Add(link);
                a.Degree++;
                b.Degree++;
            }
        }

        var seeded = SeedPositions();

        if (seeded == _nodes.Count)
        {
            _viewTouched = false;
        }

        AssignRadii();
        BuildVisuals();
        ReconcileSelection();
        _alpha = 0;
        Reheat(seeded == _nodes.Count ? 1 : 0.5);
    }

    private int SeedPositions()
    {
        var placed = new HashSet<NetworkGraphNode>(_nodes.Where(n => n.X != 0 || n.Y != 0));
        var anchors = new Dictionary<NetworkGraphNode, NetworkGraphNode>();

        foreach (var link in _links)
        {
            if (placed.Contains(link.A) && !placed.Contains(link.B))
            {
                anchors.TryAdd(link.B, link.A);
            }
            else if (placed.Contains(link.B) && !placed.Contains(link.A))
            {
                anchors.TryAdd(link.A, link.B);
            }
        }

        var random = new Random(7);
        var seeded = 0;

        for (var i = 0; i < _nodes.Count; i++)
        {
            var node = _nodes[i];
            if (placed.Contains(node))
            {
                continue;
            }

            if (anchors.TryGetValue(node, out var anchor))
            {
                var angle = random.NextDouble() * 2 * Math.PI;
                node.X = anchor.X + Math.Cos(angle) * LinkDistance;
                node.Y = anchor.Y + Math.Sin(angle) * LinkDistance;
            }
            else
            {
                var angle = 2 * Math.PI * i / _nodes.Count;
                var r = 60 + random.NextDouble() * 60;
                node.X = Math.Cos(angle) * r;
                node.Y = Math.Sin(angle) * r;
            }

            seeded++;
        }

        return seeded;
    }

    private void AssignRadii()
    {
        foreach (var node in _nodes)
        {
            node.Radius = NodeRadius + Math.Min(node.Degree, 8) * 1.5;
        }
    }

    private void RefreshNode(NetworkGraphNode? node)
    {
        if (node != null && _nodeItems.TryGetValue(node, out var item))
        {
            item.SetMarkers(_selectedSet.Contains(node), node.IsPinned);
        }
    }

    private void BindToSelf(FrameworkElement target, DependencyProperty targetProperty, string sourceProperty)
    {
        target.SetBinding(targetProperty, new Binding
        {
            Source = this,
            Path = new PropertyPath(sourceProperty)
        });
    }

    private void BuildVisuals()
    {
        if (_world == null)
        {
            return;
        }

        EndDrag();
        _pointerNode = null;
        SetHovered(null);

        _world.Children.Clear();
        _edgeItems.Clear();
        _nodeItems.Clear();

        foreach (var link in _links)
        {
            var edge = new NetworkGraphEdgeItem { StrokeThickness = EdgeThickness(link) };
            BindToSelf(edge, ForegroundProperty, nameof(Foreground));
            _edgeItems.Add(edge);
            _world.Children.Add(edge);
        }

        var measure = new Size(double.PositiveInfinity, double.PositiveInfinity);

        foreach (var node in _nodes)
        {
            var item = new NetworkGraphNodeItem
            {
                Node = node,
                Diameter = node.Radius * 2,
                Label = node.Label
            };

            if (node.Fill != null)
            {
                item.Background = node.Fill;
            }

            BindToSelf(item, ForegroundProperty, nameof(Foreground));
            BindToSelf(item, BorderBrushProperty, nameof(SelectionBrush));

            var name = string.IsNullOrEmpty(node.Label) ? node.Id : node.Label;
            ToolTipService.SetToolTip(item, name);
            Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(item, name);

            item.Configure(node.Group, node.Fill != null, ShowLabels);
            item.SetMarkers(_selectedSet.Contains(node), node.IsPinned);
            item.PointerEntered += OnNodePointerEntered;
            item.PointerExited += OnNodePointerExited;
            item.PointerPressed += OnNodePointerPressed;
            item.PointerMoved += OnNodePointerMoved;
            item.PointerReleased += OnNodePointerReleased;
            item.PointerCaptureLost += OnNodePointerCaptureLost;
            item.DoubleTapped += OnNodeDoubleTapped;

            _nodeItems[node] = item;
            _world.Children.Add(item);
            item.Measure(measure);
        }

        UpdateHighlight();
        UpdatePositions();
    }

    private static double EdgeThickness(Link link)
    {
        return Math.Clamp(link.Weight, 1, 4);
    }
}
