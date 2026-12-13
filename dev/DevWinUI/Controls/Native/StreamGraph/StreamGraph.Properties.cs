namespace DevWinUI;

public partial class StreamGraph
{
    public IList<StreamGraphSeries>? Series
    {
        get { return (IList<StreamGraphSeries>?)GetValue(SeriesProperty); }
        set { SetValue(SeriesProperty, value); }
    }

    public static readonly DependencyProperty SeriesProperty =
        DependencyProperty.Register(nameof(Series), typeof(IList<StreamGraphSeries>), typeof(StreamGraph), new PropertyMetadata(null, OnSeriesChanged));

    public StreamGraphBaseline Baseline
    {
        get { return (StreamGraphBaseline)GetValue(BaselineProperty); }
        set { SetValue(BaselineProperty, value); }
    }

    public static readonly DependencyProperty BaselineProperty =
        DependencyProperty.Register(nameof(Baseline), typeof(StreamGraphBaseline), typeof(StreamGraph), new PropertyMetadata(StreamGraphBaseline.Wiggle, OnDataPropertyChanged));

    public StreamGraphOrder LayerOrder
    {
        get { return (StreamGraphOrder)GetValue(LayerOrderProperty); }
        set { SetValue(LayerOrderProperty, value); }
    }

    public static readonly DependencyProperty LayerOrderProperty =
        DependencyProperty.Register(nameof(LayerOrder), typeof(StreamGraphOrder), typeof(StreamGraph), new PropertyMetadata(StreamGraphOrder.InsideOut, OnDataPropertyChanged));

    public double Smoothness
    {
        get { return (double)GetValue(SmoothnessProperty); }
        set { SetValue(SmoothnessProperty, value); }
    }

    public static readonly DependencyProperty SmoothnessProperty =
        DependencyProperty.Register(nameof(Smoothness), typeof(double), typeof(StreamGraph), new PropertyMetadata(1.0, OnShapeChanged));

    public StreamGraphCurve CurveType
    {
        get { return (StreamGraphCurve)GetValue(CurveTypeProperty); }
        set { SetValue(CurveTypeProperty, value); }
    }

    public static readonly DependencyProperty CurveTypeProperty =
        DependencyProperty.Register(nameof(CurveType), typeof(StreamGraphCurve), typeof(StreamGraph), new PropertyMetadata(StreamGraphCurve.Monotone, OnShapeChanged));

    public StreamGraphPalette? Palette
    {
        get { return (StreamGraphPalette?)GetValue(PaletteProperty); }
        set { SetValue(PaletteProperty, value); }
    }

    public static readonly DependencyProperty PaletteProperty =
        DependencyProperty.Register(nameof(Palette), typeof(StreamGraphPalette), typeof(StreamGraph), new PropertyMetadata(null, OnDataPropertyChanged));

    public Brush? LayerStroke
    {
        get { return (Brush?)GetValue(LayerStrokeProperty); }
        set { SetValue(LayerStrokeProperty, value); }
    }

    public static readonly DependencyProperty LayerStrokeProperty =
        DependencyProperty.Register(nameof(LayerStroke), typeof(Brush), typeof(StreamGraph), new PropertyMetadata(null, OnStyleChanged));

    public double LayerStrokeThickness
    {
        get { return (double)GetValue(LayerStrokeThicknessProperty); }
        set { SetValue(LayerStrokeThicknessProperty, value); }
    }

    public static readonly DependencyProperty LayerStrokeThicknessProperty =
        DependencyProperty.Register(nameof(LayerStrokeThickness), typeof(double), typeof(StreamGraph), new PropertyMetadata(0.75, OnStyleChanged));

    public Brush? GridStroke
    {
        get { return (Brush?)GetValue(GridStrokeProperty); }
        set { SetValue(GridStrokeProperty, value); }
    }

    public static readonly DependencyProperty GridStrokeProperty =
        DependencyProperty.Register(nameof(GridStroke), typeof(Brush), typeof(StreamGraph), new PropertyMetadata(null, OnAxisChanged));

    public double AxisFontSize
    {
        get { return (double)GetValue(AxisFontSizeProperty); }
        set { SetValue(AxisFontSizeProperty, value); }
    }

    public static readonly DependencyProperty AxisFontSizeProperty =
        DependencyProperty.Register(nameof(AxisFontSize), typeof(double), typeof(StreamGraph), new PropertyMetadata(11.0, OnAxisChanged));

    public Brush? LabelLightForeground
    {
        get { return (Brush?)GetValue(LabelLightForegroundProperty); }
        set { SetValue(LabelLightForegroundProperty, value); }
    }

