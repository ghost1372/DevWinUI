using System.Collections.Specialized;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using Microsoft.UI.Xaml.Shapes;
using Windows.ApplicationModel.DataTransfer;

namespace DevWinUI;

[TemplatePart(Name = PresetListPartName, Type = typeof(ListViewBase))]
[TemplatePart(Name = GraphCanvasPartName, Type = typeof(Canvas))]
[TemplatePart(Name = CurveLinePartName, Type = typeof(Polyline))]
[TemplatePart(Name = ZeroLinePartName, Type = typeof(Line))]
[TemplatePart(Name = OneLinePartName, Type = typeof(Line))]
[TemplatePart(Name = CurveDotPartName, Type = typeof(FrameworkElement))]
[TemplatePart(Name = BallPartName, Type = typeof(FrameworkElement))]
[TemplatePart(Name = StartTickPartName, Type = typeof(FrameworkElement))]
[TemplatePart(Name = EndTickPartName, Type = typeof(FrameworkElement))]
[TemplatePart(Name = ValueTextPartName, Type = typeof(TextBlock))]
[TemplatePart(Name = SnippetTextPartName, Type = typeof(TextBlock))]
[TemplateVisualState(GroupName = TickStatesGroupName, Name = TicksHiddenStateName)]
[TemplateVisualState(GroupName = TickStatesGroupName, Name = TicksVisibleStateName)]
[TemplateVisualState(GroupName = ValueTextStatesGroupName, Name = ValueTextVisibleStateName)]
[TemplateVisualState(GroupName = ValueTextStatesGroupName, Name = ValueTextCollapsedStateName)]
[TemplateVisualState(GroupName = SnippetStatesGroupName, Name = SnippetVisibleStateName)]
[TemplateVisualState(GroupName = SnippetStatesGroupName, Name = SnippetCollapsedStateName)]
[TemplateVisualState(GroupName = PresetListStatesGroupName, Name = PresetListVisibleStateName)]
[TemplateVisualState(GroupName = PresetListStatesGroupName, Name = PresetListCollapsedStateName)]
[TemplateVisualState(GroupName = SearchBoxStatesGroupName, Name = SearchBoxVisibleStateName)]
[TemplateVisualState(GroupName = SearchBoxStatesGroupName, Name = SearchBoxCollapsedStateName)]
[TemplateVisualState(GroupName = SearchResultStatesGroupName, Name = HasResultsStateName)]
[TemplateVisualState(GroupName = SearchResultStatesGroupName, Name = NoResultsStateName)]
[TemplateVisualState(GroupName = GraphWidthStatesGroupName, Name = GraphWidthAutoStateName)]
[TemplateVisualState(GroupName = GraphWidthStatesGroupName, Name = GraphWidthFixedStateName)]
[TemplateVisualState(GroupName = GraphHeightStatesGroupName, Name = GraphHeightAutoStateName)]
[TemplateVisualState(GroupName = GraphHeightStatesGroupName, Name = GraphHeightFixedStateName)]
public sealed partial class EasingPicker : Control
{
    private const string PresetListPartName = "PART_PresetList";
    private const string GraphCanvasPartName = "PART_GraphCanvas";
    private const string CurveLinePartName = "PART_CurveLine";
    private const string ZeroLinePartName = "PART_ZeroLine";
    private const string OneLinePartName = "PART_OneLine";
    private const string CurveDotPartName = "PART_CurveDot";
    private const string BallPartName = "PART_Ball";
    private const string StartTickPartName = "PART_StartTick";
    private const string EndTickPartName = "PART_EndTick";
    private const string ValueTextPartName = "PART_ValueText";
    private const string SnippetTextPartName = "PART_SnippetText";

