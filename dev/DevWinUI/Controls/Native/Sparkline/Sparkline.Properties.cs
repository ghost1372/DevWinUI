namespace DevWinUI;

public partial class Sparkline
{
    public IEnumerable<double>? Values
    {
        get { return (IEnumerable<double>?)GetValue(ValuesProperty); }
        set { SetValue(ValuesProperty, value); }
    }

    public static readonly DependencyProperty ValuesProperty =
        DependencyProperty.Register(nameof(Values), typeof(IEnumerable<double>), typeof(Sparkline), new PropertyMetadata(null, OnCollectionPropertyChanged));

    public IEnumerable<string>? Labels
    {
        get { return (IEnumerable<string>?)GetValue(LabelsProperty); }
        set { SetValue(LabelsProperty, value); }
    }

    public static readonly DependencyProperty LabelsProperty =
        DependencyProperty.Register(nameof(Labels), typeof(IEnumerable<string>), typeof(Sparkline), new PropertyMetadata(null, OnCollectionPropertyChanged));

    public SparklineChartType ChartType
    {
        get { return (SparklineChartType)GetValue(ChartTypeProperty); }
        set { SetValue(ChartTypeProperty, value); }
    }

    public static readonly DependencyProperty ChartTypeProperty =
        DependencyProperty.Register(nameof(ChartType), typeof(SparklineChartType), typeof(Sparkline), new PropertyMetadata(SparklineChartType.Line, OnRenderPropertyChanged));

    public double StrokeThickness
    {
        get { return (double)GetValue(StrokeThicknessProperty); }
        set { SetValue(StrokeThicknessProperty, value); }
    }

    public static readonly DependencyProperty StrokeThicknessProperty =
        DependencyProperty.Register(nameof(StrokeThickness), typeof(double), typeof(Sparkline), new PropertyMetadata(2d, OnRenderPropertyChanged));

    public bool IsSmooth
    {
        get { return (bool)GetValue(IsSmoothProperty); }
        set { SetValue(IsSmoothProperty, value); }
    }

    public static readonly DependencyProperty IsSmoothProperty =
        DependencyProperty.Register(nameof(IsSmooth), typeof(bool), typeof(Sparkline), new PropertyMetadata(false, OnRenderPropertyChanged));

    public double Minimum
    {
        get { return (double)GetValue(MinimumProperty); }
        set { SetValue(MinimumProperty, value); }
    }

    public static readonly DependencyProperty MinimumProperty =
        DependencyProperty.Register(nameof(Minimum), typeof(double), typeof(Sparkline), new PropertyMetadata(double.NaN, OnRenderPropertyChanged));

    public double Maximum
    {
        get { return (double)GetValue(MaximumProperty); }
        set { SetValue(MaximumProperty, value); }
    }

    public static readonly DependencyProperty MaximumProperty =
        DependencyProperty.Register(nameof(Maximum), typeof(double), typeof(Sparkline), new PropertyMetadata(double.NaN, OnRenderPropertyChanged));

    public double BaselineValue
    {
        get { return (double)GetValue(BaselineValueProperty); }
        set { SetValue(BaselineValueProperty, value); }
    }

    public static readonly DependencyProperty BaselineValueProperty =
        DependencyProperty.Register(nameof(BaselineValue), typeof(double), typeof(Sparkline), new PropertyMetadata(0d, OnRenderPropertyChanged));

    public bool ShowBaseline
    {
        get { return (bool)GetValue(ShowBaselineProperty); }
        set { SetValue(ShowBaselineProperty, value); }
    }

    public static readonly DependencyProperty ShowBaselineProperty =
        DependencyProperty.Register(nameof(ShowBaseline), typeof(bool), typeof(Sparkline), new PropertyMetadata(false, OnRenderPropertyChanged));

    public double ColumnSpacing
    {
        get { return (double)GetValue(ColumnSpacingProperty); }
        set { SetValue(ColumnSpacingProperty, value); }
    }

    public static readonly DependencyProperty ColumnSpacingProperty =
        DependencyProperty.Register(nameof(ColumnSpacing), typeof(double), typeof(Sparkline), new PropertyMetadata(2d, OnRenderPropertyChanged));

    public bool ShowLastMarker
    {
        get { return (bool)GetValue(ShowLastMarkerProperty); }
        set { SetValue(ShowLastMarkerProperty, value); }
    }

