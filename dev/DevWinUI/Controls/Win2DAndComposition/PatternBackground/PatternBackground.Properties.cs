namespace DevWinUI;

public partial class PatternBackground
{
    public PatternBackgroundKind Pattern
    {
        get { return (PatternBackgroundKind)GetValue(PatternProperty); }
        set { SetValue(PatternProperty, value); }
    }

    public static readonly DependencyProperty PatternProperty =
        DependencyProperty.Register(nameof(Pattern), typeof(PatternBackgroundKind), typeof(PatternBackground), new PropertyMetadata(PatternBackgroundKind.Dots, OnRenderPropertyChanged));

    public PatternBackgroundFadeMask FadeMask
    {
        get { return (PatternBackgroundFadeMask)GetValue(FadeMaskProperty); }
        set { SetValue(FadeMaskProperty, value); }
    }

    public static readonly DependencyProperty FadeMaskProperty =
        DependencyProperty.Register(nameof(FadeMask), typeof(PatternBackgroundFadeMask), typeof(PatternBackground), new PropertyMetadata(PatternBackgroundFadeMask.Radial, OnRenderPropertyChanged));

    public PatternBackgroundFadeCurve FadeCurve
    {
        get { return (PatternBackgroundFadeCurve)GetValue(FadeCurveProperty); }
        set { SetValue(FadeCurveProperty, value); }
    }

    public static readonly DependencyProperty FadeCurveProperty =
        DependencyProperty.Register(nameof(FadeCurve), typeof(PatternBackgroundFadeCurve), typeof(PatternBackground), new PropertyMetadata(PatternBackgroundFadeCurve.Smoothstep, OnRenderPropertyChanged));

    public double FadeStart
    {
        get { return (double)GetValue(FadeStartProperty); }
        set { SetValue(FadeStartProperty, value); }
    }

    public static readonly DependencyProperty FadeStartProperty =
        DependencyProperty.Register(nameof(FadeStart), typeof(double), typeof(PatternBackground), new PropertyMetadata(0.3, OnRenderPropertyChanged));

    public double FadeEnd
    {
        get { return (double)GetValue(FadeEndProperty); }
        set { SetValue(FadeEndProperty, value); }
    }

    public static readonly DependencyProperty FadeEndProperty =
        DependencyProperty.Register(nameof(FadeEnd), typeof(double), typeof(PatternBackground), new PropertyMetadata(1.0, OnRenderPropertyChanged));

    public double FadeCenterX
    {
        get { return (double)GetValue(FadeCenterXProperty); }
        set { SetValue(FadeCenterXProperty, value); }
    }

    public static readonly DependencyProperty FadeCenterXProperty =
        DependencyProperty.Register(nameof(FadeCenterX), typeof(double), typeof(PatternBackground), new PropertyMetadata(0.5, OnFadeCenterChanged));

    public double FadeCenterY
    {
        get { return (double)GetValue(FadeCenterYProperty); }
        set { SetValue(FadeCenterYProperty, value); }
    }

    public static readonly DependencyProperty FadeCenterYProperty =
        DependencyProperty.Register(nameof(FadeCenterY), typeof(double), typeof(PatternBackground), new PropertyMetadata(0.5, OnFadeCenterChanged));

    public double Spacing
    {
        get { return (double)GetValue(SpacingProperty); }
        set { SetValue(SpacingProperty, value); }
    }

    public static readonly DependencyProperty SpacingProperty =
        DependencyProperty.Register(nameof(Spacing), typeof(double), typeof(PatternBackground), new PropertyMetadata(24.0, OnRenderPropertyChanged));

    public double DotRadius
    {
        get { return (double)GetValue(DotRadiusProperty); }
        set { SetValue(DotRadiusProperty, value); }
    }

    public static readonly DependencyProperty DotRadiusProperty =
        DependencyProperty.Register(nameof(DotRadius), typeof(double), typeof(PatternBackground), new PropertyMetadata(1.5, OnRenderPropertyChanged));

    public double LineThickness
    {
        get { return (double)GetValue(LineThicknessProperty); }
        set { SetValue(LineThicknessProperty, value); }
    }

    public static readonly DependencyProperty LineThicknessProperty =
        DependencyProperty.Register(nameof(LineThickness), typeof(double), typeof(PatternBackground), new PropertyMetadata(1.0, OnRenderPropertyChanged));

    public int Seed
    {
        get { return (int)GetValue(SeedProperty); }
        set { SetValue(SeedProperty, value); }
    }