    private const string TickStatesGroupName = "TickStates";
    private const string TicksHiddenStateName = "TicksHidden";
    private const string TicksVisibleStateName = "TicksVisible";
    private const string ValueTextStatesGroupName = "ValueTextStates";
    private const string ValueTextVisibleStateName = "ValueTextVisible";
    private const string ValueTextCollapsedStateName = "ValueTextCollapsed";
    private const string SnippetStatesGroupName = "SnippetStates";
    private const string SnippetVisibleStateName = "SnippetVisible";
    private const string SnippetCollapsedStateName = "SnippetCollapsed";
    private const string PresetListStatesGroupName = "PresetListStates";
    private const string PresetListVisibleStateName = "PresetListVisible";
    private const string PresetListCollapsedStateName = "PresetListCollapsed";
    private const string SearchBoxStatesGroupName = "SearchBoxStates";
    private const string SearchBoxVisibleStateName = "SearchBoxVisible";
    private const string SearchBoxCollapsedStateName = "SearchBoxCollapsed";
    private const string SearchResultStatesGroupName = "SearchResultStates";
    private const string HasResultsStateName = "HasResults";
    private const string NoResultsStateName = "NoResults";
    private const string GraphWidthStatesGroupName = "GraphWidthStates";
    private const string GraphWidthAutoStateName = "GraphWidthAuto";
    private const string GraphWidthFixedStateName = "GraphWidthFixed";
    private const string GraphHeightStatesGroupName = "GraphHeightStates";
    private const string GraphHeightAutoStateName = "GraphHeightAuto";
    private const string GraphHeightFixedStateName = "GraphHeightFixed";

    private const string DefaultPresetName = "Cubic · EaseOut";
    private const double GraphPadding = 20;
    private const double HoldSeconds = 0.6;
    private const double MinimumDuration = 0.1;
    private const double DefaultWidth = 440;
    private const double DefaultHeight = 300;

    private readonly Stopwatch _clock = new();

    private ListViewBase? _presetList;
    private Canvas? _graphCanvas;
    private Polyline? _curveLine;
    private Line? _zeroLine;
    private Line? _oneLine;
    private FrameworkElement? _curveDot;
    private TranslateTransform? _curveDotTransform;
    private FrameworkElement? _ball;
    private TranslateTransform? _ballTransform;
    private FrameworkElement? _startTick;
    private FrameworkElement? _endTick;
    private TextBlock? _valueText;
    private TextBlock? _snippetText;

    private List<EasingPickerPreset> _visiblePresets = [];
    private INotifyCollectionChanged? _observedPresets;
    private double _min;
    private double _max = 1;
    private bool _isRendering;
    private bool _isUpdatingList;
    private bool _completedRaised;
    private string? _lastValueText;
    private Size _templateMeasuredSize;

