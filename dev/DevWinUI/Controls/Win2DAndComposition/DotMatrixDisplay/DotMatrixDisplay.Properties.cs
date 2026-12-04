namespace DevWinUI;

public partial class DotMatrixDisplay
{
    public string Text
    {
        get { return (string)GetValue(TextProperty); }
        set { SetValue(TextProperty, value); }
    }

    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(nameof(Text), typeof(string), typeof(DotMatrixDisplay),
            new PropertyMetadata(string.Empty, (d, e) => ((DotMatrixDisplay)d).BuildMessage()));

    public bool IsMarkupEnabled
    {
        get { return (bool)GetValue(IsMarkupEnabledProperty); }
        set { SetValue(IsMarkupEnabledProperty, value); }
    }

    public static readonly DependencyProperty IsMarkupEnabledProperty =
        DependencyProperty.Register(nameof(IsMarkupEnabled), typeof(bool), typeof(DotMatrixDisplay),
            new PropertyMetadata(true, (d, e) => ((DotMatrixDisplay)d).BuildMessage()));

    public int Columns
    {
        get { return (int)GetValue(ColumnsProperty); }
        set { SetValue(ColumnsProperty, value); }
    }

    public static readonly DependencyProperty ColumnsProperty =
        DependencyProperty.Register(nameof(Columns), typeof(int), typeof(DotMatrixDisplay),
            new PropertyMetadata(40, (d, e) =>
            {
                var c = (DotMatrixDisplay)d;
                c.InvalidateMeasure();
                c.Redraw();
            }));

    public double Speed
    {
        get { return (double)GetValue(SpeedProperty); }
        set { SetValue(SpeedProperty, value); }
    }

    public static readonly DependencyProperty SpeedProperty =
        DependencyProperty.Register(nameof(Speed), typeof(double), typeof(DotMatrixDisplay),
            new PropertyMetadata(12.0));

    public bool IsScrolling
    {
        get { return (bool)GetValue(IsScrollingProperty); }
        set { SetValue(IsScrollingProperty, value); }
    }

    public static readonly DependencyProperty IsScrollingProperty =
        DependencyProperty.Register(nameof(IsScrolling), typeof(bool), typeof(DotMatrixDisplay),
            new PropertyMetadata(true, (d, e) => ((DotMatrixDisplay)d).Restart()));

    public bool Loop
    {
        get { return (bool)GetValue(LoopProperty); }
        set { SetValue(LoopProperty, value); }
    }

    public static readonly DependencyProperty LoopProperty =
        DependencyProperty.Register(nameof(Loop), typeof(bool), typeof(DotMatrixDisplay),
            new PropertyMetadata(true, (d, e) =>
            {
                var c = (DotMatrixDisplay)d;
                if ((bool)e.NewValue) c._finished = false;
                c.UpdateRunning();
            }));

    public int Gap
    {
        get { return (int)GetValue(GapProperty); }
        set { SetValue(GapProperty, value); }
    }

    public static readonly DependencyProperty GapProperty =
        DependencyProperty.Register(nameof(Gap), typeof(int), typeof(DotMatrixDisplay),
            new PropertyMetadata(0));

    public bool PauseOnPointerOver
    {
        get { return (bool)GetValue(PauseOnPointerOverProperty); }
        set { SetValue(PauseOnPointerOverProperty, value); }
    }

    public static readonly DependencyProperty PauseOnPointerOverProperty =
        DependencyProperty.Register(nameof(PauseOnPointerOver), typeof(bool), typeof(DotMatrixDisplay),
            new PropertyMetadata(false, (d, e) =>
            {
                var c = (DotMatrixDisplay)d;
                c.UpdateRunning();
                c.UpdateVisualState(true);
            }));

    public bool IsInteractive
    {
        get { return (bool)GetValue(IsInteractiveProperty); }
        set { SetValue(IsInteractiveProperty, value); }
    }

