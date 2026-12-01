namespace DevWinUI;

public partial class ThermometerGaugeLiquid
{
    public double Minimum
    {
        get { return (double)GetValue(MinimumProperty); }
        set { SetValue(MinimumProperty, value); }
    }

    public static readonly DependencyProperty MinimumProperty =
        DependencyProperty.Register(nameof(Minimum), typeof(double), typeof(ThermometerGaugeLiquid), new PropertyMetadata(0.0, OnLayoutPropertyChanged));

    public double Maximum
    {
        get { return (double)GetValue(MaximumProperty); }
        set { SetValue(MaximumProperty, value); }
    }

    public static readonly DependencyProperty MaximumProperty =
        DependencyProperty.Register(nameof(Maximum), typeof(double), typeof(ThermometerGaugeLiquid), new PropertyMetadata(100.0, OnLayoutPropertyChanged));

    public double Value
    {
        get { return (double)GetValue(ValueProperty); }
        set { SetValue(ValueProperty, value); }
    }

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(nameof(Value), typeof(double), typeof(ThermometerGaugeLiquid), new PropertyMetadata(0.0, OnValuePropertyChanged));

    public string Unit
    {
        get { return (string)GetValue(UnitProperty); }
        set { SetValue(UnitProperty, value); }
    }

    public static readonly DependencyProperty UnitProperty =
        DependencyProperty.Register(nameof(Unit), typeof(string), typeof(ThermometerGaugeLiquid), new PropertyMetadata("°C", OnLayoutPropertyChanged));

    public string Caption
    {
        get { return (string)GetValue(CaptionProperty); }
        set { SetValue(CaptionProperty, value); }
    }

    public static readonly DependencyProperty CaptionProperty =
        DependencyProperty.Register(nameof(Caption), typeof(string), typeof(ThermometerGaugeLiquid), new PropertyMetadata(string.Empty, OnLayoutPropertyChanged));

    public string Description
    {
        get { return (string)GetValue(DescriptionProperty); }
        set { SetValue(DescriptionProperty, value); }
    }

    public static readonly DependencyProperty DescriptionProperty =
        DependencyProperty.Register(nameof(Description), typeof(string), typeof(ThermometerGaugeLiquid), new PropertyMetadata(string.Empty, OnLayoutPropertyChanged));

    public bool IsAnimated
    {
        get { return (bool)GetValue(IsAnimatedProperty); }
        set { SetValue(IsAnimatedProperty, value); }
    }

    public static readonly DependencyProperty IsAnimatedProperty =
        DependencyProperty.Register(nameof(IsAnimated), typeof(bool), typeof(ThermometerGaugeLiquid), new PropertyMetadata(true, OnIsAnimatedChanged));

    public TimeSpan AnimationDuration
    {
        get { return (TimeSpan)GetValue(AnimationDurationProperty); }
        set { SetValue(AnimationDurationProperty, value); }
    }

    public static readonly DependencyProperty AnimationDurationProperty =
        DependencyProperty.Register(nameof(AnimationDuration), typeof(TimeSpan), typeof(ThermometerGaugeLiquid), new PropertyMetadata(TimeSpan.FromMilliseconds(400)));

    public double MajorTickInterval
    {
        get { return (double)GetValue(MajorTickIntervalProperty); }
        set { SetValue(MajorTickIntervalProperty, value); }
    }

    public static readonly DependencyProperty MajorTickIntervalProperty =
        DependencyProperty.Register(nameof(MajorTickInterval), typeof(double), typeof(ThermometerGaugeLiquid), new PropertyMetadata(20.0, OnLayoutPropertyChanged));

    public int MinorTicksPerInterval
    {
        get { return (int)GetValue(MinorTicksPerIntervalProperty); }
        set { SetValue(MinorTicksPerIntervalProperty, value); }
    }

    public static readonly DependencyProperty MinorTicksPerIntervalProperty =
        DependencyProperty.Register(nameof(MinorTicksPerInterval), typeof(int), typeof(ThermometerGaugeLiquid), new PropertyMetadata(4, OnLayoutPropertyChanged));