    public EasingPicker()
    {
        DefaultStyleKey = typeof(EasingPicker);

        SelectedPreset = EasingPickerPreset.FindByName(DefaultPresetName) ?? EasingPickerPreset.Linear;

        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    public event EventHandler<EasingPickerPreset>? SelectionChanged;

    public event EventHandler<double>? DurationChanged;

    public event EventHandler? PreviewCompleted;

    public event EventHandler<string>? XamlCopied;

    public EasingPickerPreset SelectedPreset
    {
        get { return (EasingPickerPreset)GetValue(SelectedPresetProperty); }
        set { SetValue(SelectedPresetProperty, value); }
    }

    public static readonly DependencyProperty SelectedPresetProperty =
        DependencyProperty.Register(nameof(SelectedPreset), typeof(EasingPickerPreset), typeof(EasingPicker), new PropertyMetadata(null, OnSelectedPresetChanged));

    public EasingFunctionBase? SelectedEasingFunction
    {
        get { return (EasingFunctionBase?)GetValue(SelectedEasingFunctionProperty); }
        private set { SetValue(SelectedEasingFunctionProperty, value); }
    }

    public static readonly DependencyProperty SelectedEasingFunctionProperty =
        DependencyProperty.Register(nameof(SelectedEasingFunction), typeof(EasingFunctionBase), typeof(EasingPicker), new PropertyMetadata(null));

    public IList<EasingPickerPreset> Presets
    {
        get { return (IList<EasingPickerPreset>)GetValue(PresetsProperty); }
        set { SetValue(PresetsProperty, value); }
    }

    public static readonly DependencyProperty PresetsProperty =
        DependencyProperty.Register(nameof(Presets), typeof(IList<EasingPickerPreset>), typeof(EasingPicker), new PropertyMetadata(null, OnPresetsChanged));

    public double DurationSeconds
    {
        get { return (double)GetValue(DurationSecondsProperty); }
        set { SetValue(DurationSecondsProperty, value); }
    }

    public static readonly DependencyProperty DurationSecondsProperty =
        DependencyProperty.Register(nameof(DurationSeconds), typeof(double), typeof(EasingPicker), new PropertyMetadata(1.0, OnDurationSecondsChanged));

    public bool ShowTicks
    {
        get { return (bool)GetValue(ShowTicksProperty); }
        set { SetValue(ShowTicksProperty, value); }
    }

    public static readonly DependencyProperty ShowTicksProperty =
        DependencyProperty.Register(nameof(ShowTicks), typeof(bool), typeof(EasingPicker), new PropertyMetadata(false, OnVisualStatePropertyChanged));

    public bool IsPresetListVisible
    {
        get { return (bool)GetValue(IsPresetListVisibleProperty); }
        set { SetValue(IsPresetListVisibleProperty, value); }
    }

    public static readonly DependencyProperty IsPresetListVisibleProperty =
        DependencyProperty.Register(nameof(IsPresetListVisible), typeof(bool), typeof(EasingPicker), new PropertyMetadata(true, OnVisualStatePropertyChanged));

    public bool IsValueTextVisible
    {
        get { return (bool)GetValue(IsValueTextVisibleProperty); }
        set { SetValue(IsValueTextVisibleProperty, value); }
    }

    public static readonly DependencyProperty IsValueTextVisibleProperty =
        DependencyProperty.Register(nameof(IsValueTextVisible), typeof(bool), typeof(EasingPicker), new PropertyMetadata(true, OnVisualStatePropertyChanged));

    public bool IsXamlSnippetVisible
    {
        get { return (bool)GetValue(IsXamlSnippetVisibleProperty); }
        set { SetValue(IsXamlSnippetVisibleProperty, value); }
    }

    public static readonly DependencyProperty IsXamlSnippetVisibleProperty =
        DependencyProperty.Register(nameof(IsXamlSnippetVisible), typeof(bool), typeof(EasingPicker), new PropertyMetadata(false, OnVisualStatePropertyChanged));

    public bool IsSearchBoxVisible
    {
        get { return (bool)GetValue(IsSearchBoxVisibleProperty); }
        set { SetValue(IsSearchBoxVisibleProperty, value); }
    }

    public static readonly DependencyProperty IsSearchBoxVisibleProperty =
        DependencyProperty.Register(nameof(IsSearchBoxVisible), typeof(bool), typeof(EasingPicker), new PropertyMetadata(true, OnVisualStatePropertyChanged));

    public string SearchText
    {
        get { return (string)GetValue(SearchTextProperty); }
        set { SetValue(SearchTextProperty, value); }
    }

    public static readonly DependencyProperty SearchTextProperty =
        DependencyProperty.Register(nameof(SearchText), typeof(string), typeof(EasingPicker), new PropertyMetadata(string.Empty, OnSearchTextChanged));

    public string SearchPlaceholderText
    {
        get { return (string)GetValue(SearchPlaceholderTextProperty); }
        set { SetValue(SearchPlaceholderTextProperty, value); }
    }

    public static readonly DependencyProperty SearchPlaceholderTextProperty =
        DependencyProperty.Register(nameof(SearchPlaceholderText), typeof(string), typeof(EasingPicker), new PropertyMetadata(Strings.EasingPicker_SearchPlaceholderText.GetLocalized()));

    public string NoResultsText
    {
        get { return (string)GetValue(NoResultsTextProperty); }
        set { SetValue(NoResultsTextProperty, value); }
    }

    public static readonly DependencyProperty NoResultsTextProperty =
        DependencyProperty.Register(nameof(NoResultsText), typeof(string), typeof(EasingPicker), new PropertyMetadata(Strings.EasingPicker_NoResultsText.GetLocalized()));

    public double GraphWidth
    {
        get { return (double)GetValue(GraphWidthProperty); }
        set { SetValue(GraphWidthProperty, value); }
    }

    public static readonly DependencyProperty GraphWidthProperty =
        DependencyProperty.Register(nameof(GraphWidth), typeof(double), typeof(EasingPicker), new PropertyMetadata(double.NaN, OnGraphSizeChanged));

    public double GraphHeight
    {
        get { return (double)GetValue(GraphHeightProperty); }
        set { SetValue(GraphHeightProperty, value); }
    }

    public static readonly DependencyProperty GraphHeightProperty =
        DependencyProperty.Register(nameof(GraphHeight), typeof(double), typeof(EasingPicker), new PropertyMetadata(double.NaN, OnGraphSizeChanged));

    public bool IsPreviewPaused { get; private set; }

    private IEnumerable<EasingPickerPreset> EffectivePresets => (IEnumerable<EasingPickerPreset>?)Presets ?? EasingPickerPreset.All;

    private double EffectiveDuration
    {
        get
        {
            var duration = DurationSeconds;
            return double.IsNaN(duration) || duration < MinimumDuration ? MinimumDuration : duration;
        }
    }

    private double PlotWidth => Math.Max(0, GetLength(_graphCanvas, horizontal: true) - 2 * GraphPadding);

    private double PlotHeight => Math.Max(0, GetLength(_graphCanvas, horizontal: false) - 2 * GraphPadding);

    public EasingFunctionBase? CreateSelectedEasing() => SelectedPreset?.CreateFunction();

    public DoubleAnimation CreateAnimation(double from, double to) => new()
    {
        From = from,
        To = to,
        Duration = new Duration(TimeSpan.FromSeconds(EffectiveDuration)),
        EasingFunction = CreateSelectedEasing(),
    };

    public bool SelectByName(string name)
    {
        if (EasingPickerPreset.FindByName(EffectivePresets, name) is not { } preset)
        {
            return false;
        }

        SelectedPreset = preset;
        return true;
    }

    public void Play()
    {
        IsPreviewPaused = false;
        if (IsLoaded)
        {
            _clock.Start();
        }

        UpdateRenderingSubscription();
    }

    public void Pause()
    {
        IsPreviewPaused = true;
        _clock.Stop();
        UpdateRenderingSubscription();
    }

    public void Restart()
    {
        IsPreviewPaused = false;
        RestartClock();
        UpdateRenderingSubscription();
    }

    public bool CopyXamlToClipboard()
    {
        if (SelectedPreset is not { } preset)
        {
            return false;
        }

        try
        {
            var package = new DataPackage();
            package.SetText(preset.XamlSnippet);
            Clipboard.SetContent(package);
        }
        catch (Exception ex) when (ex is COMException or UnauthorizedAccessException)
        {
            return false;
        }

        XamlCopied?.Invoke(this, preset.XamlSnippet);
        return true;
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var autoWidth = double.IsInfinity(availableSize.Width);
        var autoHeight = double.IsInfinity(availableSize.Height);
        var fixedWidth = IsFixedLength(GraphWidth);
        var fixedHeight = IsFixedLength(GraphHeight);

        var width = autoWidth ? (fixedWidth ? double.PositiveInfinity : DefaultWidth) : availableSize.Width;
        var height = autoHeight ? DefaultHeight : availableSize.Height;

        _templateMeasuredSize = new Size(width, height);
        var desired = base.MeasureOverride(_templateMeasuredSize);

        return new Size(
            autoWidth ? (fixedWidth ? desired.Width : DefaultWidth) : availableSize.Width,
            autoHeight ? (fixedHeight ? desired.Height : DefaultHeight) : availableSize.Height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (finalSize != _templateMeasuredSize && VisualTreeHelper.GetChildrenCount(this) > 0 && VisualTreeHelper.GetChild(this, 0) is UIElement root)
        {
            _templateMeasuredSize = finalSize;
            root.Measure(finalSize);
        }

        return base.ArrangeOverride(finalSize);
    }

    protected override void OnApplyTemplate()
    {
        _presetList?.SelectionChanged -= PresetList_SelectionChanged;

        _graphCanvas?.SizeChanged -= GraphCanvas_SizeChanged;

        base.OnApplyTemplate();

        _presetList = GetTemplateChild(PresetListPartName) as ListViewBase;
        _graphCanvas = GetTemplateChild(GraphCanvasPartName) as Canvas;
        _curveLine = GetTemplateChild(CurveLinePartName) as Polyline;
        _zeroLine = GetTemplateChild(ZeroLinePartName) as Line;
        _oneLine = GetTemplateChild(OneLinePartName) as Line;
        _curveDot = GetTemplateChild(CurveDotPartName) as FrameworkElement;
        _ball = GetTemplateChild(BallPartName) as FrameworkElement;
        _startTick = GetTemplateChild(StartTickPartName) as FrameworkElement;
        _endTick = GetTemplateChild(EndTickPartName) as FrameworkElement;
        _valueText = GetTemplateChild(ValueTextPartName) as TextBlock;
        _snippetText = GetTemplateChild(SnippetTextPartName) as TextBlock;

        _curveDotTransform = EnsureTranslateTransform(_curveDot);
        _ballTransform = EnsureTranslateTransform(_ball);
        _lastValueText = null;

        _presetList?.SelectionChanged += PresetList_SelectionChanged;

        _graphCanvas?.SizeChanged += GraphCanvas_SizeChanged;

        UpdateVisualStates(false);

        if (SelectedPreset is { } preset)
        {
            ApplyPreset(preset);
        }

        ApplyFilter();
        RenderFrame();
    }

    private static void OnSelectedPresetChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (EasingPicker)d;

        if (e.NewValue is not EasingPickerPreset preset)
        {
            picker.SelectedPreset = picker.GetFallbackPreset();
            return;
        }

        picker.SelectedEasingFunction = preset.CreateFunction();
        picker.ApplyPreset(preset);
        picker.SyncList();
        picker.RestartClock();
        picker.SelectionChanged?.Invoke(picker, preset);
    }

    private static void OnPresetsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (EasingPicker)d;
        picker.UpdateCollectionSubscription();
        picker.OnPresetsContentChanged();
    }