    public static readonly DependencyProperty SeedProperty =
        DependencyProperty.Register(nameof(Seed), typeof(int), typeof(PatternBackground), new PropertyMetadata(0, OnRenderPropertyChanged));

    public double OffsetX
    {
        get { return (double)GetValue(OffsetXProperty); }
        set { SetValue(OffsetXProperty, value); }
    }

    public static readonly DependencyProperty OffsetXProperty =
        DependencyProperty.Register(nameof(OffsetX), typeof(double), typeof(PatternBackground), new PropertyMetadata(0.0, OnRenderPropertyChanged));

    public double OffsetY
    {
        get { return (double)GetValue(OffsetYProperty); }
        set { SetValue(OffsetYProperty, value); }
    }

    public static readonly DependencyProperty OffsetYProperty =
        DependencyProperty.Register(nameof(OffsetY), typeof(double), typeof(PatternBackground), new PropertyMetadata(0.0, OnRenderPropertyChanged));

    public double DriftX
    {
        get { return (double)GetValue(DriftXProperty); }
        set { SetValue(DriftXProperty, value); }
    }

    public static readonly DependencyProperty DriftXProperty =
        DependencyProperty.Register(nameof(DriftX), typeof(double), typeof(PatternBackground), new PropertyMetadata(0.0, OnAnimationPropertyChanged));

    public double DriftY
    {
        get { return (double)GetValue(DriftYProperty); }
        set { SetValue(DriftYProperty, value); }
    }

    public static readonly DependencyProperty DriftYProperty =
        DependencyProperty.Register(nameof(DriftY), typeof(double), typeof(PatternBackground), new PropertyMetadata(0.0, OnAnimationPropertyChanged));

    public Brush? PatternBrush
    {
        get { return (Brush?)GetValue(PatternBrushProperty); }
        set { SetValue(PatternBrushProperty, value); }
    }

    public static readonly DependencyProperty PatternBrushProperty =
        DependencyProperty.Register(nameof(PatternBrush), typeof(Brush), typeof(PatternBackground), new PropertyMetadata(null, OnPatternBrushChanged));

    public Brush? PatternBrushEnd
    {
        get { return (Brush?)GetValue(PatternBrushEndProperty); }
        set { SetValue(PatternBrushEndProperty, value); }
    }

    public static readonly DependencyProperty PatternBrushEndProperty =
        DependencyProperty.Register(nameof(PatternBrushEnd), typeof(Brush), typeof(PatternBackground), new PropertyMetadata(null, OnPatternBrushEndChanged));

    public bool Halftone
    {
        get { return (bool)GetValue(HalftoneProperty); }
        set { SetValue(HalftoneProperty, value); }
    }

    public static readonly DependencyProperty HalftoneProperty =
        DependencyProperty.Register(nameof(Halftone), typeof(bool), typeof(PatternBackground), new PropertyMetadata(false, OnRenderPropertyChanged));

    public bool FollowPointer
    {
        get { return (bool)GetValue(FollowPointerProperty); }
        set { SetValue(FollowPointerProperty, value); }
    }

    public static readonly DependencyProperty FollowPointerProperty =
        DependencyProperty.Register(nameof(FollowPointer), typeof(bool), typeof(PatternBackground), new PropertyMetadata(false, OnFollowPointerChanged));

    public UIElement? PointerSource
    {
        get { return (UIElement?)GetValue(PointerSourceProperty); }
        set { SetValue(PointerSourceProperty, value); }
    }

    public static readonly DependencyProperty PointerSourceProperty =
        DependencyProperty.Register(nameof(PointerSource), typeof(UIElement), typeof(PatternBackground), new PropertyMetadata(null, OnPointerSourceChanged));

    public PatternBackgroundPulse PulseMode
    {
        get { return (PatternBackgroundPulse)GetValue(PulseModeProperty); }
        set { SetValue(PulseModeProperty, value); }
    }

    public static readonly DependencyProperty PulseModeProperty =
        DependencyProperty.Register(nameof(PulseMode), typeof(PatternBackgroundPulse), typeof(PatternBackground), new PropertyMetadata(PatternBackgroundPulse.None, OnAnimationPropertyChanged));

    public double PulsePeriod
    {
        get { return (double)GetValue(PulsePeriodProperty); }
        set { SetValue(PulsePeriodProperty, value); }
    }

    public static readonly DependencyProperty PulsePeriodProperty =
        DependencyProperty.Register(nameof(PulsePeriod), typeof(double), typeof(PatternBackground), new PropertyMetadata(4.0, OnRenderPropertyChanged));

