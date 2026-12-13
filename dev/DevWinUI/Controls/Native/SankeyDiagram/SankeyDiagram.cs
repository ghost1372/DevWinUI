using System.Collections.Specialized;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Shapes;
using Path = Microsoft.UI.Xaml.Shapes.Path;
using VirtualKey = Windows.System.VirtualKey;

namespace DevWinUI;

[TemplatePart(Name = RootPartName, Type = typeof(Grid))]
[TemplatePart(Name = CanvasPartName, Type = typeof(Canvas))]
[TemplatePart(Name = FocusRingPartName, Type = typeof(Rectangle))]
[TemplatePart(Name = LegendPanelPartName, Type = typeof(VariableSizedWrapGrid))]
public partial class SankeyDiagram : Control
{
    private const string RootPartName = "PART_Root";
    private const string CanvasPartName = "PART_Canvas";
    private const string FocusRingPartName = "PART_FocusRing";
    private const string LegendPanelPartName = "PART_LegendPanel";

    private const double PlotMargin = 8;
    private const double LabelGap = 6;
    private const double MinLabelWidth = 24;
    private const double LoopRadius = 8;
    private const double LoopGap = 4;
    private const double DimmedFactor = 0.25;
    private const double DimmedNodeOpacity = 0.35;
    private const int OrderingSweeps = 6;
    private const int RelaxationPasses = 24;
    private const int MaxColumn = 100;
    private const double EmptyNodeHeight = 2;
    private const double WideNodeWidth = 40;
    private const double LegendItemWidth = 140;
    private const string DefaultValueFormat = "0.##";
    private const double RevealSoftness = 48;
    private const double ShimmerPeriod = 1.8;
    private const double DragThreshold = 4;

    private List<LayoutNode> _layoutNodes = [];
    private List<LayoutLink> _layoutLinks = [];
    private LayoutNode? _hoveredNode;
    private LayoutLink? _hoveredLink;
    private string? _hoveredLegendKey;
    private readonly ObservableCollection<SankeyNode> _selectedNodes = [];
    private readonly ObservableCollection<SankeyLink> _selectedLinks = [];
    private readonly ObservableCollection<string> _selectedLegendEntries = [];
    private bool _syncingSelection;

    private readonly System.Diagnostics.Stopwatch _clock = System.Diagnostics.Stopwatch.StartNew();
    private readonly Dictionary<string, double> _dragOffsets = [];
    private double _lastTick;
    private double _entranceStart = -1;
    private double _transitionStart = -1;
    private double _transitionEase = 1;
    private double _reveal = double.PositiveInfinity;
    private double _nodeWidth;
    private double _plotBottom;
    private bool _ticking;
    private bool _animateNext;
    private bool _entranceRequested;
    private bool _suppressTap;
    private DragState? _drag;
    private string? _focusedId;
    private Rectangle? _focusRing;
    private Grid? _root;
    private Canvas? _rootCanvas;
    private VariableSizedWrapGrid? _legendPanel;
    private bool _renderQueued;

    private INotifyCollectionChanged? _observedNodes;
    private INotifyCollectionChanged? _observedLinks;

    private Canvas RootCanvas => _rootCanvas!;

    private VariableSizedWrapGrid LegendPanel => _legendPanel!;

    public SankeyDiagram()
    {
        DefaultStyleKey = typeof(SankeyDiagram);
        SelectedNodes = new ReadOnlyObservableCollection<SankeyNode>(_selectedNodes);
        SelectedLinks = new ReadOnlyObservableCollection<SankeyLink>(_selectedLinks);
        SelectedLegendEntries = new ReadOnlyObservableCollection<string>(_selectedLegendEntries);
        Nodes.CollectionChanged += OnCollectionChanged;
        Links.CollectionChanged += OnCollectionChanged;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        ActualThemeChanged += OnActualThemeChanged;
        IsEnabledChanged += OnIsEnabledChanged;
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        if (_rootCanvas is not null)
        {
            _rootCanvas.SizeChanged -= OnCanvasSizeChanged;
            _rootCanvas.Tapped -= OnCanvasTapped;
        }

        StopTicking();
        _layoutNodes = [];
        _layoutLinks = [];

        _root = GetTemplateChild(RootPartName) as Grid;
        _rootCanvas = GetTemplateChild(CanvasPartName) as Canvas;
        _focusRing = GetTemplateChild(FocusRingPartName) as Rectangle;
        _legendPanel = GetTemplateChild(LegendPanelPartName) as VariableSizedWrapGrid;

        if (_rootCanvas is not null)
        {
            _rootCanvas.SizeChanged += OnCanvasSizeChanged;
            _rootCanvas.Tapped += OnCanvasTapped;
        }

        UpdateEnabledVisualState(false);
        UpdateFocusVisualState(false);
        QueueRender(false);
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new SankeyDiagramAutomationPeer(this);
    }

    public event EventHandler<SankeyNode>? NodeInvoked;

    public event EventHandler<SankeyLink>? LinkInvoked;

    public event EventHandler<SankeyNode?>? SelectedNodeChanged;

    public event EventHandler<SankeyLink?>? SelectedLinkChanged;

    public event EventHandler<SankeySelectionChangedEventArgs>? SelectionChanged;

    public event EventHandler<SankeyNode?>? NodeHovered;

    public event EventHandler<SankeyLink?>? LinkHovered;

    public event EventHandler<SankeyNodeRightTappedEventArgs>? NodeRightTapped;

    public event EventHandler<SankeyLinkRightTappedEventArgs>? LinkRightTapped;

    public ObservableCollection<SankeyNode> Nodes { get; } = [];

    public ObservableCollection<SankeyLink> Links { get; } = [];

    public ReadOnlyObservableCollection<SankeyNode> SelectedNodes { get; }

    public ReadOnlyObservableCollection<SankeyLink> SelectedLinks { get; }

    public ReadOnlyObservableCollection<string> SelectedLegendEntries { get; }

    /// <summary>Selects a node. In Single mode it replaces the selection, otherwise it is added.</summary>
    public void Select(SankeyNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        SelectItem(node);
    }

    /// <summary>Selects a flow. In Single mode it replaces the selection, otherwise it is added.</summary>
    public void Select(SankeyLink link)
    {
        ArgumentNullException.ThrowIfNull(link);
        SelectItem(link);
    }

    /// <summary>Selects a legend entry. In Single mode it replaces the selection, otherwise it is added.</summary>
    public void SelectLegendEntry(string entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        SelectItem(entry);
    }

    public void Deselect(SankeyNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        DeselectItem(node);
    }

    public void Deselect(SankeyLink link)
    {
        ArgumentNullException.ThrowIfNull(link);
        DeselectItem(link);
    }

    public void DeselectLegendEntry(string entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        DeselectItem(entry);
    }

    /// <summary>Selects every node that is drawn. Does nothing in Single mode.</summary>
    public void SelectAll()
    {
        if (SelectionMode == SankeySelectionMode.Single) return;

        var (nodes, totals) = ReadData();
        Commit(nodes.Values.Where(n => ShowEmptyNodes || totals[n.Id] > 0), _selectedLinks, _selectedLegendEntries);
    }

    /// <summary>Clears every selected node, flow and legend entry.</summary>
    public void ClearSelection()
    {
        Commit([], [], []);
    }

    /// <summary>The total of a node: the larger of its incoming and outgoing flow. Zero for an unknown node.</summary>
    public double GetNodeTotal(SankeyNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        return GetNodeTotal(node.Id);
    }

    public double GetNodeTotal(string id)
    {
        return string.IsNullOrEmpty(id) ? 0 : ReadData().Totals.GetValueOrDefault(id);
    }

    /// <summary>
    /// Adds up the totals of the selected nodes (including the nodes of selected legend entries, each counted once)
    /// and the values of the selected flows.
    /// </summary>
    public double GetSelectionTotal()
    {
        var (nodes, totals) = ReadData();
        var ids = new HashSet<string>();

        foreach (var node in _selectedNodes)
        {
            if (totals.ContainsKey(node.Id)) ids.Add(node.Id);
        }

        foreach (var node in nodes.Values.Where(n => _selectedLegendEntries.Contains(LegendKeyOf(n))))
        {
            ids.Add(node.Id);
        }

        var total = ids.Sum(id => totals[id]);
        return total + _selectedLinks.Where(l => double.IsFinite(l.Value) && l.Value > 0).Sum(l => l.Value);
    }

    /// <summary>Redraws the diagram immediately. Call after editing a node, link or palette in place.</summary>
    public void Refresh() => Render(true);

    private static void OnLayoutPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        => ((SankeyDiagram)d).QueueRender();

    private static void OnSelectionBrushChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        => ((SankeyDiagram)d).ApplyEmphasis();

    private static void OnSelectedNodeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var diagram = (SankeyDiagram)d;
        if (diagram._syncingSelection) return;

