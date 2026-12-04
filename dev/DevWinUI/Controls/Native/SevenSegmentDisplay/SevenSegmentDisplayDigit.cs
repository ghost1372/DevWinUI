using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml.Shapes;

namespace DevWinUI;

[TemplatePart(Name = SkewPartName, Type = typeof(SkewTransform))]
[TemplateVisualState(GroupName = DecimalPointStatesName, Name = "DecimalPointOn")]
[TemplateVisualState(GroupName = DecimalPointStatesName, Name = "DecimalPointOff")]
[TemplateVisualState(GroupName = ColonStatesName, Name = "ColonOn")]
[TemplateVisualState(GroupName = ColonStatesName, Name = "ColonOff")]
public partial class SevenSegmentDisplayDigit : Control
{
    private const string SkewPartName = "PART_Skew";
    private const string DecimalPointStatesName = "DecimalPointStates";
    private const string ColonStatesName = "ColonStates";

    private static readonly string[] SegmentStatePrefixes =
    [
        "SegmentA", "SegmentB", "SegmentC", "SegmentD", "SegmentE", "SegmentF", "SegmentG"
    ];

    private static readonly string[] LitPartNames =
    [
        "PART_SegmentA", "PART_SegmentB", "PART_SegmentC", "PART_SegmentD", "PART_SegmentE",
        "PART_SegmentF", "PART_SegmentG", "PART_DecimalPoint", "PART_ColonTop", "PART_ColonBottom"
    ];

    private readonly List<Shape> _litShapes = [];
    private readonly List<(Shape Shape, SpriteVisual Visual, DropShadow Shadow)> _glows = [];
    private SkewTransform? _skew;
    private bool _isLoaded;

    public SevenSegmentDisplayDigit()
    {
        DefaultStyleKey = typeof(SevenSegmentDisplayDigit);
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    public int Value
    {
        get { return (int)GetValue(ValueProperty); }
        set { SetValue(ValueProperty, value); }
    }

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(nameof(Value), typeof(int), typeof(SevenSegmentDisplayDigit), new PropertyMetadata(-1, OnSegmentsChanged));

    public int Mask
    {
        get { return (int)GetValue(MaskProperty); }
        set { SetValue(MaskProperty, value); }
    }

    public static readonly DependencyProperty MaskProperty =
        DependencyProperty.Register(nameof(Mask), typeof(int), typeof(SevenSegmentDisplayDigit), new PropertyMetadata(-1, OnSegmentsChanged));

    public bool ShowDecimalPoint
    {
        get { return (bool)GetValue(ShowDecimalPointProperty); }
        set { SetValue(ShowDecimalPointProperty, value); }
    }

    public static readonly DependencyProperty ShowDecimalPointProperty =
        DependencyProperty.Register(nameof(ShowDecimalPoint), typeof(bool), typeof(SevenSegmentDisplayDigit), new PropertyMetadata(false, OnSegmentsChanged));

    public bool ShowColon
    {
        get { return (bool)GetValue(ShowColonProperty); }
        set { SetValue(ShowColonProperty, value); }
    }

    public static readonly DependencyProperty ShowColonProperty =
        DependencyProperty.Register(nameof(ShowColon), typeof(bool), typeof(SevenSegmentDisplayDigit), new PropertyMetadata(false, OnSegmentsChanged));

    public Brush OnBrush
    {
        get { return (Brush)GetValue(OnBrushProperty); }
        set { SetValue(OnBrushProperty, value); }
    }

    public static readonly DependencyProperty OnBrushProperty =
        DependencyProperty.Register(nameof(OnBrush), typeof(Brush), typeof(SevenSegmentDisplayDigit), new PropertyMetadata(null, OnGlowChanged));

    public Brush OffBrush
    {
        get { return (Brush)GetValue(OffBrushProperty); }
        set { SetValue(OffBrushProperty, value); }
    }

    public static readonly DependencyProperty OffBrushProperty =
        DependencyProperty.Register(nameof(OffBrush), typeof(Brush), typeof(SevenSegmentDisplayDigit), new PropertyMetadata(null));

    public double Slant
    {
        get { return (double)GetValue(SlantProperty); }
        set { SetValue(SlantProperty, value); }
    }

    public static readonly DependencyProperty SlantProperty =
        DependencyProperty.Register(nameof(Slant), typeof(double), typeof(SevenSegmentDisplayDigit), new PropertyMetadata(0.0, OnSlantChanged));

    public double GlowRadius
    {
        get { return (double)GetValue(GlowRadiusProperty); }
        set { SetValue(GlowRadiusProperty, value); }
    }

    public static readonly DependencyProperty GlowRadiusProperty =
        DependencyProperty.Register(nameof(GlowRadius), typeof(double), typeof(SevenSegmentDisplayDigit), new PropertyMetadata(0.0, OnGlowChanged));

    public TimeSpan FadeDuration
    {
        get { return (TimeSpan)GetValue(FadeDurationProperty); }
        set { SetValue(FadeDurationProperty, value); }
    }

    public static readonly DependencyProperty FadeDurationProperty =
        DependencyProperty.Register(nameof(FadeDuration), typeof(TimeSpan), typeof(SevenSegmentDisplayDigit), new PropertyMetadata(TimeSpan.Zero, OnFadeChanged));

    private static void OnSegmentsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((SevenSegmentDisplayDigit)d).UpdateStates(true);
    }

