using Microsoft.UI.Text;

namespace DevWinUI;

public partial class AnalogClock
{
    public bool IsRunning
    {
        get { return (bool)GetValue(IsRunningProperty); }
        set { SetValue(IsRunningProperty, value); }
    }

    public static readonly DependencyProperty IsRunningProperty =
        DependencyProperty.Register(nameof(IsRunning), typeof(bool), typeof(AnalogClock), new PropertyMetadata(true, OnTimingChanged));

    public TimeSpan Time
    {
        get { return (TimeSpan)GetValue(TimeProperty); }
        set { SetValue(TimeProperty, value); }
    }

    public static readonly DependencyProperty TimeProperty =
        DependencyProperty.Register(nameof(Time), typeof(TimeSpan), typeof(AnalogClock), new PropertyMetadata(new TimeSpan(10, 10, 0), OnTimeChanged));

    public double UtcOffsetHours
    {
        get { return (double)GetValue(UtcOffsetHoursProperty); }
        set { SetValue(UtcOffsetHoursProperty, value); }
    }

    public static readonly DependencyProperty UtcOffsetHoursProperty =
        DependencyProperty.Register(nameof(UtcOffsetHours), typeof(double), typeof(AnalogClock), new PropertyMetadata(double.NaN, OnTimeChanged));

    public string TimeZoneId
    {
        get { return (string)GetValue(TimeZoneIdProperty); }
        set { SetValue(TimeZoneIdProperty, value); }
    }

    public static readonly DependencyProperty TimeZoneIdProperty =
        DependencyProperty.Register(nameof(TimeZoneId), typeof(string), typeof(AnalogClock), new PropertyMetadata(string.Empty, OnTimeZoneIdChanged));

    public bool ShowSecondHand
    {
        get { return (bool)GetValue(ShowSecondHandProperty); }
        set { SetValue(ShowSecondHandProperty, value); }
    }

    public static readonly DependencyProperty ShowSecondHandProperty =
        DependencyProperty.Register(nameof(ShowSecondHand), typeof(bool), typeof(AnalogClock), new PropertyMetadata(true, OnSecondHandChanged));

    public bool SmoothSecondHand
    {
        get { return (bool)GetValue(SmoothSecondHandProperty); }
        set { SetValue(SmoothSecondHandProperty, value); }
    }

    public static readonly DependencyProperty SmoothSecondHandProperty =
        DependencyProperty.Register(nameof(SmoothSecondHand), typeof(bool), typeof(AnalogClock), new PropertyMetadata(false, OnTimingChanged));

    public bool ShowHourTicks
    {
        get { return (bool)GetValue(ShowHourTicksProperty); }
        set { SetValue(ShowHourTicksProperty, value); }
    }

    public static readonly DependencyProperty ShowHourTicksProperty =
        DependencyProperty.Register(nameof(ShowHourTicks), typeof(bool), typeof(AnalogClock), new PropertyMetadata(true, OnFaceChanged));

    public bool ShowMinuteTicks
    {
        get { return (bool)GetValue(ShowMinuteTicksProperty); }
        set { SetValue(ShowMinuteTicksProperty, value); }
    }

    public static readonly DependencyProperty ShowMinuteTicksProperty =
        DependencyProperty.Register(nameof(ShowMinuteTicks), typeof(bool), typeof(AnalogClock), new PropertyMetadata(true, OnFaceChanged));

    public AnalogClockNumeralStyle NumeralStyle
    {
        get { return (AnalogClockNumeralStyle)GetValue(NumeralStyleProperty); }
        set { SetValue(NumeralStyleProperty, value); }
    }

    public static readonly DependencyProperty NumeralStyleProperty =
        DependencyProperty.Register(nameof(NumeralStyle), typeof(AnalogClockNumeralStyle), typeof(AnalogClock), new PropertyMetadata(AnalogClockNumeralStyle.English, OnFaceChanged));

    public AnalogClockNumeralPlacement NumeralPlacement
    {
        get { return (AnalogClockNumeralPlacement)GetValue(NumeralPlacementProperty); }
        set { SetValue(NumeralPlacementProperty, value); }
    }

    public static readonly DependencyProperty NumeralPlacementProperty =
        DependencyProperty.Register(nameof(NumeralPlacement), typeof(AnalogClockNumeralPlacement), typeof(AnalogClock), new PropertyMetadata(AnalogClockNumeralPlacement.Inside, OnFaceChanged));

    public Windows.UI.Text.FontWeight NumeralFontWeight
    {
        get { return (Windows.UI.Text.FontWeight)GetValue(NumeralFontWeightProperty); }
        set { SetValue(NumeralFontWeightProperty, value); }
    }