    public static readonly DependencyProperty IsInteractiveProperty =
        DependencyProperty.Register(nameof(IsInteractive), typeof(bool), typeof(DotMatrixDisplay),
            new PropertyMetadata(false, (d, e) =>
            {
                var c = (DotMatrixDisplay)d;
                c._userPaused = false;
                c._dragging = false;
                c.UpdateRunning();
                c.UpdateVisualState(true);
            }));

    public DotMatrixDisplayScrollDirection Direction
    {
        get { return (DotMatrixDisplayScrollDirection)GetValue(DirectionProperty); }
        set { SetValue(DirectionProperty, value); }
    }

    public static readonly DependencyProperty DirectionProperty =
        DependencyProperty.Register(nameof(Direction), typeof(DotMatrixDisplayScrollDirection), typeof(DotMatrixDisplay),
            new PropertyMetadata(DotMatrixDisplayScrollDirection.RightToLeft, (d, e) => ((DotMatrixDisplay)d).Redraw()));

    public DotMatrixDisplayLedShape LedShape
    {
        get { return (DotMatrixDisplayLedShape)GetValue(LedShapeProperty); }
        set { SetValue(LedShapeProperty, value); }
    }

    public static readonly DependencyProperty LedShapeProperty =
        DependencyProperty.Register(nameof(LedShape), typeof(DotMatrixDisplayLedShape), typeof(DotMatrixDisplay),
            new PropertyMetadata(DotMatrixDisplayLedShape.Circle, (d, e) => ((DotMatrixDisplay)d).Redraw()));

    public bool IsGlowEnabled
    {
        get { return (bool)GetValue(IsGlowEnabledProperty); }
        set { SetValue(IsGlowEnabledProperty, value); }
    }

    public static readonly DependencyProperty IsGlowEnabledProperty =
        DependencyProperty.Register(nameof(IsGlowEnabled), typeof(bool), typeof(DotMatrixDisplay),
            new PropertyMetadata(true, (d, e) => ((DotMatrixDisplay)d).Redraw()));

    public double Afterglow
    {
        get { return (double)GetValue(AfterglowProperty); }
        set { SetValue(AfterglowProperty, value); }
    }

    public static readonly DependencyProperty AfterglowProperty =
        DependencyProperty.Register(nameof(Afterglow), typeof(double), typeof(DotMatrixDisplay),
            new PropertyMetadata(0.0, (d, e) => ((DotMatrixDisplay)d).Redraw()));

    public int EdgeFade
    {
        get { return (int)GetValue(EdgeFadeProperty); }
        set { SetValue(EdgeFadeProperty, value); }
    }

    public static readonly DependencyProperty EdgeFadeProperty =
        DependencyProperty.Register(nameof(EdgeFade), typeof(int), typeof(DotMatrixDisplay),
            new PropertyMetadata(0, (d, e) => ((DotMatrixDisplay)d).Redraw()));

    public bool IsInverted
    {
        get { return (bool)GetValue(IsInvertedProperty); }
        set { SetValue(IsInvertedProperty, value); }
    }

    public static readonly DependencyProperty IsInvertedProperty =
        DependencyProperty.Register(nameof(IsInverted), typeof(bool), typeof(DotMatrixDisplay),
            new PropertyMetadata(false, (d, e) => ((DotMatrixDisplay)d).Redraw()));

    public double Brightness
    {
        get { return (double)GetValue(BrightnessProperty); }
        set { SetValue(BrightnessProperty, value); }
    }

    public static readonly DependencyProperty BrightnessProperty =
        DependencyProperty.Register(nameof(Brightness), typeof(double), typeof(DotMatrixDisplay),
            new PropertyMetadata(1.0, (d, e) => ((DotMatrixDisplay)d).Redraw()));

    public Brush? OnBrush
    {
        get { return (Brush?)GetValue(OnBrushProperty); }
        set { SetValue(OnBrushProperty, value); }
    }