        if (e.NewValue is SankeyNode node)
        {
            diagram.Commit((SankeyNode[])[node], [], []);
        }
        else
        {
            diagram.Commit([], diagram._selectedLinks, diagram._selectedLegendEntries);
        }
    }

    private static void OnSelectedLinkChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var diagram = (SankeyDiagram)d;
        if (diagram._syncingSelection) return;

        if (e.NewValue is SankeyLink link)
        {
            diagram.Commit([], (SankeyLink[])[link], []);
        }
        else
        {
            diagram.Commit(diagram._selectedNodes, [], diagram._selectedLegendEntries);
        }
    }

    private static void OnSelectionModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var diagram = (SankeyDiagram)d;
        var count = diagram._selectedNodes.Count + diagram._selectedLinks.Count + diagram._selectedLegendEntries.Count;
        if (diagram.SelectionMode == SankeySelectionMode.Single && count > 1) diagram.ClearSelection();
    }

    private void Commit(IEnumerable<SankeyNode> nodes, IEnumerable<SankeyLink> links, IEnumerable<string> legend)
    {
        var newNodes = nodes.Distinct().ToList();
        var newLinks = links.Distinct().ToList();
        var newLegend = legend.Distinct().ToList();

        var addedNodes = newNodes.Except(_selectedNodes).ToList();
        var removedNodes = _selectedNodes.Except(newNodes).ToList();
        var addedLinks = newLinks.Except(_selectedLinks).ToList();
        var removedLinks = _selectedLinks.Except(newLinks).ToList();
        var addedLegend = newLegend.Except(_selectedLegendEntries).ToList();
        var removedLegend = _selectedLegendEntries.Except(newLegend).ToList();

        if (addedNodes.Count + removedNodes.Count + addedLinks.Count + removedLinks.Count
            + addedLegend.Count + removedLegend.Count == 0) return;

        var oldNode = _selectedNodes.FirstOrDefault();
        var oldLink = _selectedLinks.FirstOrDefault();

        foreach (var node in removedNodes) _selectedNodes.Remove(node);
        foreach (var node in addedNodes) _selectedNodes.Add(node);
        foreach (var link in removedLinks) _selectedLinks.Remove(link);
        foreach (var link in addedLinks) _selectedLinks.Add(link);
        foreach (var entry in removedLegend) _selectedLegendEntries.Remove(entry);
        foreach (var entry in addedLegend) _selectedLegendEntries.Add(entry);

        var primaryNode = _selectedNodes.FirstOrDefault();
        var primaryLink = _selectedLinks.FirstOrDefault();

        _syncingSelection = true;
        try
        {
            SelectedNode = primaryNode;
            SelectedLink = primaryLink;
        }
        finally
        {
            _syncingSelection = false;
        }

        ApplyEmphasis();

        if (!ReferenceEquals(oldNode, primaryNode)) SelectedNodeChanged?.Invoke(this, primaryNode);
        if (!ReferenceEquals(oldLink, primaryLink)) SelectedLinkChanged?.Invoke(this, primaryLink);

        SelectionChanged?.Invoke(this, new SankeySelectionChangedEventArgs(
            addedNodes, removedNodes, addedLinks, removedLinks, addedLegend, removedLegend));
    }

    private (List<SankeyNode> Nodes, List<SankeyLink> Links, List<string> Legend) Snapshot()
        => ([.. _selectedNodes], [.. _selectedLinks], [.. _selectedLegendEntries]);

    private static void AddItem(object item, List<SankeyNode> nodes, List<SankeyLink> links, List<string> legend)
    {
        if (item is SankeyNode node && !nodes.Contains(node)) nodes.Add(node);
        else if (item is SankeyLink link && !links.Contains(link)) links.Add(link);
        else if (item is string entry && !legend.Contains(entry)) legend.Add(entry);
    }

    private static void RemoveItem(object item, List<SankeyNode> nodes, List<SankeyLink> links, List<string> legend)
    {
        if (item is SankeyNode node) nodes.Remove(node);
        else if (item is SankeyLink link) links.Remove(link);
        else if (item is string entry) legend.Remove(entry);
    }

    private void SelectItem(object item)
    {
        var (nodes, links, legend) = Snapshot();

        if (SelectionMode == SankeySelectionMode.Single)
        {
            nodes.Clear();
            links.Clear();
            legend.Clear();
        }

        AddItem(item, nodes, links, legend);
        Commit(nodes, links, legend);
    }

    private void DeselectItem(object item)
    {
        var (nodes, links, legend) = Snapshot();
        RemoveItem(item, nodes, links, legend);
        Commit(nodes, links, legend);
    }

    private void HandleClick(object item)
    {
        var (nodes, links, legend) = Snapshot();

        var selected = item switch
        {
            SankeyNode node => nodes.Contains(node),
            SankeyLink link => links.Contains(link),
            string entry => legend.Contains(entry),
            _ => false,
        };

        var count = nodes.Count + links.Count + legend.Count;
        var additive = SelectionMode == SankeySelectionMode.Multiple
            || (SelectionMode == SankeySelectionMode.Extended && IsControlDown());

        if (additive)
        {
            if (selected) RemoveItem(item, nodes, links, legend);
            else AddItem(item, nodes, links, legend);
        }
        else
        {
            nodes.Clear();
            links.Clear();
            legend.Clear();
            if (!(selected && count == 1)) AddItem(item, nodes, links, legend);
        }

        Commit(nodes, links, legend);
    }

    private static bool IsControlDown()
    {
        return Microsoft.UI.Input.InputKeyboardSource
            .GetKeyStateForCurrentThread(Windows.System.VirtualKey.Control)
            .HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down);
    }

    private (Dictionary<string, SankeyNode> Nodes, Dictionary<string, double> Totals) ReadData()
    {
        var nodes = new Dictionary<string, SankeyNode>();
        foreach (var node in NodesSource ?? Nodes)
        {
            if (node is null || string.IsNullOrEmpty(node.Id)) continue;
            nodes.TryAdd(node.Id, node);
        }

        var incoming = nodes.Keys.ToDictionary(k => k, _ => 0.0);
        var outgoing = nodes.Keys.ToDictionary(k => k, _ => 0.0);

        foreach (var link in LinksSource ?? Links)
        {
            if (link is null || !double.IsFinite(link.Value) || link.Value <= 0) continue;
            if (string.IsNullOrEmpty(link.Source) || !outgoing.ContainsKey(link.Source)) continue;
            if (string.IsNullOrEmpty(link.Target) || !incoming.ContainsKey(link.Target)) continue;
            if (link.Source == link.Target) continue;

            outgoing[link.Source] += link.Value;
            incoming[link.Target] += link.Value;
        }

        var totals = nodes.Keys.ToDictionary(k => k, k => Math.Max(incoming[k], outgoing[k]));
        return (nodes, totals);
    }

    private static void OnSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var diagram = (SankeyDiagram)d;
        if (diagram.IsLoaded) diagram.ObserveSources();
        diagram.QueueRender();
    }

    private void ObserveSources()
    {
        StopObservingSources();

        _observedNodes = NodesSource as INotifyCollectionChanged;
        _observedLinks = LinksSource as INotifyCollectionChanged;

        _observedNodes?.CollectionChanged += OnCollectionChanged;
        _observedLinks?.CollectionChanged += OnCollectionChanged;
    }

    private void StopObservingSources()
    {
        _observedNodes?.CollectionChanged -= OnCollectionChanged;
        _observedLinks?.CollectionChanged -= OnCollectionChanged;
        _observedNodes = null;
        _observedLinks = null;
    }

    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) => QueueRender();

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        ObserveSources();
        QueueRender(false);
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (IsLoaded) return;

        StopObservingSources();
        StopTicking();
    }

    private void OnCanvasSizeChanged(object sender, SizeChangedEventArgs e) => QueueRender(false);

    private void OnCanvasTapped(object sender, TappedRoutedEventArgs e)
    {
        Focus(FocusState.Pointer);
        if (!IsControlDown()) ClearSelection();
    }

    private void QueueRender(bool animate = true)
    {
        _animateNext |= animate;
        if (_renderQueued) return;

        _renderQueued = DispatcherQueue.TryEnqueue(() =>
        {
            _renderQueued = false;
            var animated = _animateNext;
            _animateNext = false;
            Render(animated);
        });
    }

    private sealed partial class LayoutNode
    {
        public SankeyNode Source = null!;
        public int Index;
        public int Column;
        public int VisitState;
        public double In, Out, Value;
        public double X, Y, Height;
        public Color Color;
        public int? FixedColumn;
        public double Share;
        public Shape? Body;
        public FrameworkElement? Label;
        public FrameworkElement? ValueText;
        public double BaseY;
        public double StartX, StartY, StartHeight, GoalX, GoalY, GoalHeight;
        public double LabelDx, LabelDy, ValueDx, ValueDy;
        public double BodyTarget = 1, LabelTarget = 1;
        public bool IsNew;
        public readonly List<LayoutLink> OutLinks = [];
        public readonly List<LayoutLink> InLinks = [];
        public double CenterY => Y + Height / 2;
    }

    private sealed partial class LayoutLink
    {
        public SankeyLink Source = null!;
        public LayoutNode From = null!;
        public LayoutNode To = null!;
        public bool IsLoop;
        public double Width;
        public double FromY;
        public double ToY;
        public double LaneY;
        public Path? Shape;
        public FrameworkElement? Tag;
        public Path? Shimmer;
        public LinearGradientBrush? ShimmerBrush;
        public double StartFromY, StartToY, StartWidth, StartLaneY, GoalFromY, GoalToY, GoalWidth, GoalLaneY;
        public double ShapeTarget = 1, TagTarget = 1, ShimmerTarget;
        public bool IsNew;
    }

    private sealed partial class DragState(LayoutNode node, double pointerY)
    {
        public LayoutNode Node { get; } = node;
        public double StartPointerY { get; } = pointerY;
        public double StartNodeY { get; } = node.GoalY;
        public bool Moved { get; set; }
    }

    private (List<LayoutNode> Nodes, List<LayoutLink> Links, int Columns, double NodeWidth, double LeftRoom, double RightRoom) BuildLayout(double width, double height)
    {
        var empty = (new List<LayoutNode>(), new List<LayoutLink>(), 0, 0.0, 0.0, 0.0);

        var byId = new Dictionary<string, LayoutNode>();
        foreach (var node in NodesSource ?? Nodes)
        {
            if (node is null || string.IsNullOrEmpty(node.Id) || byId.ContainsKey(node.Id)) continue;
            byId[node.Id] = new LayoutNode
            {
                Source = node,
                Index = byId.Count,
                FixedColumn = node.Column is { } c ? Math.Clamp(c, 0, MaxColumn) : null,
            };
        }

        var links = new List<LayoutLink>();
        foreach (var link in LinksSource ?? Links)
        {
            if (link is null || !double.IsFinite(link.Value) || link.Value <= 0) continue;
            if (string.IsNullOrEmpty(link.Source) || !byId.TryGetValue(link.Source, out var from)) continue;
            if (string.IsNullOrEmpty(link.Target) || !byId.TryGetValue(link.Target, out var to)) continue;
            if (ReferenceEquals(from, to)) continue;

            var layoutLink = new LayoutLink { Source = link, From = from, To = to };
            links.Add(layoutLink);
            from.OutLinks.Add(layoutLink);
            to.InLinks.Add(layoutLink);
            from.Out += link.Value;
            to.In += link.Value;
        }

        var nodes = byId.Values.Where(n => ShowEmptyNodes || n.In > 0 || n.Out > 0).OrderBy(n => n.Index).ToList();
        if (nodes.Count == 0) return empty;

        foreach (var n in nodes)
        {
            n.Value = Math.Max(n.In, n.Out);
        }

        var columnCount = AssignColumns(nodes, ColumnAlignment);

        foreach (var link in links)
        {
            link.IsLoop = link.To.Column <= link.From.Column;
        }

        var columns = Enumerable.Range(0, columnCount)
            .Select(c => nodes.Where(n => n.Column == c).ToList())
            .ToList();

        var availableHeight = Math.Max(1, height - 2 * PlotMargin);
        var loops = links.Where(l => l.IsLoop).ToList();
        var loopSpacing = loops.Count > 0 ? 2 * LoopRadius + (loops.Count - 1) * LoopGap : 0;
        var loopTotal = loops.Sum(l => l.Source.Value);

        var padding = double.IsFinite(NodePadding) ? Math.Max(0, NodePadding) : 0;
        var tallest = columns.Max(c => c.Count);
        if (tallest > 1) padding = Math.Min(padding, availableHeight / 2 / (tallest - 1));

        var scale = double.MaxValue;
        foreach (var column in columns.Where(c => c.Sum(n => n.Value) > 0))
        {
            var room = availableHeight - loopSpacing - (column.Count - 1) * padding;
            var total = column.Sum(n => n.Value) + loopTotal;
            scale = Math.Min(scale, Math.Max(room, 1) / total);
        }

        if (scale == double.MaxValue) scale = 0;

        foreach (var n in nodes)
        {
            n.Height = Math.Max(n.Value > 0 ? 1 : EmptyNodeHeight, n.Value * scale);
        }

        foreach (var column in columns)
        {
            var total = column.Sum(n => n.Value);
            foreach (var n in column) n.Share = total > 0 ? n.Value / total : 0;
        }

        foreach (var link in links)
        {
            link.Width = link.Source.Value * scale;
        }

        var loopBand = loopSpacing + loops.Sum(l => Math.Max(1, l.Width));
        var plotHeight = Math.Max(1, availableHeight - loopBand);

        var nodeWidth = double.IsFinite(NodeWidth) ? Math.Max(1, NodeWidth) : 16;
        var sideRoom = loops.Count > 0 ? LoopRadius + loops.Max(l => Math.Max(1, l.Width)) : 0;
        sideRoom = Math.Min(sideRoom, width / 4);

        var leftRoom = OuterLabelRoom(columns[0], columnCount, SankeyLabelPlacement.Left, width);
        var rightRoom = OuterLabelRoom(columns[columnCount - 1], columnCount, SankeyLabelPlacement.Right, width);
        var usableWidth = Math.Max(0, width - 2 * (PlotMargin + sideRoom) - leftRoom - rightRoom - nodeWidth);

        for (var c = 0; c < columns.Count; c++)
        {
            var x = PlotMargin + sideRoom + leftRoom + (columnCount == 1 ? 0 : c * usableWidth / (columnCount - 1));
            foreach (var n in columns[c]) n.X = x;
            StackColumn(columns[c], plotHeight, padding);
        }

        if (OptimizeNodeOrder)
        {
            ReduceCrossings(columns, links, plotHeight, padding);
        }

        Arrange(columns, plotHeight, padding);

        _plotBottom = PlotMargin + plotHeight;
        foreach (var n in nodes)
        {
            n.BaseY = n.Y;
            if (_dragOffsets.TryGetValue(n.Source.Id, out var fraction))
            {
                n.Y = Math.Clamp(n.Y + fraction * plotHeight, PlotMargin, Math.Max(PlotMargin, _plotBottom - n.Height));
            }
        }

        var palette = ActivePalette();
        var groupIndex = new Dictionary<string, int>();
        foreach (var n in nodes)
        {
            var index = n.Index;
            if (!string.IsNullOrEmpty(n.Source.Group))
            {
                groupIndex.TryAdd(n.Source.Group, groupIndex.Count);
                index = groupIndex[n.Source.Group];
            }

            var color = n.Source.Color;
            n.Color = color.A == 0 ? palette[index % palette.Count] : color;
        }

        var laneY = PlotMargin + plotHeight + 2 * LoopRadius;
        foreach (var loop in loops)
        {
            loop.LaneY = laneY;
            laneY += Math.Max(1, loop.Width) + LoopGap;
        }

        AssignRibbonOffsets(nodes);

        return (nodes, links, columnCount, nodeWidth, leftRoom, rightRoom);
    }

    private static int AssignColumns(List<LayoutNode> nodes, SankeyColumnAlignment alignment)
    {
        var finished = new List<LayoutNode>(nodes.Count);
        var stack = new Stack<(LayoutNode Node, int Next)>();

        foreach (var root in nodes.OrderBy(n => n.InLinks.Count == 0 ? 0 : 1).ThenBy(n => n.Index))
        {
            if (root.VisitState != 0) continue;

            root.VisitState = 1;
            stack.Push((root, 0));

            while (stack.Count > 0)
            {
                var (node, next) = stack.Pop();
                if (next == node.OutLinks.Count)
                {
                    node.VisitState = 2;
                    finished.Add(node);
                    continue;
                }

                stack.Push((node, next + 1));

                var link = node.OutLinks[next];
                if (link.To.VisitState == 1)
                {
                    link.IsLoop = true;
                }
                else if (link.To.VisitState == 0)
                {
                    link.To.VisitState = 1;
                    stack.Push((link.To, 0));
                }
            }
        }

        foreach (var n in nodes)
        {
            n.Column = n.FixedColumn ?? 0;
        }

        for (var i = finished.Count - 1; i >= 0; i--)
        {
            foreach (var link in finished[i].OutLinks.Where(l => !l.IsLoop && l.To.FixedColumn is null))
            {
                link.To.Column = Math.Max(link.To.Column, link.From.Column + 1);
            }
        }

        var maxColumn = nodes.Max(n => n.Column);

        if (alignment == SankeyColumnAlignment.Justify)
        {
            foreach (var n in nodes.Where(n => n.FixedColumn is null && n.OutLinks.Count == 0 && n.InLinks.Count > 0))
            {
                n.Column = maxColumn;
            }
        }
        else if (alignment == SankeyColumnAlignment.Right)
        {
            foreach (var n in finished.Where(n => n.FixedColumn is null))
            {
                var ahead = n.OutLinks.Where(l => !l.IsLoop).ToList();
                var wanted = ahead.Count > 0 ? ahead.Min(l => l.To.Column) - 1
                    : n.InLinks.Count > 0 ? maxColumn
                    : n.Column;
                n.Column = Math.Max(n.Column, wanted);
            }
        }

        return maxColumn + 1;
    }

    private void Arrange(List<List<LayoutNode>> columns, double plotHeight, double padding)
    {
        if (NodeArrangement == SankeyNodeArrangement.Center) return;

        foreach (var column in columns.Where(c => c.Count > 0))
        {
            var heights = column.Sum(n => n.Height);
            var stack = heights + (column.Count - 1) * padding;
            var y = PlotMargin;
            var gap = padding;

            if (NodeArrangement == SankeyNodeArrangement.Bottom) y += plotHeight - stack;
            else if (NodeArrangement == SankeyNodeArrangement.Relaxed) continue;
            else if (NodeArrangement == SankeyNodeArrangement.Justify)
            {
                if (column.Count == 1) continue;
                gap = Math.Max(0, (plotHeight - heights) / (column.Count - 1));
            }

            foreach (var n in column)
            {
                n.Y = y;
                y += n.Height + gap;
            }
        }

        if (NodeArrangement == SankeyNodeArrangement.Relaxed)
        {
            Relax(columns, plotHeight, padding);
        }
    }

    private static void Relax(List<List<LayoutNode>> columns, double plotHeight, double padding)
    {
        for (var pass = 0; pass < RelaxationPasses; pass++)
        {
            var leftToRight = pass % 2 == 0;

            for (var step = 0; step < columns.Count; step++)
            {
                var column = columns[leftToRight ? step : columns.Count - 1 - step];

                foreach (var n in column)
                {
                    n.Y = NeighbourCenter(n, leftToRight) - n.Height / 2;
                }

                var top = PlotMargin;
                foreach (var n in column)
                {
                    n.Y = Math.Max(n.Y, top);
                    top = n.Y + n.Height + padding;
                }

                var bottom = PlotMargin + plotHeight;
                for (var i = column.Count - 1; i >= 0; i--)
                {
                    var n = column[i];
                    n.Y = Math.Min(n.Y, bottom - n.Height);
                    bottom = n.Y - padding;
                }
            }
        }
    }

    private static void StackColumn(List<LayoutNode> column, double plotHeight, double padding)
    {
        var stackHeight = column.Sum(n => n.Height) + (column.Count - 1) * padding;
        var y = PlotMargin + (plotHeight - stackHeight) / 2;

        foreach (var n in column)
        {
            n.Y = y;
            y += n.Height + padding;
        }
    }

    private static void ReduceCrossings(List<List<LayoutNode>> columns, List<LayoutLink> links,
        double plotHeight, double padding)
    {
        var forward = links.Where(l => !l.IsLoop).ToList();
        var best = columns.Select(c => c.ToList()).ToList();
        var bestScore = CrossingScore(forward);

        for (var sweep = 0; sweep < OrderingSweeps && bestScore > 0; sweep++)
        {
            var leftToRight = sweep % 2 == 0;

            for (var step = 0; step < columns.Count; step++)
            {
                var column = columns[leftToRight ? step : columns.Count - 1 - step];
                var sorted = column.OrderBy(n => NeighbourCenter(n, leftToRight)).ToList();
                column.Clear();
                column.AddRange(sorted);
                StackColumn(column, plotHeight, padding);
            }

            var score = CrossingScore(forward);
            if (score < bestScore)
            {
                bestScore = score;
                best = [.. columns.Select(c => c.ToList())];
            }
        }

        for (var c = 0; c < columns.Count; c++)
        {
            columns[c].Clear();
            columns[c].AddRange(best[c]);
            StackColumn(columns[c], plotHeight, padding);
        }
    }

    private static double NeighbourCenter(LayoutNode node, bool useSources)
    {
        double sum = 0, weight = 0;
        foreach (var link in (useSources ? node.InLinks : node.OutLinks).Where(l => !l.IsLoop))
        {
            var other = useSources ? link.From : link.To;
            sum += other.CenterY * link.Source.Value;
            weight += link.Source.Value;
        }

        return weight > 0 ? sum / weight : node.CenterY;
    }

    private static double CrossingScore(List<LayoutLink> links)
    {
        static double YAt(LayoutLink l, int column)
        {
            var t = (double)(column - l.From.Column) / (l.To.Column - l.From.Column);
            return l.From.CenterY + t * (l.To.CenterY - l.From.CenterY);
        }

        double score = 0;
        for (var i = 0; i < links.Count; i++)
        {
            for (var j = i + 1; j < links.Count; j++)
            {
                var a = links[i];
                var b = links[j];
                var left = Math.Max(a.From.Column, b.From.Column);
                var right = Math.Min(a.To.Column, b.To.Column);
                if (left >= right) continue;

                if ((YAt(a, left) - YAt(b, left)) * (YAt(a, right) - YAt(b, right)) < 0)
                {
                    score += a.Source.Value * b.Source.Value;
                }
            }
        }

        return score;
    }

    private void Render(bool animate = false)
    {
        if (_rootCanvas is null || _legendPanel is null) return;

        ReconcileSelection();

        var previousCount = _layoutNodes.Count;
        Dictionary<string, (double X, double Y, double Height)>? previousNodes = null;
        Dictionary<string, (double FromY, double ToY, double Width, double LaneY)>? previousLinks = null;

        if (animate && AnimationsEnabled && previousCount > 0)
        {
            previousNodes = [];
            foreach (var n in _layoutNodes) previousNodes.TryAdd(n.Source.Id, (n.X, n.Y, n.Height));
            previousLinks = [];
            foreach (var l in _layoutLinks) previousLinks.TryAdd(LinkKey(l.Source), (l.FromY, l.ToY, l.Width, l.LaneY));
        }

        _drag = null;
        _entranceStart = -1;
        _transitionStart = -1;
        _transitionEase = 1;
        _reveal = double.PositiveInfinity;

        _hoveredLegendKey = null;
        SetHoveredNode(null);
        SetHoveredLink(null);
        _layoutNodes = [];
        _layoutLinks = [];
        RootCanvas.Children.Clear();
        UpdateFocusRing();

        VisualStateManager.GoToState(this, string.IsNullOrEmpty(Title) ? "TitleCollapsed" : "TitleVisible", false);
        VisualStateManager.GoToState(this, ShowLegend ? "LegendVisible" : "LegendCollapsed", false);
        LegendPanel.Children.Clear();

        var width = RootCanvas.ActualWidth;
        var height = RootCanvas.ActualHeight;
        if (width <= 0 || height <= 0) return;

        var (nodes, links, columnCount, nodeWidth, leftRoom, rightRoom) = BuildLayout(width, height);
        if (nodes.Count == 0)
        {
            Commit(_selectedNodes, _selectedLinks, []);
            return;
        }

        _nodeWidth = nodeWidth;
        _layoutNodes = nodes;
        _layoutLinks = links;

        DrawLinks(links, nodeWidth);
        DrawNodes(nodes, nodeWidth);

        var taken = new List<Rect>();
        if (ShowLabels) DrawLabels(nodes, columnCount, nodeWidth, width, height, leftRoom, rightRoom, taken);
        if (ShowValuesInNodes) DrawNodeValues(nodes, nodeWidth);
        if (ShowLinkLabels) DrawLinkLabels(links, nodeWidth, taken);
        if (ShowLegend) DrawLegend(nodes);
        UpdateFocusRing();

        HashSet<string> shownEntries = ShowLegend ? [.. nodes.Select(LegendKey)] : [];
        Commit(_selectedNodes, _selectedLinks, _selectedLegendEntries.Where(shownEntries.Contains));

        foreach (var n in nodes)
        {
            if (n.Label is { } label)
            {
                n.LabelDx = Canvas.GetLeft(label) - n.X;
                n.LabelDy = Canvas.GetTop(label) - n.Y;
            }

            if (n.ValueText is { } value)
            {
                n.ValueDx = Canvas.GetLeft(value) - n.X;
                n.ValueDy = Canvas.GetTop(value) - n.Y;
            }
        }

        CaptureGoals();
        StartMotion(previousCount, previousNodes, previousLinks);
        ApplyEmphasis(immediate: true);

        if (_entranceStart >= 0 || _transitionStart >= 0) EnsureTicking();
    }

    private static string LinkKey(SankeyLink link) => $"{link.Source}|{link.Target}";

    private void ReconcileSelection()
    {
        if (_selectedNodes.Count == 0 && _selectedLinks.Count == 0) return;

        var nodes = (NodesSource ?? Nodes).OfType<SankeyNode>().ToList();
        var links = (LinksSource ?? Links).OfType<SankeyLink>().ToList();
        var knownNodes = nodes.ToHashSet();
        var knownLinks = links.ToHashSet();

        var keptNodes = _selectedNodes
            .Select(n => knownNodes.Contains(n) ? n : nodes.FirstOrDefault(x => x.Id == n.Id))
            .OfType<SankeyNode>();
        var keptLinks = _selectedLinks
            .Select(l => knownLinks.Contains(l) ? l : links.FirstOrDefault(x => x.Source == l.Source && x.Target == l.Target))
            .OfType<SankeyLink>();

        Commit(keptNodes, keptLinks, _selectedLegendEntries);
    }

    private void DrawLinks(List<LayoutLink> links, double nodeWidth)
    {
        foreach (var link in links)
        {
            var (x0, x1) = LinkEnds(link, nodeWidth);
            var path = new Path { Data = LinkGeometry(link, x0, x1), Fill = LinkBrush(link) };

            var from = LabelOf(link.From);
            var to = LabelOf(link.To);
            SetTooltip(path, $"{from} → {to}", $"{from} → {to}: {FormatValue(link.Source.Value)}", [
                (Strings.SankeyDiagram_Value.GetLocalized(), FormatValue(link.Source.Value)),
                (Strings.SankeyDiagram_OfOutgoingFormat.GetLocalized(from), (link.Source.Value / link.From.Out).ToString("P1")),
                (Strings.SankeyDiagram_OfIncomingFormat.GetLocalized(to), (link.Source.Value / link.To.In).ToString("P1")),
            ]);

            path.PointerEntered += (_, _) => SetHoveredLink(link);
            path.PointerExited += (_, _) =>
            {
                if (_hoveredLink == link) SetHoveredLink(null);
            };
            path.Tapped += (_, e) =>
            {
                e.Handled = true;
                OnLinkClicked(link.Source);
            };
            path.DoubleTapped += (_, e) =>
            {
                e.Handled = true;
                OnLinkClicked(link.Source);
            };
            path.RightTapped += (_, e) =>
            {
                e.Handled = true;
                LinkRightTapped?.Invoke(this, new SankeyLinkRightTappedEventArgs(link.Source, e.GetPosition(this)));
            };

            link.Shape = path;
            RootCanvas.Children.Add(path);

            if (!ShowFlowShimmer) continue;

            if (FlowShimmerBrush is not SolidColorBrush shimmer) continue;

            var peak = shimmer.Color;
            var edge = Color.FromArgb(0, peak.R, peak.G, peak.B);
            var brush = new LinearGradientBrush { StartPoint = new Point(0, 0.5), EndPoint = new Point(1, 0.5) };
            brush.GradientStops.Add(new GradientStop { Color = edge, Offset = 0 });
            brush.GradientStops.Add(new GradientStop { Color = peak, Offset = 0.5 });
            brush.GradientStops.Add(new GradientStop { Color = edge, Offset = 1 });

            link.ShimmerBrush = brush;
            link.Shimmer = new Path { Data = LinkGeometry(link, x0, x1), Fill = brush, Opacity = 0, IsHitTestVisible = false };
            RootCanvas.Children.Add(link.Shimmer);
        }
    }

    private PathGeometry LinkGeometry(LayoutLink link, double x0, double x1)
    {
        var geometry = new PathGeometry();
        geometry.Figures.Add(link.IsLoop ? LoopFigure(link, x0, x1) : RibbonFigure(link, x0, x1, Curvature));
        return geometry;
    }

    private void SetTooltip(UIElement element, string title, string plain, (string Label, string Value)[] rows)
    {
        if (!RichTooltips)
        {
            ToolTipService.SetToolTip(element, plain);
            return;
        }

        var grid = new Grid { ColumnSpacing = 16, RowSpacing = 2 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var heading = new TextBlock
        {
            Text = title,
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            Margin = new Thickness(0, 0, 0, 4),
        };
        Grid.SetColumnSpan(heading, 2);
        grid.Children.Add(heading);

        for (var i = 0; i < rows.Length; i++)
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var label = new TextBlock { Text = rows[i].Label, Opacity = 0.7 };
            var value = new TextBlock { Text = rows[i].Value, HorizontalAlignment = HorizontalAlignment.Right };
            Grid.SetRow(label, i + 1);
            Grid.SetRow(value, i + 1);
            Grid.SetColumn(value, 1);
            grid.Children.Add(label);
            grid.Children.Add(value);
        }

        ToolTipService.SetToolTip(element, new ToolTip { Content = grid });
    }

    private void SetHoveredNode(LayoutNode? node)
    {
        if (_hoveredNode == node) return;
        _hoveredNode = node;
        ApplyEmphasis();
        NodeHovered?.Invoke(this, node?.Source);
    }

    private void SetHoveredLink(LayoutLink? link)
    {
        if (_hoveredLink == link) return;
        _hoveredLink = link;
        ApplyEmphasis();
        LinkHovered?.Invoke(this, link?.Source);
    }

    private void OnNodeClicked(SankeyNode node)
    {
        _focusedId = node.Id;
        Focus(FocusState.Pointer);
        HandleClick(node);
        NodeInvoked?.Invoke(this, node);
    }

    private void OnLinkClicked(SankeyLink link)
    {
        Focus(FocusState.Pointer);
        HandleClick(link);
        LinkInvoked?.Invoke(this, link);
    }

    private void OnLegendClicked(string key)
    {
        Focus(FocusState.Pointer);
        HandleClick(key);
    }

    private static PathFigure RibbonFigure(LayoutLink link, double x0, double x1, double curvature)
    {
        var w = Math.Max(1, link.Width);
        var top0 = link.FromY;
        var top1 = link.ToY;
        var c0 = x0 + (x1 - x0) * curvature;
        var c1 = x1 - (x1 - x0) * curvature;

        var figure = new PathFigure { StartPoint = new Point(x0, top0), IsClosed = true, IsFilled = true };
        figure.Segments.Add(Curve(c0, top0, c1, top1, x1, top1));
        figure.Segments.Add(LineTo(x1, top1 + w));
        figure.Segments.Add(Curve(c1, top1 + w, c0, top0 + w, x0, top0 + w));
        return figure;
    }

    private static PathFigure LoopFigure(LayoutLink link, double x0, double x1)
    {
        const double r = LoopRadius;
        var w = Math.Max(1, link.Width);
        var from = link.FromY;
        var to = link.ToY;
        var lane = link.LaneY;

        var figure = new PathFigure { StartPoint = new Point(x0, from), IsClosed = true, IsFilled = true };

        figure.Segments.Add(Curve(x0 + r + w, from, x0 + r + w, from, x0 + r + w, from + r + w));
        figure.Segments.Add(LineTo(x0 + r + w, lane - r));
        figure.Segments.Add(Curve(x0 + r + w, lane + w, x0 + r + w, lane + w, x0, lane + w));
        figure.Segments.Add(LineTo(x1, lane + w));
        figure.Segments.Add(Curve(x1 - r - w, lane + w, x1 - r - w, lane + w, x1 - r - w, lane - r));
        figure.Segments.Add(LineTo(x1 - r - w, to + r + w));
        figure.Segments.Add(Curve(x1 - r - w, to, x1 - r - w, to, x1, to));

        figure.Segments.Add(LineTo(x1, to + w));
        figure.Segments.Add(Curve(x1 - r, to + w, x1 - r, to + w, x1 - r, to + w + r));
        figure.Segments.Add(LineTo(x1 - r, lane - r));
        figure.Segments.Add(Curve(x1 - r, lane, x1 - r, lane, x1, lane));
        figure.Segments.Add(LineTo(x0, lane));
        figure.Segments.Add(Curve(x0 + r, lane, x0 + r, lane, x0 + r, lane - r));
        figure.Segments.Add(LineTo(x0 + r, from + w + r));
        figure.Segments.Add(Curve(x0 + r, from + w, x0 + r, from + w, x0, from + w));
        return figure;
    }

    private static BezierSegment Curve(double x1, double y1, double x2, double y2, double x3, double y3)
        => new() { Point1 = new Point(x1, y1), Point2 = new Point(x2, y2), Point3 = new Point(x3, y3) };

    private static LineSegment LineTo(double x, double y) => new() { Point = new Point(x, y) };

    private void DrawNodes(List<LayoutNode> nodes, double nodeWidth)
    {
        foreach (var n in nodes)
        {
            var rect = CreateNodeShape(n, nodeWidth);
            SetTooltip(rect, LabelOf(n), $"{LabelOf(n)}: {FormatValue(n.Value)}", [
                (Strings.SankeyDiagram_Value.GetLocalized(), FormatValue(n.Value)),
                (Strings.SankeyDiagram_ShareOfColumn.GetLocalized(), n.Share.ToString("P1")),
                (Strings.SankeyDiagram_Incoming.GetLocalized(), FormatValue(n.In)),
                (Strings.SankeyDiagram_Outgoing.GetLocalized(), FormatValue(n.Out)),
            ]);
            Canvas.SetLeft(rect, n.X);
            Canvas.SetTop(rect, n.Y);

            rect.PointerEntered += (_, _) => SetHoveredNode(n);
            rect.PointerExited += (_, _) =>
            {
                if (_hoveredNode == n) SetHoveredNode(null);
            };
            rect.PointerPressed += (_, e) => BeginDrag(n, rect, e);
            rect.PointerMoved += (_, e) => MoveDrag(n, e);
            rect.PointerReleased += (_, e) => EndDrag(n, rect, e);
            rect.PointerCaptureLost += (_, _) =>
            {
                if (_drag?.Node == n) _drag = null;
            };
            rect.Tapped += (_, e) =>
            {
                e.Handled = true;
                if (!ConsumeDragTap()) OnNodeClicked(n.Source);
            };
            rect.DoubleTapped += (_, e) =>
            {
                e.Handled = true;
                if (!ConsumeDragTap()) OnNodeClicked(n.Source);
            };
            rect.RightTapped += (_, e) =>
            {
                e.Handled = true;
                NodeRightTapped?.Invoke(this, new SankeyNodeRightTappedEventArgs(n.Source, e.GetPosition(this)));
            };

            n.Body = rect;
            RootCanvas.Children.Add(rect);
        }
    }

    private double Curvature => double.IsFinite(LinkCurvature) ? Math.Clamp(LinkCurvature, 0, 1) : 0.5;

    private (double Start, double End) LinkEnds(LayoutLink link, double nodeWidth)
    {
        var gap = double.IsFinite(LinkGap) ? Math.Max(0, LinkGap) : 0;
        return (link.From.X + nodeWidth + gap, link.To.X - gap);
    }

    private Brush LinkBrush(LayoutLink link)
    {
        if (link.Source.Color.A != 0) return new SolidColorBrush(link.Source.Color);
        if (LinkColorMode == SankeyLinkColorMode.Source) return new SolidColorBrush(link.From.Color);
        if (LinkColorMode == SankeyLinkColorMode.Target) return new SolidColorBrush(link.To.Color);

        var brush = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0.5),
            EndPoint = new Point(1, 0.5),
        };
        brush.GradientStops.Add(new GradientStop { Color = (link.IsLoop ? link.To : link.From).Color, Offset = 0 });
        brush.GradientStops.Add(new GradientStop { Color = (link.IsLoop ? link.From : link.To).Color, Offset = 1 });
        return brush;
    }

    private Shape CreateNodeShape(LayoutNode n, double nodeWidth)
    {
        Shape shape;

        if (NodeShape == SankeyNodeShape.Arrow)
        {
            shape = new Polygon { Points = ArrowPoints(nodeWidth, n.Height) };
        }
        else
        {
            var radius = double.IsFinite(NodeCornerRadius) ? Math.Max(0, NodeCornerRadius) : 0;
            shape = new Rectangle { RadiusX = radius, RadiusY = radius };
        }

        shape.Width = nodeWidth;
        shape.Height = n.Height;
        shape.Fill = new SolidColorBrush(n.Color);
        return shape;
    }

    private double FontSizeForLabels => double.IsFinite(LabelFontSize) ? Math.Max(1, LabelFontSize) : 12;

    private string LabelText(LayoutNode n)
    {
        var name = LabelOf(n);

        if (!string.IsNullOrEmpty(LabelFormat))
        {
            try
            {
                return string.Format(LabelFormat, name, n.Value, n.Share);
            }
            catch (FormatException)
            {
                return name;
            }
        }

        return ShowValues ? $"{name}  {FormatValue(n.Value)}" : name;
    }

    private SankeyLabelPlacement SideOf(LayoutNode n, int columnCount)
    {
        var placement = n.Source.LabelPlacement ?? LabelPlacement;

        if (placement == SankeyLabelPlacement.Auto)
        {
            return columnCount > 1 && n.Column == columnCount - 1
                ? SankeyLabelPlacement.Left
                : SankeyLabelPlacement.Right;
        }

        if (placement == SankeyLabelPlacement.Outside)
        {
            return n.Column == 0 ? SankeyLabelPlacement.Left : SankeyLabelPlacement.Right;
        }

        return placement;
    }

    private double OuterLabelRoom(List<LayoutNode> column, int columnCount, SankeyLabelPlacement side, double width)
    {
        if (!ShowLabels) return 0;

        double widest = 0;
        foreach (var n in column.Where(n => SideOf(n, columnCount) == side))
        {
            var element = CreateLabel(n, double.PositiveInfinity, inside: false);
            widest = Math.Max(widest, element.DesiredSize.Width + LabelGap);
        }

        return Math.Min(widest, width * 0.3);
    }

    private FrameworkElement CreateLabel(LayoutNode n, double maxWidth, bool inside)
    {
        var textBlock = new TextBlock
        {
            Text = LabelText(n),
            FontSize = FontSizeForLabels,
            FontWeight = LabelFontWeight,
            TextAlignment = inside ? TextAlignment.Center : TextAlignment.Left,
            TextTrimming = TextTrimming.CharacterEllipsis,
            IsHitTestVisible = false,
        };

        if (LabelForeground is not null) textBlock.Foreground = LabelForeground;
        else if (inside) textBlock.Foreground = ContrastBrush(n.Color);

        FrameworkElement element = textBlock;
        if (LabelBackground is not null)
        {
            element = new Border
            {
                Child = textBlock,
                Background = LabelBackground,
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(4, 1, 4, 1),
                IsHitTestVisible = false,
            };
        }

        element.MaxWidth = maxWidth;
        element.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        return element;
    }

    private void DrawLabels(List<LayoutNode> nodes, int columnCount, double nodeWidth, double width, double height,
        double leftRoom, double rightRoom, List<Rect> taken)
    {
        var first = nodes.OrderBy(n => n.Column).First();
        var second = nodes.Where(n => n.Column > first.Column).OrderBy(n => n.Column).FirstOrDefault();
        var columnGap = second is null
            ? 0
            : Math.Max(0, (second.X - first.X) / (second.Column - first.Column) - nodeWidth);

        foreach (var n in nodes.OrderByDescending(n => n.Value).ThenBy(n => n.Index))
        {
            var side = SideOf(n, columnCount);
            var centered = side == SankeyLabelPlacement.Center;
            var outerLeft = side == SankeyLabelPlacement.Left && n.Column == 0;
            var outerRight = side == SankeyLabelPlacement.Right && n.Column == columnCount - 1;

            double room;
            if (centered) room = nodeWidth >= WideNodeWidth ? nodeWidth - 4 : nodeWidth + columnGap;
            else if (outerLeft && leftRoom > 0) room = leftRoom - LabelGap;
            else if (outerRight && rightRoom > 0) room = rightRoom - LabelGap;
            else if (columnCount > 1) room = columnGap - 2 * LabelGap;
            else room = width - n.X - nodeWidth - LabelGap - PlotMargin;

            if (room < MinLabelWidth) continue;

            var inside = centered && nodeWidth >= WideNodeWidth;
            var element = CreateLabel(n, room, inside);
            var size = element.DesiredSize;

            var left = centered ? Math.Clamp(n.X + (nodeWidth - size.Width) / 2, 0, Math.Max(0, width - size.Width))
                : side == SankeyLabelPlacement.Left ? n.X - size.Width - LabelGap
                : n.X + nodeWidth + LabelGap;
            var top = Math.Clamp(n.CenterY - size.Height / 2, 0, Math.Max(0, height - size.Height));

            if (HideOverlappingLabels)
            {
                var bounds = new Rect(left, top, size.Width, size.Height);
                if (taken.Any(other => Overlaps(other, bounds))) continue;
                taken.Add(bounds);
            }

            Canvas.SetLeft(element, left);
            Canvas.SetTop(element, top);
            n.Label = element;
            RootCanvas.Children.Add(element);
        }
    }

    private void DrawNodeValues(List<LayoutNode> nodes, double nodeWidth)
    {
        foreach (var n in nodes.Where(n => n.Value > 0))
        {
            var text = new TextBlock
            {
                Text = FormatValue(n.Value),
                FontSize = Math.Max(1, FontSizeForLabels - 2),
                Foreground = ContrastBrush(n.Color),
                IsHitTestVisible = false,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = new RotateTransform { Angle = 90 },
            };
            text.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            var size = text.DesiredSize;

            if (size.Height > nodeWidth + 2 || size.Width > n.Height) continue;

            Canvas.SetLeft(text, n.X + (nodeWidth - size.Width) / 2);
            Canvas.SetTop(text, n.CenterY - size.Height / 2);
            n.ValueText = text;
            RootCanvas.Children.Add(text);
        }
    }

    private (double X, double Y) TagCenter(LayoutLink link, double nodeWidth)
    {
        var position = double.IsFinite(LinkLabelPosition) ? Math.Clamp(LinkLabelPosition, 0, 1) : 0.5;
        var (x0, x1) = LinkEnds(link, nodeWidth);

        if (link.IsLoop) return (x0 + (x1 - x0) * position, link.LaneY + link.Width / 2);

        double t = position, u = 1 - t;
        var c0 = x0 + (x1 - x0) * Curvature;
        var c1 = x1 - (x1 - x0) * Curvature;
        var x = u * u * u * x0 + 3 * u * u * t * c0 + 3 * u * t * t * c1 + t * t * t * x1;
        var blend = t * t * (3 - 2 * t);
        return (x, link.FromY + (link.ToY - link.FromY) * blend + link.Width / 2);
    }

    private void DrawLinkLabels(List<LayoutLink> links, double nodeWidth, List<Rect> taken)
    {
        foreach (var link in links.OrderByDescending(l => l.Source.Value))
        {
            var (x, y) = TagCenter(link, nodeWidth);

            var color = link.Source.Color.A != 0 ? link.Source.Color
                : LinkColorMode == SankeyLinkColorMode.Target ? link.To.Color
                : link.From.Color;

            var tag = new Border
            {
                Background = new SolidColorBrush(color),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(5, 1, 5, 2),
                IsHitTestVisible = false,
                Child = new TextBlock
                {
                    Text = FormatValue(link.Source.Value, LinkLabelFormat ?? ValueFormat),
                    FontSize = Math.Max(1, FontSizeForLabels - 2),
                    Foreground = ContrastBrush(color),
                },
            };
            tag.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            var size = tag.DesiredSize;
            var bounds = new Rect(x - size.Width / 2, y - size.Height / 2, size.Width, size.Height);

            if (HideOverlappingLabels)
            {
                if (taken.Any(other => Overlaps(other, bounds))) continue;
                taken.Add(bounds);
            }

            Canvas.SetLeft(tag, bounds.X);
            Canvas.SetTop(tag, bounds.Y);
            link.Tag = tag;
            RootCanvas.Children.Add(tag);
        }
    }

    private static string LegendKey(LayoutNode n) => LegendKeyOf(n.Source);

    private static string LegendKeyOf(SankeyNode n)
        => string.IsNullOrEmpty(n.Group) ? n.Label ?? n.Id : n.Group;

    private void DrawLegend(List<LayoutNode> nodes)
    {
        foreach (var group in nodes.GroupBy(LegendKey))
        {
            var firstNode = group.First();
            var entry = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 6,
                Background = new SolidColorBrush(Colors.Transparent),
            };
            entry.Children.Add(new Rectangle { Width = 10, Height = 10, Fill = new SolidColorBrush(firstNode.Color) });
            entry.Children.Add(new TextBlock
            {
                Text = group.Key,
                FontSize = FontSizeForLabels,
                MaxWidth = LegendItemWidth - 24,
                TextTrimming = TextTrimming.CharacterEllipsis,
                VerticalAlignment = VerticalAlignment.Center,
            });
            ToolTipService.SetToolTip(entry, group.Key);

            var key = group.Key;
            entry.Tag = key;
            entry.PointerEntered += (_, _) =>
            {
                _hoveredLegendKey = key;
                ApplyEmphasis();
            };
            entry.PointerExited += (_, _) =>
            {
                _hoveredLegendKey = null;
                ApplyEmphasis();
            };
            entry.Tapped += (_, e) =>
            {
                e.Handled = true;
                OnLegendClicked(key);
            };
            entry.DoubleTapped += (_, e) =>
            {
                e.Handled = true;
                OnLegendClicked(key);
            };

            LegendPanel.Children.Add(entry);
        }
    }

    private Brush ContrastBrush(Color background)
    {
        var luminance = 0.299 * background.R + 0.587 * background.G + 0.114 * background.B;
        return (luminance > 150 ? DarkForegroundBrush : LightForegroundBrush) ?? Foreground;
    }

    private static bool Overlaps(Rect a, Rect b)
        => a.Left < b.Right && b.Left < a.Right && a.Top < b.Bottom && b.Top < a.Bottom;

    private static string LabelOf(LayoutNode node) => node.Source.Label ?? node.Source.Id;

    private string FormatValue(double value) => FormatValue(value, ValueFormat);

    private static string FormatValue(double value, string? format)
    {
        try
        {
            return value.ToString(format ?? DefaultValueFormat);
        }
        catch (FormatException)
        {
            return value.ToString(DefaultValueFormat);
        }
    }

    private sealed partial class Trail
    {
        public readonly HashSet<LayoutNode> Nodes = [];
        public readonly HashSet<LayoutLink> Links = [];
    }

    private void ApplyEmphasis(bool immediate = false)
    {
        var selectedNodes = _selectedNodes.ToHashSet();
        var selectedLinks = _selectedLinks.ToHashSet();
        var selectedEntries = _selectedLegendEntries.ToHashSet();

        var trails = new List<Trail>();
        trails.AddRange(_layoutNodes.Where(n => selectedNodes.Contains(n.Source)).Select(n => TrailOf(n)));
        trails.AddRange(_layoutLinks.Where(l => selectedLinks.Contains(l.Source)).Select(l => TrailOf(l)));
        trails.AddRange(selectedEntries.Select(e => TrailOfEntry(e)).OfType<Trail>());

        var litNodes = new HashSet<LayoutNode>();
        var litLinks = new HashSet<LayoutLink>();
        var hasSelection = trails.Count > 0;

        for (var i = 0; i < trails.Count; i++)
        {
            if (i == 0 || SelectionHighlight == SankeySelectionHighlight.Union)
            {
                litNodes.UnionWith(trails[i].Nodes);
                litLinks.UnionWith(trails[i].Links);
            }
            else
            {
                litNodes.IntersectWith(trails[i].Nodes);
                litLinks.IntersectWith(trails[i].Links);
            }
        }

        var active = hasSelection;

        if (!(hasSelection && LockHighlightOnSelection))
        {
            var hover = _hoveredLink is not null ? TrailOf(_hoveredLink)
                : _hoveredNode is not null ? TrailOf(_hoveredNode)
                : _hoveredLegendKey is not null ? TrailOfEntry(_hoveredLegendKey)
                : null;

            if (hover is not null)
            {
                litNodes.UnionWith(hover.Nodes);
                litLinks.UnionWith(hover.Links);
                active = true;
            }
        }

        var normal = Math.Clamp(LinkOpacity, 0, 1);
        var anyShimmer = false;

        foreach (var l in _layoutLinks)
        {
            var lit = litLinks.Contains(l);
            l.TagTarget = !active || lit ? 1 : DimmedNodeOpacity;
            l.ShapeTarget = !active ? normal
                : lit ? Math.Min(1, normal + 0.35)
                : normal * DimmedFactor;

            var shimmer = AnimationsEnabled && active && lit;
            if (shimmer && l.ShimmerTarget <= 0) RefreshShimmer(l);
            l.ShimmerTarget = shimmer && l.Shimmer is not null ? 1 : 0;
            anyShimmer |= l.ShimmerTarget > 0;
        }

        var outline = SelectionBrush;

        foreach (var l in _layoutLinks)
        {
            if (l.Shape is null) continue;
            var isSelected = selectedLinks.Contains(l.Source);
            l.Shape.Stroke = isSelected ? outline : null;
            l.Shape.StrokeThickness = isSelected && outline is not null ? 2 : 0;
        }

        foreach (var entry in _legendPanel?.Children.OfType<StackPanel>() ?? (StackPanel[])[])
        {
            if (entry.Tag is string key && entry.Children.OfType<TextBlock>().FirstOrDefault() is { } text)
            {
                text.FontWeight = selectedEntries.Contains(key)
                    ? Microsoft.UI.Text.FontWeights.Bold
                    : Microsoft.UI.Text.FontWeights.Normal;
            }
        }

        foreach (var n in _layoutNodes)
        {
            var opacity = !active || litNodes.Contains(n) ? 1 : DimmedNodeOpacity;
            n.LabelTarget = opacity;
            if (n.Body is null) continue;

            var isSelected = selectedNodes.Contains(n.Source);
            var outlined = isSelected && outline is not null;
            n.BodyTarget = isSelected ? 1 : opacity;
            n.Body.Stroke = outlined ? outline : NodeStroke;
            n.Body.StrokeThickness = outlined ? 3
                : NodeStroke is null ? 0
                : Math.Max(0, NodeStrokeThickness);
        }

        if (immediate || !AnimationsEnabled) StepOpacities(0, true);
        if (AnimationsEnabled && (!immediate || anyShimmer)) EnsureTicking();
    }

    private static Trail TrailOf(LayoutNode node)
    {
        var trail = new Trail();
        Through(node, upstream: true, trail);
        Through(node, upstream: false, trail);
        return trail;
    }

    private static Trail TrailOf(LayoutLink link)
    {
        var trail = new Trail();
        trail.Links.Add(link);
        Through(link.From, upstream: true, trail);
        Through(link.To, upstream: false, trail);
        return trail;
    }

    private Trail? TrailOfEntry(string key)
    {
        var starts = _layoutNodes.Where(n => LegendKey(n) == key).ToList();
        if (starts.Count == 0) return null;

        var trail = new Trail();
        foreach (var start in starts)
        {
            Through(start, upstream: true, trail);
            Through(start, upstream: false, trail);
        }

        return trail;
    }

    private static void Through(LayoutNode start, bool upstream, Trail trail)
    {
        trail.Nodes.Add(start);
        Trace(start, upstream, trail.Nodes, trail.Links);
    }

    private static void Trace(LayoutNode start, bool upstream, HashSet<LayoutNode> nodes, HashSet<LayoutLink> links)
    {
        var seen = new HashSet<LayoutNode> { start };
        var queue = new Queue<LayoutNode>();
        queue.Enqueue(start);

        while (queue.Count > 0)
        {
            var node = queue.Dequeue();
            foreach (var link in upstream ? node.InLinks : node.OutLinks)
            {
                links.Add(link);
                var next = upstream ? link.From : link.To;
                nodes.Add(next);
                if (seen.Add(next)) queue.Enqueue(next);
            }
        }
    }

    /// <summary>Puts dragged nodes back where the layout placed them.</summary>
    public void ResetLayout()
    {
        if (_dragOffsets.Count == 0) return;

        _dragOffsets.Clear();
        QueueRender();
    }

    /// <summary>Plays the left-to-right entrance again.</summary>
    public void PlayEntrance()
    {
        _entranceRequested = true;
        QueueRender(false);
    }

    private IList<Color> ActivePalette()
    {
        if (Palette is { Count: > 0 } custom) return custom;

        var colors = LoadPalette(PalettePreset);

        if (colors.Count == 0 && PalettePreset != SankeyPalettePreset.Default) colors = LoadPalette(SankeyPalettePreset.Default);
        if (colors.Count == 0) colors.Add(default);
        return colors;
    }

    private static List<Color> LoadPalette(SankeyPalettePreset preset)
    {
        var colors = new List<Color>();

        for (var i = 0; Application.Current.Resources.TryGetValue($"SankeyDiagram{preset}Palette{i}", out var value) && value is Color color; i++)
        {
            colors.Add(color);
        }

        return colors;
    }

    private static void AssignRibbonOffsets(IEnumerable<LayoutNode> nodes)
    {
        foreach (var n in nodes)
        {
            var offset = n.Y;
            foreach (var link in n.OutLinks.OrderBy(l => l.IsLoop).ThenBy(l => l.To.CenterY))
            {
                link.FromY = offset;
                offset += link.Width;
            }

            offset = n.Y;
            foreach (var link in n.InLinks.OrderBy(l => l.IsLoop).ThenBy(l => l.From.CenterY))
            {
                link.ToY = offset;
                offset += link.Width;
            }
        }
    }

    private static PointCollection ArrowPoints(double nodeWidth, double height)
    {
        var shoulder = nodeWidth * 0.7;
        return
        [
            new Point(0, 0),
            new Point(shoulder, 0),
            new Point(nodeWidth, height / 2),
            new Point(shoulder, height),
            new Point(0, height),
        ];
    }

    private static double Lerp(double from, double to, double t) => from + (to - from) * t;

    private static double EaseInOut(double p) => p < 0.5 ? 4 * p * p * p : 1 - Math.Pow(-2 * p + 2, 3) / 2;

    private void CaptureGoals()
    {
        foreach (var n in _layoutNodes)
        {
            n.GoalX = n.X;
            n.GoalY = n.Y;
            n.GoalHeight = n.Height;
        }

        foreach (var l in _layoutLinks)
        {
            l.GoalFromY = l.FromY;
            l.GoalToY = l.ToY;
            l.GoalWidth = l.Width;
            l.GoalLaneY = l.LaneY;
        }
    }

    private void SetPose(double t)
    {
        foreach (var n in _layoutNodes)
        {
            n.X = Lerp(n.StartX, n.GoalX, t);
            n.Y = Lerp(n.StartY, n.GoalY, t);
            n.Height = Lerp(n.StartHeight, n.GoalHeight, t);
        }

        foreach (var l in _layoutLinks)
        {
            l.FromY = Lerp(l.StartFromY, l.GoalFromY, t);
            l.ToY = Lerp(l.StartToY, l.GoalToY, t);
            l.Width = Lerp(l.StartWidth, l.GoalWidth, t);
            l.LaneY = Lerp(l.StartLaneY, l.GoalLaneY, t);
        }
    }

    private void StartMotion(int previousCount,
        Dictionary<string, (double X, double Y, double Height)>? previousNodes,
        Dictionary<string, (double FromY, double ToY, double Width, double LaneY)>? previousLinks)
    {
        foreach (var n in _layoutNodes)
        {
            n.StartX = n.GoalX;
            n.StartY = n.GoalY;
            n.StartHeight = n.GoalHeight;
        }

        foreach (var l in _layoutLinks)
        {
            l.StartFromY = l.GoalFromY;
            l.StartToY = l.GoalToY;
            l.StartWidth = l.GoalWidth;
            l.StartLaneY = l.GoalLaneY;
        }

        var now = _clock.Elapsed.TotalSeconds;

        if (AnimationsEnabled && EntranceDuration > 0 && (_entranceRequested || previousCount == 0))
        {
            _entranceStart = now;
            _reveal = 0;
            ApplyReveal();
        }
        else if (previousNodes is not null && previousLinks is not null && AnimationDuration > 0)
        {
            foreach (var n in _layoutNodes)
            {
                if (previousNodes.TryGetValue(n.Source.Id, out var pose))
                {
                    n.StartX = pose.X;
                    n.StartY = pose.Y;
                    n.StartHeight = pose.Height;
                }
                else
                {
                    n.IsNew = true;
                }
            }

            foreach (var l in _layoutLinks)
            {
                if (previousLinks.TryGetValue(LinkKey(l.Source), out var pose))
                {
                    l.StartFromY = pose.FromY;
                    l.StartToY = pose.ToY;
                    l.StartWidth = pose.Width;
                    l.StartLaneY = pose.LaneY;
                }
                else
                {
                    l.IsNew = true;
                }
            }

            _transitionStart = now;
            _transitionEase = 0;
            SetPose(0);
            UpdateShapes();
        }

        _entranceRequested = false;
    }

    private void FinishTransition()
    {
        if (_transitionStart < 0) return;

        _transitionStart = -1;
        _transitionEase = 1;
        SetPose(1);
    }

    private void EnsureTicking()
    {
        if (_ticking) return;

        _ticking = true;
        _lastTick = _clock.Elapsed.TotalSeconds;
        CompositionTarget.Rendering += OnRendering;
    }

    private void StopTicking()
    {
        if (!_ticking) return;

        _ticking = false;
        CompositionTarget.Rendering -= OnRendering;
    }

    private void OnRendering(object? sender, object e)
    {
        var now = _clock.Elapsed.TotalSeconds;
        var dt = Math.Min(now - _lastTick, 0.1);
        _lastTick = now;

        if (!Step(now, dt)) StopTicking();
    }

    private bool Step(double now, double dt)
    {
        var busy = false;

        if (_entranceStart >= 0)
        {
            var p = Math.Clamp((now - _entranceStart) / Math.Max(0.001, EntranceDuration / 1000), 0, 1);
            if (p >= 1)
            {
                _entranceStart = -1;
                _reveal = double.PositiveInfinity;
            }
            else
            {
                _reveal = (1 - Math.Pow(1 - p, 3)) * (RootCanvas.ActualWidth + RevealSoftness);
                busy = true;
            }

            ApplyReveal();
        }

        if (_transitionStart >= 0)
        {
            var p = Math.Clamp((now - _transitionStart) / Math.Max(0.001, AnimationDuration / 1000), 0, 1);
            _transitionEase = EaseInOut(p);
            SetPose(_transitionEase);
            UpdateShapes();

            if (p >= 1) _transitionStart = -1;
            else busy = true;
        }

        if (StepOpacities(dt, false)) busy = true;
        if (StepShimmer(now)) busy = true;
        return busy;
    }

    private void ApplyReveal()
    {
        var reveal = !double.IsPositiveInfinity(_reveal);
        var height = RootCanvas.ActualHeight;

        foreach (var l in _layoutLinks)
        {
            l.Shape?.Clip = reveal ? new RectangleGeometry { Rect = new Rect(0, 0, _reveal, height) } : null;
            l.Shimmer?.Clip = reveal ? new RectangleGeometry { Rect = new Rect(0, 0, _reveal, height) } : null;
        }
    }

    private static bool Approach(UIElement? element, double target, double k)
    {
        if (element is null) return false;

        var difference = target - element.Opacity;
        if (Math.Abs(difference) < 0.004)
        {
            element.Opacity = target;
            return false;
        }

        element.Opacity += difference * k;
        return true;
    }

    private bool StepOpacities(double dt, bool immediate)
    {
        var tau = Math.Max(0.01, AnimationDuration / 1000 * 0.15);
        var k = immediate ? 1 : 1 - Math.Exp(-dt / tau);
        var busy = false;

        foreach (var n in _layoutNodes)
        {
            var factor = Math.Clamp((_reveal - n.X) / RevealSoftness, 0, 1) * (n.IsNew ? _transitionEase : 1);
            busy |= Approach(n.Body, n.BodyTarget * factor, k);
            busy |= Approach(n.Label, n.LabelTarget * factor, k);
            busy |= Approach(n.ValueText, factor, k);
        }

        foreach (var l in _layoutLinks)
        {
            var appear = l.IsNew ? _transitionEase : 1;
            var reached = Math.Clamp((_reveal - (l.From.X + l.To.X) / 2) / RevealSoftness, 0, 1);
            busy |= Approach(l.Shape, l.ShapeTarget * appear, k);
            busy |= Approach(l.Tag, l.TagTarget * appear * reached, k);
            busy |= Approach(l.Shimmer, l.ShimmerTarget * appear, k);
        }

        return busy;
    }

    private bool StepShimmer(double now)
    {
        var busy = false;
        var center = -0.2 + now / ShimmerPeriod % 1.0 * 1.4;

        foreach (var l in _layoutLinks)
        {
            if (l.ShimmerBrush is null || l.Shimmer is null) continue;
            if (l.ShimmerTarget <= 0 && l.Shimmer.Opacity <= 0.004) continue;

            var c = l.IsLoop ? 1 - center : center;
            var stops = l.ShimmerBrush.GradientStops;
            stops[0].Offset = Math.Clamp(c - 0.18, 0, 1);
            stops[1].Offset = Math.Clamp(c, 0, 1);
            stops[2].Offset = Math.Clamp(c + 0.18, 0, 1);
            busy |= l.ShimmerTarget > 0;
        }

        return busy;
    }

    private void RefreshShimmer(LayoutLink link)
    {
        if (link.Shimmer is null) return;

        var (x0, x1) = LinkEnds(link, _nodeWidth);
        link.Shimmer.Data = LinkGeometry(link, x0, x1);
    }

    private void UpdateShapes()
    {
        foreach (var l in _layoutLinks)
        {
            var (x0, x1) = LinkEnds(l, _nodeWidth);
            l.Shape?.Data = LinkGeometry(l, x0, x1);
            if (l.Shimmer is not null && (l.ShimmerTarget > 0 || l.Shimmer.Opacity > 0.004)) l.Shimmer.Data = LinkGeometry(l, x0, x1);

            if (l.Tag is not null)
            {
                var (x, y) = TagCenter(l, _nodeWidth);
                Canvas.SetLeft(l.Tag, x - l.Tag.DesiredSize.Width / 2);
                Canvas.SetTop(l.Tag, y - l.Tag.DesiredSize.Height / 2);
            }
        }

        foreach (var n in _layoutNodes)
        {
            if (n.Body is { } body)
            {
                Canvas.SetLeft(body, n.X);
                Canvas.SetTop(body, n.Y);
                body.Height = n.Height;
                if (body is Polygon polygon) polygon.Points = ArrowPoints(_nodeWidth, n.Height);
            }

            if (n.Label is { } label)
            {
                Canvas.SetLeft(label, n.X + n.LabelDx);
                Canvas.SetTop(label, n.Y + n.LabelDy);
            }

            if (n.ValueText is { } value)
            {
                Canvas.SetLeft(value, n.X + n.ValueDx);
                Canvas.SetTop(value, n.Y + n.ValueDy);
            }
        }

        UpdateFocusRing();
    }

    private void BeginDrag(LayoutNode node, Shape shape, PointerRoutedEventArgs e)
    {
        _suppressTap = false;
        if (!AllowNodeDragging) return;

        var point = e.GetCurrentPoint(RootCanvas);
        if (!point.Properties.IsLeftButtonPressed) return;

        _drag = new DragState(node, point.Position.Y);
        shape.CapturePointer(e.Pointer);
    }

    private void MoveDrag(LayoutNode node, PointerRoutedEventArgs e)
    {
        if (_drag is not { } drag || drag.Node != node) return;

        var delta = e.GetCurrentPoint(RootCanvas).Position.Y - drag.StartPointerY;
        if (!drag.Moved && Math.Abs(delta) < DragThreshold) return;

        drag.Moved = true;
        FinishTransition();

        var y = Math.Clamp(drag.StartNodeY + delta, PlotMargin, Math.Max(PlotMargin, _plotBottom - node.Height));
        _dragOffsets[node.Source.Id] = (y - node.BaseY) / Math.Max(1, _plotBottom - PlotMargin);

        node.Y = y;
        AssignRibbonOffsets(_layoutNodes);
        CaptureGoals();
        UpdateShapes();
        e.Handled = true;
    }

    private void EndDrag(LayoutNode node, Shape shape, PointerRoutedEventArgs e)
    {
        if (_drag is not { } drag || drag.Node != node) return;

        _suppressTap = drag.Moved;
        _drag = null;
        shape.ReleasePointerCapture(e.Pointer);
    }

    private bool ConsumeDragTap()
    {
        if (!_suppressTap) return false;

        _suppressTap = false;
        return true;
    }

    private LayoutNode? FocusedLayoutNode() => _layoutNodes.FirstOrDefault(n => n.Source.Id == _focusedId);

    private void UpdateFocusRing()
    {
        if (_focusRing is null) return;

        var node = FocusedLayoutNode();
        if (node is null)
        {
            _focusRing.Visibility = Visibility.Collapsed;
            return;
        }

        Canvas.SetLeft(_focusRing, node.X - 3);
        Canvas.SetTop(_focusRing, node.Y - 3);
        _focusRing.Width = _nodeWidth + 6;
        _focusRing.Height = node.Height + 6;
        _focusRing.Visibility = Visibility.Visible;
    }

    private void UpdateFocusVisualState(bool useTransitions = true)
    {
        var state = FocusState switch
        {
            FocusState.Keyboard => "Focused",
            FocusState.Unfocused => "Unfocused",
            _ => "PointerFocused",
        };

        VisualStateManager.GoToState(this, state, useTransitions);
    }

    private void UpdateEnabledVisualState(bool useTransitions = true)
    {
        VisualStateManager.GoToState(this, IsEnabled ? "Normal" : "Disabled", useTransitions);
    }

    private void OnIsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        UpdateEnabledVisualState();
    }

    private void OnActualThemeChanged(FrameworkElement sender, object args)
    {
        QueueRender(false);
    }

    protected override void OnGotFocus(RoutedEventArgs e)
    {
        base.OnGotFocus(e);

        if (FocusedLayoutNode() is null)
        {
            _focusedId = _layoutNodes.OrderBy(n => n.Column).ThenBy(n => n.Y).FirstOrDefault()?.Source.Id;
        }

        UpdateFocusVisualState();
        UpdateFocusRing();
    }

    protected override void OnLostFocus(RoutedEventArgs e)
    {
        base.OnLostFocus(e);
        UpdateFocusVisualState();
        UpdateFocusRing();
    }

    protected override void OnKeyDown(KeyRoutedEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled) return;

        switch (e.Key)
        {
            case VirtualKey.Escape:
                ClearSelection();
                e.Handled = true;
                break;

            case VirtualKey.Space:
            case VirtualKey.Enter:
                if (FocusedLayoutNode() is { } focused)
                {
                    HandleClick(focused.Source);
                    NodeInvoked?.Invoke(this, focused.Source);
                    e.Handled = true;
                }

                break;

            case VirtualKey.Left:
            case VirtualKey.Right:
            case VirtualKey.Up:
            case VirtualKey.Down:
                Navigate(e.Key);
                e.Handled = true;
                break;
        }
    }

    private void Navigate(VirtualKey key)
    {
        var current = FocusedLayoutNode();
        if (current is null)
        {
            _focusedId = _layoutNodes.OrderBy(n => n.Column).ThenBy(n => n.Y).FirstOrDefault()?.Source.Id;
            UpdateFocusRing();
            return;
        }

        var next = key switch
        {
            VirtualKey.Up => ColumnNeighbour(current, -1),
            VirtualKey.Down => ColumnNeighbour(current, 1),
            VirtualKey.Right => current.OutLinks.Where(l => !l.IsLoop).OrderByDescending(l => l.Source.Value).Select(l => l.To).FirstOrDefault(),
            _ => current.InLinks.Where(l => !l.IsLoop).OrderByDescending(l => l.Source.Value).Select(l => l.From).FirstOrDefault(),
        };

        if (next is null) return;

        _focusedId = next.Source.Id;
        UpdateFocusRing();
    }

    private LayoutNode? ColumnNeighbour(LayoutNode node, int step)
    {
        var column = _layoutNodes.Where(n => n.Column == node.Column).OrderBy(n => n.Y).ToList();
        var index = column.IndexOf(node) + step;
        return index >= 0 && index < column.Count ? column[index] : null;
    }
}