    public static readonly DependencyProperty ShowLastMarkerProperty =
        DependencyProperty.Register(nameof(ShowLastMarker), typeof(bool), typeof(Sparkline), new PropertyMetadata(false, OnRenderPropertyChanged));

    public bool ShowMinMarker
    {
        get { return (bool)GetValue(ShowMinMarkerProperty); }
        set { SetValue(ShowMinMarkerProperty, value); }
    }

    public static readonly DependencyProperty ShowMinMarkerProperty =
        DependencyProperty.Register(nameof(ShowMinMarker), typeof(bool), typeof(Sparkline), new PropertyMetadata(false, OnRenderPropertyChanged));

    public bool ShowMaxMarker
    {
        get { return (bool)GetValue(ShowMaxMarkerProperty); }
        set { SetValue(ShowMaxMarkerProperty, value); }
    }

    public static readonly DependencyProperty ShowMaxMarkerProperty =
        DependencyProperty.Register(nameof(ShowMaxMarker), typeof(bool), typeof(Sparkline), new PropertyMetadata(false, OnRenderPropertyChanged));

    public double MarkerSize
    {
        get { return (double)GetValue(MarkerSizeProperty); }
        set { SetValue(MarkerSizeProperty, value); }
    }

    public static readonly DependencyProperty MarkerSizeProperty =
        DependencyProperty.Register(nameof(MarkerSize), typeof(double), typeof(Sparkline), new PropertyMetadata(8d, OnRenderPropertyChanged));

    public bool IsInteractive
    {
        get { return (bool)GetValue(IsInteractiveProperty); }
        set { SetValue(IsInteractiveProperty, value); }
    }

    public static readonly DependencyProperty IsInteractiveProperty =
        DependencyProperty.Register(nameof(IsInteractive), typeof(bool), typeof(Sparkline), new PropertyMetadata(true, OnIsInteractiveChanged));

    public bool ShowCursorLine
    {
        get { return (bool)GetValue(ShowCursorLineProperty); }
        set { SetValue(ShowCursorLineProperty, value); }
    }

    public static readonly DependencyProperty ShowCursorLineProperty =
        DependencyProperty.Register(nameof(ShowCursorLine), typeof(bool), typeof(Sparkline), new PropertyMetadata(true, OnHoverPropertyChanged));

    public bool ShowHoverMarker
    {
        get { return (bool)GetValue(ShowHoverMarkerProperty); }
        set { SetValue(ShowHoverMarkerProperty, value); }
    }

    public static readonly DependencyProperty ShowHoverMarkerProperty =
        DependencyProperty.Register(nameof(ShowHoverMarker), typeof(bool), typeof(Sparkline), new PropertyMetadata(true, OnHoverPropertyChanged));

    public bool ShowValueLabel
    {
        get { return (bool)GetValue(ShowValueLabelProperty); }
        set { SetValue(ShowValueLabelProperty, value); }
    }

    public static readonly DependencyProperty ShowValueLabelProperty =
        DependencyProperty.Register(nameof(ShowValueLabel), typeof(bool), typeof(Sparkline), new PropertyMetadata(true, OnHoverPropertyChanged));

    public string? ValueFormat
    {
        get { return (string?)GetValue(ValueFormatProperty); }
        set { SetValue(ValueFormatProperty, value); }
    }

    public static readonly DependencyProperty ValueFormatProperty =
        DependencyProperty.Register(nameof(ValueFormat), typeof(string), typeof(Sparkline), new PropertyMetadata("0.##", OnHoverPropertyChanged));

    public bool ShowPointerOverBackground
    {
        get { return (bool)GetValue(ShowPointerOverBackgroundProperty); }
        set { SetValue(ShowPointerOverBackgroundProperty, value); }
    }

    public static readonly DependencyProperty ShowPointerOverBackgroundProperty =
        DependencyProperty.Register(nameof(ShowPointerOverBackground), typeof(bool), typeof(Sparkline), new PropertyMetadata(true, OnShowPointerOverBackgroundChanged));

    public int HoverIndex
    {
        get { return (int)GetValue(HoverIndexProperty); }
        set { SetValue(HoverIndexProperty, value); }
    }

    public static readonly DependencyProperty HoverIndexProperty =
        DependencyProperty.Register(nameof(HoverIndex), typeof(int), typeof(Sparkline), new PropertyMetadata(-1, OnHoverPropertyChanged));

    public double? HoverValue
    {
        get { return (double?)GetValue(HoverValueProperty); }
        set { SetValue(HoverValueProperty, value); }
    }

