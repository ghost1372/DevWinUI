using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Input;
using System.Collections.Specialized;
using System.Globalization;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;
using Windows.System;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace DevWinUI;

[TemplatePart(Name = PartCanvas, Type = typeof(Canvas))]
public sealed partial class ChordDiagramGroup : Control
{
    private const string PartCanvas = "PART_Canvas";
    private const double DefaultStartAngle = -90;
    private const double DimmedRibbon = 0.06;
    private const double DimmedArc = 0.35;
    private const double HighlightedRibbon = 0.9;
    private const double HighlightedLinkRibbon = 0.95;
    private const double MinGroupShare = 0.01;
    private const double MaxTotalGap = 180;
    private const double TickLength = 6;
    private const int MaxRings = 8;
    private const int MaxTicks = 2000;

    private const string NormalState = "Normal";
    private const string DisabledState = "Disabled";

    private sealed partial class LinkInfo
    {
        public required ChordLink Link;
        public int S;
        public int T;
        public double SV;
        public double TV;
        public double A0;
        public double A1;
        public double B0;
        public double B1;
    }

    private sealed partial class ArcVisual
    {
        public required Path Path;
        public required ChordGroup Group;
        public int Index;
    }

    private sealed partial class RibbonVisual
    {
        public required Path Path;
        public required LinkInfo Info;
    }

    private sealed partial class ExtraVisual
    {
        public required Path Path;
        public int Index;
    }

    private readonly List<ArcVisual> _arcs = [];
    private readonly List<RibbonVisual> _ribbons = [];
    private readonly List<ExtraVisual> _extras = [];
    private readonly List<TextBlock> _labels = [];
    private readonly List<TextBlock> _tickTexts = [];
    private readonly List<Path> _tickPaths = [];

    private Canvas? _canvas;
    private List<ChordGroup> _groups = [];
    private Brush[] _brushes = [];
    private Dictionary<string, double> _totals = [];
    private INotifyCollectionChanged? _groupsSource;
    private INotifyCollectionChanged? _linksSource;
    private LinkInfo? _hoverLink;
    private int _hoverGroup = -1;
    private int _focusIndex = -1;
    private HashSet<int> _selectedIndices = [];
    private HashSet<LinkInfo> _selectedInfos = [];
    private readonly HashSet<string> _selectedIds = [];
    private readonly HashSet<ChordLink> _selectedLinks = [];
    private bool _updatingSelection;
    private bool _buildQueued;

    public ChordDiagramGroup()
    {
        DefaultStyleKey = typeof(ChordDiagramGroup);

        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        IsEnabledChanged += OnIsEnabledChanged;
        ActualThemeChanged += OnActualThemeChanged;

        RegisterPropertyChangedCallback(ForegroundProperty, OnForegroundChanged);
        RegisterPropertyChangedCallback(FontSizeProperty, OnFontChanged);
        RegisterPropertyChangedCallback(FontFamilyProperty, OnFontChanged);
    }

