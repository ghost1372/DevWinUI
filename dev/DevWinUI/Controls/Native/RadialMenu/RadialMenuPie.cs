using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Shapes;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows.Input;
using Windows.System;
using Windows.UI.Core;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace DevWinUI;

[TemplatePart(Name = PartCanvas, Type = typeof(Canvas))]
public sealed partial class RadialMenuPie : ContentControl
{
    private const string PartCanvas = "PART_Canvas";
    private const string IconFont = "Segoe Fluent Icons, Segoe MDL2 Assets";
    private const string BackGlyph = "\uE72B";
    private const string ChevronGlyph = "\uE76C";
    private const int OuterIndex = 1000;
    private const double DisabledOpacity = 0.5;
    private const double GestureThreshold = 8;
    private const double NavSize = 28;
    private const double NavGap = 10;
    private const string ForwardGlyph = "\uE72A";

    private enum Hit
    {
        Outside,
        Gap,
        Center,
        NavPrev,
        NavNext,
        Slice
    }

    private sealed partial class Slice
    {
        public required RadialMenuItem Item;
        public Path? Highlight;
        public Action<bool>? Style;
    }

    private sealed partial class Ring
    {
        public required IList<RadialMenuItem> Items;
        public int ParentIndex = -1;
        public double R0;
        public double R1;
        public double Begin;
        public double[] Offsets = [];
        public Canvas? Host;
        public readonly List<Slice> Slices = [];

        public double SliceBegin(int i)
        {
            return Begin + Offsets[i];
        }

        public double SliceSpan(int i)
        {
            return Offsets[i + 1] - Offsets[i];
        }

        public double SliceCenter(int i)
        {
            return SliceBegin(i) + SliceSpan(i) / 2;
        }
    }

    private readonly List<Ring> _rings = [];
    private readonly List<(RadialMenuItem Item, ICommand? Command)> _observed = [];
    private readonly FontFamily _iconFont = new(IconFont);
    private readonly Canvas _layer = new() { IsHitTestVisible = false };
    private readonly Rectangle _backdrop = new() { IsHitTestVisible = false, Opacity = 0 };
    private readonly Ellipse?[] _navFill = new Ellipse?[2];
    private readonly TextBlock?[] _navGlyphs = new TextBlock?[2];

    private Ring? _outer;
    private Canvas? _canvas;
    private Ellipse? _centerHighlight;
    private TextBlock? _centerLabel;
    private TextBlock? _centerGlyph;
    private Storyboard? _storyboard;
    private Storyboard? _ringStoryboard;
    private Point _anchor;
    private Point _center;
    private Point _lastPointer;
    private Point? _gestureOrigin;
    private double _r0;
    private double _r1;
    private int _hoverRing = -1;
    private int _hover = -1;
    private bool _hoverCenter;
    private bool _shown;
    private bool _pendingOpen;
    private bool _usingPointer;
    private bool _rebuildQueued;
    private bool _silent;
    private Path? _indicator;
    private Ring? _indicatorRing;
    private StackPanel? _centerPanel;
    private TextBlock? _centerCaption;
    private TextBlock? _centerSub;
    private Rect _navPrev;
    private Rect _navNext;
    private int _hoverNav = -1;
    private bool _navVisible;

    public RadialMenuPie()
    {
        DefaultStyleKey = typeof(RadialMenuPie);

        AddHandler(PointerPressedEvent, new PointerEventHandler(OnRootPointerPressed), true);
        AddHandler(RightTappedEvent, new RightTappedEventHandler(OnRootRightTapped), true);
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        IsEnabledChanged += OnIsEnabledChanged;

        Items = [];
        OuterItems = [];
    }

    public event EventHandler<RadialMenuItem>? ItemInvoked;
    public event EventHandler? CenterInvoked;
    public event EventHandler? Opened;
    public event EventHandler? Closed;
    public event EventHandler<RadialMenuItem>? SelectionChanged;

    private bool ReplaceMode
    {
        get { return Layout == RadialMenuLayout.Nodes || SubmenuMode == RadialMenuSubmenuMode.Replace; }
    }

    private int FirstVisible
    {
        get { return ReplaceMode ? Math.Max(_rings.Count - 1, 0) : 0; }
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        if (_canvas != null)
        {
            _canvas.PointerMoved -= OnCanvasPointerMoved;
            _canvas.PointerPressed -= OnCanvasPointerPressed;
            _canvas.PointerReleased -= OnCanvasPointerReleased;
            _canvas.PointerExited -= OnCanvasPointerExited;
            _canvas.SizeChanged -= OnCanvasSizeChanged;
            _canvas.Children.Remove(_backdrop);
            _canvas.Children.Remove(_layer);
        }

        _canvas = GetTemplateChild(PartCanvas) as Canvas;

        if (_canvas != null)
        {
            _canvas.Children.Add(_backdrop);
            _canvas.Children.Add(_layer);
            _canvas.PointerMoved += OnCanvasPointerMoved;
            _canvas.PointerPressed += OnCanvasPointerPressed;
            _canvas.PointerReleased += OnCanvasPointerReleased;
            _canvas.PointerExited += OnCanvasPointerExited;
            _canvas.SizeChanged += OnCanvasSizeChanged;
        }

        UpdateVisualState(false);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        AttachCollections();
        RestorePersistent();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        DetachCollections();
        Dismiss(false);
    }

