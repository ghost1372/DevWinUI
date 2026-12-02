using System.Collections;

namespace DevWinUI;

public sealed partial class Heatmap
{
    public event TypedEventHandler<Heatmap, HeatmapCellEventArgs>? CellInvoked;

    public event TypedEventHandler<Heatmap, HeatmapCellEventArgs>? SelectionChanged;

    public event TypedEventHandler<Heatmap, HeatmapCellEventArgs>? CellPointerEntered;

    public object? ItemsSource
    {
        get { return GetValue(ItemsSourceProperty); }
        set { SetValue(ItemsSourceProperty, value); }
    }

    public static readonly DependencyProperty ItemsSourceProperty =
        DependencyProperty.Register(nameof(ItemsSource), typeof(object), typeof(Heatmap), new PropertyMetadata(null, OnRebuildChanged));

    public IEnumerable? RowHeaders
    {
        get { return (IEnumerable?)GetValue(RowHeadersProperty); }
        set { SetValue(RowHeadersProperty, value); }
    }

    public static readonly DependencyProperty RowHeadersProperty =
        DependencyProperty.Register(nameof(RowHeaders), typeof(IEnumerable), typeof(Heatmap), new PropertyMetadata(null, OnRebuildChanged));

    public IEnumerable? ColumnHeaders
    {
        get { return (IEnumerable?)GetValue(ColumnHeadersProperty); }
        set { SetValue(ColumnHeadersProperty, value); }
    }

    public static readonly DependencyProperty ColumnHeadersProperty =
        DependencyProperty.Register(nameof(ColumnHeaders), typeof(IEnumerable), typeof(Heatmap), new PropertyMetadata(null, OnRebuildChanged));

    public string RowAxisTitle
    {
        get { return (string)GetValue(RowAxisTitleProperty); }
        set { SetValue(RowAxisTitleProperty, value); }
    }

    public static readonly DependencyProperty RowAxisTitleProperty =
        DependencyProperty.Register(nameof(RowAxisTitle), typeof(string), typeof(Heatmap), new PropertyMetadata(string.Empty, OnRebuildChanged));

    public string ColumnAxisTitle
    {
        get { return (string)GetValue(ColumnAxisTitleProperty); }
        set { SetValue(ColumnAxisTitleProperty, value); }
    }

    public static readonly DependencyProperty ColumnAxisTitleProperty =
        DependencyProperty.Register(nameof(ColumnAxisTitle), typeof(string), typeof(Heatmap), new PropertyMetadata(string.Empty, OnRebuildChanged));

    public Brush? HeaderForeground
    {
        get { return (Brush?)GetValue(HeaderForegroundProperty); }
        set { SetValue(HeaderForegroundProperty, value); }
    }

    public static readonly DependencyProperty HeaderForegroundProperty =
        DependencyProperty.Register(nameof(HeaderForeground), typeof(Brush), typeof(Heatmap), new PropertyMetadata(null, OnRebuildChanged));

    public double CellWidth
    {
        get { return (double)GetValue(CellWidthProperty); }
        set { SetValue(CellWidthProperty, value); }
    }

    public static readonly DependencyProperty CellWidthProperty =
        DependencyProperty.Register(nameof(CellWidth), typeof(double), typeof(Heatmap), new PropertyMetadata(36d, OnRebuildChanged));

    public double CellHeight
    {
        get { return (double)GetValue(CellHeightProperty); }
        set { SetValue(CellHeightProperty, value); }
    }

    public static readonly DependencyProperty CellHeightProperty =
        DependencyProperty.Register(nameof(CellHeight), typeof(double), typeof(Heatmap), new PropertyMetadata(36d, OnRebuildChanged));

    public double CellSpacing
    {
        get { return (double)GetValue(CellSpacingProperty); }
        set { SetValue(CellSpacingProperty, value); }
    }

    public static readonly DependencyProperty CellSpacingProperty =
        DependencyProperty.Register(nameof(CellSpacing), typeof(double), typeof(Heatmap), new PropertyMetadata(2d, OnRebuildChanged));

    public CornerRadius CellCornerRadius
    {
        get { return (CornerRadius)GetValue(CellCornerRadiusProperty); }
        set { SetValue(CellCornerRadiusProperty, value); }
    }