    public static readonly DependencyProperty NumeralFontWeightProperty =
        DependencyProperty.Register(nameof(NumeralFontWeight), typeof(Windows.UI.Text.FontWeight), typeof(AnalogClock), new PropertyMetadata(FontWeights.SemiBold, OnFaceChanged));

    public bool RotateNumerals
    {
        get { return (bool)GetValue(RotateNumeralsProperty); }
        set { SetValue(RotateNumeralsProperty, value); }
    }

    public static readonly DependencyProperty RotateNumeralsProperty =
        DependencyProperty.Register(nameof(RotateNumerals), typeof(bool), typeof(AnalogClock), new PropertyMetadata(false, OnFaceChanged));

    public bool ShowMinuteNumerals
    {
        get { return (bool)GetValue(ShowMinuteNumeralsProperty); }
        set { SetValue(ShowMinuteNumeralsProperty, value); }
    }

    public static readonly DependencyProperty ShowMinuteNumeralsProperty =
        DependencyProperty.Register(nameof(ShowMinuteNumerals), typeof(bool), typeof(AnalogClock), new PropertyMetadata(false, OnBezelChanged));

    public double BezelThickness
    {
        get { return (double)GetValue(BezelThicknessProperty); }
        set { SetValue(BezelThicknessProperty, value); }
    }

    public static readonly DependencyProperty BezelThicknessProperty =
        DependencyProperty.Register(nameof(BezelThickness), typeof(double), typeof(AnalogClock), new PropertyMetadata(6d, OnBezelChanged));

    public AnalogClockHandStyle HandStyle
    {
        get { return (AnalogClockHandStyle)GetValue(HandStyleProperty); }
        set { SetValue(HandStyleProperty, value); }
    }

    public static readonly DependencyProperty HandStyleProperty =
        DependencyProperty.Register(nameof(HandStyle), typeof(AnalogClockHandStyle), typeof(AnalogClock), new PropertyMetadata(AnalogClockHandStyle.Rounded, OnHandStyleChanged));

    public bool ShowGlare
    {
        get { return (bool)GetValue(ShowGlareProperty); }
        set { SetValue(ShowGlareProperty, value); }
    }

    public static readonly DependencyProperty ShowGlareProperty =
        DependencyProperty.Register(nameof(ShowGlare), typeof(bool), typeof(AnalogClock), new PropertyMetadata(false, OnStateChanged));

    public string Label
    {
        get { return (string)GetValue(LabelProperty); }
        set { SetValue(LabelProperty, value); }
    }

    public static readonly DependencyProperty LabelProperty =
        DependencyProperty.Register(nameof(Label), typeof(string), typeof(AnalogClock), new PropertyMetadata(string.Empty, OnStateChanged));

    public AnalogClockLabelPlacement LabelPlacement
    {
        get { return (AnalogClockLabelPlacement)GetValue(LabelPlacementProperty); }
        set { SetValue(LabelPlacementProperty, value); }
    }

    public static readonly DependencyProperty LabelPlacementProperty =
        DependencyProperty.Register(nameof(LabelPlacement), typeof(AnalogClockLabelPlacement), typeof(AnalogClock), new PropertyMetadata(AnalogClockLabelPlacement.Top, OnStateChanged));

    public string LeftInfoFormat
    {
        get { return (string)GetValue(LeftInfoFormatProperty); }
        set { SetValue(LeftInfoFormatProperty, value); }
    }

    public static readonly DependencyProperty LeftInfoFormatProperty =
        DependencyProperty.Register(nameof(LeftInfoFormat), typeof(string), typeof(AnalogClock), new PropertyMetadata(string.Empty, OnInfoChanged));

    public string RightInfoFormat
    {
        get { return (string)GetValue(RightInfoFormatProperty); }
        set { SetValue(RightInfoFormatProperty, value); }
    }

    public static readonly DependencyProperty RightInfoFormatProperty =
        DependencyProperty.Register(nameof(RightInfoFormat), typeof(string), typeof(AnalogClock), new PropertyMetadata(string.Empty, OnInfoChanged));

    public string BottomInfoFormat
    {
        get { return (string)GetValue(BottomInfoFormatProperty); }
        set { SetValue(BottomInfoFormatProperty, value); }
    }

    public static readonly DependencyProperty BottomInfoFormatProperty =
        DependencyProperty.Register(nameof(BottomInfoFormat), typeof(string), typeof(AnalogClock), new PropertyMetadata(string.Empty, OnInfoChanged));

    public bool ShowInfoBorders
    {
        get { return (bool)GetValue(ShowInfoBordersProperty); }
        set { SetValue(ShowInfoBordersProperty, value); }
    }