    public static readonly DependencyProperty OnBrushProperty =
        DependencyProperty.Register(nameof(OnBrush), typeof(Brush), typeof(DotMatrixDisplay),
            new PropertyMetadata(null, (d, e) =>
            {
                var c = (DotMatrixDisplay)d;
                c.Track(e.NewValue as Brush, ref c._trackedOn, ref c._onToken);
                c.Redraw();
            }));

    public Brush? OffBrush
    {
        get { return (Brush?)GetValue(OffBrushProperty); }
        set { SetValue(OffBrushProperty, value); }
    }

    public static readonly DependencyProperty OffBrushProperty =
        DependencyProperty.Register(nameof(OffBrush), typeof(Brush), typeof(DotMatrixDisplay),
            new PropertyMetadata(null, (d, e) =>
            {
                var c = (DotMatrixDisplay)d;
                c.Track(e.NewValue as Brush, ref c._trackedOff, ref c._offToken);
                c.Redraw();
            }));

    public DotMatrixDisplayAnimation Animation
    {
        get { return (DotMatrixDisplayAnimation)GetValue(AnimationProperty); }
        set { SetValue(AnimationProperty, value); }
    }

    public static readonly DependencyProperty AnimationProperty =
        DependencyProperty.Register(nameof(Animation), typeof(DotMatrixDisplayAnimation), typeof(DotMatrixDisplay),
            new PropertyMetadata(DotMatrixDisplayAnimation.Scroll, (d, e) => ((DotMatrixDisplay)d).Restart()));

    public double HoldTime
    {
        get { return (double)GetValue(HoldTimeProperty); }
        set { SetValue(HoldTimeProperty, value); }
    }

    public static readonly DependencyProperty HoldTimeProperty =
        DependencyProperty.Register(nameof(HoldTime), typeof(double), typeof(DotMatrixDisplay),
            new PropertyMetadata(1.5));

    public HorizontalAlignment StaticAlignment
    {
        get { return (HorizontalAlignment)GetValue(StaticAlignmentProperty); }
        set { SetValue(StaticAlignmentProperty, value); }
    }

    public static readonly DependencyProperty StaticAlignmentProperty =
        DependencyProperty.Register(nameof(StaticAlignment), typeof(HorizontalAlignment), typeof(DotMatrixDisplay),
            new PropertyMetadata(HorizontalAlignment.Left, (d, e) => ((DotMatrixDisplay)d).Redraw()));

    public Uri? BitmapSource
    {
        get { return (Uri?)GetValue(BitmapSourceProperty); }
        set { SetValue(BitmapSourceProperty, value); }
    }

    public static readonly DependencyProperty BitmapSourceProperty =
        DependencyProperty.Register(nameof(BitmapSource), typeof(Uri), typeof(DotMatrixDisplay),
            new PropertyMetadata(null, (d, e) => ((DotMatrixDisplay)d).LoadBitmap(e.NewValue as Uri)));

    public double BitmapThreshold
    {
        get { return (double)GetValue(BitmapThresholdProperty); }
        set { SetValue(BitmapThresholdProperty, value); }
    }

    public static readonly DependencyProperty BitmapThresholdProperty =
        DependencyProperty.Register(nameof(BitmapThreshold), typeof(double), typeof(DotMatrixDisplay),
            new PropertyMetadata(0.35, (d, e) => ((DotMatrixDisplay)d).ReloadBitmap()));

    public bool UseBitmapColors
    {
        get { return (bool)GetValue(UseBitmapColorsProperty); }
        set { SetValue(UseBitmapColorsProperty, value); }
    }

    public static readonly DependencyProperty UseBitmapColorsProperty =
        DependencyProperty.Register(nameof(UseBitmapColors), typeof(bool), typeof(DotMatrixDisplay),
            new PropertyMetadata(true, (d, e) => ((DotMatrixDisplay)d).ReloadBitmap()));
}