    public static readonly DependencyProperty CellCornerRadiusProperty =
        DependencyProperty.Register(nameof(CellCornerRadius), typeof(CornerRadius), typeof(Heatmap), new PropertyMetadata(new CornerRadius(4), OnApplyChanged));

    public double CellFontSize
    {
        get { return (double)GetValue(CellFontSizeProperty); }
        set { SetValue(CellFontSizeProperty, value); }
    }

    public static readonly DependencyProperty CellFontSizeProperty =
        DependencyProperty.Register(nameof(CellFontSize), typeof(double), typeof(Heatmap), new PropertyMetadata(11d, OnApplyChanged));

    public DataTemplate? CellTemplate
    {
        get { return (DataTemplate?)GetValue(CellTemplateProperty); }
        set { SetValue(CellTemplateProperty, value); }
    }

    public static readonly DependencyProperty CellTemplateProperty =
        DependencyProperty.Register(nameof(CellTemplate), typeof(DataTemplate), typeof(Heatmap), new PropertyMetadata(null, OnApplyChanged));

    public bool AutoRange
    {
        get { return (bool)GetValue(AutoRangeProperty); }
        set { SetValue(AutoRangeProperty, value); }
    }

    public static readonly DependencyProperty AutoRangeProperty =
        DependencyProperty.Register(nameof(AutoRange), typeof(bool), typeof(Heatmap), new PropertyMetadata(true, OnRangeChanged));

    public double Minimum
    {
        get { return (double)GetValue(MinimumProperty); }
        set { SetValue(MinimumProperty, value); }
    }

    public static readonly DependencyProperty MinimumProperty =
        DependencyProperty.Register(nameof(Minimum), typeof(double), typeof(Heatmap), new PropertyMetadata(0d, OnRangeChanged));

    public double Maximum
    {
        get { return (double)GetValue(MaximumProperty); }
        set { SetValue(MaximumProperty, value); }
    }

    public static readonly DependencyProperty MaximumProperty =
        DependencyProperty.Register(nameof(Maximum), typeof(double), typeof(Heatmap), new PropertyMetadata(1d, OnRangeChanged));

    public double LowerPercentile
    {
        get { return (double)GetValue(LowerPercentileProperty); }
        set { SetValue(LowerPercentileProperty, value); }
    }

    public static readonly DependencyProperty LowerPercentileProperty =
        DependencyProperty.Register(nameof(LowerPercentile), typeof(double), typeof(Heatmap), new PropertyMetadata(0d, OnRangeChanged));

    public double UpperPercentile
    {
        get { return (double)GetValue(UpperPercentileProperty); }
        set { SetValue(UpperPercentileProperty, value); }
    }

    public static readonly DependencyProperty UpperPercentileProperty =
        DependencyProperty.Register(nameof(UpperPercentile), typeof(double), typeof(Heatmap), new PropertyMetadata(100d, OnRangeChanged));

    public double ActualMinimum
    {
        get { return (double)GetValue(ActualMinimumProperty); }
        private set { SetValue(ActualMinimumProperty, value); }
    }

    public static readonly DependencyProperty ActualMinimumProperty =
        DependencyProperty.Register(nameof(ActualMinimum), typeof(double), typeof(Heatmap), new PropertyMetadata(0d));

    public double ActualMaximum
    {
        get { return (double)GetValue(ActualMaximumProperty); }
        private set { SetValue(ActualMaximumProperty, value); }
    }

    public static readonly DependencyProperty ActualMaximumProperty =
        DependencyProperty.Register(nameof(ActualMaximum), typeof(double), typeof(Heatmap), new PropertyMetadata(1d));

    public double Midpoint
    {
        get { return (double)GetValue(MidpointProperty); }
        set { SetValue(MidpointProperty, value); }
    }

    public static readonly DependencyProperty MidpointProperty =
        DependencyProperty.Register(nameof(Midpoint), typeof(double), typeof(Heatmap), new PropertyMetadata(double.NaN, OnApplyChanged));

