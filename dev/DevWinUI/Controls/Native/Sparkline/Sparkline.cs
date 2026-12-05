using System.Collections.Specialized;
using System.Globalization;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Shapes;
using Windows.System;
using Windows.UI.ViewManagement;
using DispatcherQueuePriority = Microsoft.UI.Dispatching.DispatcherQueuePriority;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace DevWinUI;

[TemplatePart(Name = CanvasPartName, Type = typeof(Canvas))]
[TemplatePart(Name = RangeBandPartName, Type = typeof(Rectangle))]
[TemplatePart(Name = BaselinePartName, Type = typeof(Line))]
[TemplatePart(Name = TargetLinePartName, Type = typeof(Line))]
[TemplatePart(Name = PreviousPartName, Type = typeof(Path))]
[TemplatePart(Name = AreaPartName, Type = typeof(Path))]
[TemplatePart(Name = PositiveColumnsPartName, Type = typeof(Path))]
[TemplatePart(Name = NegativeColumnsPartName, Type = typeof(Path))]
[TemplatePart(Name = HoverPositiveColumnPartName, Type = typeof(Path))]
[TemplatePart(Name = HoverNegativeColumnPartName, Type = typeof(Path))]
[TemplatePart(Name = SelectedColumnPartName, Type = typeof(Path))]
[TemplatePart(Name = LinePartName, Type = typeof(Path))]
[TemplatePart(Name = DotsPartName, Type = typeof(Path))]
[TemplatePart(Name = LastMarkerPartName, Type = typeof(Ellipse))]
[TemplatePart(Name = MinMarkerPartName, Type = typeof(Ellipse))]
[TemplatePart(Name = MaxMarkerPartName, Type = typeof(Ellipse))]
[TemplatePart(Name = CursorLinePartName, Type = typeof(Line))]
[TemplatePart(Name = SelectedMarkerPartName, Type = typeof(Ellipse))]
[TemplatePart(Name = HoverMarkerPartName, Type = typeof(Ellipse))]
[TemplatePart(Name = ValueLabelPartName, Type = typeof(FrameworkElement))]
[TemplatePart(Name = ValueLabelTextPartName, Type = typeof(TextBlock))]
[TemplatePart(Name = ValueLabelCategoryPartName, Type = typeof(TextBlock))]
[TemplatePart(Name = ValueLabelPreviousTextPartName, Type = typeof(TextBlock))]
[TemplateVisualState(GroupName = "CommonStates", Name = "Normal")]
[TemplateVisualState(GroupName = "CommonStates", Name = "PointerOver")]
[TemplateVisualState(GroupName = "CommonStates", Name = "Disabled")]
[TemplateVisualState(GroupName = "FocusStates", Name = "Focused")]
[TemplateVisualState(GroupName = "FocusStates", Name = "Unfocused")]
[TemplateVisualState(GroupName = "FocusStates", Name = "PointerFocused")]
[TemplateVisualState(GroupName = "TrendStates", Name = "TrendNone")]
[TemplateVisualState(GroupName = "TrendStates", Name = "TrendUp")]
[TemplateVisualState(GroupName = "TrendStates", Name = "TrendDown")]
[TemplateVisualState(GroupName = "TrendStates", Name = "TrendFlat")]
[TemplateVisualState(GroupName = "RevealStates", Name = "RevealVisible")]
[TemplateVisualState(GroupName = "RevealStates", Name = "RevealHidden")]
[TemplateVisualState(GroupName = "CursorLineStates", Name = "CursorLineCollapsed")]
[TemplateVisualState(GroupName = "CursorLineStates", Name = "CursorLineVisible")]
[TemplateVisualState(GroupName = "HoverMarkerStates", Name = "HoverMarkerCollapsed")]
[TemplateVisualState(GroupName = "HoverMarkerStates", Name = "HoverMarkerVisible")]
[TemplateVisualState(GroupName = "ColumnHighlightStates", Name = "ColumnHighlightCollapsed")]
[TemplateVisualState(GroupName = "ColumnHighlightStates", Name = "ColumnHighlightPositive")]
[TemplateVisualState(GroupName = "ColumnHighlightStates", Name = "ColumnHighlightNegative")]
[TemplateVisualState(GroupName = "ValueLabelStates", Name = "ValueLabelCollapsed")]
[TemplateVisualState(GroupName = "ValueLabelStates", Name = "ValueLabelVisible")]
[TemplateVisualState(GroupName = "ValueLabelStates", Name = "ValueLabelWithCategoryVisible")]
[TemplateVisualState(GroupName = "SelectionStates", Name = "Unselected")]
[TemplateVisualState(GroupName = "SelectionStates", Name = "PointSelected")]
[TemplateVisualState(GroupName = "SelectionStates", Name = "ColumnSelected")]
[TemplateVisualState(GroupName = "RangeStates", Name = "RangeCollapsed")]
[TemplateVisualState(GroupName = "RangeStates", Name = "RangeVisible")]
[TemplateVisualState(GroupName = "TargetLineStates", Name = "TargetLineCollapsed")]
[TemplateVisualState(GroupName = "TargetLineStates", Name = "TargetLineVisible")]
[TemplateVisualState(GroupName = "PreviousLabelStates", Name = "PreviousLabelCollapsed")]
[TemplateVisualState(GroupName = "PreviousLabelStates", Name = "PreviousLabelVisible")]
public partial class Sparkline : Control
{
    private const string CanvasPartName = "PART_Canvas";
    private const string BaselinePartName = "PART_BaselineLine";
    private const string AreaPartName = "PART_AreaPath";
    private const string PositiveColumnsPartName = "PART_PositiveColumnsPath";
    private const string NegativeColumnsPartName = "PART_NegativeColumnsPath";
    private const string HoverPositiveColumnPartName = "PART_HoverPositiveColumn";
    private const string HoverNegativeColumnPartName = "PART_HoverNegativeColumn";
    private const string SelectedColumnPartName = "PART_SelectedColumn";
    private const string LinePartName = "PART_LinePath";
    private const string DotsPartName = "PART_DotsPath";
    private const string LastMarkerPartName = "PART_LastMarker";
    private const string MinMarkerPartName = "PART_MinMarker";
    private const string MaxMarkerPartName = "PART_MaxMarker";
    private const string CursorLinePartName = "PART_CursorLine";
    private const string SelectedMarkerPartName = "PART_SelectedMarker";
    private const string HoverMarkerPartName = "PART_HoverMarker";
    private const string ValueLabelPartName = "PART_ValueLabel";
    private const string ValueLabelTextPartName = "PART_ValueLabelText";
    private const string ValueLabelCategoryPartName = "PART_ValueLabelCategory";
    private const string ValueLabelPreviousTextPartName = "PART_ValueLabelPreviousText";
    private const string RangeBandPartName = "PART_RangeBand";
    private const string TargetLinePartName = "PART_TargetLine";
    private const string PreviousPartName = "PART_PreviousPath";