    public ThermometerTickPlacement TickPlacement
    {
        get { return (ThermometerTickPlacement)GetValue(TickPlacementProperty); }
        set { SetValue(TickPlacementProperty, value); }
    }

    public static readonly DependencyProperty TickPlacementProperty =
        DependencyProperty.Register(nameof(TickPlacement), typeof(ThermometerTickPlacement), typeof(ThermometerGaugeLiquid), new PropertyMetadata(ThermometerTickPlacement.Right, OnLayoutPropertyChanged));

    public string TickLabelFormat
    {
        get { return (string)GetValue(TickLabelFormatProperty); }
        set { SetValue(TickLabelFormatProperty, value); }
    }

    public static readonly DependencyProperty TickLabelFormatProperty =
        DependencyProperty.Register(nameof(TickLabelFormat), typeof(string), typeof(ThermometerGaugeLiquid), new PropertyMetadata("0.##", OnLayoutPropertyChanged));

    public bool ShowTicks
    {
        get { return (bool)GetValue(ShowTicksProperty); }
        set { SetValue(ShowTicksProperty, value); }
    }

    public static readonly DependencyProperty ShowTicksProperty =
        DependencyProperty.Register(nameof(ShowTicks), typeof(bool), typeof(ThermometerGaugeLiquid), new PropertyMetadata(true, OnLayoutPropertyChanged));

    public bool ShowMinorTicks
    {
        get { return (bool)GetValue(ShowMinorTicksProperty); }
        set { SetValue(ShowMinorTicksProperty, value); }
    }

    public static readonly DependencyProperty ShowMinorTicksProperty =
        DependencyProperty.Register(nameof(ShowMinorTicks), typeof(bool), typeof(ThermometerGaugeLiquid), new PropertyMetadata(true, OnLayoutPropertyChanged));

    public bool ShowLabels
    {
        get { return (bool)GetValue(ShowLabelsProperty); }
        set { SetValue(ShowLabelsProperty, value); }
    }

    public static readonly DependencyProperty ShowLabelsProperty =
        DependencyProperty.Register(nameof(ShowLabels), typeof(bool), typeof(ThermometerGaugeLiquid), new PropertyMetadata(true, OnLayoutPropertyChanged));

    public bool ShowFrame
    {
        get { return (bool)GetValue(ShowFrameProperty); }
        set { SetValue(ShowFrameProperty, value); }
    }

    public static readonly DependencyProperty ShowFrameProperty =
        DependencyProperty.Register(nameof(ShowFrame), typeof(bool), typeof(ThermometerGaugeLiquid), new PropertyMetadata(true, OnLayoutPropertyChanged));

    public bool ShowReadout
    {
        get { return (bool)GetValue(ShowReadoutProperty); }
        set { SetValue(ShowReadoutProperty, value); }
    }

    public static readonly DependencyProperty ShowReadoutProperty =
        DependencyProperty.Register(nameof(ShowReadout), typeof(bool), typeof(ThermometerGaugeLiquid), new PropertyMetadata(true, OnLayoutPropertyChanged));

    public bool ShowMarker
    {
        get { return (bool)GetValue(ShowMarkerProperty); }
        set { SetValue(ShowMarkerProperty, value); }
    }

    public static readonly DependencyProperty ShowMarkerProperty =
        DependencyProperty.Register(nameof(ShowMarker), typeof(bool), typeof(ThermometerGaugeLiquid), new PropertyMetadata(true, OnLayoutPropertyChanged));

    public bool IsLiquidTopRounded
    {
        get { return (bool)GetValue(IsLiquidTopRoundedProperty); }
        set { SetValue(IsLiquidTopRoundedProperty, value); }
    }

    public static readonly DependencyProperty IsLiquidTopRoundedProperty =
        DependencyProperty.Register(nameof(IsLiquidTopRounded), typeof(bool), typeof(ThermometerGaugeLiquid), new PropertyMetadata(false, OnLayoutPropertyChanged));

    public double FrameThickness
    {
        get { return (double)GetValue(FrameThicknessProperty); }
        set { SetValue(FrameThicknessProperty, value); }
    }