    public static readonly DependencyProperty HoverValueProperty =
        DependencyProperty.Register(nameof(HoverValue), typeof(double?), typeof(Sparkline), new PropertyMetadata(null));

    public bool IsSelectionEnabled
    {
        get { return (bool)GetValue(IsSelectionEnabledProperty); }
        set { SetValue(IsSelectionEnabledProperty, value); }
    }

    public static readonly DependencyProperty IsSelectionEnabledProperty =
        DependencyProperty.Register(nameof(IsSelectionEnabled), typeof(bool), typeof(Sparkline), new PropertyMetadata(true, OnIsSelectionEnabledChanged));

    public int SelectedIndex
    {
        get { return (int)GetValue(SelectedIndexProperty); }
        set { SetValue(SelectedIndexProperty, value); }
    }

    public static readonly DependencyProperty SelectedIndexProperty =
        DependencyProperty.Register(nameof(SelectedIndex), typeof(int), typeof(Sparkline), new PropertyMetadata(-1, OnSelectedIndexChanged));

    public double? SelectedValue
    {
        get { return (double?)GetValue(SelectedValueProperty); }
        set { SetValue(SelectedValueProperty, value); }
    }

    public static readonly DependencyProperty SelectedValueProperty =
        DependencyProperty.Register(nameof(SelectedValue), typeof(double?), typeof(Sparkline), new PropertyMetadata(null));

    public Brush? AreaBrush
    {
        get { return (Brush?)GetValue(AreaBrushProperty); }
        set { SetValue(AreaBrushProperty, value); }
    }

    public static readonly DependencyProperty AreaBrushProperty =
        DependencyProperty.Register(nameof(AreaBrush), typeof(Brush), typeof(Sparkline), new PropertyMetadata(null));

    public Brush? NegativeBrush
    {
        get { return (Brush?)GetValue(NegativeBrushProperty); }
        set { SetValue(NegativeBrushProperty, value); }
    }

    public static readonly DependencyProperty NegativeBrushProperty =
        DependencyProperty.Register(nameof(NegativeBrush), typeof(Brush), typeof(Sparkline), new PropertyMetadata(null));

    public Brush? BaselineBrush
    {
        get { return (Brush?)GetValue(BaselineBrushProperty); }
        set { SetValue(BaselineBrushProperty, value); }
    }

    public static readonly DependencyProperty BaselineBrushProperty =
        DependencyProperty.Register(nameof(BaselineBrush), typeof(Brush), typeof(Sparkline), new PropertyMetadata(null));

    public Brush? LastPointBrush
    {
        get { return (Brush?)GetValue(LastPointBrushProperty); }
        set { SetValue(LastPointBrushProperty, value); }
    }

    public static readonly DependencyProperty LastPointBrushProperty =
        DependencyProperty.Register(nameof(LastPointBrush), typeof(Brush), typeof(Sparkline), new PropertyMetadata(null));

    public Brush? MinPointBrush
    {
        get { return (Brush?)GetValue(MinPointBrushProperty); }
        set { SetValue(MinPointBrushProperty, value); }
    }

    public static readonly DependencyProperty MinPointBrushProperty =
        DependencyProperty.Register(nameof(MinPointBrush), typeof(Brush), typeof(Sparkline), new PropertyMetadata(null));

    public Brush? MaxPointBrush
    {
        get { return (Brush?)GetValue(MaxPointBrushProperty); }
        set { SetValue(MaxPointBrushProperty, value); }
    }

    public static readonly DependencyProperty MaxPointBrushProperty =
        DependencyProperty.Register(nameof(MaxPointBrush), typeof(Brush), typeof(Sparkline), new PropertyMetadata(null));

    public Brush? CursorBrush
    {
        get { return (Brush?)GetValue(CursorBrushProperty); }
        set { SetValue(CursorBrushProperty, value); }
    }

    public static readonly DependencyProperty CursorBrushProperty =
        DependencyProperty.Register(nameof(CursorBrush), typeof(Brush), typeof(Sparkline), new PropertyMetadata(null));

    public Brush? SelectionBrush
    {
        get { return (Brush?)GetValue(SelectionBrushProperty); }
        set { SetValue(SelectionBrushProperty, value); }
    }

    public static readonly DependencyProperty SelectionBrushProperty =
        DependencyProperty.Register(nameof(SelectionBrush), typeof(Brush), typeof(Sparkline), new PropertyMetadata(null));