    private void OnIsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (IsEnabled)
        {
            RestorePersistent();
        }
        else
        {
            Dismiss(false);
        }
    }

    private void RestorePersistent()
    {
        if (IsPersistent && IsLoaded && IsEnabled && !_shown)
        {
            Open(CanvasCenter());
        }
    }

    private void AttachCollections()
    {
        DetachCollections();
        Items.CollectionChanged += OnItemsCollectionChanged;
        OuterItems.CollectionChanged += OnOuterItemsCollectionChanged;
    }

    private void DetachCollections()
    {
        Items.CollectionChanged -= OnItemsCollectionChanged;
        OuterItems.CollectionChanged -= OnOuterItemsCollectionChanged;
    }

    private void UpdateVisualState(bool useTransitions)
    {
        VisualStateManager.GoToState(this, _shown ? "Open" : "Closed", useTransitions);
    }

    protected override void OnKeyDown(KeyRoutedEventArgs e)
    {
        base.OnKeyDown(e);

        if (!_shown)
        {
            var shift = InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Shift).HasFlag(CoreVirtualKeyStates.Down);
            if (e.Key == VirtualKey.Application || (shift && e.Key == VirtualKey.F10))
            {
                _usingPointer = false;
                Open(CanvasCenter());
                e.Handled = _shown;
            }

            return;
        }

        _usingPointer = false;

        if (TryShortcut(e.Key))
        {
            e.Handled = true;
            return;
        }

        switch (e.Key)
        {
            case VirtualKey.Escape:
            case VirtualKey.Back:
                CenterAction();
                e.Handled = true;
                break;
            case VirtualKey.Left:
            case VirtualKey.Up:
                MoveHover(-1);
                e.Handled = true;
                break;
            case VirtualKey.Right:
            case VirtualKey.Down:
                MoveHover(1);
                e.Handled = true;
                break;
            case VirtualKey.Home:
                SetHover(-1, -1, false);
                MoveHover(1);
                e.Handled = true;
                break;
            case VirtualKey.End:
                SetHover(-1, -1, false);
                MoveHover(-1);
                e.Handled = true;
                break;
            case VirtualKey.Enter:
            case VirtualKey.Space:
                var ring = RingAt(_hoverRing);
                if (ring != null && _hover >= 0 && _hover < ring.Slices.Count)
                {
                    Invoke(_hoverRing, ring.Slices[_hover].Item);
                }
                else if (_hoverCenter)
                {
                    CenterAction();
                }

                e.Handled = true;
                break;
        }
    }

    protected override void OnLostFocus(RoutedEventArgs e)
    {
        base.OnLostFocus(e);

        if (_shown && !IsPersistent)
        {
            Close();
        }
    }

    public void Open(Point position)
    {
        _anchor = position;

        if (!IsEnabled || Items.Count == 0)
        {
            _pendingOpen = false;
            SetIsOpen(false);
            return;
        }

        if (_canvas == null || _canvas.ActualWidth <= 0 || _canvas.ActualHeight <= 0)
        {
            _pendingOpen = true;
            return;
        }

        _pendingOpen = false;
        var raise = !_shown;
        _shown = true;
        _rings.Clear();
        _rings.Add(new Ring { Items = Items });

        UpdateGeometry();
        BuildMenu();
        UpdateVisualState(false);
        _backdrop.Opacity = 1;
        SetIsOpen(true);
        AnimateLayer(0.75, 1, 0, 1, 140, null);

        if (!IsPersistent)
        {
            Focus(_usingPointer ? FocusState.Pointer : FocusState.Keyboard);
        }

        if (raise)
        {
            Opened?.Invoke(this, EventArgs.Empty);
        }
    }

    public void Close()
    {
        Dismiss(IsAnimationEnabled);
    }

    public void Expand(params RadialMenuItem[] path)
    {
        if (!_shown)
        {
            return;
        }

        if (_rings.Count > 1)
        {
            _rings.RemoveRange(1, _rings.Count - 1);
        }

        foreach (var item in path)
        {
            var ring = _rings[^1];
            var index = ring.Items.IndexOf(item);
            if (index < 0 || item.Children.Count == 0)
            {
                break;
            }

            _rings.Add(new Ring { Items = item.Children, ParentIndex = index });
        }

        BuildMenu();
    }

    private void Dismiss(bool animate)
    {
        var wasShown = _shown;

        _pendingOpen = false;
        _shown = false;
        _hoverRing = -1;
        _hover = -1;
        _hoverCenter = false;
        _hoverNav = -1;
        _gestureOrigin = null;
        _rings.Clear();
        _outer = null;
        UnobserveItems();
        SetIsOpen(false);

        UpdateVisualState(false);

        if (!wasShown)
        {
            ClearLayer();
            return;
        }

        _backdrop.Opacity = 0;

        if (animate && _layer.Children.Count > 0)
        {
            AnimateLayer(1, 0.9, 1, 0, 100, ClearLayer);
        }
        else
        {
            ClearLayer();
        }

        Closed?.Invoke(this, EventArgs.Empty);
    }

    private void ClearLayer()
    {
        if (_shown)
        {
            return;
        }

        _storyboard?.Stop();
        _ringStoryboard?.Stop();
        _centerHighlight = null;
        _centerLabel = null;
        _centerGlyph = null;
        _centerCaption = null;
        _centerSub = null;
        _centerPanel = null;
        _indicator = null;
        _indicatorRing = null;
        _navFill[0] = null;
        _navFill[1] = null;
        _navGlyphs[0] = null;
        _navGlyphs[1] = null;
        _navVisible = false;

        _layer.Children.Clear();
        _layer.Opacity = 1;
        _layer.RenderTransform = null;
    }

    private void SetIsOpen(bool value)
    {
        if (IsOpen == value)
        {
            return;
        }

        _silent = true;
        IsOpen = value;
        _silent = false;
    }

    private Point CanvasCenter()
    {
        return _canvas == null ? new Point(0, 0) : new Point(_canvas.ActualWidth / 2, _canvas.ActualHeight / 2);
    }

    private Ring? RingAt(int index)
    {
        if (index == OuterIndex)
        {
            return _outer;
        }

        return index >= 0 && index < _rings.Count ? _rings[index] : null;
    }

    private void RefreshLayout()
    {
        if (_shown)
        {
            Rebuild();
        }
    }

    private void OnItemsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (!_shown)
        {
            return;
        }

        if (Items.Count == 0)
        {
            Dismiss(false);
            return;
        }

        if (_rings.Count > 1)
        {
            _rings.RemoveRange(1, _rings.Count - 1);
        }

        QueueRebuild();
    }

    private void OnOuterItemsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        QueueRebuild();
    }

    private void OnCanvasSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (_shown)
        {
            Rebuild();
        }
        else if (_pendingOpen)
        {
            Open(CanvasCenter());
        }
    }

    private void ObserveItems(IEnumerable<RadialMenuItem> items)
    {
        UnobserveItems();

        foreach (var item in items)
        {
            var command = item.Command;
            item.PropertyChanged += OnItemPropertyChanged;
            command?.CanExecuteChanged += OnItemCommandChanged;

            _observed.Add((item, command));
        }
    }

    private void UnobserveItems()
    {
        foreach (var (item, command) in _observed)
        {
            item.PropertyChanged -= OnItemPropertyChanged;
            command?.CanExecuteChanged -= OnItemCommandChanged;
        }

        _observed.Clear();
    }

    private void OnItemPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        QueueRebuild();
    }

    private void OnItemCommandChanged(object? sender, EventArgs e)
    {
        QueueRebuild();
    }

    private void QueueRebuild()
    {
        if (!_shown || _rebuildQueued)
        {
            return;
        }

        _rebuildQueued = true;
        DispatcherQueue.TryEnqueue(() =>
        {
            _rebuildQueued = false;
            if (_shown)
            {
                Rebuild();
            }
        });
    }

    private bool PruneRings()
    {
        if (_rings.Count == 0 || _rings[0].Items.Count == 0)
        {
            return false;
        }

        for (var k = 1; k < _rings.Count; k++)
        {
            var ring = _rings[k];
            var parent = _rings[k - 1];

            if (ring.ParentIndex < 0
                || ring.ParentIndex >= parent.Items.Count
                || !ReferenceEquals(parent.Items[ring.ParentIndex].Children, ring.Items)
                || ring.Items.Count == 0)
            {
                _rings.RemoveRange(k, _rings.Count - k);
                break;
            }
        }

        return true;
    }

    private void Rebuild()
    {
        if (!_shown || _canvas == null || _canvas.ActualWidth <= 0 || _canvas.ActualHeight <= 0 || !PruneRings())
        {
            Dismiss(false);
            return;
        }

        var hoverRing = _hoverRing;
        var hover = _hover;
        var center = _hoverCenter;
        var nav = _hoverNav;

        UpdateGeometry();
        BuildMenu();

        var ring = RingAt(hoverRing);
        if (ring != null && hover >= 0 && hover < ring.Slices.Count && IsItemEnabled(ring.Slices[hover].Item))
        {
            SetHover(hoverRing, hover, false);
        }
        else if (center)
        {
            SetHover(-1, -1, true);
        }
        else if (nav >= 0)
        {
            SetHover(-1, -1, false, nav);
        }
    }

    private static int Depth(IEnumerable<RadialMenuItem> items)
    {
        var depth = 0;

        foreach (var item in items)
        {
            if (item.Children.Count > 0)
            {
                depth = Math.Max(depth, 1 + Depth(item.Children));
            }
        }

        return depth;
    }

    private void UpdateGeometry()
    {
        if (_canvas == null)
        {
            return;
        }

        var w = _canvas.ActualWidth;
        var h = _canvas.ActualHeight;

        var nodes = Layout == RadialMenuLayout.Nodes;
        var cap = Math.Min(w, h) / 2 - (nodes ? NodeSize / 2 + 4 : 0);

        _r1 = Math.Max(Math.Min(OuterRadius, cap), 24);
        _r0 = Math.Min(Math.Max(InnerRadius, 0), _r1 * 0.6);

        var extent = _r1;
        if (nodes)
        {
            extent += NodeSize / 2;
        }
        else
        {
            if (!ReplaceMode)
            {
                extent += Depth(Items) * (RingSpacing + RingThickness);
            }

            if (OuterItems.Count > 0)
            {
                extent += OuterSpacing + OuterThickness;
            }
        }

        var reach = Math.Min(extent, Math.Min(w, h) / 2);
        _center = new Point(
            w > reach * 2 ? Math.Clamp(_anchor.X, reach, w - reach) : w / 2,
            h > reach * 2 ? Math.Clamp(_anchor.Y, reach, h - reach) : h / 2);
    }

    private static double WeightOf(RadialMenuItem item)
    {
        return Math.Max(item.Weight, 0.01);
    }

    private static double WeightSum(IList<RadialMenuItem> items)
    {
        double sum = 0;
        foreach (var item in items)
        {
            sum += WeightOf(item);
        }

        return sum;
    }

    private static void SetOffsets(Ring ring, double total)
    {
        var n = ring.Items.Count;
        var sum = Math.Max(WeightSum(ring.Items), 0.01);
        ring.Offsets = new double[n + 1];

        double acc = 0;
        for (var i = 0; i < n; i++)
        {
            acc += WeightOf(ring.Items[i]);
            ring.Offsets[i + 1] = total * acc / sum;
        }
    }

    private void LayoutRings()
    {
        var sweep = Math.Clamp(SweepAngle, 1, 360);

        for (var k = 0; k < _rings.Count; k++)
        {
            var ring = _rings[k];

            if (k == 0 || ReplaceMode)
            {
                ring.R0 = _r0;
                ring.R1 = _r1;
                SetOffsets(ring, sweep);
                ring.Begin = StartAngle - ring.SliceSpan(0) / 2;
            }
            else
            {
                var parent = _rings[k - 1];
                var unit = Math.Min(parent.SliceSpan(ring.ParentIndex), Math.Max(SubmenuSliceAngle, 5));
                var total = Math.Min(unit * WeightSum(ring.Items), 360);

                SetOffsets(ring, total);
                ring.Begin = parent.SliceCenter(ring.ParentIndex) - total / 2;
                ring.R0 = parent.R1 + RingSpacing;
                ring.R1 = ring.R0 + RingThickness;
            }
        }

        if (_outer != null)
        {
            _outer.R0 = _r1 + OuterSpacing;
            _outer.R1 = _outer.R0 + OuterThickness;
            SetOffsets(_outer, 360);
            _outer.Begin = OuterStartAngle;
        }
    }

    private static bool IsItemEnabled(RadialMenuItem item)
    {
        return !item.IsSpacer && item.IsEnabled && (item.Command == null || item.Command.CanExecute(item));
    }

    private Brush? GetContrastBrush(Brush? background)
    {
        Color color;

        if (background is SolidColorBrush solid)
        {
            color = solid.Color;
        }
        else if (background is GradientBrush gradient && gradient.GradientStops.Count > 0)
        {
            double r = 0;
            double g = 0;
            double b = 0;
            double a = 0;

            foreach (var stop in gradient.GradientStops)
            {
                r += stop.Color.R;
                g += stop.Color.G;
                b += stop.Color.B;
                a += stop.Color.A;
            }

            var count = gradient.GradientStops.Count;
            color = Color.FromArgb((byte)(a / count), (byte)(r / count), (byte)(g / count), (byte)(b / count));
        }
        else
        {
            return null;
        }

        if (color.A < 128)
        {
            return null;
        }

        var luminance = (0.299 * color.R + 0.587 * color.G + 0.114 * color.B) / 255;
        return luminance > 0.6 ? ContrastDarkBrush : ContrastLightBrush;
    }

    private Brush? GetItemForeground(RadialMenuItem item)
    {
        if (item.Foreground != null)
        {
            return item.Foreground;
        }

        return item.Fill != null ? GetContrastBrush(item.Fill) ?? Foreground : Foreground;
    }

    private Brush? GetCenterForeground()
    {
        return CenterForeground ?? GetContrastBrush(CenterBrush ?? SliceBrush) ?? Foreground;
    }

    private Brush? GetArrowBrush(RadialMenuItem item)
    {
        return GetContrastBrush(item.RimFill ?? RimBrush) ?? Foreground;
    }

    private ScalarTransition? CreateTransition(int milliseconds)
    {
        return IsAnimationEnabled ? new ScalarTransition { Duration = TimeSpan.FromMilliseconds(milliseconds) } : null;
    }

    private double HighlightOpacity(int ring, int slice)
    {
        if (_hoverRing == ring && _hover == slice)
        {
            return HoverOpacity;
        }

        var expanded = !ReplaceMode
            && ring != OuterIndex
            && ring + 1 < _rings.Count
            && _rings[ring + 1].ParentIndex == slice;

        return expanded ? HoverOpacity : 0;
    }

    private bool IsActive(int ring, int slice)
    {
        if (_hoverRing == ring && _hover == slice)
        {
            return true;
        }

        var target = RingAt(ring);
        if (Layout == RadialMenuLayout.Nodes && target != null && slice >= 0 && slice < target.Items.Count)
        {
            return target.Items[slice].IsChecked || (ring == 0 && slice == SelectedIndex);
        }

        return false;
    }

    private void ApplyHighlight(int ring, int slice)
    {
        var target = RingAt(ring);
        if (target == null || slice < 0 || slice >= target.Slices.Count)
        {
            return;
        }

        var entry = target.Slices[slice];

        entry.Highlight?.Opacity = HighlightOpacity(ring, slice);

        entry.Style?.Invoke(IsActive(ring, slice));
    }

    private void BuildMenu()
    {
        if (_canvas == null)
        {
            return;
        }

        _layer.Children.Clear();
        _hoverRing = -1;
        _hover = -1;
        _hoverCenter = false;
        _hoverNav = -1;
        _indicator = null;
        _indicatorRing = null;

        _outer = Layout == RadialMenuLayout.Pie && OuterItems.Count > 0 ? new Ring { Items = OuterItems } : null;
        LayoutRings();

        var first = FirstVisible;
        var observed = _rings.Skip(first).SelectMany(r => r.Items).ToList();
        if (_outer != null)
        {
            observed.AddRange(_outer.Items);
        }

        ObserveItems(observed);

        _backdrop.Width = _canvas.ActualWidth;
        _backdrop.Height = _canvas.ActualHeight;
        _backdrop.Fill = BackdropBrush;
        _backdrop.OpacityTransition = CreateTransition(140);

        for (var k = first; k < _rings.Count; k++)
        {
            if (Layout == RadialMenuLayout.Nodes)
            {
                BuildNodes(_rings[k], k);
            }
            else
            {
                BuildRing(_rings[k], k);
            }
        }

        if (_outer != null)
        {
            BuildRing(_outer, OuterIndex);
        }

        BuildCenter();

        for (var k = first; k < _rings.Count - 1; k++)
        {
            ApplyHighlight(k, _rings[k + 1].ParentIndex);
        }
    }

    private void BuildRing(Ring ring, int k)
    {
        ring.Slices.Clear();
        var host = new Canvas { IsHitTestVisible = false };
        ring.Host = host;
        _layer.Children.Add(host);

        var n = ring.Items.Count;
        var band = ring.R1 - ring.R0;
        var rim = k == OuterIndex ? 0 : Math.Clamp(RimThickness, 0, band * 0.8);
        var inner = band - rim;
        var mid = ring.R0 + inner / 2;
        var ringBrush = k == 0 || k == OuterIndex ? SliceBrush : SubmenuBrush ?? SliceBrush;

        for (var i = 0; i < n; i++)
        {
            var item = ring.Items[i];
            var spacer = item.IsSpacer;
            var enabled = IsItemEnabled(item);
            var opacity = spacer || enabled ? 1 : DisabledOpacity;
            var span = ring.SliceSpan(i);
            var angle = ring.SliceCenter(i);
            var gap = n == 1 ? 0 : Math.Max(SliceSpacing, 0);
            var start = ring.SliceBegin(i);
            var sw = span;
            var chord = 2 * mid * Math.Sin(Math.Min(sw, 180) * Math.PI / 360);
            var labelWidth = Math.Max(Math.Min(inner * 1.2, chord * 0.95), 28);

            var fill = item.Fill ?? ringBrush;
            var foreground = GetItemForeground(item);
            var glyphBrush = item.GlyphForeground ?? foreground;

            host.Children.Add(new Path
            {
                Data = CreateSector(_center, ring.R0, ring.R1, start, sw, gap),
                Fill = fill,
                Stroke = SliceStroke,
                StrokeThickness = SliceStroke == null ? 0 : SliceStrokeThickness,
                Opacity = opacity,
                IsHitTestVisible = false
            });

            if (rim > 0 && !spacer)
            {
                var rimFill = item.RimFill ?? RimBrush ?? ringBrush;
                host.Children.Add(new Path
                {
                    Data = CreateSector(_center, ring.R1 - rim, ring.R1, start, sw, gap),
                    Fill = rimFill,
                    Opacity = opacity,
                    IsHitTestVisible = false
                });

                if (ShowRimArrows)
                {
                    AddRimArrow(host, ring.R1 - rim / 2, angle, GetArrowBrush(item), opacity);
                }
            }

            var highlight = new Path
            {
                Data = CreateSector(_center, ring.R0, ring.R1, start, sw, gap),
                Fill = HoverBrush,
                Opacity = 0,
                OpacityTransition = CreateTransition(100),
                IsHitTestVisible = false
            };
            host.Children.Add(highlight);
            ring.Slices.Add(new Slice { Item = item, Highlight = highlight });

            if (spacer)
            {
                continue;
            }

            if (item.IsChecked)
            {
                host.Children.Add(new Path
                {
                    Data = CreateArc(_center, ring.R1 - rim - 2, start, sw),
                    Stroke = SelectionBrush ?? HoverBrush,
                    StrokeThickness = 4,
                    IsHitTestVisible = false
                });
            }

            var content = CreateContent(item, inner, labelWidth, foreground, glyphBrush);
            if (content != null)
            {
                content.Opacity = opacity;
                content.IsHitTestVisible = false;
                content.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                var p = Polar(_center, mid, angle);
                Canvas.SetLeft(content, p.X - content.DesiredSize.Width / 2);
                Canvas.SetTop(content, p.Y - content.DesiredSize.Height / 2);
                host.Children.Add(content);
            }

            if (k != OuterIndex && item.Children.Count > 0 && !(rim > 0 && ShowRimArrows))
            {
                var chevron = new TextBlock
                {
                    Text = ChevronGlyph,
                    FontFamily = _iconFont,
                    FontSize = 10,
                    Foreground = foreground,
                    Opacity = enabled ? 0.7 : DisabledOpacity,
                    IsHitTestVisible = false
                };

                chevron.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                var cw = chevron.DesiredSize.Width;
                var ch = chevron.DesiredSize.Height;
                var cp = Polar(_center, ring.R1 - rim - 9, angle);
                chevron.RenderTransform = new RotateTransform { Angle = angle, CenterX = cw / 2, CenterY = ch / 2 };
                Canvas.SetLeft(chevron, cp.X - cw / 2);
                Canvas.SetTop(chevron, cp.Y - ch / 2);
                host.Children.Add(chevron);
            }
        }
    }

    private void AddRimArrow(Canvas host, double radius, double angle, Brush? brush, double opacity)
    {
        var rad = angle * Math.PI / 180;
        var ux = Math.Cos(rad);
        var uy = Math.Sin(rad);

        Point P(double r, double t)
        {
            return new Point(_center.X + ux * r - uy * t, _center.Y + uy * r + ux * t);
        }

        var triangle = new Polygon { Fill = brush, Opacity = opacity, IsHitTestVisible = false };
        triangle.Points.Add(P(radius + 4, 0));
        triangle.Points.Add(P(radius - 4, -5));
        triangle.Points.Add(P(radius - 4, 5));
        host.Children.Add(triangle);
    }

    private void BuildCenter()
    {
        _centerHighlight = null;
        _centerLabel = null;
        _centerGlyph = null;
        _centerCaption = null;
        _centerSub = null;
        _centerPanel = null;
        _navFill[0] = null;
        _navFill[1] = null;
        _navGlyphs[0] = null;
        _navGlyphs[1] = null;
        _navVisible = false;

        if (_r0 <= 12)
        {
            return;
        }

        var dr = _r0 - 4;
        var foreground = GetCenterForeground();

        var disc = new Ellipse
        {
            Width = dr * 2,
            Height = dr * 2,
            Fill = CenterBrush ?? SliceBrush,
            Stroke = CenterStroke,
            StrokeThickness = CenterStroke == null ? 0 : CenterStrokeThickness,
            IsHitTestVisible = false
        };
        Canvas.SetLeft(disc, _center.X - dr);
        Canvas.SetTop(disc, _center.Y - dr);
        _layer.Children.Add(disc);

        _centerHighlight = new Ellipse
        {
            Width = dr * 2,
            Height = dr * 2,
            Fill = HoverBrush,
            Opacity = 0,
            OpacityTransition = CreateTransition(100),
            IsHitTestVisible = false
        };
        Canvas.SetLeft(_centerHighlight, _center.X - dr);
        Canvas.SetTop(_centerHighlight, _center.Y - dr);
        _layer.Children.Add(_centerHighlight);

        if (CenterContent != null)
        {
            CenterContent.IsHitTestVisible = false;
            _layer.Children.Add(CenterContent);

            if (CenterContent is FrameworkElement content)
            {
                CenterElement(content, double.PositiveInfinity);
            }
        }

        var textWidth = Math.Max((_r0 - 8) * 2 * 0.92, 20);

        _centerCaption = new TextBlock
        {
            FontFamily = FontFamily,
            FontSize = Math.Max(FontSize - 5, 8),
            CharacterSpacing = 200,
            Foreground = foreground,
            Opacity = 0.6,
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
            MaxWidth = textWidth,
            IsHitTestVisible = false
        };

        _centerLabel = new TextBlock
        {
            FontFamily = FontFamily,
            FontSize = Math.Max(FontSize - 2, 8),
            FontWeight = FontWeight,
            Foreground = foreground,
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
            MaxWidth = textWidth,
            IsHitTestVisible = false
        };

        _centerSub = new TextBlock
        {
            FontFamily = FontFamily,
            FontSize = Math.Max(FontSize - 3, 8),
            Foreground = foreground,
            Opacity = 0.75,
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
            MaxWidth = textWidth,
            IsHitTestVisible = false
        };

        _centerPanel = new StackPanel { Spacing = 3, IsHitTestVisible = false };
        _centerPanel.Children.Add(_centerCaption);
        _centerPanel.Children.Add(_centerLabel);
        _centerPanel.Children.Add(_centerSub);
        _layer.Children.Add(_centerPanel);

        if (ShowCenterNav && _r0 >= 44)
        {
            for (var i = 0; i < 2; i++)
            {
                var fill = new Ellipse
                {
                    Width = NavSize,
                    Height = NavSize,
                    Fill = foreground,
                    Opacity = 0.12,
                    OpacityTransition = CreateTransition(100),
                    IsHitTestVisible = false
                };

                var arrow = new TextBlock
                {
                    Text = i == 0 ? BackGlyph : ForwardGlyph,
                    FontFamily = _iconFont,
                    FontSize = 12,
                    Foreground = foreground,
                    IsHitTestVisible = false
                };

                _layer.Children.Add(fill);
                _layer.Children.Add(arrow);
                _navFill[i] = fill;
                _navGlyphs[i] = arrow;
            }
        }

        _centerGlyph = new TextBlock
        {
            FontFamily = _iconFont,
            FontSize = Math.Clamp(_r0 * 0.55, 16, 30),
            Foreground = foreground,
            IsHitTestVisible = false
        };
        _layer.Children.Add(_centerGlyph);

        UpdateCenter();
    }

    private FrameworkElement? CreateContent(RadialMenuItem item, double thickness, double labelWidth, Brush? foreground, Brush? glyphBrush)
    {
        var hasImage = item.ImageSource != null;
        var hasGlyph = !string.IsNullOrEmpty(item.Glyph);
        var hasIcon = hasImage || hasGlyph;
        var hasLabel = !string.IsNullOrEmpty(item.Label);
        var showLabel = !hasIcon || ShowLabels;
        var stacked = showLabel && hasLabel && hasIcon;

        FrameworkElement? icon = null;
        TextBlock? label = null;

        if (hasImage)
        {
            var size = Math.Clamp(thickness * (stacked ? 0.32 : 0.45), 20, 40);
            var host = new Grid
            {
                Width = size,
                Height = size,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            host.Children.Add(new Image { Source = item.ImageSource, Stretch = Stretch.Uniform });
            icon = host;
        }
        else if (hasGlyph)
        {
            icon = new TextBlock
            {
                Text = item.Glyph,
                Foreground = glyphBrush,
                FontFamily = item.GlyphFontFamily ?? _iconFont,
                FontSize = Math.Clamp(thickness * (stacked ? 0.3 : 0.4), 14, 28),
                TextAlignment = TextAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center
            };
        }

        if (showLabel && (hasLabel || !hasIcon))
        {
            label = new TextBlock
            {
                Text = item.Label ?? string.Empty,
                Foreground = foreground,
                FontSize = Math.Max(FontSize - (hasIcon ? 3 : 2), 8),
                FontWeight = FontWeight,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                TextTrimming = TextTrimming.CharacterEllipsis,
                MaxLines = 2,
                MaxWidth = labelWidth
            };
        }

        if (icon != null && label != null)
        {
            var panel = new StackPanel { Spacing = 2 };
            panel.Children.Add(LabelAboveIcon ? label : icon);
            panel.Children.Add(LabelAboveIcon ? icon : label);
            return panel;
        }

        return icon ?? label;
    }

    private Storyboard? AnimateElement(UIElement target, double fromScale, double toScale, double fromOpacity, double toOpacity, int milliseconds, Action? completed)
    {
        var scale = new ScaleTransform { CenterX = _center.X, CenterY = _center.Y, ScaleX = toScale, ScaleY = toScale };
        target.RenderTransform = scale;
        target.Opacity = toOpacity;

        if (!IsAnimationEnabled)
        {
            completed?.Invoke();
            return null;
        }

        var storyboard = new Storyboard();
        AddAnimation(storyboard, scale, "ScaleX", fromScale, toScale, milliseconds);
        AddAnimation(storyboard, scale, "ScaleY", fromScale, toScale, milliseconds);
        AddAnimation(storyboard, target, "Opacity", fromOpacity, toOpacity, milliseconds);

        if (completed != null)
        {
            storyboard.Completed += (s, e) => completed();
        }

        storyboard.Begin();
        return storyboard;
    }

    private void AnimateLayer(double fromScale, double toScale, double fromOpacity, double toOpacity, int milliseconds, Action? completed)
    {
        _storyboard?.Stop();
        _storyboard = AnimateElement(_layer, fromScale, toScale, fromOpacity, toOpacity, milliseconds, completed);
    }

    private void AnimateLastRing()
    {
        _ringStoryboard?.Stop();

        var host = _rings[^1].Host;
        if (host != null)
        {
            _ringStoryboard = AnimateElement(host, 0.9, 1, 0, 1, 120, null);
        }
    }

    private static void AddAnimation(Storyboard storyboard, DependencyObject target, string property, double from, double to, int milliseconds)
    {
        var animation = new DoubleAnimation
        {
            From = from,
            To = to,
            Duration = new Duration(TimeSpan.FromMilliseconds(milliseconds)),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        Storyboard.SetTarget(animation, target);
        Storyboard.SetTargetProperty(animation, property);
        storyboard.Children.Add(animation);
    }

    private void OnRootPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (_shown || _canvas == null || e.Pointer.PointerDeviceType == PointerDeviceType.Touch)
        {
            return;
        }

        var point = e.GetCurrentPoint(_canvas);
        if (!point.Properties.IsRightButtonPressed)
        {
            return;
        }

        _usingPointer = true;
        _lastPointer = point.Position;
        Open(point.Position);

        if (_shown)
        {
            _gestureOrigin = point.Position;
            _canvas.CapturePointer(e.Pointer);
            UpdateHover(point.Position);
        }
    }

    private void OnRootRightTapped(object sender, RightTappedRoutedEventArgs e)
    {
        if (_shown || _canvas == null || e.PointerDeviceType != PointerDeviceType.Touch)
        {
            return;
        }

        var position = e.GetPosition(_canvas);
        _usingPointer = true;
        _lastPointer = position;
        Open(position);

        if (_shown)
        {
            e.Handled = true;
        }
    }

    private void OnCanvasPointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (!_shown || _canvas == null)
        {
            return;
        }

        _usingPointer = true;
        _lastPointer = e.GetCurrentPoint(_canvas).Position;
        UpdateHover(_lastPointer);
    }

    private void OnCanvasPointerExited(object sender, PointerRoutedEventArgs e)
    {
        if (_shown && _gestureOrigin == null && _usingPointer)
        {
            SetHover(-1, -1, false);
        }
    }

    private void OnCanvasPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (!_shown || _canvas == null)
        {
            return;
        }

        _usingPointer = true;
        _lastPointer = e.GetCurrentPoint(_canvas).Position;
        Focus(FocusState.Pointer);
        PerformHit(_lastPointer, false);
        e.Handled = true;
    }

    private void OnCanvasPointerReleased(object sender, PointerRoutedEventArgs e)
    {
        _canvas?.ReleasePointerCapture(e.Pointer);

        var origin = _gestureOrigin;
        _gestureOrigin = null;

        if (!_shown || origin == null || _canvas == null)
        {
            return;
        }

        var point = e.GetCurrentPoint(_canvas);
        if (point.Properties.PointerUpdateKind != PointerUpdateKind.RightButtonReleased)
        {
            return;
        }

        var dx = point.Position.X - origin.Value.X;
        var dy = point.Position.Y - origin.Value.Y;
        if (dx * dx + dy * dy < GestureThreshold * GestureThreshold)
        {
            return;
        }

        PerformHit(point.Position, true);
    }

    private void PerformHit(Point position, bool fromRelease)
    {
        var hit = HitTest(position, out var ring, out var index);

        if (hit == Hit.Slice)
        {
            var item = RingAt(ring)!.Slices[index].Item;
            if (IsItemEnabled(item))
            {
                Invoke(ring, item);
            }
        }
        else if (hit == Hit.Outside)
        {
            if (!IsPersistent)
            {
                Close();
            }
        }
        else if (hit == Hit.Center && !fromRelease)
        {
            CenterAction();
        }
        else if (hit == Hit.NavPrev && !fromRelease)
        {
            StepSelection(-1);
        }
        else if (hit == Hit.NavNext && !fromRelease)
        {
            StepSelection(1);
        }
    }

    private void CenterAction()
    {
        if (_rings.Count > 1)
        {
            GoBack();
            return;
        }

        CenterInvoked?.Invoke(this, EventArgs.Empty);

        if (!IsPersistent)
        {
            Close();
        }
    }

    private void Invoke(int ring, RadialMenuItem item)
    {
        if (ring != OuterIndex && item.Children.Count > 0)
        {
            Enter(ring, item);
            return;
        }

        if (item.IsCheckable)
        {
            item.IsChecked = !item.IsChecked;
        }

        if (SelectOnInvoke && ring == 0)
        {
            var selected = Items.IndexOf(item);
            if (selected >= 0)
            {
                SetSelected(selected);
            }
        }

        if (!IsPersistent)
        {
            Close();
        }
        else if (CollapseOnInvoke && _rings.Count > 1)
        {
            Collapse();
        }

        ItemInvoked?.Invoke(this, item);

        if (item.Command != null && item.Command.CanExecute(item))
        {
            item.Command.Execute(item);
        }
    }

    private void Enter(int ring, RadialMenuItem item)
    {
        var index = _rings[ring].Items.IndexOf(item);
        var collapse = ring + 1 < _rings.Count && _rings[ring + 1].ParentIndex == index;

        if (ring + 1 < _rings.Count)
        {
            _rings.RemoveRange(ring + 1, _rings.Count - ring - 1);
        }

        if (!collapse)
        {
            _rings.Add(new Ring { Items = item.Children, ParentIndex = index });
        }

        BuildMenu();

        if (collapse)
        {
            RestoreHover(index);
            return;
        }

        if (!ReplaceMode)
        {
            AnimateLastRing();
        }
        else
        {
            AnimateLayer(0.88, 1, 0, 1, 120, null);
        }

        RestoreHover(-1);
    }

    private void Collapse()
    {
        var parent = _rings[1].ParentIndex;
        _rings.RemoveRange(1, _rings.Count - 1);
        BuildMenu();

        if (ReplaceMode)
        {
            AnimateLayer(1.12, 1, 0, 1, 120, null);
        }

        RestoreHover(parent);
    }

    private void GoBack()
    {
        if (_rings.Count <= 1)
        {
            return;
        }

        var previous = _rings[^1].ParentIndex;
        _rings.RemoveAt(_rings.Count - 1);
        BuildMenu();

        if (ReplaceMode)
        {
            AnimateLayer(1.12, 1, 0, 1, 120, null);
        }

        RestoreHover(previous);
    }

    private void RestoreHover(int preferred)
    {
        if (_usingPointer)
        {
            UpdateHover(_lastPointer);
            return;
        }

        var ring = _rings.Count - 1;
        if (preferred >= 0 && preferred < _rings[ring].Slices.Count && IsItemEnabled(_rings[ring].Slices[preferred].Item))
        {
            SetHover(ring, preferred, false);
        }
        else
        {
            MoveHover(1);
        }
    }

    private static int FindSlice(Ring ring, double dx, double dy)
    {
        var angle = Math.Atan2(dy, dx) * 180 / Math.PI - ring.Begin;
        angle = ((angle % 360) + 360) % 360;

        for (var i = 0; i < ring.Slices.Count && i + 1 < ring.Offsets.Length; i++)
        {
            if (angle >= ring.Offsets[i] && angle < ring.Offsets[i + 1])
            {
                return i;
            }
        }

        return -1;
    }

    private Hit HitTest(Point p, out int ringIndex, out int index)
    {
        ringIndex = -1;
        index = -1;

        if (_rings.Count == 0)
        {
            return Hit.Outside;
        }

        var dx = p.X - _center.X;
        var dy = p.Y - _center.Y;
        var distance = Math.Sqrt(dx * dx + dy * dy);

        if (distance < _r0)
        {
            if (_navVisible)
            {
                if (_navPrev.Contains(p))
                {
                    return Hit.NavPrev;
                }

                if (_navNext.Contains(p))
                {
                    return Hit.NavNext;
                }
            }

            return Hit.Center;
        }

        for (var k = FirstVisible; k < _rings.Count; k++)
        {
            var ring = _rings[k];
            if (distance < ring.R0 || distance > ring.R1)
            {
                continue;
            }

            var i = FindSlice(ring, dx, dy);
            if (i < 0)
            {
                return Hit.Outside;
            }

            ringIndex = k;
            index = i;
            return Hit.Slice;
        }

        if (_outer != null && distance >= _outer.R0 && distance <= _outer.R1)
        {
            var i = FindSlice(_outer, dx, dy);
            if (i < 0)
            {
                return Hit.Outside;
            }

            ringIndex = OuterIndex;
            index = i;
            return Hit.Slice;
        }

        var reach = _outer != null ? _outer.R1 : _rings[^1].R1;
        return distance < reach ? Hit.Gap : Hit.Outside;
    }

    private void UpdateHover(Point p)
    {
        var hit = HitTest(p, out var ring, out var index);

        if (hit == Hit.Slice && IsItemEnabled(RingAt(ring)!.Slices[index].Item))
        {
            SetHover(ring, index, false);
        }
        else
        {
            SetHover(-1, -1, hit == Hit.Center, hit == Hit.NavPrev ? 0 : hit == Hit.NavNext ? 1 : -1);
        }
    }

    private void MoveHover(int step)
    {
        var ringIndex = _hoverRing >= 0 && _hover >= 0 ? _hoverRing : _rings.Count - 1;
        var ring = RingAt(ringIndex);
        if (ring == null || ring.Slices.Count == 0)
        {
            return;
        }

        var n = ring.Slices.Count;
        var index = _hoverRing == ringIndex ? _hover : -1;

        for (var i = 0; i < n; i++)
        {
            index = index < 0 ? (step > 0 ? 0 : n - 1) : ((index + step) % n + n) % n;
            if (IsItemEnabled(ring.Slices[index].Item))
            {
                SetHover(ringIndex, index, false);
                return;
            }
        }
    }

    private void SetHover(int ring, int slice, bool center, int nav = -1)
    {
        if (slice < 0)
        {
            ring = -1;
        }

        if (ring == _hoverRing && slice == _hover && center == _hoverCenter && nav == _hoverNav)
        {
            return;
        }

        var oldRing = _hoverRing;
        var oldSlice = _hover;

        _hoverRing = ring;
        _hover = slice;
        _hoverCenter = center;
        _hoverNav = nav;

        ApplyHighlight(oldRing, oldSlice);
        ApplyHighlight(_hoverRing, _hover);
        UpdateIndicator();
        UpdateCenter();
    }

    private void UpdateCenter()
    {
        if (_centerLabel == null
            || _centerCaption == null
            || _centerSub == null
            || _centerGlyph == null
            || _centerPanel == null
            || _centerHighlight == null)
        {
            return;
        }

        var caption = CenterCaption ?? string.Empty;
        var label = string.Empty;
        var sub = string.Empty;
        var glyph = string.Empty;

        var ring = RingAt(_hoverRing);
        if (CenterShowsLabels && ring != null && _hover >= 0 && _hover < ring.Slices.Count)
        {
            var hovered = ring.Slices[_hover].Item;
            label = hovered.Label ?? string.Empty;
            sub = hovered.Description ?? string.Empty;
        }

        if (label.Length == 0)
        {
            sub = string.Empty;

            var selected = SelectedIndex >= 0 && SelectedIndex < Items.Count ? Items[SelectedIndex] : null;

            if (_rings.Count > 1)
            {
                glyph = BackGlyph;
            }
            else if (CenterShowsLabels && selected != null && !selected.IsSpacer && !string.IsNullOrEmpty(selected.Label))
            {
                label = selected.Label;
                sub = selected.Description ?? string.Empty;
            }
            else if (!string.IsNullOrEmpty(CenterText))
            {
                label = CenterText;
            }
            else if (!string.IsNullOrEmpty(CenterGlyph))
            {
                glyph = CenterGlyph;
            }
        }

        var centerForeground = GetCenterForeground();
        _centerCaption.Foreground = centerForeground;
        _centerLabel.Foreground = centerForeground;
        _centerSub.Foreground = centerForeground;
        _centerGlyph.Foreground = centerForeground;

        _centerCaption.Text = caption;
        _centerCaption.Visibility = caption.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        _centerLabel.Text = label;
        _centerLabel.Visibility = label.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        _centerLabel.FontSize = CenterTitleSize > 0 ? CenterTitleSize : Math.Max(FontSize - 2, 8);
        _centerSub.Text = sub;
        _centerSub.Visibility = sub.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        _centerGlyph.Text = glyph;
        _centerGlyph.Visibility = glyph.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        _centerHighlight.Opacity = _hoverCenter ? HoverOpacity : 0;

        CenterContent?.Visibility = label.Length > 0 ? Visibility.Collapsed : Visibility.Visible;

        var navOn = _navFill[0] != null && _rings.Count == 1;
        var hasText = caption.Length + label.Length + sub.Length > 0;

        _centerPanel.Visibility = hasText ? Visibility.Visible : Visibility.Collapsed;
        _centerPanel.Measure(new Size(_centerLabel.MaxWidth, double.PositiveInfinity));

        var panelWidth = hasText ? _centerPanel.DesiredSize.Width : 0;
        var panelHeight = hasText ? _centerPanel.DesiredSize.Height : 0;
        var total = panelHeight + (navOn ? (panelHeight > 0 ? 8 : 0) + NavSize : 0);
        var top = _center.Y - total / 2;

        Canvas.SetLeft(_centerPanel, _center.X - panelWidth / 2);
        Canvas.SetTop(_centerPanel, top);

        _navVisible = navOn;

        for (var i = 0; i < 2; i++)
        {
            var fill = _navFill[i];
            var glyphText = _navGlyphs[i];
            if (fill == null || glyphText == null)
            {
                continue;
            }

            var visibility = navOn ? Visibility.Visible : Visibility.Collapsed;
            fill.Visibility = visibility;
            glyphText.Visibility = visibility;
        }

        if (navOn)
        {
            var navTop = top + total - NavSize;
            _navPrev = new Rect(_center.X - NavGap / 2 - NavSize, navTop, NavSize, NavSize);
            _navNext = new Rect(_center.X + NavGap / 2, navTop, NavSize, NavSize);
            PlaceNav(0, _navPrev);
            PlaceNav(1, _navNext);
        }

        CenterElement(_centerGlyph, double.PositiveInfinity);
    }

    private void PlaceNav(int index, Rect rect)
    {
        var fill = _navFill[index];
        var arrow = _navGlyphs[index];
        if (fill == null || arrow == null)
        {
            return;
        }

        fill.Opacity = _hoverNav == index ? 0.3 : 0.12;
        Canvas.SetLeft(fill, rect.X);
        Canvas.SetTop(fill, rect.Y);

        arrow.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        Canvas.SetLeft(arrow, rect.X + (rect.Width - arrow.DesiredSize.Width) / 2);
        Canvas.SetTop(arrow, rect.Y + (rect.Height - arrow.DesiredSize.Height) / 2);
    }

    private void CenterElement(FrameworkElement element, double maxWidth)
    {
        element.Measure(new Size(maxWidth, double.PositiveInfinity));
        Canvas.SetLeft(element, _center.X - element.DesiredSize.Width / 2);
        Canvas.SetTop(element, _center.Y - element.DesiredSize.Height / 2);
    }

    private void StepSelection(int step)
    {
        var count = Items.Count;
        var index = SelectedIndex;

        for (var i = 0; i < count; i++)
        {
            index = index < 0 ? (step > 0 ? 0 : count - 1) : ((index + step) % count + count) % count;
            if (IsItemEnabled(Items[index]))
            {
                SetSelected(index);
                return;
            }
        }
    }

    private void SetSelected(int index)
    {
        SelectedIndex = index;

        if (index >= 0 && index < Items.Count)
        {
            SelectionChanged?.Invoke(this, Items[index]);
        }
    }

    private static string? KeyToText(VirtualKey key)
    {
        var code = (int)key;

        if (code >= (int)VirtualKey.A && code <= (int)VirtualKey.Z)
        {
            return ((char)code).ToString();
        }

        if (code >= (int)VirtualKey.Number0 && code <= (int)VirtualKey.Number9)
        {
            return ((char)code).ToString();
        }

        if (code >= (int)VirtualKey.NumberPad0 && code <= (int)VirtualKey.NumberPad9)
        {
            return ((char)('0' + code - (int)VirtualKey.NumberPad0)).ToString();
        }

        return null;
    }

    private bool TryShortcut(VirtualKey key)
    {
        var text = KeyToText(key);
        if (text == null || _rings.Count == 0)
        {
            return false;
        }

        var ringIndex = _rings.Count - 1;

        foreach (var item in _rings[ringIndex].Items)
        {
            if (!string.IsNullOrEmpty(item.Shortcut)
                && string.Equals(item.Shortcut, text, StringComparison.OrdinalIgnoreCase)
                && IsItemEnabled(item))
            {
                Invoke(ringIndex, item);
                return true;
            }
        }

        return false;
    }

    private Shape MakeNodeShape(double width, double height)
    {
        if (NodeShape == RadialMenuNodeShape.Circle)
        {
            return new Ellipse { Width = width, Height = height, IsHitTestVisible = false };
        }

        var radius = NodeShape == RadialMenuNodeShape.Pill ? height / 2 : Math.Min(NodeCornerRadius, Math.Min(width, height) / 2);
        return new Rectangle { Width = width, Height = height, RadiusX = radius, RadiusY = radius, IsHitTestVisible = false };
    }

    private void AddTrack(Canvas host, double radius)
    {
        var track = new Ellipse
        {
            Width = radius * 2,
            Height = radius * 2,
            Stroke = TrackBrush ?? Foreground,
            StrokeThickness = TrackThickness,
            Opacity = TrackBrush == null ? 0.2 : 1,
            IsHitTestVisible = false
        };

        if (TrackDashArray != null && TrackDashArray.Count > 0)
        {
            var dashes = new DoubleCollection();
            foreach (var dash in TrackDashArray)
            {
                dashes.Add(dash);
            }

            track.StrokeDashArray = dashes;
        }

        Canvas.SetLeft(track, _center.X - radius);
        Canvas.SetTop(track, _center.Y - radius);
        host.Children.Add(track);
    }

    private void UpdateIndicator()
    {
        if (_indicator == null || _indicatorRing == null)
        {
            return;
        }

        var slice = -1;

        if (_hover >= 0 && ReferenceEquals(RingAt(_hoverRing), _indicatorRing))
        {
            slice = _hover;
        }
        else if (_rings.Count > 0
            && ReferenceEquals(_indicatorRing, _rings[0])
            && SelectedIndex >= 0
            && SelectedIndex < _indicatorRing.Items.Count
            && !_indicatorRing.Items[SelectedIndex].IsSpacer)
        {
            slice = SelectedIndex;
        }

        if (slice < 0 || slice + 1 >= _indicatorRing.Offsets.Length || IndicatorStyle == RadialMenuIndicator.None)
        {
            _indicator.Opacity = 0;
            return;
        }

        var angle = _indicatorRing.SliceCenter(slice);
        var width = Math.Clamp(IndicatorAngle, 1, 359);

        _indicator.Data = IndicatorStyle == RadialMenuIndicator.Arc
            ? CreateSector(_center, _r1 - IndicatorThickness / 2, _r1 + IndicatorThickness / 2, angle - width / 2, width)
            : CreateSector(_center, _r0, _r1, angle - width / 2, width);
        _indicator.Opacity = IndicatorBrush == null ? HoverOpacity : 1;
    }

    private void BuildNodes(Ring ring, int k)
    {
        ring.Slices.Clear();
        var host = new Canvas { IsHitTestVisible = false };
        ring.Host = host;
        _layer.Children.Add(host);

        var trackR = _r1;
        var reach = trackR;
        var pillShape = NodeShape == RadialMenuNodeShape.Pill;

        if (TrackThickness > 0)
        {
            AddTrack(host, trackR);

            if (SecondaryTrackRadius > 0)
            {
                AddTrack(host, SecondaryTrackRadius);
            }
        }

        _indicator = new Path
        {
            Fill = IndicatorBrush ?? HoverBrush,
            Opacity = 0,
            OpacityTransition = CreateTransition(100),
            IsHitTestVisible = false
        };
        _indicatorRing = ring;
        host.Children.Add(_indicator);

        void Extend(double left, double top, double width, double height)
        {
            var corners = new[]
            {
                new Point(left, top),
                new Point(left + width, top),
                new Point(left, top + height),
                new Point(left + width, top + height)
            };

            foreach (var corner in corners)
            {
                var dx = corner.X - _center.X;
                var dy = corner.Y - _center.Y;
                reach = Math.Max(reach, Math.Sqrt(dx * dx + dy * dy));
            }
        }

        for (var i = 0; i < ring.Items.Count; i++)
        {
            var item = ring.Items[i];
            var slice = new Slice { Item = item };
            ring.Slices.Add(slice);

            if (item.IsSpacer)
            {
                continue;
            }

            var enabled = IsItemEnabled(item);
            var angle = ring.SliceCenter(i);
            var rad = angle * Math.PI / 180;
            var ux = Math.Cos(rad);
            var uy = Math.Sin(rad);
            var p = Polar(_center, trackR, angle);

            var group = new Canvas { Opacity = enabled ? 1 : DisabledOpacity, IsHitTestVisible = false };
            host.Children.Add(group);

            var hasLabel = !string.IsNullOrEmpty(item.Label);
            var showNode = item.ShowNode;
            var outside = hasLabel && !pillShape && LabelPlacement == RadialMenuLabelPlacement.Outside;
            var hasImage = item.ImageSource != null;
            var hasGlyph = !string.IsNullOrEmpty(item.Glyph);
            var hasIcon = hasImage || hasGlyph;
            var labelInside = showNode && hasLabel && (pillShape || (!outside && (!hasIcon || ShowLabels)));

            var nodeFill = item.Fill ?? NodeBrush ?? SliceBrush;
            var activeFill = NodeSelectedBrush ?? SelectionBrush ?? HoverBrush ?? nodeFill;
            var baseFg = GetItemForeground(item);
            var glyphFg = item.GlyphForeground ?? baseFg;
            var activeFg = NodeSelectedForeground ?? GetContrastBrush(activeFill) ?? baseFg;

            var texts = new List<TextBlock>();
            var glyphs = new List<TextBlock>();
            FrameworkElement? icon = null;
            TextBlock? label = null;

            if (showNode)
            {
                if (hasImage)
                {
                    var size = Math.Clamp(NodeSize * 0.5, 16, 40);
                    var imageHost = new Grid { Width = size, Height = size, HorizontalAlignment = HorizontalAlignment.Center };
                    imageHost.Children.Add(new Image { Source = item.ImageSource, Stretch = Stretch.Uniform });
                    icon = imageHost;
                }
                else if (hasGlyph)
                {
                    var glyphText = new TextBlock
                    {
                        Text = item.Glyph,
                        Foreground = glyphFg,
                        FontFamily = item.GlyphFontFamily ?? _iconFont,
                        FontSize = Math.Clamp(NodeSize * 0.42, 14, 28),
                        TextAlignment = TextAlignment.Center,
                        HorizontalAlignment = HorizontalAlignment.Center
                    };
                    glyphs.Add(glyphText);
                    icon = glyphText;
                }

                if (labelInside)
                {
                    label = new TextBlock
                    {
                        Text = item.Label,
                        Foreground = baseFg,
                        FontFamily = FontFamily,
                        FontSize = pillShape ? Math.Max(FontSize - 2, 9) : Math.Max(FontSize - (hasIcon ? 5 : 4), 8),
                        FontWeight = FontWeight,
                        TextAlignment = TextAlignment.Center,
                        TextWrapping = TextWrapping.NoWrap,
                        TextTrimming = TextTrimming.CharacterEllipsis,
                        MaxWidth = pillShape ? 160 : Math.Max(NodeSize - 6, 20)
                    };
                    texts.Add(label);
                }
            }

            var content = icon ?? label;
            if (icon != null && label != null)
            {
                var stack = new StackPanel
                {
                    Orientation = pillShape ? Orientation.Horizontal : Orientation.Vertical,
                    Spacing = pillShape ? 6 : 1
                };
                stack.Children.Add(icon);
                stack.Children.Add(label);
                content = stack;
            }

            var w = NodeSize;
            var h = NodeSize;

            if (content != null)
            {
                content.IsHitTestVisible = false;
                content.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));

                if (pillShape)
                {
                    w = Math.Max(NodeSize, content.DesiredSize.Width + NodeSize * 0.7);
                }
            }

            var hw = showNode ? w / 2 : 0;
            var hh = showNode ? h / 2 : 0;
            Shape? node = null;
            Canvas? glow = null;
            Ellipse? dot = null;

            if (showNode)
            {
                if (GlowBrush != null)
                {
                    glow = new Canvas { Visibility = Visibility.Collapsed, IsHitTestVisible = false };

                    for (var g = 4; g >= 1; g--)
                    {
                        var grow = GlowRadius * g / 4;
                        var halo = MakeNodeShape(w + grow * 2, h + grow * 2);
                        halo.Fill = GlowBrush;
                        halo.Opacity = 0.12;
                        Canvas.SetLeft(halo, p.X - w / 2 - grow);
                        Canvas.SetTop(halo, p.Y - h / 2 - grow);
                        glow.Children.Add(halo);
                    }

                    group.Children.Add(glow);
                }

                node = MakeNodeShape(w, h);
                node.Fill = nodeFill;
                node.Stroke = NodeStroke;
                node.StrokeThickness = NodeStroke == null ? 0 : NodeStrokeThickness;
                Canvas.SetLeft(node, p.X - hw);
                Canvas.SetTop(node, p.Y - hh);
                group.Children.Add(node);
                Extend(p.X - hw, p.Y - hh, w, h);

                if (content != null)
                {
                    Canvas.SetLeft(content, p.X - content.DesiredSize.Width / 2);
                    Canvas.SetTop(content, p.Y - content.DesiredSize.Height / 2);
                    group.Children.Add(content);
                }

                if (item.Children.Count > 0)
                {
                    dot = new Ellipse { Width = 5, Height = 5, Fill = baseFg, Opacity = 0.7, IsHitTestVisible = false };
                    Canvas.SetLeft(dot, p.X + hw * 0.72 - 2.5);
                    Canvas.SetTop(dot, p.Y - hh * 0.72 - 2.5);
                    group.Children.Add(dot);
                }
            }

            Border? pill = null;
            Border? badge = null;
            TextBlock? pillText = null;
            TextBlock? badgeText = null;
            var pillFill = LabelPillBrush;
            var pillFg = LabelPillForeground ?? Foreground;
            var badgeFill = BadgeBrush;

            if (hasLabel && (outside || !showNode))
            {
                var badgeFirst = ux < -0.25;

                pillText = new TextBlock
                {
                    Text = item.Label,
                    FontFamily = FontFamily,
                    FontSize = Math.Max(FontSize - 1, 10),
                    FontWeight = FontWeight,
                    Foreground = pillFg,
                    VerticalAlignment = VerticalAlignment.Center,
                    IsHitTestVisible = false
                };

                if (!string.IsNullOrEmpty(item.Shortcut))
                {
                    badgeText = new TextBlock
                    {
                        Text = item.Shortcut,
                        FontFamily = FontFamily,
                        FontSize = Math.Max(FontSize - 3, 9),
                        FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                        Foreground = pillFg,
                        Opacity = 0.85,
                        TextAlignment = TextAlignment.Center,
                        HorizontalAlignment = HorizontalAlignment.Center
                    };

                    badge = new Border
                    {
                        Background = badgeFill,
                        CornerRadius = new CornerRadius(5),
                        Padding = new Thickness(5, 1, 5, 1),
                        MinWidth = 20,
                        Child = badgeText,
                        VerticalAlignment = VerticalAlignment.Center
                    };
                }

                var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };

                if (badge != null && badgeFirst)
                {
                    row.Children.Add(badge);
                }

                row.Children.Add(pillText);

                if (badge != null && !badgeFirst)
                {
                    row.Children.Add(badge);
                }

                pill = new Border
                {
                    Background = pillFill,
                    Padding = new Thickness(badge != null && badgeFirst ? 6 : 12, 4, badge != null && !badgeFirst ? 6 : 12, 4),
                    Child = row,
                    IsHitTestVisible = false
                };
                pill.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));

                var pw = pill.DesiredSize.Width;
                var ph = pill.DesiredSize.Height;
                pill.CornerRadius = new CornerRadius(ph / 2);

                double pl;
                double pt;

                if (!showNode)
                {
                    pl = p.X - pw / 2;
                    pt = p.Y - ph / 2;
                }
                else if (ux > 0.25)
                {
                    pl = p.X + hw + 6;
                    pt = p.Y - ph / 2;
                }
                else if (ux < -0.25)
                {
                    pl = p.X - hw - 6 - pw;
                    pt = p.Y - ph / 2;
                }
                else
                {
                    pl = p.X - pw / 2;
                    pt = uy < 0 ? p.Y - hh - 6 - ph : p.Y + hh + 6;
                }

                Canvas.SetLeft(pill, pl);
                Canvas.SetTop(pill, pt);
                group.Children.Add(pill);
                Extend(pl, pt, pw, ph);

                if (!showNode && item.Children.Count > 0)
                {
                    dot = new Ellipse { Width = 5, Height = 5, Fill = pillFg, Opacity = 0.7, IsHitTestVisible = false };
                    Canvas.SetLeft(dot, pl + pw - 9);
                    Canvas.SetTop(dot, pt + ph / 2 - 2.5);
                    group.Children.Add(dot);
                }
            }

            slice.Style = active =>
            {
                node?.Fill = active ? activeFill : nodeFill;

                foreach (var text in texts)
                {
                    text.Foreground = active ? activeFg : baseFg;
                }

                foreach (var glyphText in glyphs)
                {
                    glyphText.Foreground = active ? activeFg : glyphFg;
                }

                glow?.Visibility = active ? Visibility.Visible : Visibility.Collapsed;

                dot?.Fill = active ? activeFg : showNode ? baseFg : pillFg;

                if (pill != null && pillText != null)
                {
                    pill.Background = active ? activeFill : pillFill;
                    pillText.Foreground = active ? activeFg : pillFg;

                    if (badge != null && badgeText != null)
                    {
                        badge.Background = active ? activeFg : badgeFill;
                        badgeText.Foreground = active ? activeFill : pillFg;
                    }
                }
            };

            slice.Style(IsActive(k, i));
        }

        ring.R0 = _r0;
        ring.R1 = reach + 4;
        UpdateIndicator();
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

    private static PathGeometry CreateSector(Point c, double r0, double r1, double start, double sweep, double gap)
    {
        var half = gap / 2;
        if (half <= 0)
        {
            return CreateSector(c, r0, r1, start, sweep);
        }

        r1 = Math.Max(r1, 1);
        var outerInset = Math.Asin(Math.Min(half / r1, 1)) * 180 / Math.PI;
        var innerInset = r0 > half ? Math.Asin(half / r0) * 180 / Math.PI : 0;
        var outerSweep = sweep - 2 * outerInset;
        var innerSweep = sweep - 2 * innerInset;

        if (outerSweep < 0.5 || innerSweep < 0.5)
        {
            return CreateSector(c, r0, r1, start, sweep);
        }

        var figure = new PathFigure { StartPoint = Polar(c, r1, start + outerInset), IsClosed = true };
        figure.Segments.Add(new ArcSegment
        {
            Point = Polar(c, r1, start + sweep - outerInset),
            Size = new Size(r1, r1),
            SweepDirection = SweepDirection.Clockwise,
            IsLargeArc = outerSweep > 180
        });
        figure.Segments.Add(new LineSegment { Point = Polar(c, r0, start + sweep - innerInset) });

        if (r0 > 0.5)
        {
            figure.Segments.Add(new ArcSegment
            {
                Point = Polar(c, r0, start + innerInset),
                Size = new Size(r0, r0),
                SweepDirection = SweepDirection.Counterclockwise,
                IsLargeArc = innerSweep > 180
            });
        }

        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);
        return geometry;
    }

    private static PathGeometry CreateArc(Point c, double r, double start, double sweep)
    {
        sweep = Math.Clamp(sweep, 0.5, 359.99);

        var figure = new PathFigure { StartPoint = Polar(c, r, start), IsClosed = false };
        figure.Segments.Add(new ArcSegment
        {
            Point = Polar(c, r, start + sweep),
            Size = new Size(r, r),
            SweepDirection = SweepDirection.Clockwise,
            IsLargeArc = sweep > 180
        });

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