    private const double ValueLabelOffset = 6;
    private const double SelectedMarkerGrowth = 6;
    private const double SelectedColumnInflate = 1;
    private const double WinLossGap = 2;
    private const double RevealClipBleed = 8;
    private const double AutoPointsPerDip = 2;
    private const double AutoColumnMinWidth = 2;
    private const int MinimumPointBudget = 4;

    private static readonly UISettings _uiSettings = new();

    private Canvas? _canvas;
    private Rectangle? _rangeBand;
    private Line? _baselineLine;
    private Line? _targetLine;
    private Path? _previousPath;
    private Path? _areaPath;
    private Path? _positiveColumnsPath;
    private Path? _negativeColumnsPath;
    private Path? _hoverPositiveColumn;
    private Path? _hoverNegativeColumn;
    private Path? _selectedColumn;
    private Path? _linePath;
    private Path? _dotsPath;
    private Ellipse? _lastMarker;
    private Ellipse? _minMarker;
    private Ellipse? _maxMarker;
    private Line? _cursorLine;
    private Ellipse? _selectedMarker;
    private Ellipse? _hoverMarker;
    private FrameworkElement? _valueLabel;
    private TextBlock? _valueLabelText;
    private TextBlock? _valueLabelCategory;
    private TextBlock? _valueLabelPreviousText;
    private INotifyCollectionChanged? _observableValues;
    private INotifyCollectionChanged? _observableLabels;
    private INotifyCollectionChanged? _observablePrevious;
    private double[] _data = [];
    private double[] _previous = [];
    private int[] _visible = [];
    private int[] _previousVisible = [];
    private string[]? _labels;
    private int _pointCount;
    private bool _isReady;
    private bool _isRenderPending;
    private bool _isReplayPending;
    private bool _isPointerOver;
    private double _canvasWidth;
    private double _canvasHeight;
    private double _plotLeft;
    private double _plotTop;
    private double _plotWidth;
    private double _plotHeight;
    private double _min;
    private double _max;

    public event TypedEventHandler<Sparkline, SparklinePointInvokedEventArgs>? PointInvoked;

    public Sparkline()
    {
        DefaultStyleKey = typeof(Sparkline);
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        IsEnabledChanged += OnIsEnabledChanged;
    }

    private bool IsColumnLayout
    {
        get { return ChartType is SparklineChartType.Column or SparklineChartType.WinLoss; }
    }

    private double SelectedMarkerSize
    {
        get { return MarkerSize + SelectedMarkerGrowth; }
    }

    private double DotDiameter
    {
        get { return Math.Max(2, StrokeThickness * 2); }
    }

    public void PlayEntranceAnimation()
    {
        if (_canvas is null || !IsLoaded || _data.Length == 0 || !IsEntranceAnimationEnabled || !_uiSettings.AnimationsEnabled)
        {
            return;
        }

        VisualStateManager.GoToState(this, "RevealHidden", false);
        VisualStateManager.GoToState(this, "RevealVisible", true);
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _canvas?.SizeChanged -= OnCanvasSizeChanged;

        _canvas = GetTemplateChild(CanvasPartName) as Canvas;
        _rangeBand = GetTemplateChild(RangeBandPartName) as Rectangle;
        _baselineLine = GetTemplateChild(BaselinePartName) as Line;
        _targetLine = GetTemplateChild(TargetLinePartName) as Line;
        _previousPath = GetTemplateChild(PreviousPartName) as Path;
        _areaPath = GetTemplateChild(AreaPartName) as Path;
        _positiveColumnsPath = GetTemplateChild(PositiveColumnsPartName) as Path;
        _negativeColumnsPath = GetTemplateChild(NegativeColumnsPartName) as Path;
        _hoverPositiveColumn = GetTemplateChild(HoverPositiveColumnPartName) as Path;
        _hoverNegativeColumn = GetTemplateChild(HoverNegativeColumnPartName) as Path;
        _selectedColumn = GetTemplateChild(SelectedColumnPartName) as Path;
        _linePath = GetTemplateChild(LinePartName) as Path;
        _dotsPath = GetTemplateChild(DotsPartName) as Path;
        _lastMarker = GetTemplateChild(LastMarkerPartName) as Ellipse;
        _minMarker = GetTemplateChild(MinMarkerPartName) as Ellipse;
        _maxMarker = GetTemplateChild(MaxMarkerPartName) as Ellipse;
        _cursorLine = GetTemplateChild(CursorLinePartName) as Line;
        _selectedMarker = GetTemplateChild(SelectedMarkerPartName) as Ellipse;
        _hoverMarker = GetTemplateChild(HoverMarkerPartName) as Ellipse;
        _valueLabel = GetTemplateChild(ValueLabelPartName) as FrameworkElement;
        _valueLabelText = GetTemplateChild(ValueLabelTextPartName) as TextBlock;
        _valueLabelCategory = GetTemplateChild(ValueLabelCategoryPartName) as TextBlock;
        _valueLabelPreviousText = GetTemplateChild(ValueLabelPreviousTextPartName) as TextBlock;

        _canvas?.SizeChanged += OnCanvasSizeChanged;

        VisualStateManager.GoToState(this, "RevealVisible", false);
        UpdateFocusState(false);
        UpdateDashes();
        Render();
        UpdateEnabledStates(false);
    }

