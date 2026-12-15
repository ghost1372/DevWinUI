using System.Collections.Specialized;
using System.Diagnostics;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Shapes;

namespace DevWinUI;

[TemplatePart(Name = CanvasPartName, Type = typeof(Canvas))]
[TemplatePart(Name = CenterHostPartName, Type = typeof(ContentPresenter))]
[TemplatePart(Name = CenterHolePartName, Type = typeof(Ellipse))]
[TemplatePart(Name = PaletteHostPartName, Type = typeof(Panel))]
[TemplatePart(Name = TintSourcePartName, Type = typeof(Border))]
[TemplatePart(Name = LabelDarkSourcePartName, Type = typeof(Border))]
[TemplatePart(Name = LabelLightSourcePartName, Type = typeof(Border))]
[TemplatePart(Name = OutlineFillSourcePartName, Type = typeof(Border))]
[TemplateVisualState(GroupName = ZoomStatesGroupName, Name = OverviewStateName)]
[TemplateVisualState(GroupName = ZoomStatesGroupName, Name = ZoomedStateName)]
public sealed partial class SunburstChartHierarchy : Control
{
    private const string CanvasPartName = "PART_Canvas";
    private const string CenterHostPartName = "PART_CenterHost";
    private const string CenterHolePartName = "PART_CenterHole";
    private const string PaletteHostPartName = "PART_PaletteHost";
    private const string TintSourcePartName = "PART_TintSource";
    private const string LabelDarkSourcePartName = "PART_LabelDarkSource";
    private const string LabelLightSourcePartName = "PART_LabelLightSource";
    private const string OutlineFillSourcePartName = "PART_OutlineFillSource";

    private const string ZoomStatesGroupName = "ZoomStates";
    private const string OverviewStateName = "Overview";
    private const string ZoomedStateName = "Zoomed";

    private const double MinTrimmedLabelWidth = 26;
    private const double OutlineThickness = 1.5;
    private const double MaxTint = 0.6;
    private const double LightLuminanceThreshold = 0.6;

    private sealed partial class Segment(SunburstNode node, SunburstSegment visual, SunburstChartHierarchy.Segment? parent, double r0, double r1, double start, double sweep)
    {
        public SunburstNode Node { get; } = node;

        public SunburstSegment Visual { get; } = visual;

        public Segment? Parent { get; } = parent;

        public List<Segment> Children { get; } = [];

        public double R0 { get; } = r0;

        public double R1 { get; } = r1;

        public double Start { get; } = start;

        public double Sweep { get; } = sweep;
    }

    private Canvas? _canvas;
    private ContentPresenter? _centerHost;
    private Ellipse? _centerHole;
    private Panel? _paletteHost;
    private Border? _tintSource;
    private Border? _labelDarkSource;
    private Border? _labelLightSource;
    private Border? _outlineFillSource;

    private readonly Dictionary<SunburstNode, double> _totals = [];
    private readonly Dictionary<SunburstNode, Segment> _byNode = [];
    private readonly List<Segment> _segments = [];
    private readonly List<Segment> _topSegments = [];
    private readonly List<UIElement> _labels = [];

    private Point _center;
    private double _inner;
    private double _unit;
    private double _grandTotal;
    private double _startAngle;
    private IList<Brush> _palette = Array.Empty<Brush>();
    private Color? _tintColor;
    private Brush? _labelDarkBrush;
    private Brush? _labelLightBrush;
    private Brush? _outlineFillBrush;
    private bool _zoomActive;

    private INotifyCollectionChanged? _observedSource;
    private readonly Dictionary<SunburstNode, INotifyCollectionChanged?> _watched = [];
    private bool _watchDirty = true;
    private bool _refreshQueued;
    private bool _animateNext = true;

    private readonly Stopwatch _stopwatch = new();
    private bool _animating;
    private double _durationMs;