    public int StepCount
    {
        get { return (int)GetValue(StepCountProperty); }
        set { SetValue(StepCountProperty, value); }
    }

    public static readonly DependencyProperty StepCountProperty =
        DependencyProperty.Register(nameof(StepCount), typeof(int), typeof(Heatmap), new PropertyMetadata(0, OnApplyChanged));

    public DoubleCollection? Thresholds
    {
        get { return (DoubleCollection?)GetValue(ThresholdsProperty); }
        set { SetValue(ThresholdsProperty, value); }
    }

    public static readonly DependencyProperty ThresholdsProperty =
        DependencyProperty.Register(nameof(Thresholds), typeof(DoubleCollection), typeof(Heatmap), new PropertyMetadata(null, OnThresholdsChanged));

    public Brush? ColorScale
    {
        get { return (Brush?)GetValue(ColorScaleProperty); }
        set { SetValue(ColorScaleProperty, value); }
    }

    public static readonly DependencyProperty ColorScaleProperty =
        DependencyProperty.Register(nameof(ColorScale), typeof(Brush), typeof(Heatmap), new PropertyMetadata(null, OnColorScaleChanged));

    public bool IsReversed
    {
        get { return (bool)GetValue(IsReversedProperty); }
        set { SetValue(IsReversedProperty, value); }
    }

    public static readonly DependencyProperty IsReversedProperty =
        DependencyProperty.Register(nameof(IsReversed), typeof(bool), typeof(Heatmap), new PropertyMetadata(false, OnApplyChanged));

    public bool ShowValues
    {
        get { return (bool)GetValue(ShowValuesProperty); }
        set { SetValue(ShowValuesProperty, value); }
    }

    public static readonly DependencyProperty ShowValuesProperty =
        DependencyProperty.Register(nameof(ShowValues), typeof(bool), typeof(Heatmap), new PropertyMetadata(true, OnApplyChanged));

    public string ValueFormat
    {
        get { return (string)GetValue(ValueFormatProperty); }
        set { SetValue(ValueFormatProperty, value); }
    }

    public static readonly DependencyProperty ValueFormatProperty =
        DependencyProperty.Register(nameof(ValueFormat), typeof(string), typeof(Heatmap), new PropertyMetadata("0.##", OnApplyChanged));

    public Func<double, string>? ValueFormatter
    {
        get { return (Func<double, string>?)GetValue(ValueFormatterProperty); }
        set { SetValue(ValueFormatterProperty, value); }
    }

    public static readonly DependencyProperty ValueFormatterProperty =
        DependencyProperty.Register(nameof(ValueFormatter), typeof(Func<double, string>), typeof(Heatmap), new PropertyMetadata(null, OnApplyChanged));

    public Brush? NoDataBrush
    {
        get { return (Brush?)GetValue(NoDataBrushProperty); }
        set { SetValue(NoDataBrushProperty, value); }
    }

    public static readonly DependencyProperty NoDataBrushProperty =
        DependencyProperty.Register(nameof(NoDataBrush), typeof(Brush), typeof(Heatmap), new PropertyMetadata(null, OnApplyChanged));

    public Brush? NoDataFallbackBrush
    {
        get { return (Brush?)GetValue(NoDataFallbackBrushProperty); }
        set { SetValue(NoDataFallbackBrushProperty, value); }
    }

    public static readonly DependencyProperty NoDataFallbackBrushProperty =
        DependencyProperty.Register(nameof(NoDataFallbackBrush), typeof(Brush), typeof(Heatmap), new PropertyMetadata(null, OnApplyChanged));

    public Brush? NoDataHatchBrush
    {
        get { return (Brush?)GetValue(NoDataHatchBrushProperty); }
        set { SetValue(NoDataHatchBrushProperty, value); }
    }

    public static readonly DependencyProperty NoDataHatchBrushProperty =
        DependencyProperty.Register(nameof(NoDataHatchBrush), typeof(Brush), typeof(Heatmap), new PropertyMetadata(null, OnApplyChanged));

    public string NoDataText
    {
        get { return (string)GetValue(NoDataTextProperty); }
        set { SetValue(NoDataTextProperty, value); }
    }