    protected override void OnPointerEntered(PointerRoutedEventArgs e)
    {
        base.OnPointerEntered(e);
        _isPointerOver = true;
        UpdateCommonState(true);
    }

    protected override void OnPointerExited(PointerRoutedEventArgs e)
    {
        base.OnPointerExited(e);
        _isPointerOver = false;
        HoverIndex = -1;
        UpdateCommonState(true);
    }

    protected override void OnPointerCanceled(PointerRoutedEventArgs e)
    {
        base.OnPointerCanceled(e);
        _isPointerOver = false;
        HoverIndex = -1;
        UpdateCommonState(true);
    }

    protected override void OnPointerCaptureLost(PointerRoutedEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        HoverIndex = -1;
    }

    protected override void OnPointerMoved(PointerRoutedEventArgs e)
    {
        base.OnPointerMoved(e);

        if (!IsInteractive || _canvas is null || !_isReady)
        {
            return;
        }

        HoverIndex = GetIndexAt(e.GetCurrentPoint(_canvas).Position.X);
    }

    protected override void OnPointerPressed(PointerRoutedEventArgs e)
    {
        base.OnPointerPressed(e);

        if (IsInteractive && IsTabStop)
        {
            Focus(FocusState.Pointer);
        }
    }

    protected override void OnTapped(TappedRoutedEventArgs e)
    {
        base.OnTapped(e);

        if (!IsInteractive || _canvas is null || !_isReady)
        {
            return;
        }

        if (InvokePoint(GetIndexAt(e.GetPosition(_canvas).X)))
        {
            e.Handled = true;
        }
    }

    protected override void OnKeyDown(KeyRoutedEventArgs e)
    {
        base.OnKeyDown(e);

        if (e.Handled || !IsInteractive || !_isReady)
        {
            return;
        }

        switch (e.Key)
        {
            case VirtualKey.Left:
                e.Handled = MoveHover(-1);
                break;
            case VirtualKey.Right:
                e.Handled = MoveHover(1);
                break;
            case VirtualKey.Home:
                e.Handled = SetHoverSlot(FindVisibleSlot(0, 1));
                break;
            case VirtualKey.End:
                e.Handled = SetHoverSlot(FindVisibleSlot(_visible.Length - 1, -1));
                break;
            case VirtualKey.Enter:
            case VirtualKey.Space:
                e.Handled = InvokePoint(HoverIndex);
                break;
            case VirtualKey.Escape:
                if (SelectedIndex >= 0)
                {
                    SelectedIndex = -1;
                    e.Handled = true;
                }
                else if (HoverIndex >= 0)
                {
                    HoverIndex = -1;
                    e.Handled = true;
                }
                break;
        }
    }

    protected override void OnGotFocus(RoutedEventArgs e)
    {
        base.OnGotFocus(e);
        UpdateFocusState(true);
    }

    protected override void OnLostFocus(RoutedEventArgs e)
    {
        base.OnLostFocus(e);

        if (!_isPointerOver)
        {
            HoverIndex = -1;
        }

        UpdateFocusState(true);
    }

    private static void OnCollectionPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var sparkline = (Sparkline)d;
        sparkline.DetachCollections();

        if (sparkline.IsLoaded)
        {
            sparkline.AttachCollections();
        }

        sparkline.Render();