    public static readonly DependencyProperty ShowInfoBordersProperty =
        DependencyProperty.Register(nameof(ShowInfoBorders), typeof(bool), typeof(AnalogClock), new PropertyMetadata(true, OnStateChanged));

    public bool InfoUpperCase
    {
        get { return (bool)GetValue(InfoUpperCaseProperty); }
        set { SetValue(InfoUpperCaseProperty, value); }
    }

    public static readonly DependencyProperty InfoUpperCaseProperty =
        DependencyProperty.Register(nameof(InfoUpperCase), typeof(bool), typeof(AnalogClock), new PropertyMetadata(true, OnInfoChanged));

    public Brush? InfoBrush
    {
        get { return (Brush?)GetValue(InfoBrushProperty); }
        set { SetValue(InfoBrushProperty, value); }
    }

    public static readonly DependencyProperty InfoBrushProperty =
        DependencyProperty.Register(nameof(InfoBrush), typeof(Brush), typeof(AnalogClock), new PropertyMetadata(null));

    public Brush? FaceBrush
    {
        get { return (Brush?)GetValue(FaceBrushProperty); }
        set { SetValue(FaceBrushProperty, value); }
    }

    public static readonly DependencyProperty FaceBrushProperty =
        DependencyProperty.Register(nameof(FaceBrush), typeof(Brush), typeof(AnalogClock), new PropertyMetadata(null));

    public Brush? RimBrush
    {
        get { return (Brush?)GetValue(RimBrushProperty); }
        set { SetValue(RimBrushProperty, value); }
    }

    public static readonly DependencyProperty RimBrushProperty =
        DependencyProperty.Register(nameof(RimBrush), typeof(Brush), typeof(AnalogClock), new PropertyMetadata(null));

    public Brush? GlareBrush
    {
        get { return (Brush?)GetValue(GlareBrushProperty); }
        set { SetValue(GlareBrushProperty, value); }
    }

    public static readonly DependencyProperty GlareBrushProperty =
        DependencyProperty.Register(nameof(GlareBrush), typeof(Brush), typeof(AnalogClock), new PropertyMetadata(null));

    public Brush? BezelTextBrush
    {
        get { return (Brush?)GetValue(BezelTextBrushProperty); }
        set { SetValue(BezelTextBrushProperty, value); }
    }

    public static readonly DependencyProperty BezelTextBrushProperty =
        DependencyProperty.Register(nameof(BezelTextBrush), typeof(Brush), typeof(AnalogClock), new PropertyMetadata(null, OnFaceChanged));

    public Brush? TickBrush
    {
        get { return (Brush?)GetValue(TickBrushProperty); }
        set { SetValue(TickBrushProperty, value); }
    }

    public static readonly DependencyProperty TickBrushProperty =
        DependencyProperty.Register(nameof(TickBrush), typeof(Brush), typeof(AnalogClock), new PropertyMetadata(null, OnFaceChanged));

    public Brush? HandBrush
    {
        get { return (Brush?)GetValue(HandBrushProperty); }
        set { SetValue(HandBrushProperty, value); }
    }

    public static readonly DependencyProperty HandBrushProperty =
        DependencyProperty.Register(nameof(HandBrush), typeof(Brush), typeof(AnalogClock), new PropertyMetadata(null));

    public Brush? SecondHandBrush
    {
        get { return (Brush?)GetValue(SecondHandBrushProperty); }
        set { SetValue(SecondHandBrushProperty, value); }
    }

    public static readonly DependencyProperty SecondHandBrushProperty =
        DependencyProperty.Register(nameof(SecondHandBrush), typeof(Brush), typeof(AnalogClock), new PropertyMetadata(null));

    private static void OnTimingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var clock = (AnalogClock)d;
        clock.UpdateTimer();
        clock.Refresh();
    }

    private static void OnTimeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((AnalogClock)d).Refresh();
    }

    private static void OnTimeZoneIdChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var clock = (AnalogClock)d;
        clock.ResolveZone();
        clock.Refresh();
    }

    private static void OnSecondHandChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var clock = (AnalogClock)d;
        clock.UpdateVisualStates();
        clock.UpdateTimer();
        clock.Refresh();
    }

    private static void OnFaceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((AnalogClock)d).InvalidateFace();
    }

    private static void OnBezelChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var clock = (AnalogClock)d;
        clock.ApplyBezelScale();
        clock.InvalidateFace();
    }

    private static void OnHandStyleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var clock = (AnalogClock)d;
        clock.UpdateVisualStates();
        clock.InvalidateFace();
    }

    private static void OnStateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((AnalogClock)d).UpdateVisualStates();
    }

    private static void OnInfoChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var clock = (AnalogClock)d;
        clock.UpdateVisualStates();
        clock.Refresh();
    }
}