    public static readonly DependencyProperty NoDataTextProperty =
        DependencyProperty.Register(nameof(NoDataText), typeof(string), typeof(Heatmap), new PropertyMetadata(string.Empty, OnApplyChanged));

    public HeatmapNoDataStyle NoDataStyle
    {
        get { return (HeatmapNoDataStyle)GetValue(NoDataStyleProperty); }
        set { SetValue(NoDataStyleProperty, value); }
    }

    public static readonly DependencyProperty NoDataStyleProperty =
        DependencyProperty.Register(nameof(NoDataStyle), typeof(HeatmapNoDataStyle), typeof(Heatmap), new PropertyMetadata(HeatmapNoDataStyle.Solid, OnApplyChanged));

    public HeatmapForegroundMode ForegroundMode
    {
        get { return (HeatmapForegroundMode)GetValue(ForegroundModeProperty); }
        set { SetValue(ForegroundModeProperty, value); }
    }

    public static readonly DependencyProperty ForegroundModeProperty =
        DependencyProperty.Register(nameof(ForegroundMode), typeof(HeatmapForegroundMode), typeof(Heatmap), new PropertyMetadata(HeatmapForegroundMode.Auto, OnApplyChanged));

    public Brush? LightCellForeground
    {
        get { return (Brush?)GetValue(LightCellForegroundProperty); }
        set { SetValue(LightCellForegroundProperty, value); }
    }

    public static readonly DependencyProperty LightCellForegroundProperty =
        DependencyProperty.Register(nameof(LightCellForeground), typeof(Brush), typeof(Heatmap), new PropertyMetadata(null, OnApplyChanged));

    public Brush? DarkCellForeground
    {
        get { return (Brush?)GetValue(DarkCellForegroundProperty); }
        set { SetValue(DarkCellForegroundProperty, value); }
    }

    public static readonly DependencyProperty DarkCellForegroundProperty =
        DependencyProperty.Register(nameof(DarkCellForeground), typeof(Brush), typeof(Heatmap), new PropertyMetadata(null, OnApplyChanged));

    public TimeSpan ColorTransitionDuration
    {
        get { return (TimeSpan)GetValue(ColorTransitionDurationProperty); }
        set { SetValue(ColorTransitionDurationProperty, value); }
    }

    public static readonly DependencyProperty ColorTransitionDurationProperty =
        DependencyProperty.Register(nameof(ColorTransitionDuration), typeof(TimeSpan), typeof(Heatmap), new PropertyMetadata(TimeSpan.Zero, OnApplyChanged));

    public bool ShowLegend
    {
        get { return (bool)GetValue(ShowLegendProperty); }
        set { SetValue(ShowLegendProperty, value); }
    }

    public static readonly DependencyProperty ShowLegendProperty =
        DependencyProperty.Register(nameof(ShowLegend), typeof(bool), typeof(Heatmap), new PropertyMetadata(true, OnApplyChanged));

    public double LegendWidth
    {
        get { return (double)GetValue(LegendWidthProperty); }
        set { SetValue(LegendWidthProperty, value); }
    }

    public static readonly DependencyProperty LegendWidthProperty =
        DependencyProperty.Register(nameof(LegendWidth), typeof(double), typeof(Heatmap), new PropertyMetadata(240d, OnApplyChanged));

    public int LegendTickCount
    {
        get { return (int)GetValue(LegendTickCountProperty); }
        set { SetValue(LegendTickCountProperty, value); }
    }

    public static readonly DependencyProperty LegendTickCountProperty =
        DependencyProperty.Register(nameof(LegendTickCount), typeof(int), typeof(Heatmap), new PropertyMetadata(2, OnApplyChanged));

    public bool IsSelectionEnabled
    {
        get { return (bool)GetValue(IsSelectionEnabledProperty); }
        set { SetValue(IsSelectionEnabledProperty, value); }
    }

    public static readonly DependencyProperty IsSelectionEnabledProperty =
        DependencyProperty.Register(nameof(IsSelectionEnabled), typeof(bool), typeof(Heatmap), new PropertyMetadata(true, OnSelectionPropertyChanged));

    public int SelectedRow
    {
        get { return (int)GetValue(SelectedRowProperty); }
        set { SetValue(SelectedRowProperty, value); }
    }