    public static readonly DependencyProperty FrameThicknessProperty =
        DependencyProperty.Register(nameof(FrameThickness), typeof(double), typeof(ThermometerGaugeLiquid), new PropertyMetadata(2.0, OnLayoutPropertyChanged));

    public ThermometerSide ReadoutPlacement
    {
        get { return (ThermometerSide)GetValue(ReadoutPlacementProperty); }
        set { SetValue(ReadoutPlacementProperty, value); }
    }

    public static readonly DependencyProperty ReadoutPlacementProperty =
        DependencyProperty.Register(nameof(ReadoutPlacement), typeof(ThermometerSide), typeof(ThermometerGaugeLiquid), new PropertyMetadata(ThermometerSide.Left, OnLayoutPropertyChanged));

    public ThermometerReadoutStyle ReadoutStyle
    {
        get { return (ThermometerReadoutStyle)GetValue(ReadoutStyleProperty); }
        set { SetValue(ReadoutStyleProperty, value); }
    }

    public static readonly DependencyProperty ReadoutStyleProperty =
        DependencyProperty.Register(nameof(ReadoutStyle), typeof(ThermometerReadoutStyle), typeof(ThermometerGaugeLiquid), new PropertyMetadata(ThermometerReadoutStyle.Text, OnLayoutPropertyChanged));

    public string ReadoutFormat
    {
        get { return (string)GetValue(ReadoutFormatProperty); }
        set { SetValue(ReadoutFormatProperty, value); }
    }

    public static readonly DependencyProperty ReadoutFormatProperty =
        DependencyProperty.Register(nameof(ReadoutFormat), typeof(string), typeof(ThermometerGaugeLiquid), new PropertyMetadata("0.#", OnLayoutPropertyChanged));

    public double ReadoutFontSize
    {
        get { return (double)GetValue(ReadoutFontSizeProperty); }
        set { SetValue(ReadoutFontSizeProperty, value); }
    }

    public static readonly DependencyProperty ReadoutFontSizeProperty =
        DependencyProperty.Register(nameof(ReadoutFontSize), typeof(double), typeof(ThermometerGaugeLiquid), new PropertyMetadata(12.0, OnLayoutPropertyChanged));

    public double LargeReadoutFontSize
    {
        get { return (double)GetValue(LargeReadoutFontSizeProperty); }
        set { SetValue(LargeReadoutFontSizeProperty, value); }
    }

    public static readonly DependencyProperty LargeReadoutFontSizeProperty =
        DependencyProperty.Register(nameof(LargeReadoutFontSize), typeof(double), typeof(ThermometerGaugeLiquid), new PropertyMetadata(44.0, OnLayoutPropertyChanged));

    public ThermometerColorMode ColorMode
    {
        get { return (ThermometerColorMode)GetValue(ColorModeProperty); }
        set { SetValue(ColorModeProperty, value); }
    }

    public static readonly DependencyProperty ColorModeProperty =
        DependencyProperty.Register(nameof(ColorMode), typeof(ThermometerColorMode), typeof(ThermometerGaugeLiquid), new PropertyMetadata(ThermometerColorMode.Fixed, OnColorPropertyChanged));

    public ThermometerColorPreset ColorPreset
    {
        get { return (ThermometerColorPreset)GetValue(ColorPresetProperty); }
        set { SetValue(ColorPresetProperty, value); }
    }

    public static readonly DependencyProperty ColorPresetProperty =
        DependencyProperty.Register(nameof(ColorPreset), typeof(ThermometerColorPreset), typeof(ThermometerGaugeLiquid), new PropertyMetadata(ThermometerColorPreset.Custom, OnColorPropertyChanged));

    public GradientBrush ColorScaleBrush
    {
        get { return (GradientBrush)GetValue(ColorScaleBrushProperty); }
        set { SetValue(ColorScaleBrushProperty, value); }
    }

    public static readonly DependencyProperty ColorScaleBrushProperty =
        DependencyProperty.Register(nameof(ColorScaleBrush), typeof(GradientBrush), typeof(ThermometerGaugeLiquid), new PropertyMetadata(null, OnColorPropertyChanged));