    public static readonly DependencyProperty LabelLightForegroundProperty =
        DependencyProperty.Register(nameof(LabelLightForeground), typeof(Brush), typeof(StreamGraph), new PropertyMetadata(null, OnStyleChanged));

    public Brush? LabelDarkForeground
    {
        get { return (Brush?)GetValue(LabelDarkForegroundProperty); }
        set { SetValue(LabelDarkForegroundProperty, value); }
    }

    public static readonly DependencyProperty LabelDarkForegroundProperty =
        DependencyProperty.Register(nameof(LabelDarkForeground), typeof(Brush), typeof(StreamGraph), new PropertyMetadata(null, OnStyleChanged));

    public Brush? GradientHighlight
    {
        get { return (Brush?)GetValue(GradientHighlightProperty); }
        set { SetValue(GradientHighlightProperty, value); }
    }

    public static readonly DependencyProperty GradientHighlightProperty =
        DependencyProperty.Register(nameof(GradientHighlight), typeof(Brush), typeof(StreamGraph), new PropertyMetadata(null, OnStyleChanged));

    public Brush? GradientShade
    {
        get { return (Brush?)GetValue(GradientShadeProperty); }
        set { SetValue(GradientShadeProperty, value); }
    }

    public static readonly DependencyProperty GradientShadeProperty =
        DependencyProperty.Register(nameof(GradientShade), typeof(Brush), typeof(StreamGraph), new PropertyMetadata(null, OnStyleChanged));

    public double GradientHighlightAmount
    {
        get { return (double)GetValue(GradientHighlightAmountProperty); }
        set { SetValue(GradientHighlightAmountProperty, value); }
    }

    public static readonly DependencyProperty GradientHighlightAmountProperty =
        DependencyProperty.Register(nameof(GradientHighlightAmount), typeof(double), typeof(StreamGraph), new PropertyMetadata(0.22, OnStyleChanged));

    public double GradientShadeAmount
    {
        get { return (double)GetValue(GradientShadeAmountProperty); }
        set { SetValue(GradientShadeAmountProperty, value); }
    }

    public static readonly DependencyProperty GradientShadeAmountProperty =
        DependencyProperty.Register(nameof(GradientShadeAmount), typeof(double), typeof(StreamGraph), new PropertyMetadata(0.18, OnStyleChanged));

    public double GradientBottomOpacity
    {
        get { return (double)GetValue(GradientBottomOpacityProperty); }
        set { SetValue(GradientBottomOpacityProperty, value); }
    }

    public static readonly DependencyProperty GradientBottomOpacityProperty =
        DependencyProperty.Register(nameof(GradientBottomOpacity), typeof(double), typeof(StreamGraph), new PropertyMetadata(0.5, OnStyleChanged));

    public TimeSpan AnimationDuration
    {
        get { return (TimeSpan)GetValue(AnimationDurationProperty); }
        set { SetValue(AnimationDurationProperty, value); }
    }

    public static readonly DependencyProperty AnimationDurationProperty =
        DependencyProperty.Register(nameof(AnimationDuration), typeof(TimeSpan), typeof(StreamGraph), new PropertyMetadata(TimeSpan.FromMilliseconds(650)));

    public bool AnimateIntro
    {
        get { return (bool)GetValue(AnimateIntroProperty); }
        set { SetValue(AnimateIntroProperty, value); }
    }

    public static readonly DependencyProperty AnimateIntroProperty =
        DependencyProperty.Register(nameof(AnimateIntro), typeof(bool), typeof(StreamGraph), new PropertyMetadata(true));

    public double HoverDimOpacity
    {
        get { return (double)GetValue(HoverDimOpacityProperty); }
        set { SetValue(HoverDimOpacityProperty, value); }
    }

    public static readonly DependencyProperty HoverDimOpacityProperty =
        DependencyProperty.Register(nameof(HoverDimOpacity), typeof(double), typeof(StreamGraph), new PropertyMetadata(0.4, OnStyleChanged));

    public bool GradientFill
    {
        get { return (bool)GetValue(GradientFillProperty); }
        set { SetValue(GradientFillProperty, value); }
    }

    public static readonly DependencyProperty GradientFillProperty =
        DependencyProperty.Register(nameof(GradientFill), typeof(bool), typeof(StreamGraph), new PropertyMetadata(true, OnStyleChanged));

    public bool ShowLayerLabels
    {
        get { return (bool)GetValue(ShowLayerLabelsProperty); }
        set { SetValue(ShowLayerLabelsProperty, value); }
    }