    public event EventHandler<ChordGroup>? GroupInvoked;
    public event EventHandler<ChordLink>? LinkInvoked;
    public event EventHandler<ChordGroup?>? GroupHovered;
    public event EventHandler<ChordLink?>? LinkHovered;
    public event EventHandler<ChordSelectionChangedEventArgs>? SelectionChanged;

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        HookSources();
        RequestBuild();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        Hook(ref _groupsSource, null);
        Hook(ref _linksSource, null);
    }

    private void HookSources()
    {
        Hook(ref _groupsSource, Groups as INotifyCollectionChanged);
        Hook(ref _linksSource, Links as INotifyCollectionChanged);
    }

    private void Hook(ref INotifyCollectionChanged? current, INotifyCollectionChanged? next)
    {
        if (ReferenceEquals(current, next))
        {
            return;
        }

        current?.CollectionChanged -= OnSourceCollectionChanged;

        current = next;

        current?.CollectionChanged += OnSourceCollectionChanged;
    }

    private void OnSourceCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        RequestBuild();
    }

    private void OnForegroundChanged(DependencyObject sender, DependencyProperty dp)
    {
        foreach (var label in _labels)
        {
            label.Foreground = Foreground;
        }

        foreach (var text in _tickTexts)
        {
            text.Foreground = Foreground;
        }

        foreach (var path in _tickPaths)
        {
            path.Stroke = Foreground;
        }

        ApplyHighlight();
    }

    private void OnFontChanged(DependencyObject sender, DependencyProperty dp)
    {
        RequestBuild();
    }

    private void OnIsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        UpdateVisualState(true);
        ApplyHighlight();
    }

    private void OnActualThemeChanged(FrameworkElement sender, object args)
    {
        RequestBuild();
    }

    private void UpdateVisualState(bool useTransitions)
    {
        VisualStateManager.GoToState(this, IsEnabled ? NormalState : DisabledState, useTransitions);
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new ChordDiagramGroupAutomationPeer(this);
    }

    internal string GetSummary()
    {
        return string.Join("; ", _groups.Select((grp, i) => $"{GroupName(i)}: {FormatValue(_totals[grp.Id])}"));
    }

    protected override void OnGotFocus(RoutedEventArgs e)
    {
        base.OnGotFocus(e);

        if (FocusState == FocusState.Keyboard && _focusIndex < 0 && _groups.Count > 0)
        {
            _focusIndex = 0;
            ApplyHighlight();
        }
    }

    protected override void OnLostFocus(RoutedEventArgs e)
    {
        base.OnLostFocus(e);

        if (_focusIndex >= 0)
        {
            _focusIndex = -1;
            ApplyHighlight();
        }
    }

    protected override void OnKeyDown(KeyRoutedEventArgs e)
    {
        base.OnKeyDown(e);

        if (!IsEnabled || e.Handled || _groups.Count == 0)
        {
            return;
        }

        var count = _groups.Count;
        int next;

        switch (e.Key)
        {
            case VirtualKey.Right:
            case VirtualKey.Down:
                next = _focusIndex < 0 ? 0 : (_focusIndex + 1) % count;
                break;
            case VirtualKey.Left:
            case VirtualKey.Up:
                next = _focusIndex < 0 ? count - 1 : (_focusIndex - 1 + count) % count;
                break;
            case VirtualKey.Home:
                next = 0;
                break;
            case VirtualKey.End:
                next = count - 1;
                break;
            case VirtualKey.Enter:
            case VirtualKey.Space:
                if (_focusIndex >= 0 && _focusIndex < count)
                {
                    var group = _groups[_focusIndex];
                    ToggleGroupSelection(group.Id);
                    GroupInvoked?.Invoke(this, group);
                    e.Handled = true;
                }

                return;
            case VirtualKey.Escape:
                ClearSelection();
                e.Handled = true;
                return;
            default:
                return;
        }

        _focusIndex = next;
        ApplyHighlight();
        e.Handled = true;
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _canvas?.SizeChanged -= OnCanvasSizeChanged;

        _canvas = GetTemplateChild(PartCanvas) as Canvas;

        _canvas?.SizeChanged += OnCanvasSizeChanged;

        UpdateVisualState(false);
        RequestBuild();
    }

    private void OnCanvasSizeChanged(object sender, SizeChangedEventArgs e)
    {
        Build();
    }

    public void Refresh()
    {
        Build();
    }

    public IReadOnlyList<ChordGroup> SelectedGroups
    {
        get { return (List<ChordGroup>)[.. CollectGroups().Where(grp => _selectedIds.Contains(grp.Id))]; }
    }

    public IReadOnlyList<ChordLink> SelectedLinks
    {
        get { return Links == null ? new List<ChordLink>() : (List<ChordLink>)[.. Links.Where(l => l != null && _selectedLinks.Contains(l)).Distinct()]; }
    }

    public bool IsGroupSelected(string id)
    {
        return id != null && _selectedIds.Contains(id);
    }

    public bool IsLinkSelected(ChordLink link)
    {
        return link != null && _selectedLinks.Contains(link);
    }

    public bool SelectGroup(string id)
    {
        if (string.IsNullOrEmpty(id) || SelectionMode == ChordSelectionMode.None || !CollectGroups().Any(grp => grp.Id == id))
        {
            return false;
        }

        ApplySelection(() =>
        {
            if (SelectionMode == ChordSelectionMode.Single)
            {
                _selectedIds.Clear();
                _selectedLinks.Clear();
            }

            _selectedIds.Add(id);
        });

        return IsGroupSelected(id);
    }

    public bool DeselectGroup(string id)
    {
        if (!IsGroupSelected(id))
        {
            return false;
        }

        ApplySelection(() => _selectedIds.Remove(id));
        return true;
    }

    public bool SelectLink(ChordLink link)
    {
        if (link == null || SelectionMode == ChordSelectionMode.None || Links == null || !Links.Contains(link))
        {
            return false;
        }

        ApplySelection(() =>
        {
            if (SelectionMode == ChordSelectionMode.Single)
            {
                _selectedIds.Clear();
                _selectedLinks.Clear();
            }

            _selectedLinks.Add(link);
        });

        return IsLinkSelected(link);
    }

    public bool DeselectLink(ChordLink link)
    {
        if (!IsLinkSelected(link))
        {
            return false;
        }

        ApplySelection(() => _selectedLinks.Remove(link));
        return true;
    }

    public void SelectAll()
    {
        if (SelectionMode != ChordSelectionMode.Multiple)
        {
            return;
        }

        ApplySelection(() =>
        {
            _selectedLinks.Clear();
            foreach (var group in CollectGroups())
            {
                _selectedIds.Add(group.Id);
            }
        });
    }

    public void ClearSelection()
    {
        ApplySelection(() =>
        {
            _selectedIds.Clear();
            _selectedLinks.Clear();
        });
    }

    public void Rotate(double degrees)
    {
        StartAngle = (StartAngle + degrees) % 360;
    }

    public void ResetRotation()
    {
        StartAngle = DefaultStartAngle;
    }

    public double GetGroupTotal(string id)
    {
        return id != null && _totals.TryGetValue(id, out var total) ? total : 0;
    }

    public Brush? GetGroupBrush(string id)
    {
        var index = _groups.FindIndex(grp => grp.Id == id);
        return index < 0 ? null : _brushes[index];
    }

    public IReadOnlyList<ChordLink> GetLinks(string id)
    {
        return (List<ChordLink>)[.. _ribbons
            .Where(r => _groups[r.Info.S].Id == id || _groups[r.Info.T].Id == id)
            .Select(r => r.Info.Link)];
    }

    public async Task ExportToPngAsync(IRandomAccessStream stream)
    {
        if (_canvas == null || _canvas.ActualWidth <= 0 || _canvas.ActualHeight <= 0)
        {
            throw new InvalidOperationException("The diagram has not been rendered yet.");
        }

        var bitmap = new RenderTargetBitmap();
        await bitmap.RenderAsync(_canvas);
        var pixels = await bitmap.GetPixelsAsync();

        var dpi = 96 * (XamlRoot?.RasterizationScale ?? 1.0);
        var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, stream);
        encoder.SetPixelData(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Premultiplied, (uint)bitmap.PixelWidth, (uint)bitmap.PixelHeight, dpi, dpi, pixels.ToArray());
        await encoder.FlushAsync();
    }

    private void RequestBuild()
    {
        if (_buildQueued)
        {
            return;
        }

        _buildQueued = true;

        if (!DispatcherQueue.TryEnqueue(() =>
        {
            _buildQueued = false;
            Build();
        }))
        {
            _buildQueued = false;
        }
    }

    private List<ChordGroup> CollectGroups()
    {
        var result = new List<ChordGroup>();
        var ids = new HashSet<string>();

        if (Groups != null)
        {
            foreach (var group in Groups)
            {
                if (group != null && !string.IsNullOrEmpty(group.Id) && ids.Add(group.Id))
                {
                    result.Add(group);
                }
            }
        }

        return result;
    }

    private static double TargetValueOf(ChordLink link)
    {
        return link.TargetValue is double target && double.IsFinite(target) && target > 0 ? target : link.Value;
    }

    private List<ChordLink> CollectLinks(Dictionary<string, double> totals)
    {
        var result = new List<ChordLink>();

        if (Links != null)
        {
            foreach (var link in Links)
            {
                if (link != null
                    && link.Source != null
                    && link.Target != null
                    && link.Source != link.Target
                    && double.IsFinite(link.Value)
                    && link.Value > 0
                    && totals.ContainsKey(link.Source)
                    && totals.ContainsKey(link.Target))
                {
                    totals[link.Source] += link.Value;
                    totals[link.Target] += TargetValueOf(link);
                    result.Add(link);
                }
            }
        }

        return result;
    }

    private List<ChordGroup> SortGroups(List<ChordGroup> groups, Dictionary<string, double> totals, Dictionary<string, int> categoryOrder)
    {
        return SortMode switch
        {
            ChordSortMode.ValueDescending => [.. groups.OrderByDescending(grp => totals[grp.Id])],
            ChordSortMode.ValueAscending => [.. groups.OrderBy(grp => totals[grp.Id])],
            ChordSortMode.LabelAscending => [.. groups.OrderBy(DisplayName, StringComparer.CurrentCultureIgnoreCase)],
            ChordSortMode.Category => [.. groups.OrderBy(grp => categoryOrder[grp.Category ?? string.Empty])],
            _ => groups
        };
    }

    private static bool SameCategory(ChordGroup a, ChordGroup b)
    {
        return string.Equals(a.Category ?? string.Empty, b.Category ?? string.Empty, StringComparison.OrdinalIgnoreCase);
    }

    private Brush GetPaletteBrush(int index)
    {
        return (Brush)GetValue(PaletteProperties[index % PaletteProperties.Length]) ?? Foreground;
    }

    private Brush ResolveBrush(ChordGroup group, int index, Dictionary<string, int> categoryOrder)
    {
        if (group.Fill != null)
        {
            return group.Fill;
        }

        if (ColorByCategory && !string.IsNullOrEmpty(group.Category))
        {
            return GetPaletteBrush(categoryOrder[group.Category]);
        }

        return GetPaletteBrush(index);
    }

    private void Build()
    {
        if (_canvas == null)
        {
            return;
        }

        _canvas.Children.Clear();
        _arcs.Clear();
        _ribbons.Clear();
        _extras.Clear();
        _labels.Clear();
        _tickTexts.Clear();
        _tickPaths.Clear();
        _groups = [];
        _brushes = [];
        _totals = [];
        _hoverGroup = -1;
        _hoverLink = null;
        _selectedIndices = [];
        _selectedInfos = [];

        var w = _canvas.ActualWidth;
        var h = _canvas.ActualHeight;
        if (w <= 0 || h <= 0)
        {
            return;
        }

        var groups = CollectGroups();
        if (groups.Count == 0)
        {
            if (_selectedIds.Count > 0 || _selectedLinks.Count > 0)
            {
                _selectedIds.Clear();
                _selectedLinks.Clear();
                SyncSelectionState();
            }

            return;
        }

        var categoryOrder = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var group in groups)
        {
            var category = group.Category ?? string.Empty;
            if (!categoryOrder.ContainsKey(category))
            {
                categoryOrder[category] = categoryOrder.Count;
            }
        }

        var totalsById = groups.ToDictionary(grp => grp.Id, grp => 0.0);
        var links = CollectLinks(totalsById);

        _totals = totalsById;
        _groups = SortGroups(groups, totalsById, categoryOrder);
        var n = _groups.Count;

        _brushes = new Brush[n];
        var index = new Dictionary<string, int>();
        for (var i = 0; i < n; i++)
        {
            index[_groups[i].Id] = i;
            _brushes[i] = ResolveBrush(_groups[i], i, categoryOrder);
        }

        var infos = links.Select(l => new LinkInfo
        {
            Link = l,
            S = index[l.Source],
            T = index[l.Target],
            SV = l.Value,
            TV = TargetValueOf(l)
        }).ToList();

        var totals = _groups.Select(grp => totalsById[grp.Id]).ToArray();

        var sum = totals.Sum();
        var weights = new double[n];
        if (sum > 0)
        {
            var min = sum * MinGroupShare;
            for (var i = 0; i < n; i++)
            {
                weights[i] = Math.Max(totals[i], min);
            }
        }
        else
        {
            Array.Fill(weights, 1.0);
        }

        var grand = weights.Sum();

        var gaps = new double[n];
        if (n > 1)
        {
            var basePadding = Math.Max(GroupPadding, 0);
            var categoryExtra = Math.Max(CategoryGap, 0);
            double totalGap = 0;
            for (var i = 0; i < n; i++)
            {
                var current = _groups[i];
                var following = _groups[(i + 1) % n];
                gaps[i] = current.GapAfter.HasValue
                    ? Math.Max(current.GapAfter.Value, 0)
                    : basePadding + (SameCategory(current, following) ? 0 : categoryExtra);
                totalGap += gaps[i];
            }

            if (totalGap > MaxTotalGap)
            {
                var factor = MaxTotalGap / totalGap;
                for (var i = 0; i < n; i++)
                {
                    gaps[i] *= factor;
                }
            }
        }

        var scale = (360 - gaps.Sum()) / grand;

        var starts = new double[n];
        var spans = new double[n];
        var angle = StartAngle + gaps[n - 1] / 2;
        for (var i = 0; i < n; i++)
        {
            starts[i] = angle;
            spans[i] = weights[i] * scale;
            angle += spans[i] + gaps[i];
        }

        var minSide = Math.Min(w, h);
        var labelMaxWidth = LabelOrientation switch
        {
            ChordLabelOrientation.Horizontal => Math.Max(w * 0.35 - 14, 24),
            ChordLabelOrientation.Radial => Math.Max(minSide * 0.22, 24),
            _ => Math.Max(minSide * 0.3, 24)
        };

        double maxLabelWidth = 0;
        double maxLabelHeight = 0;
        if (ShowLabels)
        {
            foreach (var group in _groups)
            {
                var label = new TextBlock
                {
                    Text = DisplayName(group),
                    FontSize = FontSize,
                    FontFamily = FontFamily,
                    Foreground = Foreground,
                    MaxWidth = labelMaxWidth,
                    TextWrapping = TextWrapping.NoWrap,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    IsHitTestVisible = false
                };
                label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                maxLabelWidth = Math.Max(maxLabelWidth, label.DesiredSize.Width);
                maxLabelHeight = Math.Max(maxLabelHeight, label.DesiredSize.Height);
                _labels.Add(label);
            }
        }

        double marginX = 8;
        double marginY = 8;
        if (ShowLabels)
        {
            switch (LabelOrientation)
            {
                case ChordLabelOrientation.Horizontal:
                    marginX = maxLabelWidth + 14;
                    marginY = maxLabelHeight / 2 + 14;
                    break;
                case ChordLabelOrientation.Radial:
                    marginX = marginY = maxLabelWidth + 10;
                    break;
                default:
                    marginX = marginY = maxLabelHeight + 10;
                    break;
            }
        }

        var tickFontSize = Math.Max(FontSize * 0.75, 8);
        double major = 0;
        double tickLabelWidth = 0;
        double tickLabelHeight = 0;
        double tickBand = 0;
        var ticks = ShowTicks && sum > 0;
        if (ticks)
        {
            major = TickInterval > 0 ? TickInterval : NiceInterval(14.0 / scale);
            if (sum / major > MaxTicks)
            {
                ticks = false;
            }
        }

        if (ticks)
        {
            var sample = CreateTickLabel(FormatValue(totals.Max()), tickFontSize);
            tickLabelWidth = sample.DesiredSize.Width;
            tickLabelHeight = sample.DesiredSize.Height;
            tickBand = TickLength + 2 + tickLabelHeight + 2;
        }

        var ringCount = 0;
        if (ShowRings)
        {
            foreach (var group in _groups)
            {
                ringCount = Math.Max(ringCount, group.RingValues?.Count ?? 0);
            }

            ringCount = Math.Min(ringCount, MaxRings);
        }

        var ringThickness = Math.Max(RingThickness, 1);
        var ringGap = Math.Max(RingGap, 0);
        var ringsExtent = ringCount * (ringThickness + ringGap);

        var hasBars = ShowBars && _groups.Any(grp => grp.BarValue.HasValue && double.IsFinite(grp.BarValue.Value) && grp.BarValue.Value > 0);
        var barMaxHeight = Math.Max(BarMaxHeight, 4);
        var barsExtent = hasBars ? barMaxHeight + 4 : 0;

        var outerExtent = tickBand + ringsExtent + barsExtent;
        var radius = Math.Min(w / 2 - marginX - outerExtent, h / 2 - marginY - outerExtent);
        if (radius < 40)
        {
            return;
        }

        var thickness = Math.Clamp(ArcThickness, 4, radius * 0.4);
        var r1 = radius;
        var r0 = radius - thickness;
        var ribbonRadius = Math.Max(r0 - Math.Max(RibbonGap, 0), 1);
        var curvature = Math.Clamp(LinkCurvature, 0, 1);
        var center = new Point(w / 2, h / 2);

        for (var gi = 0; gi < n; gi++)
        {
            var ends = new List<(LinkInfo Info, bool IsSource, int Key)>();
            foreach (var info in infos)
            {
                if (info.S == gi)
                {
                    ends.Add((info, true, (info.T - gi + n) % n));
                }
                else if (info.T == gi)
                {
                    ends.Add((info, false, (info.S - gi + n) % n));
                }
            }

            var position = starts[gi];
            foreach (var (linkInfo, isSource, _) in ends.OrderByDescending(x => x.Key))
            {
                var next = position + (isSource ? linkInfo.SV : linkInfo.TV) * scale;
                if (isSource)
                {
                    linkInfo.A0 = position;
                    linkInfo.A1 = next;
                }
                else
                {
                    linkInfo.B0 = position;
                    linkInfo.B1 = next;
                }

                position = next;
            }
        }

        var lineStyle = LinkStyle == ChordLinkStyle.Line;

        foreach (var info in infos)
        {
            var path = new Path
            {
                Opacity = RibbonOpacity,
                Tag = info
            };

            var brush = CreateRibbonBrush(info, center, ribbonRadius);
            if (lineStyle)
            {
                path.Data = CreateLine(center, ribbonRadius, info, curvature);
                path.Stroke = brush;
                path.StrokeThickness = Math.Max(LinkLineThickness, 0.5);
            }
            else
            {
                path.Data = CreateRibbon(center, ribbonRadius, info, curvature);
                path.Fill = brush;
            }

            var a = GroupName(info.S);
            var b = GroupName(info.T);
            var text = info.TV != info.SV
                ? $"{a} → {b}: {FormatValue(info.SV)} | {b} → {a}: {FormatValue(info.TV)}"
                : $"{a} ↔ {b}: {FormatValue(info.SV)}";
            AutomationProperties.SetName(path, text);
            if (ShowToolTips)
            {
                ToolTipService.SetToolTip(path, text);
            }

            path.PointerEntered += OnRibbonPointerEntered;
            path.PointerExited += OnRibbonPointerExited;
            path.Tapped += OnRibbonTapped;

            _ribbons.Add(new RibbonVisual { Path = path, Info = info });
            _canvas.Children.Add(path);
        }

        for (var i = 0; i < n; i++)
        {
            var path = new Path
            {
                Data = CreateSector(center, r0, r1, starts[i], spans[i]),
                Fill = _brushes[i],
                Tag = i
            };

            var text = $"{GroupName(i)}: {FormatValue(totals[i])}";
            AutomationProperties.SetName(path, text);
            if (ShowToolTips)
            {
                ToolTipService.SetToolTip(path, text);
            }

            path.PointerEntered += OnArcPointerEntered;
            path.PointerExited += OnArcPointerExited;
            path.Tapped += OnArcTapped;

            _arcs.Add(new ArcVisual { Path = path, Group = _groups[i], Index = i });
            _canvas.Children.Add(path);
        }

        if (ringCount > 0)
        {
            var ringMin = RingMinimum;
            var ringMax = RingMaximum;
            if (!(ringMax > ringMin))
            {
                var peak = _groups
                    .SelectMany(grp => grp.RingValues ?? Array.Empty<double?>())
                    .OfType<double>()
                    .Where(v => double.IsFinite(v))
                    .Select(v => Math.Abs(v))
                    .DefaultIfEmpty(0)
                    .Max();
                if (peak <= 0)
                {
                    peak = 1;
                }

                ringMin = -peak;
                ringMax = peak;
            }

            var ringBase = r1 + tickBand;
            for (var i = 0; i < n; i++)
            {
                var values = _groups[i].RingValues;
                if (values == null)
                {
                    continue;
                }

                for (var k = 0; k < Math.Min(ringCount, values.Count); k++)
                {
                    var inner = ringBase + ringGap + k * (ringThickness + ringGap);
                    var value = values[k];
                    Brush fill;
                    string text;

                    if (value is double ringValue && double.IsFinite(ringValue))
                    {
                        fill = new SolidColorBrush(RingColor(ringValue, ringMin, ringMax));
                        text = $"{GroupName(i)} · {k + 1}: {FormatValue(ringValue)}";
                    }
                    else
                    {
                        fill = RingEmptyBrush;
                        text = $"{GroupName(i)} · {k + 1}";
                    }

                    AddExtra(CreateSector(center, inner, inner + ringThickness, starts[i], spans[i]), fill, i, text);
                }
            }
        }

        if (hasBars)
        {
            var barMax = BarMaximum > 0
                ? BarMaximum
                : _groups.Select(grp => grp.BarValue).OfType<double>().Where(v => double.IsFinite(v)).DefaultIfEmpty(0).Max();

            if (barMax > 0)
            {
                var barBase = r1 + tickBand + ringsExtent + 4;
                for (var i = 0; i < n; i++)
                {
                    var value = _groups[i].BarValue;
                    if (!value.HasValue || !double.IsFinite(value.Value) || value.Value <= 0)
                    {
                        continue;
                    }

                    var height = Math.Max(1, Math.Min(value.Value / barMax, 1) * barMaxHeight);
                    AddExtra(CreateSector(center, barBase, barBase + height, starts[i], spans[i]), _brushes[i], i, $"{GroupName(i)}: {FormatValue(value.Value)}");
                }
            }
        }

        if (ticks)
        {
            AddTicks(center, r1, starts, totals, scale, major, tickFontSize, tickLabelWidth);
        }

        var labelRadius = r1 + outerExtent + 8;
        for (var i = 0; i < _labels.Count; i++)
        {
            var label = _labels[i];
            var mid = starts[i] + spans[i] / 2;
            var rad = mid * Math.PI / 180;
            var size = label.DesiredSize;

            switch (LabelOrientation)
            {
                case ChordLabelOrientation.Radial:
                    PlaceRotated(label, center, labelRadius + size.Width / 2, mid, Math.Cos(rad) >= 0 ? mid : mid + 180);
                    break;
                case ChordLabelOrientation.Tangential:
                    PlaceRotated(label, center, labelRadius + size.Height / 2, mid, TangentRotation(mid));
                    break;
                default:
                    var p = Polar(center, labelRadius, mid);
                    Canvas.SetLeft(label, p.X - size.Width / 2 + Math.Cos(rad) * size.Width / 2);
                    Canvas.SetTop(label, p.Y - size.Height / 2 + Math.Sin(rad) * size.Height / 2);
                    _canvas.Children.Add(label);
                    break;
            }
        }

        var pruned = _selectedIds.RemoveWhere(id => !index.ContainsKey(id)) > 0;
        var presentLinks = new HashSet<ChordLink>(infos.Select(x => x.Link));
        pruned |= _selectedLinks.RemoveWhere(l => !presentLinks.Contains(l)) > 0;

        RebuildSelectionIndices();
        if (pruned)
        {
            SyncSelectionState();
        }

        _focusIndex = Math.Min(_focusIndex, n - 1);
        ApplyHighlight();
    }

    private TextBlock CreateTickLabel(string text, double fontSize)
    {
        var label = new TextBlock
        {
            Text = text,
            FontSize = fontSize,
            FontFamily = FontFamily,
            Foreground = Foreground,
            Opacity = 0.8,
            TextWrapping = TextWrapping.NoWrap,
            IsHitTestVisible = false
        };
        label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        return label;
    }

    private void AddTicks(Point center, double r1, double[] starts, double[] totals, double scale, double major, double fontSize, double labelWidth)
    {
        var minorCount = Math.Clamp(MinorTickCount, 0, 9);
        var perMajor = minorCount + 1;
        var minorStep = major / perMajor;
        if (totals.Sum() / minorStep > MaxTicks)
        {
            perMajor = 1;
            minorStep = major;
        }

        var arcLength = major * scale * Math.PI / 180 * (r1 + TickLength);
        var labelEvery = arcLength > 0 ? Math.Max(1, (int)Math.Ceiling(labelWidth * 1.3 / arcLength)) : 1;

        var geometry = new PathGeometry();
        var texts = new List<(string Text, double Angle)>();

        for (var i = 0; i < totals.Length; i++)
        {
            var steps = (int)Math.Floor(totals[i] / minorStep + 1e-9);
            for (var k = 0; k <= steps; k++)
            {
                var value = k * minorStep;
                var tickAngle = starts[i] + value * scale;
                var isMajor = k % perMajor == 0;
                var length = isMajor ? TickLength : TickLength * 0.5;

                var figure = new PathFigure { StartPoint = Polar(center, r1, tickAngle), IsClosed = false };
                figure.Segments.Add(new LineSegment { Point = Polar(center, r1 + length, tickAngle) });
                geometry.Figures.Add(figure);

                if (isMajor && (k / perMajor) % labelEvery == 0)
                {
                    texts.Add((FormatValue(value), tickAngle));
                }
            }
        }

        var path = new Path
        {
            Data = geometry,
            Stroke = Foreground,
            StrokeThickness = 1,
            Opacity = 0.7,
            IsHitTestVisible = false
        };
        _tickPaths.Add(path);
        _canvas?.Children.Add(path);

        foreach (var (text, tickAngle) in texts)
        {
            var label = CreateTickLabel(text, fontSize);
            _tickTexts.Add(label);
            PlaceRotated(label, center, r1 + TickLength + 2 + label.DesiredSize.Height / 2, tickAngle, TangentRotation(tickAngle));
        }
    }

    private void PlaceRotated(TextBlock label, Point center, double radius, double angle, double rotation)
    {
        var p = Polar(center, radius, angle);
        var size = label.DesiredSize;
        Canvas.SetLeft(label, p.X - size.Width / 2);
        Canvas.SetTop(label, p.Y - size.Height / 2);
        label.RenderTransformOrigin = new Point(0.5, 0.5);
        label.RenderTransform = new RotateTransform { Angle = rotation };
        _canvas?.Children.Add(label);
    }

    private static double TangentRotation(double angle)
    {
        var rotation = angle + 90;
        if (Math.Sin(angle * Math.PI / 180) > 0)
        {
            rotation += 180;
        }

        return rotation;
    }

    private static double NiceInterval(double raw)
    {
        if (!(raw > 0) || double.IsInfinity(raw))
        {
            return 1;
        }

        var exponent = Math.Floor(Math.Log10(raw));
        var fraction = raw / Math.Pow(10, exponent);
        double nice = fraction <= 1.5 ? 1 : fraction <= 3.5 ? 2 : fraction <= 7.5 ? 5 : 10;
        return nice * Math.Pow(10, exponent);
    }

    private void AddExtra(Geometry data, Brush fill, int index, string tip)
    {
        var path = new Path
        {
            Data = data,
            Fill = fill,
            Tag = index
        };

        AutomationProperties.SetName(path, tip);
        if (ShowToolTips)
        {
            ToolTipService.SetToolTip(path, tip);
        }

        path.PointerEntered += OnArcPointerEntered;
        path.PointerExited += OnArcPointerExited;
        path.Tapped += OnArcTapped;

        _extras.Add(new ExtraVisual { Path = path, Index = index });
        _canvas?.Children.Add(path);
    }

    private Color RingColor(double value, double min, double max)
    {
        var t = Math.Clamp((value - min) / (max - min), 0, 1);
        var low = ToColor(RingLowBrush);
        var mid = ToColor(RingMidBrush);
        var high = ToColor(RingHighBrush);
        return t < 0.5
            ? Lerp(low, mid, t * 2)
            : Lerp(mid, high, (t - 0.5) * 2);
    }

    private static Color ToColor(Brush brush)
    {
        return brush switch
        {
            SolidColorBrush solid => solid.Color,
            GradientBrush { GradientStops.Count: > 0 } gradient => gradient.GradientStops[0].Color,
            _ => default
        };
    }

    private static Color Lerp(Color a, Color b, double t)
    {
        return Color.FromArgb(
            (byte)Math.Round(a.A + (b.A - a.A) * t),
            (byte)Math.Round(a.R + (b.R - a.R) * t),
            (byte)Math.Round(a.G + (b.G - a.G) * t),
            (byte)Math.Round(a.B + (b.B - a.B) * t));
    }

    private Brush CreateRibbonBrush(LinkInfo info, Point center, double radius)
    {
        if (info.Link.Fill != null)
        {
            return info.Link.Fill;
        }

        switch (RibbonColorMode)
        {
            case ChordRibbonColorMode.Source:
                return _brushes[info.S];
            case ChordRibbonColorMode.Target:
                return _brushes[info.T];
            default:
                if (_brushes[info.S] is SolidColorBrush sourceBrush && _brushes[info.T] is SolidColorBrush targetBrush)
                {
                    var gradient = new LinearGradientBrush
                    {
                        MappingMode = BrushMappingMode.Absolute,
                        StartPoint = Polar(center, radius, (info.A0 + info.A1) / 2),
                        EndPoint = Polar(center, radius, (info.B0 + info.B1) / 2)
                    };
                    gradient.GradientStops.Add(new GradientStop { Color = sourceBrush.Color, Offset = 0 });
                    gradient.GradientStops.Add(new GradientStop { Color = targetBrush.Color, Offset = 1 });
                    return gradient;
                }

                return _brushes[info.S];
        }
    }

    private string GroupName(int index)
    {
        return DisplayName(_groups[index]);
    }

    private static string DisplayName(ChordGroup group)
    {
        return string.IsNullOrEmpty(group.Label) ? group.Id : group.Label;
    }

    private string FormatValue(double value)
    {
        try
        {
            return value.ToString(string.IsNullOrEmpty(ValueFormat) ? "0.##" : ValueFormat, CultureInfo.CurrentCulture);
        }
        catch (FormatException)
        {
            return value.ToString(CultureInfo.CurrentCulture);
        }
    }

    private void RebuildSelectionIndices()
    {
        _selectedIndices = [];
        for (var i = 0; i < _groups.Count; i++)
        {
            if (_selectedIds.Contains(_groups[i].Id))
            {
                _selectedIndices.Add(i);
            }
        }

        _selectedInfos = [.. _ribbons.Where(r => _selectedLinks.Contains(r.Info.Link)).Select(r => r.Info)];
    }

    private void SyncSelectionState()
    {
        _updatingSelection = true;
        try
        {
            if (Groups != null)
            {
                var selectedGroups = SelectedGroups;
                SetValue(SelectedGroupProperty, selectedGroups.Count > 0 ? selectedGroups[0] : null);
            }

            if (Links != null)
            {
                var selectedLinks = SelectedLinks;
                SetValue(SelectedLinkProperty, selectedLinks.Count > 0 ? selectedLinks[0] : null);
            }
        }
        finally
        {
            _updatingSelection = false;
        }
    }

    private void EnforceSelectionMode()
    {
        switch (SelectionMode)
        {
            case ChordSelectionMode.None:
                _selectedIds.Clear();
                _selectedLinks.Clear();
                break;
            case ChordSelectionMode.Single:
                if (_selectedIds.Count + _selectedLinks.Count <= 1)
                {
                    break;
                }

                var keepId = _selectedIds.Count > 0 ? CollectGroups().Select(grp => grp.Id).FirstOrDefault(id => _selectedIds.Contains(id)) : null;
                var keepLink = keepId == null ? _selectedLinks.FirstOrDefault() : null;

                _selectedIds.Clear();
                _selectedLinks.Clear();

                if (keepId != null)
                {
                    _selectedIds.Add(keepId);
                }
                else if (keepLink != null)
                {
                    _selectedLinks.Add(keepLink);
                }

                break;
        }
    }

    private void ApplySelection(Action change)
    {
        var beforeIds = new HashSet<string>(_selectedIds);
        var beforeLinks = new HashSet<ChordLink>(_selectedLinks);

        change();
        EnforceSelectionMode();

        if (beforeIds.SetEquals(_selectedIds) && beforeLinks.SetEquals(_selectedLinks))
        {
            return;
        }

        RebuildSelectionIndices();
        SyncSelectionState();
        ApplyHighlight();

        var lookup = CollectGroups().ToDictionary(grp => grp.Id);
        var addedGroups = _selectedIds.Where(id => !beforeIds.Contains(id) && lookup.ContainsKey(id)).Select(id => lookup[id]).ToList();
        var removedGroups = beforeIds.Where(id => !_selectedIds.Contains(id) && lookup.ContainsKey(id)).Select(id => lookup[id]).ToList();
        var addedLinks = _selectedLinks.Where(l => !beforeLinks.Contains(l)).ToList();
        var removedLinks = beforeLinks.Where(l => !_selectedLinks.Contains(l)).ToList();

        SelectionChanged?.Invoke(this, new ChordSelectionChangedEventArgs(SelectedGroups, SelectedLinks, addedGroups, removedGroups, addedLinks, removedLinks));
    }

    private void ToggleGroupSelection(string id)
    {
        if (SelectionMode == ChordSelectionMode.None)
        {
            return;
        }

        ApplySelection(() =>
        {
            if (_selectedIds.Remove(id))
            {
                return;
            }

            if (SelectionMode == ChordSelectionMode.Single)
            {
                _selectedIds.Clear();
                _selectedLinks.Clear();
            }

            _selectedIds.Add(id);
        });
    }

    private void ToggleLinkSelection(ChordLink link)
    {
        if (SelectionMode == ChordSelectionMode.None)
        {
            return;
        }

        ApplySelection(() =>
        {
            if (_selectedLinks.Remove(link))
            {
                return;
            }

            if (SelectionMode == ChordSelectionMode.Single)
            {
                _selectedIds.Clear();
                _selectedLinks.Clear();
            }

            _selectedLinks.Add(link);
        });
    }

    private void ApplyHighlight()
    {
        ApplySelectionVisuals();

        var focusGroups = new HashSet<int>(_selectedIndices);
        var focusLinks = new HashSet<LinkInfo>(_selectedInfos);

        if (_hoverGroup >= 0)
        {
            focusGroups.Add(_hoverGroup);
        }

        if (_hoverLink != null)
        {
            focusLinks.Add(_hoverLink);
        }

        if (_focusIndex >= 0 && _focusIndex < _groups.Count)
        {
            focusGroups.Add(_focusIndex);
        }

        if (focusGroups.Count == 0 && focusLinks.Count == 0 && !string.IsNullOrEmpty(HighlightedCategory))
        {
            for (var i = 0; i < _groups.Count; i++)
            {
                if (string.Equals(_groups[i].Category, HighlightedCategory, StringComparison.OrdinalIgnoreCase))
                {
                    focusGroups.Add(i);
                }
            }
        }

        if (focusGroups.Count == 0 && focusLinks.Count == 0)
        {
            foreach (var ribbon in _ribbons)
            {
                ribbon.Path.Opacity = RibbonOpacity;
            }

            foreach (var arc in _arcs)
            {
                arc.Path.Opacity = 1;
            }

            foreach (var extra in _extras)
            {
                extra.Path.Opacity = 1;
            }

            return;
        }

        var linked = new HashSet<int>(focusGroups);

        foreach (var ribbon in _ribbons)
        {
            var direct = focusLinks.Contains(ribbon.Info);
            var connected = focusGroups.Contains(ribbon.Info.S) || focusGroups.Contains(ribbon.Info.T);

            if (direct || connected)
            {
                linked.Add(ribbon.Info.S);
                linked.Add(ribbon.Info.T);
            }

            ribbon.Path.Opacity = direct ? HighlightedLinkRibbon : connected ? HighlightedRibbon : DimmedRibbon;
        }

        foreach (var arc in _arcs)
        {
            arc.Path.Opacity = linked.Contains(arc.Index) ? 1 : DimmedArc;
        }

        foreach (var extra in _extras)
        {
            extra.Path.Opacity = linked.Contains(extra.Index) ? 1 : DimmedArc;
        }
    }

    private void ApplySelectionVisuals()
    {
        foreach (var arc in _arcs)
        {
            var selected = _selectedIndices.Contains(arc.Index);
            arc.Path.Stroke = selected ? Foreground : null;
            arc.Path.StrokeThickness = selected ? 2 : 0;
        }

        foreach (var ribbon in _ribbons)
        {
            var selected = _selectedInfos.Contains(ribbon.Info);
            if (ribbon.Path.Fill == null)
            {
                var thickness = Math.Max(LinkLineThickness, 0.5);
                ribbon.Path.StrokeThickness = selected ? thickness * 2 : thickness;
            }
            else
            {
                ribbon.Path.Stroke = selected ? Foreground : null;
                ribbon.Path.StrokeThickness = selected ? 1.5 : 0;
            }
        }
    }

    private void OnRibbonPointerEntered(object sender, PointerRoutedEventArgs e)
    {
        if (!IsEnabled)
        {
            return;
        }

        _hoverLink = (LinkInfo)((Path)sender).Tag;
        ApplyHighlight();
        LinkHovered?.Invoke(this, _hoverLink.Link);
    }

    private void OnRibbonPointerExited(object sender, PointerRoutedEventArgs e)
    {
        _hoverLink = null;
        ApplyHighlight();
        LinkHovered?.Invoke(this, null);
    }

    private void OnArcPointerEntered(object sender, PointerRoutedEventArgs e)
    {
        if (!IsEnabled)
        {
            return;
        }

        _hoverGroup = (int)((Path)sender).Tag;
        ApplyHighlight();
        GroupHovered?.Invoke(this, _groups[_hoverGroup]);
    }

    private void OnArcPointerExited(object sender, PointerRoutedEventArgs e)
    {
        _hoverGroup = -1;
        ApplyHighlight();
        GroupHovered?.Invoke(this, null);
    }

    private void OnRibbonTapped(object sender, TappedRoutedEventArgs e)
    {
        if (!IsEnabled)
        {
            return;
        }

        var info = (LinkInfo)((Path)sender).Tag;
        ToggleLinkSelection(info.Link);
        LinkInvoked?.Invoke(this, info.Link);
    }

    private void OnArcTapped(object sender, TappedRoutedEventArgs e)
    {
        if (!IsEnabled)
        {
            return;
        }

        var index = (int)((Path)sender).Tag;
        var group = _groups[index];

        ToggleGroupSelection(group.Id);
        GroupInvoked?.Invoke(this, group);
    }

    private static Point BezierControl(Point a, Point b, Point c, double k)
    {
        var mx = (a.X + b.X) / 2;
        var my = (a.Y + b.Y) / 2;
        return new Point(mx + (c.X - mx) * k, my + (c.Y - my) * k);
    }

    private static PathGeometry CreateRibbon(Point c, double r, LinkInfo info, double curvature)
    {
        var s0 = Polar(c, r, info.A0);
        var s1 = Polar(c, r, info.A1);
        var t0 = Polar(c, r, info.B0);
        var t1 = Polar(c, r, info.B1);

        var figure = new PathFigure { StartPoint = s0, IsClosed = true };
        figure.Segments.Add(new ArcSegment
        {
            Point = s1,
            Size = new Size(r, r),
            SweepDirection = SweepDirection.Clockwise,
            IsLargeArc = info.A1 - info.A0 > 180
        });
        figure.Segments.Add(new QuadraticBezierSegment { Point1 = BezierControl(s1, t0, c, curvature), Point2 = t0 });
        figure.Segments.Add(new ArcSegment
        {
            Point = t1,
            Size = new Size(r, r),
            SweepDirection = SweepDirection.Clockwise,
            IsLargeArc = info.B1 - info.B0 > 180
        });
        figure.Segments.Add(new QuadraticBezierSegment { Point1 = BezierControl(t1, s0, c, curvature), Point2 = s0 });

        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);
        return geometry;
    }

    private static PathGeometry CreateLine(Point c, double r, LinkInfo info, double curvature)
    {
        var a = Polar(c, r, (info.A0 + info.A1) / 2);
        var b = Polar(c, r, (info.B0 + info.B1) / 2);

        var figure = new PathFigure { StartPoint = a, IsClosed = false };
        figure.Segments.Add(new QuadraticBezierSegment { Point1 = BezierControl(a, b, c, curvature), Point2 = b });

        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);
        return geometry;
    }

    private static PathGeometry CreateSector(Point c, double r0, double r1, double start, double sweep)
    {
        sweep = Math.Clamp(sweep, 0.5, 359.99);
        r1 = Math.Max(r1, 1);
        var large = sweep > 180;

        var figure = new PathFigure { StartPoint = Polar(c, r1, start), IsClosed = true };
        figure.Segments.Add(new ArcSegment
        {
            Point = Polar(c, r1, start + sweep),
            Size = new Size(r1, r1),
            SweepDirection = SweepDirection.Clockwise,
            IsLargeArc = large
        });
        figure.Segments.Add(new LineSegment { Point = Polar(c, r0, start + sweep) });

        if (r0 > 0.5)
        {
            figure.Segments.Add(new ArcSegment
            {
                Point = Polar(c, r0, start),
                Size = new Size(r0, r0),
                SweepDirection = SweepDirection.Counterclockwise,
                IsLargeArc = large
            });
        }

        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);
        return geometry;
    }

    private static Point Polar(Point c, double r, double degrees)
    {
        var rad = degrees * Math.PI / 180;
        return new Point(c.X + r * Math.Cos(rad), c.Y + r * Math.Sin(rad));
    }
}