    public bool IsColorGradient
    {
        get { return (bool)GetValue(IsColorGradientProperty); }
        set { SetValue(IsColorGradientProperty, value); }
    }

    public static readonly DependencyProperty IsColorGradientProperty =
        DependencyProperty.Register(nameof(IsColorGradient), typeof(bool), typeof(ThermometerGaugeLiquid), new PropertyMetadata(true, OnColorPropertyChanged));

    public bool ColorizeReadout
    {
        get { return (bool)GetValue(ColorizeReadoutProperty); }
        set { SetValue(ColorizeReadoutProperty, value); }
    }

    public static readonly DependencyProperty ColorizeReadoutProperty =
        DependencyProperty.Register(nameof(ColorizeReadout), typeof(bool), typeof(ThermometerGaugeLiquid), new PropertyMetadata(false, OnBrushPropertyChanged));

    public Brush LiquidBrush
    {
        get { return (Brush)GetValue(LiquidBrushProperty); }
        set { SetValue(LiquidBrushProperty, value); }
    }

    public static readonly DependencyProperty LiquidBrushProperty =
        DependencyProperty.Register(nameof(LiquidBrush), typeof(Brush), typeof(ThermometerGaugeLiquid), new PropertyMetadata(null, OnBrushPropertyChanged));

    public Brush TrackBrush
    {
        get { return (Brush)GetValue(TrackBrushProperty); }
        set { SetValue(TrackBrushProperty, value); }
    }

    public static readonly DependencyProperty TrackBrushProperty =
        DependencyProperty.Register(nameof(TrackBrush), typeof(Brush), typeof(ThermometerGaugeLiquid), new PropertyMetadata(null));

    public Brush FrameBrush
    {
        get { return (Brush)GetValue(FrameBrushProperty); }
        set { SetValue(FrameBrushProperty, value); }
    }

    public static readonly DependencyProperty FrameBrushProperty =
        DependencyProperty.Register(nameof(FrameBrush), typeof(Brush), typeof(ThermometerGaugeLiquid), new PropertyMetadata(null));

    public Brush TickBrush
    {
        get { return (Brush)GetValue(TickBrushProperty); }
        set { SetValue(TickBrushProperty, value); }
    }

    public static readonly DependencyProperty TickBrushProperty =
        DependencyProperty.Register(nameof(TickBrush), typeof(Brush), typeof(ThermometerGaugeLiquid), new PropertyMetadata(null));

    public Brush MarkerBrush
    {
        get { return (Brush)GetValue(MarkerBrushProperty); }
        set { SetValue(MarkerBrushProperty, value); }
    }

    public static readonly DependencyProperty MarkerBrushProperty =
        DependencyProperty.Register(nameof(MarkerBrush), typeof(Brush), typeof(ThermometerGaugeLiquid), new PropertyMetadata(null, OnBrushPropertyChanged));

    public Brush ReadoutForeground
    {
        get { return (Brush)GetValue(ReadoutForegroundProperty); }
        set { SetValue(ReadoutForegroundProperty, value); }
    }

    public static readonly DependencyProperty ReadoutForegroundProperty =
        DependencyProperty.Register(nameof(ReadoutForeground), typeof(Brush), typeof(ThermometerGaugeLiquid), new PropertyMetadata(null, OnBrushPropertyChanged));

    public Brush ReadoutBackground
    {
        get { return (Brush)GetValue(ReadoutBackgroundProperty); }
        set { SetValue(ReadoutBackgroundProperty, value); }
    }

    public static readonly DependencyProperty ReadoutBackgroundProperty =
        DependencyProperty.Register(nameof(ReadoutBackground), typeof(Brush), typeof(ThermometerGaugeLiquid), new PropertyMetadata(null, OnBrushPropertyChanged));

    public Brush CalloutForeground
    {
        get { return (Brush)GetValue(CalloutForegroundProperty); }
        set { SetValue(CalloutForegroundProperty, value); }
    }

    public static readonly DependencyProperty CalloutForegroundProperty =
        DependencyProperty.Register(nameof(CalloutForeground), typeof(Brush), typeof(ThermometerGaugeLiquid), new PropertyMetadata(null, OnBrushPropertyChanged));
}