    public SunburstChartHierarchy()
    {
        DefaultStyleKey = typeof(SunburstChartHierarchy);

        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        ActualThemeChanged += OnActualThemeChanged;
    }

    public event EventHandler<SunburstNode>? ItemInvoked;

    public IEnumerable<SunburstNode>? ItemsSource
    {
        get { return (IEnumerable<SunburstNode>?)GetValue(ItemsSourceProperty); }
        set { SetValue(ItemsSourceProperty, value); }
    }

    public static readonly DependencyProperty ItemsSourceProperty =
        DependencyProperty.Register(nameof(ItemsSource), typeof(IEnumerable<SunburstNode>), typeof(SunburstChartHierarchy), new PropertyMetadata(null, OnItemsSourceChanged));

    public double InnerRadius
    {
        get { return (double)GetValue(InnerRadiusProperty); }
        set { SetValue(InnerRadiusProperty, value); }
    }

    public static readonly DependencyProperty InnerRadiusProperty =
        DependencyProperty.Register(nameof(InnerRadius), typeof(double), typeof(SunburstChartHierarchy), new PropertyMetadata(40.0, OnLayoutPropertyChanged));

    public double RingGap
    {
        get { return (double)GetValue(RingGapProperty); }
        set { SetValue(RingGapProperty, value); }
    }

    public static readonly DependencyProperty RingGapProperty =
        DependencyProperty.Register(nameof(RingGap), typeof(double), typeof(SunburstChartHierarchy), new PropertyMetadata(2.0, OnLayoutPropertyChanged));

    public double SegmentSpacing
    {
        get { return (double)GetValue(SegmentSpacingProperty); }
        set { SetValue(SegmentSpacingProperty, value); }
    }

    public static readonly DependencyProperty SegmentSpacingProperty =
        DependencyProperty.Register(nameof(SegmentSpacing), typeof(double), typeof(SunburstChartHierarchy), new PropertyMetadata(0.6, OnLayoutPropertyChanged));

    public bool ShowLabels
    {
        get { return (bool)GetValue(ShowLabelsProperty); }
        set { SetValue(ShowLabelsProperty, value); }
    }

    public static readonly DependencyProperty ShowLabelsProperty =
        DependencyProperty.Register(nameof(ShowLabels), typeof(bool), typeof(SunburstChartHierarchy), new PropertyMetadata(true, OnLayoutPropertyChanged));

    public SunburstNode? SelectedItem
    {
        get { return (SunburstNode?)GetValue(SelectedItemProperty); }
        set { SetValue(SelectedItemProperty, value); }
    }

    public static readonly DependencyProperty SelectedItemProperty =
        DependencyProperty.Register(nameof(SelectedItem), typeof(SunburstNode), typeof(SunburstChartHierarchy), new PropertyMetadata(null, OnSelectedItemChanged));

    public SunburstNode? HoveredItem
    {
        get { return (SunburstNode?)GetValue(HoveredItemProperty); }
        private set { SetValue(HoveredItemProperty, value); }
    }

    public static readonly DependencyProperty HoveredItemProperty =
        DependencyProperty.Register(nameof(HoveredItem), typeof(SunburstNode), typeof(SunburstChartHierarchy), new PropertyMetadata(null));

    public IList<Brush>? Palette
    {
        get { return (IList<Brush>?)GetValue(PaletteProperty); }
        set { SetValue(PaletteProperty, value); }
    }

