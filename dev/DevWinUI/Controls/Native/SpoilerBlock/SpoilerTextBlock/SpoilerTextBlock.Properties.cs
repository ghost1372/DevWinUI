namespace DevWinUI;

public sealed partial class SpoilerTextBlock
{
    public string Text
    {
        get { return (string)GetValue(TextProperty); }
        set { SetValue(TextProperty, value); }
    }

    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(nameof(Text), typeof(string), typeof(SpoilerTextBlock), new PropertyMetadata(string.Empty, OnTextChanged));

    public TextWrapping TextWrapping
    {
        get { return (TextWrapping)GetValue(TextWrappingProperty); }
        set { SetValue(TextWrappingProperty, value); }
    }

    public static readonly DependencyProperty TextWrappingProperty =
        DependencyProperty.Register(nameof(TextWrapping), typeof(TextWrapping), typeof(SpoilerTextBlock), new PropertyMetadata(TextWrapping.Wrap));

    public bool IsTextSelectionEnabled
    {
        get { return (bool)GetValue(IsTextSelectionEnabledProperty); }
        set { SetValue(IsTextSelectionEnabledProperty, value); }
    }

    public static readonly DependencyProperty IsTextSelectionEnabledProperty =
        DependencyProperty.Register(nameof(IsTextSelectionEnabled), typeof(bool), typeof(SpoilerTextBlock), new PropertyMetadata(false, OnIsTextSelectionEnabledChanged));

    public bool RevealTogether
    {
        get { return (bool)GetValue(RevealTogetherProperty); }
        set { SetValue(RevealTogetherProperty, value); }
    }

    public static readonly DependencyProperty RevealTogetherProperty =
        DependencyProperty.Register(nameof(RevealTogether), typeof(bool), typeof(SpoilerTextBlock), new PropertyMetadata(false));

    public bool ResetOnDataContextChanged
    {
        get { return (bool)GetValue(ResetOnDataContextChangedProperty); }
        set { SetValue(ResetOnDataContextChangedProperty, value); }
    }

    public static readonly DependencyProperty ResetOnDataContextChangedProperty =
        DependencyProperty.Register(nameof(ResetOnDataContextChanged), typeof(bool), typeof(SpoilerTextBlock), new PropertyMetadata(true));

    public string HiddenAutomationName
    {
        get { return (string)GetValue(HiddenAutomationNameProperty); }
        set { SetValue(HiddenAutomationNameProperty, value); }
    }

    public static readonly DependencyProperty HiddenAutomationNameProperty =
        DependencyProperty.Register(nameof(HiddenAutomationName), typeof(string), typeof(SpoilerTextBlock), new PropertyMetadata(Strings.SpoilerTextBlock_HiddenAutomationName.GetLocalized(), OnHiddenAutomationNameChanged));

    public bool IsHoverEnabled
    {
        get { return (bool)GetValue(IsHoverEnabledProperty); }
        set { SetValue(IsHoverEnabledProperty, value); }
    }

    public static readonly DependencyProperty IsHoverEnabledProperty =
        DependencyProperty.Register(nameof(IsHoverEnabled), typeof(bool), typeof(SpoilerTextBlock), new PropertyMetadata(true, OnIsHoverEnabledChanged));

    public bool IsAnimated
    {
        get { return (bool)GetValue(IsAnimatedProperty); }
        set { SetValue(IsAnimatedProperty, value); }
    }

    public static readonly DependencyProperty IsAnimatedProperty =
        DependencyProperty.Register(nameof(IsAnimated), typeof(bool), typeof(SpoilerTextBlock), new PropertyMetadata(true, OnParticleSettingsChanged));

    public Thickness PatchPadding
    {
        get { return (Thickness)GetValue(PatchPaddingProperty); }
        set { SetValue(PatchPaddingProperty, value); }
    }

    public static readonly DependencyProperty PatchPaddingProperty =
        DependencyProperty.Register(nameof(PatchPadding), typeof(Thickness), typeof(SpoilerTextBlock), new PropertyMetadata(new Thickness(0), OnParticleSettingsChanged));

    public double ParticleDensity
    {
        get { return (double)GetValue(ParticleDensityProperty); }
        set { SetValue(ParticleDensityProperty, value); }
    }

    public static readonly DependencyProperty ParticleDensityProperty =
        DependencyProperty.Register(nameof(ParticleDensity), typeof(double), typeof(SpoilerTextBlock), new PropertyMetadata(1d, OnParticleSettingsChanged));

    public double ParticleMinSize
    {
        get { return (double)GetValue(ParticleMinSizeProperty); }
        set { SetValue(ParticleMinSizeProperty, value); }
    }

    public static readonly DependencyProperty ParticleMinSizeProperty =
        DependencyProperty.Register(nameof(ParticleMinSize), typeof(double), typeof(SpoilerTextBlock), new PropertyMetadata(1d, OnParticleSettingsChanged));

    public double ParticleMaxSize
    {
        get { return (double)GetValue(ParticleMaxSizeProperty); }
        set { SetValue(ParticleMaxSizeProperty, value); }
    }

    public static readonly DependencyProperty ParticleMaxSizeProperty =
        DependencyProperty.Register(nameof(ParticleMaxSize), typeof(double), typeof(SpoilerTextBlock), new PropertyMetadata(2.4d, OnParticleSettingsChanged));

    public double AccentParticleRatio
    {
        get { return (double)GetValue(AccentParticleRatioProperty); }
        set { SetValue(AccentParticleRatioProperty, value); }
    }

    public static readonly DependencyProperty AccentParticleRatioProperty =
        DependencyProperty.Register(nameof(AccentParticleRatio), typeof(double), typeof(SpoilerTextBlock), new PropertyMetadata(0.12d, OnParticleSettingsChanged));

    public Brush ParticleBrush
    {
        get { return (Brush)GetValue(ParticleBrushProperty); }
        set { SetValue(ParticleBrushProperty, value); }
    }

    public static readonly DependencyProperty ParticleBrushProperty =
        DependencyProperty.Register(nameof(ParticleBrush), typeof(Brush), typeof(SpoilerTextBlock), new PropertyMetadata(null, OnParticleBrushChanged));

    public Brush ParticleAccentBrush
    {
        get { return (Brush)GetValue(ParticleAccentBrushProperty); }
        set { SetValue(ParticleAccentBrushProperty, value); }
    }

    public static readonly DependencyProperty ParticleAccentBrushProperty =
        DependencyProperty.Register(nameof(ParticleAccentBrush), typeof(Brush), typeof(SpoilerTextBlock), new PropertyMetadata(null, OnParticleBrushChanged));

    private static void OnTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((SpoilerTextBlock)d).OnTextChanged();
    }

    private static void OnIsTextSelectionEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((SpoilerTextBlock)d).UpdateState();
    }

    private static void OnHiddenAutomationNameChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((SpoilerTextBlock)d).RaiseAutomationChanges();
    }

    private static void OnIsHoverEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (SpoilerTextBlock)d;

        if (!(bool)e.NewValue)
        {
            control.SetHoverSpan(null);
        }
    }

    private static void OnParticleSettingsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (SpoilerTextBlock)d;

        if (control._loaded)
        {
            control.ScheduleRebuild();
        }
    }

    private static void OnParticleBrushChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((SpoilerTextBlock)d).OnParticleColorSourceChanged();
    }
}