    public static readonly DependencyProperty SelectedRowProperty =
        DependencyProperty.Register(nameof(SelectedRow), typeof(int), typeof(Heatmap), new PropertyMetadata(-1, OnSelectionPropertyChanged));

    public int SelectedColumn
    {
        get { return (int)GetValue(SelectedColumnProperty); }
        set { SetValue(SelectedColumnProperty, value); }
    }

    public static readonly DependencyProperty SelectedColumnProperty =
        DependencyProperty.Register(nameof(SelectedColumn), typeof(int), typeof(Heatmap), new PropertyMetadata(-1, OnSelectionPropertyChanged));

    public Brush? SelectionBrush
    {
        get { return (Brush?)GetValue(SelectionBrushProperty); }
        set { SetValue(SelectionBrushProperty, value); }
    }

    public static readonly DependencyProperty SelectionBrushProperty =
        DependencyProperty.Register(nameof(SelectionBrush), typeof(Brush), typeof(Heatmap), new PropertyMetadata(null, OnSelectionPropertyChanged));

    public HeatmapDisplayMode DisplayMode
    {
        get { return (HeatmapDisplayMode)GetValue(DisplayModeProperty); }
        set { SetValue(DisplayModeProperty, value); }
    }

    public static readonly DependencyProperty DisplayModeProperty =
        DependencyProperty.Register(nameof(DisplayMode), typeof(HeatmapDisplayMode), typeof(Heatmap), new PropertyMetadata(HeatmapDisplayMode.Grid, OnRebuildChanged));

    public DateTimeOffset? CalendarStart
    {
        get { return (DateTimeOffset?)GetValue(CalendarStartProperty); }
        set { SetValue(CalendarStartProperty, value); }
    }

    public static readonly DependencyProperty CalendarStartProperty =
        DependencyProperty.Register(nameof(CalendarStart), typeof(DateTimeOffset?), typeof(Heatmap), new PropertyMetadata(null, OnRebuildChanged));

    public DateTimeOffset? CalendarEnd
    {
        get { return (DateTimeOffset?)GetValue(CalendarEndProperty); }
        set { SetValue(CalendarEndProperty, value); }
    }

    public static readonly DependencyProperty CalendarEndProperty =
        DependencyProperty.Register(nameof(CalendarEnd), typeof(DateTimeOffset?), typeof(Heatmap), new PropertyMetadata(null, OnRebuildChanged));

    public DayOfWeek FirstDayOfWeek
    {
        get { return (DayOfWeek)GetValue(FirstDayOfWeekProperty); }
        set { SetValue(FirstDayOfWeekProperty, value); }
    }

    public static readonly DependencyProperty FirstDayOfWeekProperty =
        DependencyProperty.Register(nameof(FirstDayOfWeek), typeof(DayOfWeek), typeof(Heatmap), new PropertyMetadata(DayOfWeek.Sunday, OnRebuildChanged));

    public double ColumnHeaderRotation
    {
        get { return (double)GetValue(ColumnHeaderRotationProperty); }
        set { SetValue(ColumnHeaderRotationProperty, value); }
    }

    public static readonly DependencyProperty ColumnHeaderRotationProperty =
        DependencyProperty.Register(nameof(ColumnHeaderRotation), typeof(double), typeof(Heatmap), new PropertyMetadata(0d, OnRebuildChanged));

    private static void OnRebuildChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((Heatmap)d).RequestRebuild();
    }

    private static void OnRangeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var heatmap = (Heatmap)d;
        heatmap._rangeDirty = true;
        heatmap.RequestApply();
    }

    private static void OnThresholdsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var heatmap = (Heatmap)d;
        heatmap._thresholdValues = null;
        heatmap.RequestApply();
    }

    private static void OnColorScaleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var heatmap = (Heatmap)d;
        heatmap._scale = null;
        heatmap.RequestApply();
    }

    private static void OnApplyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((Heatmap)d).RequestApply();
    }

    private static void OnSelectionPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var heatmap = (Heatmap)d;
        if (!heatmap._suppressSelection)
        {
            heatmap.ApplySelection(true);
        }
    }
}