    public double PulseAmount
    {
        get { return (double)GetValue(PulseAmountProperty); }
        set { SetValue(PulseAmountProperty, value); }
    }

    public static readonly DependencyProperty PulseAmountProperty =
        DependencyProperty.Register(nameof(PulseAmount), typeof(double), typeof(PatternBackground), new PropertyMetadata(0.3, OnRenderPropertyChanged));

    public double DashLength
    {
        get { return (double)GetValue(DashLengthProperty); }
        set { SetValue(DashLengthProperty, value); }
    }

    public static readonly DependencyProperty DashLengthProperty =
        DependencyProperty.Register(nameof(DashLength), typeof(double), typeof(PatternBackground), new PropertyMetadata(8.0, OnRenderPropertyChanged));

    public string Glyph
    {
        get { return (string)GetValue(GlyphProperty); }
        set { SetValue(GlyphProperty, value); }
    }

    public static readonly DependencyProperty GlyphProperty =
        DependencyProperty.Register(nameof(Glyph), typeof(string), typeof(PatternBackground), new PropertyMetadata("\u2726", OnRenderPropertyChanged));

    public double GlyphSize
    {
        get { return (double)GetValue(GlyphSizeProperty); }
        set { SetValue(GlyphSizeProperty, value); }
    }

    public static readonly DependencyProperty GlyphSizeProperty =
        DependencyProperty.Register(nameof(GlyphSize), typeof(double), typeof(PatternBackground), new PropertyMetadata(14.0, OnRenderPropertyChanged));

    public string TilePathData
    {
        get { return (string)GetValue(TilePathDataProperty); }
        set { SetValue(TilePathDataProperty, value); }
    }

    public static readonly DependencyProperty TilePathDataProperty =
        DependencyProperty.Register(nameof(TilePathData), typeof(string), typeof(PatternBackground), new PropertyMetadata("M0,-5 L1.5,-1.5 L5,0 L1.5,1.5 L0,5 L-1.5,1.5 L-5,0 L-1.5,-1.5 Z", OnRenderPropertyChanged));

    public double TileSize
    {
        get { return (double)GetValue(TileSizeProperty); }
        set { SetValue(TileSizeProperty, value); }
    }

    public static readonly DependencyProperty TileSizeProperty =
        DependencyProperty.Register(nameof(TileSize), typeof(double), typeof(PatternBackground), new PropertyMetadata(14.0, OnRenderPropertyChanged));

    public bool TileFilled
    {
        get { return (bool)GetValue(TileFilledProperty); }
        set { SetValue(TileFilledProperty, value); }
    }

    public static readonly DependencyProperty TileFilledProperty =
        DependencyProperty.Register(nameof(TileFilled), typeof(bool), typeof(PatternBackground), new PropertyMetadata(true, OnRenderPropertyChanged));

    public bool PauseWhenHidden
    {
        get { return (bool)GetValue(PauseWhenHiddenProperty); }
        set { SetValue(PauseWhenHiddenProperty, value); }
    }

    public static readonly DependencyProperty PauseWhenHiddenProperty =
        DependencyProperty.Register(nameof(PauseWhenHidden), typeof(bool), typeof(PatternBackground), new PropertyMetadata(true, OnAnimationPropertyChanged));

    private static void OnRenderPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((PatternBackground)d).Redraw();
    }

    private static void OnPatternBrushChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (PatternBackground)d;
        if (control._isLoaded)
        {
            control._startBrushWatcher.Watch(e.NewValue as Brush);
        }

        control.Redraw();
    }

    private static void OnPatternBrushEndChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (PatternBackground)d;
        if (control._isLoaded)
        {
            control._endBrushWatcher.Watch(e.NewValue as Brush);
        }

        control.Redraw();
    }

    private static void OnAnimationPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (PatternBackground)d;
        control.UpdateRunning();
        control.Redraw();
    }

    private static void OnFadeCenterChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (PatternBackground)d;
        if (control.FollowPointer && !control._pointerInside)
        {
            control.SyncSpot(false);
            control._spotMoving = true;
            control.UpdateRunning();
        }

        control.Redraw();
    }

    private static void OnFollowPointerChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (PatternBackground)d;
        control._pointerInside = false;
        control.SyncSpot(true);
        control.AttachPointer();
        control.UpdateRunning();
        control.Redraw();
    }

    private static void OnPointerSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((PatternBackground)d).AttachPointer();
    }
}