    public static readonly DependencyProperty PaletteProperty =
        DependencyProperty.Register(nameof(Palette), typeof(IList<Brush>), typeof(SunburstChartHierarchy), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public double LevelTintStep
    {
        get { return (double)GetValue(LevelTintStepProperty); }
        set { SetValue(LevelTintStepProperty, value); }
    }

    public static readonly DependencyProperty LevelTintStepProperty =
        DependencyProperty.Register(nameof(LevelTintStep), typeof(double), typeof(SunburstChartHierarchy), new PropertyMetadata(0.16, OnLayoutPropertyChanged));

    public Brush? SegmentStroke
    {
        get { return (Brush?)GetValue(SegmentStrokeProperty); }
        set { SetValue(SegmentStrokeProperty, value); }
    }

    public static readonly DependencyProperty SegmentStrokeProperty =
        DependencyProperty.Register(nameof(SegmentStroke), typeof(Brush), typeof(SunburstChartHierarchy), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public double SegmentStrokeThickness
    {
        get { return (double)GetValue(SegmentStrokeThicknessProperty); }
        set { SetValue(SegmentStrokeThicknessProperty, value); }
    }

    public static readonly DependencyProperty SegmentStrokeThicknessProperty =
        DependencyProperty.Register(nameof(SegmentStrokeThickness), typeof(double), typeof(SunburstChartHierarchy), new PropertyMetadata(0.0, OnLayoutPropertyChanged));

    public double StartAngle
    {
        get { return (double)GetValue(StartAngleProperty); }
        set { SetValue(StartAngleProperty, value); }
    }

    public static readonly DependencyProperty StartAngleProperty =
        DependencyProperty.Register(nameof(StartAngle), typeof(double), typeof(SunburstChartHierarchy), new PropertyMetadata(-90.0, OnLayoutPropertyChanged));

    public DoubleCollection? RingWeights
    {
        get { return (DoubleCollection?)GetValue(RingWeightsProperty); }
        set { SetValue(RingWeightsProperty, value); }
    }

    public static readonly DependencyProperty RingWeightsProperty =
        DependencyProperty.Register(nameof(RingWeights), typeof(DoubleCollection), typeof(SunburstChartHierarchy), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public int OutlineFromLevel
    {
        get { return (int)GetValue(OutlineFromLevelProperty); }
        set { SetValue(OutlineFromLevelProperty, value); }
    }

    public static readonly DependencyProperty OutlineFromLevelProperty =
        DependencyProperty.Register(nameof(OutlineFromLevel), typeof(int), typeof(SunburstChartHierarchy), new PropertyMetadata(-1, OnLayoutPropertyChanged));

    public object? CenterContent
    {
        get { return GetValue(CenterContentProperty); }
        set { SetValue(CenterContentProperty, value); }
    }

    public static readonly DependencyProperty CenterContentProperty =
        DependencyProperty.Register(nameof(CenterContent), typeof(object), typeof(SunburstChartHierarchy), new PropertyMetadata(null, OnCenterContentChanged));

    public Brush? CenterBrush
    {
        get { return (Brush?)GetValue(CenterBrushProperty); }
        set { SetValue(CenterBrushProperty, value); }
    }

    public static readonly DependencyProperty CenterBrushProperty =
        DependencyProperty.Register(nameof(CenterBrush), typeof(Brush), typeof(SunburstChartHierarchy), new PropertyMetadata(null));

    public SunburstLabelContent LabelContent
    {
        get { return (SunburstLabelContent)GetValue(LabelContentProperty); }
        set { SetValue(LabelContentProperty, value); }
    }

    public static readonly DependencyProperty LabelContentProperty =
        DependencyProperty.Register(nameof(LabelContent), typeof(SunburstLabelContent), typeof(SunburstChartHierarchy), new PropertyMetadata(SunburstLabelContent.Label, OnLayoutPropertyChanged));

    public SunburstLabelPlacement LabelPlacement
    {
        get { return (SunburstLabelPlacement)GetValue(LabelPlacementProperty); }
        set { SetValue(LabelPlacementProperty, value); }
    }

    public static readonly DependencyProperty LabelPlacementProperty =
        DependencyProperty.Register(nameof(LabelPlacement), typeof(SunburstLabelPlacement), typeof(SunburstChartHierarchy), new PropertyMetadata(SunburstLabelPlacement.Inside, OnLayoutPropertyChanged));

    public SunburstLabelOrientation LabelOrientation
    {
        get { return (SunburstLabelOrientation)GetValue(LabelOrientationProperty); }
        set { SetValue(LabelOrientationProperty, value); }
    }

    public static readonly DependencyProperty LabelOrientationProperty =
        DependencyProperty.Register(nameof(LabelOrientation), typeof(SunburstLabelOrientation), typeof(SunburstChartHierarchy), new PropertyMetadata(SunburstLabelOrientation.Auto, OnLayoutPropertyChanged));

    public bool LabelWrapping
    {
        get { return (bool)GetValue(LabelWrappingProperty); }
        set { SetValue(LabelWrappingProperty, value); }
    }

    public static readonly DependencyProperty LabelWrappingProperty =
        DependencyProperty.Register(nameof(LabelWrapping), typeof(bool), typeof(SunburstChartHierarchy), new PropertyMetadata(false, OnLayoutPropertyChanged));

    public double LabelFontSize
    {
        get { return (double)GetValue(LabelFontSizeProperty); }
        set { SetValue(LabelFontSizeProperty, value); }
    }

    public static readonly DependencyProperty LabelFontSizeProperty =
        DependencyProperty.Register(nameof(LabelFontSize), typeof(double), typeof(SunburstChartHierarchy), new PropertyMetadata(11.0, OnLayoutPropertyChanged));

    public double MinLabelFontSize
    {
        get { return (double)GetValue(MinLabelFontSizeProperty); }
        set { SetValue(MinLabelFontSizeProperty, value); }
    }

    public static readonly DependencyProperty MinLabelFontSizeProperty =
        DependencyProperty.Register(nameof(MinLabelFontSize), typeof(double), typeof(SunburstChartHierarchy), new PropertyMetadata(8.0, OnLayoutPropertyChanged));

    public double OuterLabelMargin
    {
        get { return (double)GetValue(OuterLabelMarginProperty); }
        set { SetValue(OuterLabelMarginProperty, value); }
    }

    public static readonly DependencyProperty OuterLabelMarginProperty =
        DependencyProperty.Register(nameof(OuterLabelMargin), typeof(double), typeof(SunburstChartHierarchy), new PropertyMetadata(80.0, OnLayoutPropertyChanged));

    public SunburstNode? ZoomedItem
    {
        get { return (SunburstNode?)GetValue(ZoomedItemProperty); }
        set { SetValue(ZoomedItemProperty, value); }
    }

    public static readonly DependencyProperty ZoomedItemProperty =
        DependencyProperty.Register(nameof(ZoomedItem), typeof(SunburstNode), typeof(SunburstChartHierarchy), new PropertyMetadata(null, OnZoomedItemChanged));

    public bool DrillDownEnabled
    {
        get { return (bool)GetValue(DrillDownEnabledProperty); }
        set { SetValue(DrillDownEnabledProperty, value); }
    }

    public static readonly DependencyProperty DrillDownEnabledProperty =
        DependencyProperty.Register(nameof(DrillDownEnabled), typeof(bool), typeof(SunburstChartHierarchy), new PropertyMetadata(true));

    public bool IsAnimationEnabled
    {
        get { return (bool)GetValue(IsAnimationEnabledProperty); }
        set { SetValue(IsAnimationEnabledProperty, value); }
    }

    public static readonly DependencyProperty IsAnimationEnabledProperty =
        DependencyProperty.Register(nameof(IsAnimationEnabled), typeof(bool), typeof(SunburstChartHierarchy), new PropertyMetadata(true));

    public TimeSpan AnimationDuration
    {
        get { return (TimeSpan)GetValue(AnimationDurationProperty); }
        set { SetValue(AnimationDurationProperty, value); }
    }

    public static readonly DependencyProperty AnimationDurationProperty =
        DependencyProperty.Register(nameof(AnimationDuration), typeof(TimeSpan), typeof(SunburstChartHierarchy), new PropertyMetadata(TimeSpan.FromMilliseconds(500)));

    public bool ZoomIn(SunburstNode node)
    {
        if (node is null || !HasDrawableChildren(node))
        {
            return false;
        }

        ZoomedItem = node;
        return true;
    }

    public bool ZoomOut()
    {
        var zoomed = ZoomedItem;
        if (zoomed is null)
        {
            return false;
        }

        var chain = ItemsSource is not null ? FindPath(ItemsSource, zoomed) : null;
        ZoomedItem = chain is not null && chain.Count > 1 ? chain[chain.Count - 2] : null;
        SelectedItem = zoomed;
        return true;
    }

    public void ResetZoom()
    {
        ZoomedItem = null;
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _canvas?.SizeChanged -= OnCanvasSizeChanged;

        _centerHole?.Tapped -= OnCenterHoleTapped;

        _canvas = GetTemplateChild(CanvasPartName) as Canvas;
        _centerHost = GetTemplateChild(CenterHostPartName) as ContentPresenter;
        _centerHole = GetTemplateChild(CenterHolePartName) as Ellipse;
        _paletteHost = GetTemplateChild(PaletteHostPartName) as Panel;
        _tintSource = GetTemplateChild(TintSourcePartName) as Border;
        _labelDarkSource = GetTemplateChild(LabelDarkSourcePartName) as Border;
        _labelLightSource = GetTemplateChild(LabelLightSourcePartName) as Border;
        _outlineFillSource = GetTemplateChild(OutlineFillSourcePartName) as Border;

        _canvas?.SizeChanged += OnCanvasSizeChanged;

        _centerHole?.Tapped += OnCenterHoleTapped;

        Refresh();
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new SunburstChartHierarchyAutomationPeer(this);
    }

    private static void OnLayoutPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((SunburstChartHierarchy)d).RequestRefresh(false);
    }

    private static void OnItemsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var chart = (SunburstChartHierarchy)d;
        chart.AttachSource(e.NewValue as IEnumerable<SunburstNode>);
        chart._watchDirty = true;
        chart.RequestRefresh(true);
    }

    private static void OnSelectedItemChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var chart = (SunburstChartHierarchy)d;
        chart.UpdateSelectionVisuals();
        chart.AnnounceSelection();
    }