    public Brush? ColumnHighlightBrush
    {
        get { return (Brush?)GetValue(ColumnHighlightBrushProperty); }
        set { SetValue(ColumnHighlightBrushProperty, value); }
    }

    public static readonly DependencyProperty ColumnHighlightBrushProperty =
        DependencyProperty.Register(nameof(ColumnHighlightBrush), typeof(Brush), typeof(Sparkline), new PropertyMetadata(null));

    public double ColumnCornerRadius
    {
        get { return (double)GetValue(ColumnCornerRadiusProperty); }
        set { SetValue(ColumnCornerRadiusProperty, value); }
    }

    public static readonly DependencyProperty ColumnCornerRadiusProperty =
        DependencyProperty.Register(nameof(ColumnCornerRadius), typeof(double), typeof(Sparkline), new PropertyMetadata(2d, OnRenderPropertyChanged));

    public SparklineTrendColoring TrendColoring
    {
        get { return (SparklineTrendColoring)GetValue(TrendColoringProperty); }
        set { SetValue(TrendColoringProperty, value); }
    }

    public static readonly DependencyProperty TrendColoringProperty =
        DependencyProperty.Register(nameof(TrendColoring), typeof(SparklineTrendColoring), typeof(Sparkline), new PropertyMetadata(SparklineTrendColoring.Normal, OnTrendPropertyChanged));

    public double TrendThreshold
    {
        get { return (double)GetValue(TrendThresholdProperty); }
        set { SetValue(TrendThresholdProperty, value); }
    }

    public static readonly DependencyProperty TrendThresholdProperty =
        DependencyProperty.Register(nameof(TrendThreshold), typeof(double), typeof(Sparkline), new PropertyMetadata(0d, OnTrendPropertyChanged));

    public SparklineTrend Trend
    {
        get { return (SparklineTrend)GetValue(TrendProperty); }
        set { SetValue(TrendProperty, value); }
    }

    public static readonly DependencyProperty TrendProperty =
        DependencyProperty.Register(nameof(Trend), typeof(SparklineTrend), typeof(Sparkline), new PropertyMetadata(SparklineTrend.None));

    public bool IsEntranceAnimationEnabled
    {
        get { return (bool)GetValue(IsEntranceAnimationEnabledProperty); }
        set { SetValue(IsEntranceAnimationEnabledProperty, value); }
    }

    public static readonly DependencyProperty IsEntranceAnimationEnabledProperty =
        DependencyProperty.Register(nameof(IsEntranceAnimationEnabled), typeof(bool), typeof(Sparkline), new PropertyMetadata(true));

    public double TargetValue
    {
        get { return (double)GetValue(TargetValueProperty); }
        set { SetValue(TargetValueProperty, value); }
    }

    public static readonly DependencyProperty TargetValueProperty =
        DependencyProperty.Register(nameof(TargetValue), typeof(double), typeof(Sparkline), new PropertyMetadata(double.NaN, OnRenderPropertyChanged));

    public Brush? TargetBrush
    {
        get { return (Brush?)GetValue(TargetBrushProperty); }
        set { SetValue(TargetBrushProperty, value); }
    }

    public static readonly DependencyProperty TargetBrushProperty =
        DependencyProperty.Register(nameof(TargetBrush), typeof(Brush), typeof(Sparkline), new PropertyMetadata(null));

    public double RangeMinimum
    {
        get { return (double)GetValue(RangeMinimumProperty); }
        set { SetValue(RangeMinimumProperty, value); }
    }

    public static readonly DependencyProperty RangeMinimumProperty =
        DependencyProperty.Register(nameof(RangeMinimum), typeof(double), typeof(Sparkline), new PropertyMetadata(double.NaN, OnRenderPropertyChanged));

    public double RangeMaximum
    {
        get { return (double)GetValue(RangeMaximumProperty); }
        set { SetValue(RangeMaximumProperty, value); }
    }

    public static readonly DependencyProperty RangeMaximumProperty =
        DependencyProperty.Register(nameof(RangeMaximum), typeof(double), typeof(Sparkline), new PropertyMetadata(double.NaN, OnRenderPropertyChanged));

    public Brush? RangeBrush
    {
        get { return (Brush?)GetValue(RangeBrushProperty); }
        set { SetValue(RangeBrushProperty, value); }
    }

