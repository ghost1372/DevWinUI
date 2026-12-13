namespace DevWinUI;

public partial class ScratchCard
{
    public object? RevealContent
    {
        get { return GetValue(RevealContentProperty); }
        set { SetValue(RevealContentProperty, value); }
    }

    public static readonly DependencyProperty RevealContentProperty =
        DependencyProperty.Register(nameof(RevealContent), typeof(object), typeof(ScratchCard), new PropertyMetadata(null));

    public double BrushSize
    {
        get { return (double)GetValue(BrushSizeProperty); }
        set { SetValue(BrushSizeProperty, value); }
    }

    public static readonly DependencyProperty BrushSizeProperty =
        DependencyProperty.Register(nameof(BrushSize), typeof(double), typeof(ScratchCard), new PropertyMetadata(24.0));

    public double RevealThreshold
    {
        get { return (double)GetValue(RevealThresholdProperty); }
        set { SetValue(RevealThresholdProperty, value); }
    }

    public static readonly DependencyProperty RevealThresholdProperty =
        DependencyProperty.Register(nameof(RevealThreshold), typeof(double), typeof(ScratchCard), new PropertyMetadata(0.55, OnRevealThresholdChanged));

    public bool AutoReveal
    {
        get { return (bool)GetValue(AutoRevealProperty); }
        set { SetValue(AutoRevealProperty, value); }
    }

    public static readonly DependencyProperty AutoRevealProperty =
        DependencyProperty.Register(nameof(AutoReveal), typeof(bool), typeof(ScratchCard), new PropertyMetadata(true, OnAutoRevealChanged));

    public bool AllowKeyboardReveal
    {
        get { return (bool)GetValue(AllowKeyboardRevealProperty); }
        set { SetValue(AllowKeyboardRevealProperty, value); }
    }

    public static readonly DependencyProperty AllowKeyboardRevealProperty =
        DependencyProperty.Register(nameof(AllowKeyboardReveal), typeof(bool), typeof(ScratchCard), new PropertyMetadata(true, OnAllowKeyboardRevealChanged));

    public Brush? CoverBrush
    {
        get { return (Brush?)GetValue(CoverBrushProperty); }
        set { SetValue(CoverBrushProperty, value); }
    }

    public static readonly DependencyProperty CoverBrushProperty =
        DependencyProperty.Register(nameof(CoverBrush), typeof(Brush), typeof(ScratchCard), new PropertyMetadata(null, OnCoverBrushChanged));

    public ScratchCardCoverStyle CoverStyle
    {
        get { return (ScratchCardCoverStyle)GetValue(CoverStyleProperty); }
        set { SetValue(CoverStyleProperty, value); }
    }

    public static readonly DependencyProperty CoverStyleProperty =
        DependencyProperty.Register(nameof(CoverStyle), typeof(ScratchCardCoverStyle), typeof(ScratchCard), new PropertyMetadata(ScratchCardCoverStyle.Foil, OnCoverStyleChanged));

    public Uri? CoverImageUri
    {
        get { return (Uri?)GetValue(CoverImageUriProperty); }
        set { SetValue(CoverImageUriProperty, value); }
    }

    public static readonly DependencyProperty CoverImageUriProperty =
        DependencyProperty.Register(nameof(CoverImageUri), typeof(Uri), typeof(ScratchCard), new PropertyMetadata(null, OnCoverImageUriChanged));

    public ScratchCardRevealEffects RevealEffect
    {
        get { return (ScratchCardRevealEffects)GetValue(RevealEffectProperty); }
        set { SetValue(RevealEffectProperty, value); }
    }

    public static readonly DependencyProperty RevealEffectProperty =
        DependencyProperty.Register(nameof(RevealEffect), typeof(ScratchCardRevealEffects), typeof(ScratchCard), new PropertyMetadata(ScratchCardRevealEffects.None));

    public int ConfettiCount
    {
        get { return (int)GetValue(ConfettiCountProperty); }
        set { SetValue(ConfettiCountProperty, value); }
    }

    public static readonly DependencyProperty ConfettiCountProperty =
        DependencyProperty.Register(nameof(ConfettiCount), typeof(int), typeof(ScratchCard), new PropertyMetadata(80));

    public Brush? ConfettiBrush
    {
        get { return (Brush?)GetValue(ConfettiBrushProperty); }
        set { SetValue(ConfettiBrushProperty, value); }
    }

    public static readonly DependencyProperty ConfettiBrushProperty =
        DependencyProperty.Register(nameof(ConfettiBrush), typeof(Brush), typeof(ScratchCard), new PropertyMetadata(null));

    public string HintText
    {
        get { return (string)GetValue(HintTextProperty); }
        set { SetValue(HintTextProperty, value); }
    }

    public static readonly DependencyProperty HintTextProperty =
        DependencyProperty.Register(nameof(HintText), typeof(string), typeof(ScratchCard), new PropertyMetadata(Strings.ScratchCard_HintText.GetLocalized(), OnHintTextChanged));

    public bool IsRevealed
    {
        get { return (bool)GetValue(IsRevealedProperty); }
        private set { SetValue(IsRevealedProperty, value); }
    }

    public static readonly DependencyProperty IsRevealedProperty =
        DependencyProperty.Register(nameof(IsRevealed), typeof(bool), typeof(ScratchCard), new PropertyMetadata(false));

    public double ScratchProgress
    {
        get { return (double)GetValue(ScratchProgressProperty); }
        private set { SetValue(ScratchProgressProperty, value); }
    }

    public static readonly DependencyProperty ScratchProgressProperty =
        DependencyProperty.Register(nameof(ScratchProgress), typeof(double), typeof(ScratchCard), new PropertyMetadata(0.0, OnScratchProgressChanged));
}