    private static void OnZoomedItemChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((SunburstChartHierarchy)d).RequestRefresh(true);
    }

    private static void OnCenterContentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((SunburstChartHierarchy)d).UpdateCenter();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        AttachSource(ItemsSource);
        WatchTree();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        StopAnimation();
        AttachSource(null);
        UnwatchAll();
    }

    private void OnActualThemeChanged(FrameworkElement sender, object args)
    {
        RequestRefresh(false);
    }

    private void OnCanvasSizeChanged(object sender, SizeChangedEventArgs e)
    {
        Refresh();
    }

    private void OnCenterHoleTapped(object sender, TappedRoutedEventArgs e)
    {
        Focus(FocusState.Pointer);
        ZoomOut();
        e.Handled = true;
    }

    private void AttachSource(IEnumerable<SunburstNode>? source)
    {
        _observedSource?.CollectionChanged -= OnSourceCollectionChanged;
        _observedSource = null;

        if (source is INotifyCollectionChanged observable)
        {
            _observedSource = observable;
            observable.CollectionChanged += OnSourceCollectionChanged;
        }
    }

    private void OnSourceCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        _watchDirty = true;
        RequestRefresh(true);
    }

    private void RequestRefresh(bool animate)
    {
        _animateNext |= animate;

        if (_refreshQueued)
        {
            return;
        }

        _refreshQueued = true;

        if (DispatcherQueue is null || !DispatcherQueue.TryEnqueue(RunQueuedRefresh))
        {
            RunQueuedRefresh();
        }
    }

    private void RunQueuedRefresh()
    {
        _refreshQueued = false;
        Refresh();
    }
}