        if (e.Property == ValuesProperty)
        {
            sparkline.PlayEntranceAnimation();
        }
    }

    private static void OnRenderPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((Sparkline)d).Render();
    }

    private static void OnDashPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((Sparkline)d).UpdateDashes();
    }

    private static void OnTrendPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((Sparkline)d).UpdateTrend(true);
    }

    private static void OnIsInteractiveChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var sparkline = (Sparkline)d;
        var isInteractive = (bool)e.NewValue;

        sparkline.IsTabStop = isInteractive;

        if (!isInteractive)
        {
            sparkline.HoverIndex = -1;
        }

        sparkline.Render();
    }

    private static void OnIsSelectionEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var sparkline = (Sparkline)d;

        if (!(bool)e.NewValue)
        {
            sparkline.SelectedIndex = -1;
        }

        sparkline.Render();
    }

    private static void OnHoverPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((Sparkline)d).UpdateHover(true);
    }

    private static void OnSelectedIndexChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((Sparkline)d).UpdateSelection(true);
    }

    private static void OnShowPointerOverBackgroundChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((Sparkline)d).UpdateCommonState(true);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        AttachCollections();
        Render();
        PlayEntranceAnimation();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        DetachCollections();
    }

    private void OnIsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (!IsEnabled)
        {
            _isPointerOver = false;
            HoverIndex = -1;
        }

        UpdateEnabledStates(true);
    }

    private void OnCanvasSizeChanged(object sender, SizeChangedEventArgs e)
    {
        Render();
    }

    private void OnValuesCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        AdjustSelection(e);

        if (e.Action == NotifyCollectionChangedAction.Reset)
        {
            _isReplayPending = true;
        }

        RequestRender();
    }

    private void OnLabelsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        RequestRender();
    }

    private void RequestRender()
    {
        if (_isRenderPending || _canvas is null)
        {
            return;
        }

        _isRenderPending = true;

        if (!DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Normal, FlushRender))
        {
            FlushRender();
        }
    }

    private void FlushRender()
    {
        _isRenderPending = false;
        Render();

        if (_isReplayPending)
        {
            _isReplayPending = false;
            PlayEntranceAnimation();
        }
    }

    private void AdjustSelection(NotifyCollectionChangedEventArgs e)
    {
        var selected = SelectedIndex;

        if (selected < 0)
        {
            return;
        }

        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Add:
                if (e.NewStartingIndex >= 0 && e.NewStartingIndex <= selected)
                {
                    SelectedIndex = selected + (e.NewItems?.Count ?? 0);
                }

                break;
            case NotifyCollectionChangedAction.Remove:
                if (e.OldStartingIndex < 0)
                {
                    break;
                }

                var removed = e.OldItems?.Count ?? 0;

                if (e.OldStartingIndex + removed <= selected)
                {
                    SelectedIndex = selected - removed;
                }
                else if (e.OldStartingIndex <= selected)
                {
                    SelectedIndex = -1;
                }

                break;
        }
    }

    private void AttachCollections()
    {
        DetachCollections();

        if (Values is INotifyCollectionChanged values)
        {
            _observableValues = values;
            values.CollectionChanged += OnValuesCollectionChanged;
        }

        if (Labels is INotifyCollectionChanged labels)
        {
            _observableLabels = labels;
            labels.CollectionChanged += OnLabelsCollectionChanged;
        }

        if (PreviousValues is INotifyCollectionChanged previous)
        {
            _observablePrevious = previous;
            previous.CollectionChanged += OnLabelsCollectionChanged;
        }
    }

    private void DetachCollections()
    {
        _observableValues?.CollectionChanged -= OnValuesCollectionChanged;
        _observableValues = null;

        _observableLabels?.CollectionChanged -= OnLabelsCollectionChanged;
        _observableLabels = null;

        _observablePrevious?.CollectionChanged -= OnLabelsCollectionChanged;
        _observablePrevious = null;
    }

    private bool MoveHover(int step)
    {
        if (_visible.Length == 0)
        {
            return false;
        }

        int start;

        if (IsValidIndex(HoverIndex))
        {
            start = FindSlot(HoverIndex) + step;
        }
        else if (IsValidIndex(SelectedIndex))
        {
            start = FindSlot(SelectedIndex);
        }
        else
        {
            start = step > 0 ? 0 : _visible.Length - 1;
        }

        SetHoverSlot(FindVisibleSlot(start, step));
        return true;
    }

    private bool SetHoverSlot(int slot)
    {
        if (slot < 0)
        {
            return false;
        }

        HoverIndex = _visible[slot];
        return true;
    }

    private int FindVisibleSlot(int start, int step)
    {
        for (var slot = start; slot >= 0 && slot < _visible.Length; slot += step)
        {
            if (double.IsFinite(_data[_visible[slot]]))
            {
                return slot;
            }
        }

        return -1;
    }

    private int FindSlot(int index)
    {
        if (IsColumnLayout)
        {
            return (int)((long)index * _visible.Length / _data.Length);
        }

        var slot = Array.BinarySearch(_visible, index);

        if (slot >= 0)
        {
            return slot;
        }

        slot = ~slot;

        if (slot <= 0)
        {
            return 0;
        }

        if (slot >= _visible.Length)
        {
            return _visible.Length - 1;
        }

        return index - _visible[slot - 1] <= _visible[slot] - index ? slot - 1 : slot;
    }

    private int FindFiniteIndex(int start, int step)
    {
        for (var i = start; i >= 0 && i < _data.Length; i += step)
        {
            if (double.IsFinite(_data[i]))
            {
                return i;
            }
        }

        return -1;
    }

    private bool InvokePoint(int index)
    {
        if (!IsValidIndex(index))
        {
            return false;
        }

        if (IsSelectionEnabled)
        {
            SelectedIndex = index;
        }

        PointInvoked?.Invoke(this, new SparklinePointInvokedEventArgs(index, _data[index], GetLabel(index)));
        return true;
    }

    private bool IsValidIndex(int index)
    {
        return _isReady && index >= 0 && index < _data.Length && double.IsFinite(_data[index]);
    }

    private bool IsPositive(double value)
    {
        return ChartType == SparklineChartType.WinLoss ? value > BaselineValue : value >= BaselineValue;
    }

    private bool IsWinLossTie(double value)
    {
        return ChartType == SparklineChartType.WinLoss && value == BaselineValue;
    }

    private string? GetLabel(int index)
    {
        return _labels is not null && index >= 0 && index < _labels.Length ? _labels[index] : null;
    }

    private string FormatValue(double value)
    {
        var format = ValueFormat;

        if (string.IsNullOrWhiteSpace(format))
        {
            return value.ToString(CultureInfo.CurrentCulture);
        }

        try
        {
            return value.ToString(format, CultureInfo.CurrentCulture);
        }
        catch (FormatException)
        {
            return value.ToString(CultureInfo.CurrentCulture);
        }
    }

    private void UpdateEnabledStates(bool useTransitions)
    {
        if (IsEnabled)
        {
            UpdateCommonState(useTransitions);
            UpdateTrend(useTransitions);
        }
        else
        {
            UpdateTrend(useTransitions);
            UpdateCommonState(useTransitions);
        }
    }

    private void UpdateCommonState(bool useTransitions)
    {
        var state = !IsEnabled ? "Disabled" : _isPointerOver && ShowPointerOverBackground ? "PointerOver" : "Normal";
        VisualStateManager.GoToState(this, state, useTransitions);
    }

    private void UpdateFocusState(bool useTransitions)
    {
        var state = FocusState switch
        {
            FocusState.Unfocused => "Unfocused",
            FocusState.Pointer => "PointerFocused",
            _ => "Focused"
        };

        VisualStateManager.GoToState(this, state, useTransitions);
    }

    private SparklineTrend CalculateTrend()
    {
        var first = FindFiniteIndex(0, 1);
        var last = FindFiniteIndex(_data.Length - 1, -1);

        if (first < 0 || last <= first)
        {
            return SparklineTrend.None;
        }

        var change = _data[last] - _data[first];

        if (Math.Abs(change) <= Math.Max(0, TrendThreshold))
        {
            return SparklineTrend.Flat;
        }

        return change > 0 ? SparklineTrend.Up : SparklineTrend.Down;
    }

    private void UpdateTrend(bool useTransitions)
    {
        var trend = CalculateTrend();
        Trend = trend;

        var state = "TrendNone";

        if (IsEnabled && !IsColumnLayout && TrendColoring != SparklineTrendColoring.None)
        {
            var isInverted = TrendColoring == SparklineTrendColoring.Inverted;

            state = trend switch
            {
                SparklineTrend.Up => isInverted ? "TrendDown" : "TrendUp",
                SparklineTrend.Down => isInverted ? "TrendUp" : "TrendDown",
                SparklineTrend.Flat => "TrendFlat",
                _ => "TrendNone"
            };
        }

        VisualStateManager.GoToState(this, state, useTransitions);
    }

    private void UpdateHover(bool useTransitions)
    {
        var index = HoverIndex;
        var isVisible = IsValidIndex(index);
        var isColumnLayout = IsColumnLayout;

        var cursorState = "CursorLineCollapsed";
        var markerState = "HoverMarkerCollapsed";
        var columnState = "ColumnHighlightCollapsed";
        var labelState = "ValueLabelCollapsed";
        var previousState = "PreviousLabelCollapsed";
        double? previousValue = null;
        var x = 0.0;
        var y = 0.0;

        if (isVisible)
        {
            var value = _data[index];
            x = GetX(index);

            if (isColumnLayout)
            {
                var column = GetColumnRect(index);
                y = column.Y + column.Height / 2;
            }
            else
            {
                y = GetY(value);
            }

            if (index < _previous.Length && double.IsFinite(_previous[index]))
            {
                previousValue = _previous[index];
            }

            if (ShowCursorLine)
            {
                if (_cursorLine is not null)
                {
                    _cursorLine.X1 = x;
                    _cursorLine.X2 = x;
                    _cursorLine.Y1 = 0;
                    _cursorLine.Y2 = _canvasHeight;
                }

                cursorState = "CursorLineVisible";
            }

            if (ShowHoverMarker)
            {
                if (isColumnLayout)
                {
                    if (!IsWinLossTie(value))
                    {
                        var isPositive = IsPositive(value);
                        var target = isPositive ? _hoverPositiveColumn : _hoverNegativeColumn;

                        target?.Data = CreateColumnGeometry(GetColumnRect(index), ColumnCornerRadius, isPositive);

                        columnState = isPositive ? "ColumnHighlightPositive" : "ColumnHighlightNegative";
                    }
                }
                else
                {
                    if (_hoverMarker is not null)
                    {
                        Canvas.SetLeft(_hoverMarker, x - MarkerSize / 2);
                        Canvas.SetTop(_hoverMarker, y - MarkerSize / 2);
                    }

                    markerState = "HoverMarkerVisible";
                }
            }

            if (ShowValueLabel)
            {
                var label = GetLabel(index);

                _valueLabelText?.Text = FormatValue(value);
                _valueLabelCategory?.Text = label ?? string.Empty;

                if (previousValue is not null)
                {
                    _valueLabelPreviousText?.Text = FormatValue(previousValue.Value);
                    previousState = "PreviousLabelVisible";
                }

                labelState = string.IsNullOrEmpty(label) ? "ValueLabelVisible" : "ValueLabelWithCategoryVisible";
            }
        }

        HoverValue = isVisible ? _data[index] : null;
        HoverPreviousValue = previousValue;

        VisualStateManager.GoToState(this, cursorState, useTransitions);
        VisualStateManager.GoToState(this, markerState, useTransitions);
        VisualStateManager.GoToState(this, columnState, useTransitions);
        VisualStateManager.GoToState(this, previousState, useTransitions);
        VisualStateManager.GoToState(this, labelState, useTransitions);

        if (labelState != "ValueLabelCollapsed")
        {
            PositionValueLabel(index, x, y);
        }
    }

    private void PositionValueLabel(int index, double x, double y)
    {
        if (_valueLabel is null)
        {
            return;
        }

        _valueLabel.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));

        var width = _valueLabel.DesiredSize.Width;
        var height = _valueLabel.DesiredSize.Height;
        double anchorTop;
        double anchorBottom;
        double halfExtent;

        if (IsColumnLayout)
        {
            var column = GetColumnRect(index);
            anchorTop = column.Y;
            anchorBottom = column.Y + column.Height;
            halfExtent = column.Width / 2;
        }
        else
        {
            halfExtent = MarkerSize / 2;
            anchorTop = y - halfExtent;
            anchorBottom = y + halfExtent;
        }

        var left = Math.Clamp(x - width / 2, 0, Math.Max(0, _canvasWidth - width));
        double top;

        if (anchorTop - ValueLabelOffset - height >= 0)
        {
            top = anchorTop - ValueLabelOffset - height;
        }
        else if (anchorBottom + ValueLabelOffset + height <= _canvasHeight)
        {
            top = anchorBottom + ValueLabelOffset;
        }
        else
        {
            top = Math.Clamp(y - height / 2, 0, Math.Max(0, _canvasHeight - height));

            var right = x + halfExtent + ValueLabelOffset;
            left = right + width <= _canvasWidth ? right : Math.Max(0, x - halfExtent - ValueLabelOffset - width);
        }

        Canvas.SetLeft(_valueLabel, left);
        Canvas.SetTop(_valueLabel, top);
    }

    private void UpdateSelection(bool useTransitions)
    {
        var index = SelectedIndex;
        var isVisible = IsValidIndex(index);
        var state = "Unselected";

        if (isVisible)
        {
            if (IsColumnLayout)
            {
                if (_selectedColumn is not null)
                {
                    var column = GetColumnRect(index);
                    var inflated = new Rect(
                        column.X - SelectedColumnInflate,
                        column.Y - SelectedColumnInflate,
                        column.Width + SelectedColumnInflate * 2,
                        column.Height + SelectedColumnInflate * 2);

                    _selectedColumn.Data = CreateColumnGeometry(inflated, ColumnCornerRadius + SelectedColumnInflate, IsPositive(_data[index]));
                }

                state = "ColumnSelected";
            }
            else
            {
                if (_selectedMarker is not null)
                {
                    var size = SelectedMarkerSize;
                    _selectedMarker.Width = size;
                    _selectedMarker.Height = size;
                    Canvas.SetLeft(_selectedMarker, GetX(index) - size / 2);
                    Canvas.SetTop(_selectedMarker, GetY(_data[index]) - size / 2);
                }

                state = "PointSelected";
            }
        }

        SelectedValue = isVisible ? _data[index] : null;
        VisualStateManager.GoToState(this, state, useTransitions);
    }

    private void Render()
    {
        if (_canvas is null)
        {
            return;
        }

        ClearVisuals();

        _data = Values?.ToArray() ?? [];
        _previous = IsColumnLayout ? [] : PreviousValues?.ToArray() ?? [];
        _labels = Labels?.ToArray();
        _pointCount = Math.Max(_data.Length, _previous.Length);
        _canvasWidth = _canvas.ActualWidth;
        _canvasHeight = _canvas.ActualHeight;
        _isReady = CalculateLayout();

        if (_isReady)
        {
            _visible = CreateVisibleIndices(_data, IsColumnLayout);
            _previousVisible = CreateVisibleIndices(_previous, false);
        }
        else
        {
            _visible = [];
            _previousVisible = [];
        }

        RenderedPointCount = _visible.Length;

        if (_canvas.Clip is RectangleGeometry revealClip)
        {
            revealClip.Rect = new Rect(-RevealClipBleed, -RevealClipBleed, _canvasWidth + RevealClipBleed * 2, _canvasHeight + RevealClipBleed * 2);
        }

        if (_isReady)
        {
            switch (ChartType)
            {
                case SparklineChartType.Column:
                case SparklineChartType.WinLoss:
                    DrawColumns();
                    break;
                case SparklineChartType.Area:
                    DrawLine(true);
                    DrawPrevious();
                    DrawMarkers();
                    break;
                case SparklineChartType.Dots:
                    DrawDots();
                    DrawPrevious();
                    DrawMarkers();
                    break;
                default:
                    DrawLine(false);
                    DrawPrevious();
                    DrawMarkers();
                    break;
            }

            DrawBaseline();
        }

        DrawReferences();
        UpdateTrend(false);
        UpdateHover(false);
        UpdateSelection(false);
    }

    private void ClearVisuals()
    {
        _linePath?.Data = null;
        _areaPath?.Data = null;
        _dotsPath?.Data = null;
        _previousPath?.Data = null;
        _positiveColumnsPath?.Data = null;
        _negativeColumnsPath?.Data = null;
        _baselineLine?.Visibility = Visibility.Collapsed;
        _lastMarker?.Visibility = Visibility.Collapsed;
        _minMarker?.Visibility = Visibility.Collapsed;
        _maxMarker?.Visibility = Visibility.Collapsed;
    }

    private int[] CreateVisibleIndices(double[] values, bool isColumn)
    {
        if (values.Length == 0)
        {
            return [];
        }

        var budget = GetPointBudget(isColumn);

        if (!IsDownsamplingEnabled || values.Length <= budget)
        {
            return SparklineDownsampler.CreateIdentity(values.Length);
        }

        return isColumn
            ? SparklineDownsampler.Bucket(values, budget, BaselineValue)
            : SparklineDownsampler.Simplify(values, budget);
    }

    private int GetPointBudget(bool isColumn)
    {
        if (MaxPoints > 0)
        {
            return Math.Max(isColumn ? 1 : MinimumPointBudget, MaxPoints);
        }

        if (isColumn)
        {
            return Math.Max(1, (int)(_plotWidth / (Math.Max(0, ColumnSpacing) + AutoColumnMinWidth)));
        }

        return Math.Max(MinimumPointBudget, (int)Math.Ceiling(_plotWidth * AutoPointsPerDip));
    }

    private static void Include(ref double min, ref double max, double value)
    {
        if (double.IsFinite(value))
        {
            min = Math.Min(min, value);
            max = Math.Max(max, value);
        }
    }

    private bool CalculateLayout()
    {
        if (_data.Length == 0 || _canvasWidth <= 0 || _canvasHeight <= 0)
        {
            return false;
        }

        var min = double.PositiveInfinity;
        var max = double.NegativeInfinity;

        foreach (var value in _data)
        {
            Include(ref min, ref max, value);
        }

        if (min > max)
        {
            return false;
        }

        if (ChartType is SparklineChartType.Area or SparklineChartType.Column && double.IsFinite(BaselineValue))
        {
            Include(ref min, ref max, BaselineValue);
        }

        foreach (var value in _previous)
        {
            Include(ref min, ref max, value);
        }

        Include(ref min, ref max, TargetValue);
        Include(ref min, ref max, RangeMinimum);
        Include(ref min, ref max, RangeMaximum);

        _min = double.IsNaN(Minimum) ? min : Minimum;
        _max = double.IsNaN(Maximum) ? max : Maximum;

        var inset = 0.0;

        if (!IsColumnLayout)
        {
            var markerExtent = 0.0;

            if (ShowLastMarker || ShowMinMarker || ShowMaxMarker || IsInteractive)
            {
                markerExtent = MarkerSize + 2;
            }

            if (IsSelectionEnabled && (IsInteractive || SelectedIndex >= 0))
            {
                markerExtent = SelectedMarkerSize;
            }

            var strokeExtent = ChartType == SparklineChartType.Dots ? DotDiameter : StrokeThickness;

            if (_previous.Length > 0)
            {
                strokeExtent = Math.Max(strokeExtent, PreviousStrokeThickness);
            }

            inset = Math.Max(strokeExtent, markerExtent) / 2;
        }

        _plotLeft = inset;
        _plotTop = inset;
        _plotWidth = Math.Max(0, _canvasWidth - inset * 2);
        _plotHeight = Math.Max(0, _canvasHeight - inset * 2);

        return true;
    }

    private double GetX(int index)
    {
        if (IsColumnLayout)
        {
            return _plotLeft + (FindSlot(index) + 0.5) * (_plotWidth / _visible.Length);
        }

        return GetLineX(index);
    }

    private double GetLineX(int index)
    {
        if (_pointCount <= 1)
        {
            return _plotLeft + _plotWidth / 2;
        }

        return _plotLeft + index * _plotWidth / (_pointCount - 1);
    }

    private double GetY(double value)
    {
        var range = _max - _min;

        if (range <= 0)
        {
            return _plotTop + _plotHeight / 2;
        }

        var ratio = Math.Clamp((value - _min) / range, 0, 1);
        return _plotTop + (1 - ratio) * _plotHeight;
    }

    private double GetBaselineY()
    {
        return ChartType == SparklineChartType.WinLoss ? _plotTop + _plotHeight / 2 : GetY(BaselineValue);
    }

    private int GetIndexAt(double x)
    {
        if (_visible.Length == 0 || _plotWidth <= 0)
        {
            return -1;
        }

        if (IsColumnLayout)
        {
            var slotWidth = _plotWidth / _visible.Length;
            var slot = (int)Math.Clamp(Math.Floor((x - _plotLeft) / slotWidth), 0, _visible.Length - 1);
            return _visible[slot];
        }

        if (_pointCount == 1)
        {
            return _visible[0];
        }

        var position = Math.Round((x - _plotLeft) / (_plotWidth / (_pointCount - 1)));
        var index = (int)Math.Clamp(position, 0, _data.Length - 1);
        return _visible[FindSlot(index)];
    }

    private Rect GetColumnRect(int index)
    {
        var slot = _plotWidth / _visible.Length;
        var columnWidth = Math.Max(1, slot - Math.Max(0, ColumnSpacing));
        var x = _plotLeft + FindSlot(index) * slot + (slot - columnWidth) / 2;
        var value = _data[index];

        if (ChartType == SparklineChartType.WinLoss)
        {
            var middle = _plotTop + _plotHeight / 2;
            var barHeight = Math.Max(1, _plotHeight / 2 - WinLossGap / 2);

            if (value == BaselineValue)
            {
                return new Rect(x, middle - 0.5, columnWidth, 1);
            }

            return value > BaselineValue
                ? new Rect(x, middle - WinLossGap / 2 - barHeight, columnWidth, barHeight)
                : new Rect(x, middle + WinLossGap / 2, columnWidth, barHeight);
        }

        var baselineY = GetY(BaselineValue);
        var y = GetY(value);
        var height = Math.Max(Math.Abs(y - baselineY), 1);

        return new Rect(x, Math.Min(y, baselineY), columnWidth, height);
    }

    private static PathGeometry CreateColumnGeometry(Rect rect, double radius, bool roundTop)
    {
        var geometry = new PathGeometry();
        geometry.Figures.Add(CreateColumnFigure(rect, radius, roundTop));
        return geometry;
    }

    private static PathFigure CreateColumnFigure(Rect rect, double radius, bool roundTop)
    {
        var r = Math.Max(0, Math.Min(radius, Math.Min(rect.Width / 2, rect.Height)));
        var left = rect.X;
        var top = rect.Y;
        var right = rect.X + rect.Width;
        var bottom = rect.Y + rect.Height;
        var figure = new PathFigure { IsClosed = true, IsFilled = true };

        if (roundTop)
        {
            figure.StartPoint = new Point(left, bottom);
            AddLine(figure, left, top + r);
            AddCorner(figure, left + r, top, r);
            AddLine(figure, right - r, top);
            AddCorner(figure, right, top + r, r);
            AddLine(figure, right, bottom);
        }
        else
        {
            figure.StartPoint = new Point(left, top);
            AddLine(figure, right, top);
            AddLine(figure, right, bottom - r);
            AddCorner(figure, right - r, bottom, r);
            AddLine(figure, left + r, bottom);
            AddCorner(figure, left, bottom - r, r);
        }

        return figure;
    }

    private static void AddLine(PathFigure figure, double x, double y)
    {
        figure.Segments.Add(new LineSegment { Point = new Point(x, y) });
    }

    private static void AddCorner(PathFigure figure, double x, double y, double radius)
    {
        if (radius <= 0)
        {
            AddLine(figure, x, y);
            return;
        }

        figure.Segments.Add(new ArcSegment
        {
            Point = new Point(x, y),
            Size = new Size(radius, radius),
            SweepDirection = SweepDirection.Clockwise
        });
    }

    private List<List<Point>> CreateRuns(double[] values, int[] indices)
    {
        var runs = new List<List<Point>>();
        List<Point>? current = null;

        foreach (var i in indices)
        {
            if (double.IsFinite(values[i]))
            {
                current ??= [];
                current.Add(new Point(GetLineX(i), GetY(values[i])));
            }
            else if (current is not null)
            {
                runs.Add(current);
                current = null;
            }
        }

        if (current is not null)
        {
            runs.Add(current);
        }

        return runs;
    }

    private void DrawLine(bool fillArea)
    {
        var runs = CreateRuns(_data, _visible);
        var lineGeometry = new PathGeometry();
        var areaGeometry = new PathGeometry();
        var baselineY = GetY(BaselineValue);

        foreach (var run in runs)
        {
            lineGeometry.Figures.Add(CreateFigure(run, false, baselineY));

            if (fillArea)
            {
                areaGeometry.Figures.Add(CreateFigure(run, true, baselineY));
            }
        }

        _linePath?.Data = lineGeometry;

        if (fillArea)
        {
            _areaPath?.Data = areaGeometry;
        }
    }

    private void DrawPrevious()
    {
        if (_previousPath is null || _previous.Length == 0)
        {
            return;
        }

        var geometry = new PathGeometry();

        foreach (var run in CreateRuns(_previous, _previousVisible))
        {
            geometry.Figures.Add(CreateFigure(run, false, 0));
        }

        _previousPath.Data = geometry;
    }

    private PathFigure CreateFigure(List<Point> run, bool closed, double baselineY)
    {
        var figure = new PathFigure { IsClosed = closed };

        if (closed)
        {
            figure.StartPoint = new Point(run[0].X, baselineY);
            figure.Segments.Add(new LineSegment { Point = run[0] });
        }
        else
        {
            figure.StartPoint = run[0];
        }

        if (run.Count == 1)
        {
            if (!closed)
            {
                figure.Segments.Add(new LineSegment { Point = run[0] });
            }
        }
        else if (ChartType == SparklineChartType.Step)
        {
            var points = new PointCollection();

            for (var i = 1; i < run.Count; i++)
            {
                points.Add(new Point(run[i].X, run[i - 1].Y));
                points.Add(run[i]);
            }

            figure.Segments.Add(new PolyLineSegment { Points = points });
        }
        else if (IsSmooth)
        {
            AddSmoothSegments(figure, run);
        }
        else
        {
            var points = new PointCollection();

            for (var i = 1; i < run.Count; i++)
            {
                points.Add(run[i]);
            }

            figure.Segments.Add(new PolyLineSegment { Points = points });
        }

        if (closed)
        {
            figure.Segments.Add(new LineSegment { Point = new Point(run[^1].X, baselineY) });
        }

        return figure;
    }

    private static void AddSmoothSegments(PathFigure figure, List<Point> run)
    {
        for (var i = 0; i < run.Count - 1; i++)
        {
            var p0 = run[Math.Max(i - 1, 0)];
            var p1 = run[i];
            var p2 = run[i + 1];
            var p3 = run[Math.Min(i + 2, run.Count - 1)];

            var minY = Math.Min(p1.Y, p2.Y);
            var maxY = Math.Max(p1.Y, p2.Y);

            var control1 = new Point(p1.X + (p2.X - p0.X) / 6, Math.Clamp(p1.Y + (p2.Y - p0.Y) / 6, minY, maxY));
            var control2 = new Point(p2.X - (p3.X - p1.X) / 6, Math.Clamp(p2.Y - (p3.Y - p1.Y) / 6, minY, maxY));

            figure.Segments.Add(new BezierSegment { Point1 = control1, Point2 = control2, Point3 = p2 });
        }
    }

    private void DrawDots()
    {
        if (_dotsPath is null)
        {
            return;
        }

        var dots = new GeometryGroup();
        var radius = DotDiameter / 2;

        foreach (var i in _visible)
        {
            if (double.IsFinite(_data[i]))
            {
                dots.Children.Add(new EllipseGeometry
                {
                    Center = new Point(GetLineX(i), GetY(_data[i])),
                    RadiusX = radius,
                    RadiusY = radius
                });
            }
        }

        _dotsPath.Data = dots;
    }

    private void DrawColumns()
    {
        var positive = new PathGeometry();
        var negative = new PathGeometry();
        var radius = Math.Max(0, ColumnCornerRadius);

        foreach (var i in _visible)
        {
            var value = _data[i];

            if (!double.IsFinite(value) || IsWinLossTie(value))
            {
                continue;
            }

            var isPositive = IsPositive(value);
            var figure = CreateColumnFigure(GetColumnRect(i), radius, isPositive);

            if (isPositive)
            {
                positive.Figures.Add(figure);
            }
            else
            {
                negative.Figures.Add(figure);
            }
        }

        _positiveColumnsPath?.Data = positive;
        _negativeColumnsPath?.Data = negative;
    }

    private void DrawMarkers()
    {
        var last = -1;
        var minIndex = -1;
        var maxIndex = -1;

        for (var i = 0; i < _data.Length; i++)
        {
            var value = _data[i];

            if (!double.IsFinite(value))
            {
                continue;
            }

            last = i;

            if (minIndex < 0 || value < _data[minIndex])
            {
                minIndex = i;
            }

            if (maxIndex < 0 || value > _data[maxIndex])
            {
                maxIndex = i;
            }
        }

        PositionMarker(_lastMarker, ShowLastMarker, last);
        PositionMarker(_minMarker, ShowMinMarker, minIndex);
        PositionMarker(_maxMarker, ShowMaxMarker, maxIndex);
    }

    private void PositionMarker(Ellipse? marker, bool isEnabled, int index)
    {
        if (marker is null)
        {
            return;
        }

        if (!isEnabled || index < 0)
        {
            marker.Visibility = Visibility.Collapsed;
            return;
        }

        Canvas.SetLeft(marker, GetLineX(index) - MarkerSize / 2);
        Canvas.SetTop(marker, GetY(_data[index]) - MarkerSize / 2);
        marker.Visibility = Visibility.Visible;
    }

    private void DrawBaseline()
    {
        if (_baselineLine is null || !ShowBaseline)
        {
            return;
        }

        var y = GetBaselineY();

        _baselineLine.X1 = 0;
        _baselineLine.X2 = _canvasWidth;
        _baselineLine.Y1 = y;
        _baselineLine.Y2 = y;
        _baselineLine.Visibility = Visibility.Visible;
    }

    private void UpdateDashes()
    {
        ApplyDashes(_baselineLine, BaselineDashArray, 3, 3);
        ApplyDashes(_targetLine, TargetDashArray);
        ApplyDashes(_previousPath, PreviousDashArray, 3, 3);
    }

    private static void ApplyDashes(Shape? shape, DoubleCollection? dashes, params double[] fallback)
    {
        if (shape is null)
        {
            return;
        }

        var source = dashes ?? (IEnumerable<double>)fallback;
        var result = new DoubleCollection();

        foreach (var value in source)
        {
            result.Add(value);
        }

        shape.StrokeDashArray = result;
    }

    private void DrawReferences()
    {
        var rangeState = "RangeCollapsed";
        var targetState = "TargetLineCollapsed";

        if (_isReady)
        {
            if (_rangeBand is not null && TryGetRange(out var low, out var high))
            {
                var top = GetY(high);
                var bottom = GetY(low);

                Canvas.SetLeft(_rangeBand, 0);
                Canvas.SetTop(_rangeBand, top);
                _rangeBand.Width = _canvasWidth;
                _rangeBand.Height = Math.Max(1, bottom - top);
                rangeState = "RangeVisible";
            }

            var target = TargetValue;

            if (_targetLine is not null && double.IsFinite(target) && target >= _min && target <= _max)
            {
                var y = GetY(target);

                _targetLine.X1 = 0;
                _targetLine.X2 = _canvasWidth;
                _targetLine.Y1 = y;
                _targetLine.Y2 = y;
                targetState = "TargetLineVisible";
            }
        }

        VisualStateManager.GoToState(this, rangeState, false);
        VisualStateManager.GoToState(this, targetState, false);
    }

    private bool TryGetRange(out double low, out double high)
    {
        var hasMinimum = double.IsFinite(RangeMinimum);
        var hasMaximum = double.IsFinite(RangeMaximum);

        low = hasMinimum ? RangeMinimum : _min;
        high = hasMaximum ? RangeMaximum : _max;

        if (!hasMinimum && !hasMaximum)
        {
            return false;
        }

        if (low > high)
        {
            (low, high) = (high, low);
        }

        return high >= _min && low <= _max;
    }
}