    private static void OnSearchTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((EasingPicker)d).ApplyFilter();
    }

    private static void OnDurationSecondsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (EasingPicker)d;
        picker.RestartClock();
        picker.DurationChanged?.Invoke(picker, (double)e.NewValue);
    }

    private static void OnGraphSizeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (EasingPicker)d;
        picker.UpdateVisualStates(true);
        picker.InvalidateMeasure();
    }

    private static bool IsFixedLength(double value) => double.IsFinite(value) && value > 0;

    private static void OnVisualStatePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((EasingPicker)d).UpdateVisualStates(true);
    }

    private static TranslateTransform? EnsureTranslateTransform(UIElement? element)
    {
        if (element is null)
        {
            return null;
        }

        if (element.RenderTransform is TranslateTransform transform)
        {
            return transform;
        }

        transform = new TranslateTransform();
        element.RenderTransform = transform;
        return transform;
    }

    private static double GetLength(FrameworkElement? element, bool horizontal)
    {
        if (element is null)
        {
            return 0;
        }

        var declared = horizontal ? element.Width : element.Height;
        return double.IsNaN(declared) ? (horizontal ? element.ActualWidth : element.ActualHeight) : declared;
    }

    private static bool Matches(EasingPickerPreset preset, string[] tokens)
    {
        foreach (var token in tokens)
        {
            if (!preset.Name.Contains(token, StringComparison.CurrentCultureIgnoreCase))
            {
                return false;
            }
        }

        return true;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        UpdateCollectionSubscription();
        RestartClock();
        UpdateRenderingSubscription();
        SyncList();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (IsLoaded)
        {
            return;
        }

        _clock.Stop();
        UpdateRenderingSubscription();
        UpdateCollectionSubscription();
    }

    private void UpdateCollectionSubscription()
    {
        var target = IsLoaded ? Presets as INotifyCollectionChanged : null;
        if (ReferenceEquals(target, _observedPresets))
        {
            return;
        }

        _observedPresets?.CollectionChanged -= Presets_CollectionChanged;

        _observedPresets = target;

        _observedPresets?.CollectionChanged += Presets_CollectionChanged;
    }

    private void Presets_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        OnPresetsContentChanged();
    }

    private void OnPresetsContentChanged()
    {
        if (!ContainsPreset(EffectivePresets, SelectedPreset))
        {
            SelectedPreset = GetFallbackPreset();
        }

        ApplyFilter();
    }

    private EasingPickerPreset GetFallbackPreset()
    {
        foreach (var preset in EffectivePresets)
        {
            return preset;
        }

        return EasingPickerPreset.Linear;
    }

    private static bool ContainsPreset(IEnumerable<EasingPickerPreset> source, EasingPickerPreset? preset)
    {
        foreach (var item in source)
        {
            if (ReferenceEquals(item, preset))
            {
                return true;
            }
        }

        return false;
    }

    private void UpdateRenderingSubscription()
    {
        var shouldRender = IsLoaded && !IsPreviewPaused;
        if (shouldRender == _isRendering)
        {
            return;
        }

        _isRendering = shouldRender;
        if (shouldRender)
        {
            CompositionTarget.Rendering += OnRendering;
        }
        else
        {
            CompositionTarget.Rendering -= OnRendering;
        }
    }

    private void RestartClock()
    {
        _completedRaised = false;

        if (IsPreviewPaused || !IsLoaded)
        {
            _clock.Reset();
        }
        else
        {
            _clock.Restart();
        }

        RenderFrame();
    }

    private void UpdateVisualStates(bool useTransitions)
    {
        VisualStateManager.GoToState(this, ShowTicks ? TicksVisibleStateName : TicksHiddenStateName, useTransitions);
        VisualStateManager.GoToState(this, IsValueTextVisible ? ValueTextVisibleStateName : ValueTextCollapsedStateName, useTransitions);
        VisualStateManager.GoToState(this, IsXamlSnippetVisible ? SnippetVisibleStateName : SnippetCollapsedStateName, useTransitions);
        VisualStateManager.GoToState(this, IsPresetListVisible ? PresetListVisibleStateName : PresetListCollapsedStateName, useTransitions);
        VisualStateManager.GoToState(this, IsSearchBoxVisible ? SearchBoxVisibleStateName : SearchBoxCollapsedStateName, useTransitions);
        VisualStateManager.GoToState(this, _visiblePresets.Count > 0 ? HasResultsStateName : NoResultsStateName, useTransitions);
        VisualStateManager.GoToState(this, IsFixedLength(GraphWidth) ? GraphWidthFixedStateName : GraphWidthAutoStateName, useTransitions);
        VisualStateManager.GoToState(this, IsFixedLength(GraphHeight) ? GraphHeightFixedStateName : GraphHeightAutoStateName, useTransitions);
    }

    private void ApplyFilter()
    {
        var tokens = (SearchText ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        var filtered = new List<EasingPickerPreset>();
        foreach (var preset in EffectivePresets)
        {
            if (Matches(preset, tokens))
            {
                filtered.Add(preset);
            }
        }

        _visiblePresets = filtered;

        if (_presetList is not null)
        {
            _isUpdatingList = true;
            try
            {
                _presetList.ItemsSource = _visiblePresets;
            }
            finally
            {
                _isUpdatingList = false;
            }
        }

        VisualStateManager.GoToState(this, _visiblePresets.Count > 0 ? HasResultsStateName : NoResultsStateName, true);
        SyncList();
    }

    private void ApplyPreset(EasingPickerPreset preset)
    {
        (_min, _max) = preset.GetRange();

        RebuildGraph(preset);

        _snippetText?.Text = preset.XamlSnippet;
    }

    private void SyncList()
    {
        if (_presetList is null)
        {
            return;
        }

        var index = _visiblePresets.IndexOf(SelectedPreset);

        _isUpdatingList = true;
        try
        {
            if (_presetList.SelectedIndex != index)
            {
                _presetList.SelectedIndex = index;
            }
        }
        finally
        {
            _isUpdatingList = false;
        }

        if (index >= 0)
        {
            _presetList.ScrollIntoView(SelectedPreset);
        }
    }

    private void PresetList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isUpdatingList)
        {
            return;
        }

        if (_presetList?.SelectedItem is EasingPickerPreset preset)
        {
            SelectedPreset = preset;
        }
        else if (_visiblePresets.Contains(SelectedPreset))
        {
            DispatcherQueue.TryEnqueue(SyncList);
        }
    }

    private void GraphCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (SelectedPreset is { } preset)
        {
            RebuildGraph(preset);
            RenderFrame();
        }
    }

    private double MapX(double t) => GraphPadding + t * PlotWidth;

    private double MapY(double value) => GraphPadding + (1 - Normalize(value)) * PlotHeight;

    private double Normalize(double value) => (value - _min) / (_max - _min);

    private void RebuildGraph(EasingPickerPreset preset)
    {
        if (_curveLine is not null)
        {
            var points = new PointCollection();
            for (var i = 0; i <= EasingPickerPreset.SampleCount; i++)
            {
                var t = (double)i / EasingPickerPreset.SampleCount;
                points.Add(new Point(MapX(t), MapY(preset.Evaluate(t))));
            }

            _curveLine.Points = points;
        }

        PositionReferenceLine(_zeroLine, 0);
        PositionReferenceLine(_oneLine, 1);
        PositionTick(_startTick, 0);
        PositionTick(_endTick, 1);
    }

    private void PositionReferenceLine(Line? line, double value)
    {
        if (line is null)
        {
            return;
        }

        var y = MapY(value);
        line.X1 = GraphPadding;
        line.X2 = GraphPadding + PlotWidth;
        line.Y1 = y;
        line.Y2 = y;
    }

    private void PositionTick(FrameworkElement? tick, double value)
    {
        if (tick is not null)
        {
            Canvas.SetLeft(tick, MapX(Normalize(value)) - GetLength(tick, horizontal: true) / 2);
        }
    }

    private void OnRendering(object? sender, object e) => RenderFrame();

    private void RenderFrame()
    {
        if (SelectedPreset is not { } preset)
        {
            return;
        }

        var duration = EffectiveDuration;
        var phase = _clock.Elapsed.TotalSeconds % (duration + HoldSeconds);
        var t = Math.Min(phase / duration, 1);
        var value = preset.Evaluate(t);

        if (_curveDot is not null && _curveDotTransform is not null)
        {
            _curveDotTransform.X = MapX(t) - GetLength(_curveDot, horizontal: true) / 2;
            _curveDotTransform.Y = MapY(value) - GetLength(_curveDot, horizontal: false) / 2;
        }

        if (_ball is not null && _ballTransform is not null)
        {
            _ballTransform.X = MapX(Normalize(value)) - GetLength(_ball, horizontal: true) / 2;
        }

        if (_valueText is not null)
        {
            var text = Strings.EasingPicker_ValueFormat.GetLocalized(t, value);
            if (!string.Equals(text, _lastValueText, StringComparison.Ordinal))
            {
                _lastValueText = text;
                _valueText.Text = text;
            }
        }

        if (t < 1)
        {
            _completedRaised = false;
        }
        else if (!_completedRaised)
        {
            _completedRaised = true;
            PreviewCompleted?.Invoke(this, EventArgs.Empty);
        }
    }
}