    public static readonly DependencyProperty RangeBrushProperty =
        DependencyProperty.Register(nameof(RangeBrush), typeof(Brush), typeof(Sparkline), new PropertyMetadata(null));

    public IEnumerable<double>? PreviousValues
    {
        get { return (IEnumerable<double>?)GetValue(PreviousValuesProperty); }
        set { SetValue(PreviousValuesProperty, value); }
    }

    public static readonly DependencyProperty PreviousValuesProperty =
        DependencyProperty.Register(nameof(PreviousValues), typeof(IEnumerable<double>), typeof(Sparkline), new PropertyMetadata(null, OnCollectionPropertyChanged));

    public Brush? PreviousBrush
    {
        get { return (Brush?)GetValue(PreviousBrushProperty); }
        set { SetValue(PreviousBrushProperty, value); }
    }

    public static readonly DependencyProperty PreviousBrushProperty =
        DependencyProperty.Register(nameof(PreviousBrush), typeof(Brush), typeof(Sparkline), new PropertyMetadata(null));

    public double PreviousStrokeThickness
    {
        get { return (double)GetValue(PreviousStrokeThicknessProperty); }
        set { SetValue(PreviousStrokeThicknessProperty, value); }
    }

    public static readonly DependencyProperty PreviousStrokeThicknessProperty =
        DependencyProperty.Register(nameof(PreviousStrokeThickness), typeof(double), typeof(Sparkline), new PropertyMetadata(1.5d, OnRenderPropertyChanged));

    public double? HoverPreviousValue
    {
        get { return (double?)GetValue(HoverPreviousValueProperty); }
        set { SetValue(HoverPreviousValueProperty, value); }
    }

    public static readonly DependencyProperty HoverPreviousValueProperty =
        DependencyProperty.Register(nameof(HoverPreviousValue), typeof(double?), typeof(Sparkline), new PropertyMetadata(null));

    public bool IsDownsamplingEnabled
    {
        get { return (bool)GetValue(IsDownsamplingEnabledProperty); }
        set { SetValue(IsDownsamplingEnabledProperty, value); }
    }

    public static readonly DependencyProperty IsDownsamplingEnabledProperty =
        DependencyProperty.Register(nameof(IsDownsamplingEnabled), typeof(bool), typeof(Sparkline), new PropertyMetadata(true, OnRenderPropertyChanged));

    public int MaxPoints
    {
        get { return (int)GetValue(MaxPointsProperty); }
        set { SetValue(MaxPointsProperty, value); }
    }

    public static readonly DependencyProperty MaxPointsProperty =
        DependencyProperty.Register(nameof(MaxPoints), typeof(int), typeof(Sparkline), new PropertyMetadata(0, OnRenderPropertyChanged));

    public int RenderedPointCount
    {
        get { return (int)GetValue(RenderedPointCountProperty); }
        set { SetValue(RenderedPointCountProperty, value); }
    }

    public static readonly DependencyProperty RenderedPointCountProperty =
        DependencyProperty.Register(nameof(RenderedPointCount), typeof(int), typeof(Sparkline), new PropertyMetadata(0));

    public DoubleCollection? BaselineDashArray
    {
        get { return (DoubleCollection?)GetValue(BaselineDashArrayProperty); }
        set { SetValue(BaselineDashArrayProperty, value); }
    }

    public static readonly DependencyProperty BaselineDashArrayProperty =
        DependencyProperty.Register(nameof(BaselineDashArray), typeof(DoubleCollection), typeof(Sparkline), new PropertyMetadata(null, OnDashPropertyChanged));

    public DoubleCollection? TargetDashArray
    {
        get { return (DoubleCollection?)GetValue(TargetDashArrayProperty); }
        set { SetValue(TargetDashArrayProperty, value); }
    }

    public static readonly DependencyProperty TargetDashArrayProperty =
        DependencyProperty.Register(nameof(TargetDashArray), typeof(DoubleCollection), typeof(Sparkline), new PropertyMetadata(null, OnDashPropertyChanged));

    public DoubleCollection? PreviousDashArray
    {
        get { return (DoubleCollection?)GetValue(PreviousDashArrayProperty); }
        set { SetValue(PreviousDashArrayProperty, value); }
    }

    public static readonly DependencyProperty PreviousDashArrayProperty =
        DependencyProperty.Register(nameof(PreviousDashArray), typeof(DoubleCollection), typeof(Sparkline), new PropertyMetadata(null, OnDashPropertyChanged));
}