    public static readonly DependencyProperty ShowLayerLabelsProperty =
        DependencyProperty.Register(nameof(ShowLayerLabels), typeof(bool), typeof(StreamGraph), new PropertyMetadata(true, OnShapeChanged));

    public bool ShowAxis
    {
        get { return (bool)GetValue(ShowAxisProperty); }
        set { SetValue(ShowAxisProperty, value); }
    }

    public static readonly DependencyProperty ShowAxisProperty =
        DependencyProperty.Register(nameof(ShowAxis), typeof(bool), typeof(StreamGraph), new PropertyMetadata(true, OnAxisChanged));

    public bool ShowGrid
    {
        get { return (bool)GetValue(ShowGridProperty); }
        set { SetValue(ShowGridProperty, value); }
    }

    public static readonly DependencyProperty ShowGridProperty =
        DependencyProperty.Register(nameof(ShowGrid), typeof(bool), typeof(StreamGraph), new PropertyMetadata(true, OnAxisChanged));

    public IList<string>? XLabels
    {
        get { return (IList<string>?)GetValue(XLabelsProperty); }
        set { SetValue(XLabelsProperty, value); }
    }

    public static readonly DependencyProperty XLabelsProperty =
        DependencyProperty.Register(nameof(XLabels), typeof(IList<string>), typeof(StreamGraph), new PropertyMetadata(null, OnAxisChanged));

    public string ValueFormat
    {
        get { return (string)GetValue(ValueFormatProperty); }
        set { SetValue(ValueFormatProperty, value); }
    }

    public static readonly DependencyProperty ValueFormatProperty =
        DependencyProperty.Register(nameof(ValueFormat), typeof(string), typeof(StreamGraph), new PropertyMetadata("0.##"));

    public string ShareFormat
    {
        get { return (string)GetValue(ShareFormatProperty); }
        set { SetValue(ShareFormatProperty, value); }
    }

    public static readonly DependencyProperty ShareFormatProperty =
        DependencyProperty.Register(nameof(ShareFormat), typeof(string), typeof(StreamGraph), new PropertyMetadata(Strings.StreamGraph_ShareFormat.GetLocalized()));

    public StreamGraphSeries? SelectedSeries
    {
        get { return (StreamGraphSeries?)GetValue(SelectedSeriesProperty); }
        set { SetValue(SelectedSeriesProperty, value); }
    }

    public static readonly DependencyProperty SelectedSeriesProperty =
        DependencyProperty.Register(nameof(SelectedSeries), typeof(StreamGraphSeries), typeof(StreamGraph), new PropertyMetadata(null, OnSelectedChanged));

    public StreamGraphAxisMode AxisMode
    {
        get { return (StreamGraphAxisMode)GetValue(AxisModeProperty); }
        set { SetValue(AxisModeProperty, value); }
    }

    public static readonly DependencyProperty AxisModeProperty =
        DependencyProperty.Register(nameof(AxisMode), typeof(StreamGraphAxisMode), typeof(StreamGraph), new PropertyMetadata(StreamGraphAxisMode.Scrolling, OnAxisChanged));

    public StreamGraphScrollDirection ScrollDirection
    {
        get { return (StreamGraphScrollDirection)GetValue(ScrollDirectionProperty); }
        set { SetValue(ScrollDirectionProperty, value); }
    }

    public static readonly DependencyProperty ScrollDirectionProperty =
        DependencyProperty.Register(nameof(ScrollDirection), typeof(StreamGraphScrollDirection), typeof(StreamGraph), new PropertyMetadata(StreamGraphScrollDirection.RightToLeft, OnAxisChanged));

    public StreamGraphLabelMode LiveLabelMode
    {
        get { return (StreamGraphLabelMode)GetValue(LiveLabelModeProperty); }
        set { SetValue(LiveLabelModeProperty, value); }
    }

    public static readonly DependencyProperty LiveLabelModeProperty =
        DependencyProperty.Register(nameof(LiveLabelMode), typeof(StreamGraphLabelMode), typeof(StreamGraph), new PropertyMetadata(StreamGraphLabelMode.Once, OnLabelModeChanged));

    public int MaxPoints
    {
        get { return (int)GetValue(MaxPointsProperty); }
        set { SetValue(MaxPointsProperty, value); }
    }

    public static readonly DependencyProperty MaxPointsProperty =
        DependencyProperty.Register(nameof(MaxPoints), typeof(int), typeof(StreamGraph), new PropertyMetadata(0, OnDataPropertyChanged));
}