    private static void OnSlantChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((SevenSegmentDisplayDigit)d).UpdateSlant();
    }

    private static void OnGlowChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((SevenSegmentDisplayDigit)d).UpdateGlow();
    }

    private static void OnFadeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((SevenSegmentDisplayDigit)d).UpdateFade();
    }

    protected override void OnApplyTemplate()
    {
        ClearGlow();
        base.OnApplyTemplate();

        _skew = GetTemplateChild(SkewPartName) as SkewTransform;

        _litShapes.Clear();
        foreach (var name in LitPartNames)
        {
            if (GetTemplateChild(name) is Shape shape)
            {
                _litShapes.Add(shape);
            }
        }

        UpdateSlant();
        UpdateStates(false);
        UpdateFade();
        QueueGlow();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _isLoaded = true;
        QueueGlow();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _isLoaded = false;
        ClearGlow();
    }

    private void UpdateStates(bool useTransitions)
    {
        var mask = Mask >= 0 ? Mask & 0x7F : SevenSegmentDisplayFont.MaskForValue(Value);

        for (var i = 0; i < SegmentStatePrefixes.Length; i++)
        {
            var lit = (mask & (1 << i)) != 0;
            VisualStateManager.GoToState(this, SegmentStatePrefixes[i] + (lit ? "On" : "Off"), useTransitions);
        }

        VisualStateManager.GoToState(this, ShowDecimalPoint ? "DecimalPointOn" : "DecimalPointOff", useTransitions);
        VisualStateManager.GoToState(this, ShowColon ? "ColonOn" : "ColonOff", useTransitions);
    }

    private void UpdateSlant()
    {
        _skew?.AngleX = -Math.Clamp(Slant, -30, 30);
    }

    private void UpdateFade()
    {
        var duration = FadeDuration;
        foreach (var shape in _litShapes)
        {
            shape.OpacityTransition = duration > TimeSpan.Zero ? new ScalarTransition { Duration = duration } : null;
        }
    }

    private void QueueGlow()
    {
        if (_isLoaded)
        {
            DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, UpdateGlow);
        }
    }

    private void UpdateGlow()
    {
        if (!_isLoaded || GlowRadius <= 0 || OnBrush is not SolidColorBrush solid)
        {
            ClearGlow();
            return;
        }

        if (_glows.Count == 0)
        {
            BuildGlow();
        }

        foreach (var glow in _glows)
        {
            glow.Shadow.BlurRadius = (float)GlowRadius;
            glow.Shadow.Color = solid.Color;
        }
    }

    private void BuildGlow()
    {
        var compositor = ElementCompositionPreview.GetElementVisual(this).Compositor;

        foreach (var shape in _litShapes)
        {
            if (shape.ActualWidth <= 0 || shape.ActualHeight <= 0)
            {
                continue;
            }

            var shadow = compositor.CreateDropShadow();
            shadow.Mask = shape.GetAlphaMask();

            var visual = compositor.CreateSpriteVisual();
            visual.Shadow = shadow;
            visual.Size = new Vector2((float)shape.ActualWidth, (float)shape.ActualHeight);

            ElementCompositionPreview.SetElementChildVisual(shape, visual);
            _glows.Add((shape, visual, shadow));
        }
    }

    private void ClearGlow()
    {
        foreach (var glow in _glows)
        {
            ElementCompositionPreview.SetElementChildVisual(glow.Shape, null);
            glow.Shadow.Dispose();
            glow.Visual.Dispose();
        }

        _glows.Clear();
    }
}
