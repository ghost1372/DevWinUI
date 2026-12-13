namespace DevWinUI;

public sealed partial class SpoilerBlock
{
    public bool IsRevealed
    {
        get { return (bool)GetValue(IsRevealedProperty); }
        set { SetValue(IsRevealedProperty, value); }
    }

    public static readonly DependencyProperty IsRevealedProperty =
        DependencyProperty.Register(nameof(IsRevealed), typeof(bool), typeof(SpoilerBlock), new PropertyMetadata(false, OnIsRevealedChanged));

    public string HintText
    {
        get { return (string)GetValue(HintTextProperty); }
        set { SetValue(HintTextProperty, value); }
    }

    public static readonly DependencyProperty HintTextProperty =
        DependencyProperty.Register(nameof(HintText), typeof(string), typeof(SpoilerBlock), new PropertyMetadata(Strings.SpoilerBlock_HintText.GetLocalized(), OnHintTextChanged));

    public string HiddenAutomationName
    {
        get { return (string)GetValue(HiddenAutomationNameProperty); }
        set { SetValue(HiddenAutomationNameProperty, value); }
    }

    public static readonly DependencyProperty HiddenAutomationNameProperty =
        DependencyProperty.Register(nameof(HiddenAutomationName), typeof(string), typeof(SpoilerBlock), new PropertyMetadata(Strings.SpoilerBlock_HiddenAutomationName.GetLocalized(), OnAutomationTextChanged));

    public bool CanUserHide
    {
        get { return (bool)GetValue(CanUserHideProperty); }
        set { SetValue(CanUserHideProperty, value); }
    }

    public static readonly DependencyProperty CanUserHideProperty =
        DependencyProperty.Register(nameof(CanUserHide), typeof(bool), typeof(SpoilerBlock), new PropertyMetadata(true, OnCanUserHideChanged));

    public SpoilerBlockRevealMode RevealMode
    {
        get { return (SpoilerBlockRevealMode)GetValue(RevealModeProperty); }
        set { SetValue(RevealModeProperty, value); }
    }

    public static readonly DependencyProperty RevealModeProperty =
        DependencyProperty.Register(nameof(RevealMode), typeof(SpoilerBlockRevealMode), typeof(SpoilerBlock), new PropertyMetadata(SpoilerBlockRevealMode.Click, OnRevealModeChanged));

    public SpoilerBlockCoverStyle CoverStyle
    {
        get { return (SpoilerBlockCoverStyle)GetValue(CoverStyleProperty); }
        set { SetValue(CoverStyleProperty, value); }
    }

    public static readonly DependencyProperty CoverStyleProperty =
        DependencyProperty.Register(nameof(CoverStyle), typeof(SpoilerBlockCoverStyle), typeof(SpoilerBlock), new PropertyMetadata(SpoilerBlockCoverStyle.Particles, OnCoverStyleChanged));

    public string GroupName
    {
        get { return (string)GetValue(GroupNameProperty); }
        set { SetValue(GroupNameProperty, value); }
    }

    public static readonly DependencyProperty GroupNameProperty =
        DependencyProperty.Register(nameof(GroupName), typeof(string), typeof(SpoilerBlock), new PropertyMetadata(string.Empty));

    public SpoilerBlockGroupMode GroupMode
    {
        get { return (SpoilerBlockGroupMode)GetValue(GroupModeProperty); }
        set { SetValue(GroupModeProperty, value); }
    }

    public static readonly DependencyProperty GroupModeProperty =
        DependencyProperty.Register(nameof(GroupMode), typeof(SpoilerBlockGroupMode), typeof(SpoilerBlock), new PropertyMetadata(SpoilerBlockGroupMode.Shared));

    public TimeSpan AutoHideDelay
    {
        get { return (TimeSpan)GetValue(AutoHideDelayProperty); }
        set { SetValue(AutoHideDelayProperty, value); }
    }

    public static readonly DependencyProperty AutoHideDelayProperty =
        DependencyProperty.Register(nameof(AutoHideDelay), typeof(TimeSpan), typeof(SpoilerBlock), new PropertyMetadata(TimeSpan.Zero, OnAutoHideDelayChanged));

    public bool HideWhenWindowDeactivated
    {
        get { return (bool)GetValue(HideWhenWindowDeactivatedProperty); }
        set { SetValue(HideWhenWindowDeactivatedProperty, value); }
    }

    public static readonly DependencyProperty HideWhenWindowDeactivatedProperty =
        DependencyProperty.Register(nameof(HideWhenWindowDeactivated), typeof(bool), typeof(SpoilerBlock), new PropertyMetadata(false, OnHideWhenWindowDeactivatedChanged));

    public bool ResetOnDataContextChanged
    {
        get { return (bool)GetValue(ResetOnDataContextChangedProperty); }
        set { SetValue(ResetOnDataContextChangedProperty, value); }
    }

    public static readonly DependencyProperty ResetOnDataContextChangedProperty =
        DependencyProperty.Register(nameof(ResetOnDataContextChanged), typeof(bool), typeof(SpoilerBlock), new PropertyMetadata(true));

    public bool IsAnimated
    {
        get { return (bool)GetValue(IsAnimatedProperty); }
        set { SetValue(IsAnimatedProperty, value); }
    }

    public static readonly DependencyProperty IsAnimatedProperty =
        DependencyProperty.Register(nameof(IsAnimated), typeof(bool), typeof(SpoilerBlock), new PropertyMetadata(true, OnParticleSettingsChanged));

    public double ParticleDensity
    {
        get { return (double)GetValue(ParticleDensityProperty); }
        set { SetValue(ParticleDensityProperty, value); }
    }

    public static readonly DependencyProperty ParticleDensityProperty =
        DependencyProperty.Register(nameof(ParticleDensity), typeof(double), typeof(SpoilerBlock), new PropertyMetadata(1d, OnParticleSettingsChanged));

    public double ParticleMinSize
    {
        get { return (double)GetValue(ParticleMinSizeProperty); }
        set { SetValue(ParticleMinSizeProperty, value); }
    }

    public static readonly DependencyProperty ParticleMinSizeProperty =
        DependencyProperty.Register(nameof(ParticleMinSize), typeof(double), typeof(SpoilerBlock), new PropertyMetadata(1d, OnParticleSettingsChanged));

    public double ParticleMaxSize
    {
        get { return (double)GetValue(ParticleMaxSizeProperty); }
        set { SetValue(ParticleMaxSizeProperty, value); }
    }

    public static readonly DependencyProperty ParticleMaxSizeProperty =
        DependencyProperty.Register(nameof(ParticleMaxSize), typeof(double), typeof(SpoilerBlock), new PropertyMetadata(2.4d, OnParticleSettingsChanged));

    public double AccentParticleRatio
    {
        get { return (double)GetValue(AccentParticleRatioProperty); }
        set { SetValue(AccentParticleRatioProperty, value); }
    }

    public static readonly DependencyProperty AccentParticleRatioProperty =
        DependencyProperty.Register(nameof(AccentParticleRatio), typeof(double), typeof(SpoilerBlock), new PropertyMetadata(0.12d, OnParticleSettingsChanged));

    public Brush ParticleBrush
    {
        get { return (Brush)GetValue(ParticleBrushProperty); }
        set { SetValue(ParticleBrushProperty, value); }
    }

    public static readonly DependencyProperty ParticleBrushProperty =
        DependencyProperty.Register(nameof(ParticleBrush), typeof(Brush), typeof(SpoilerBlock), new PropertyMetadata(null, OnParticleBrushChanged));

    public Brush ParticleAccentBrush
    {
        get { return (Brush)GetValue(ParticleAccentBrushProperty); }
        set { SetValue(ParticleAccentBrushProperty, value); }
    }

    public static readonly DependencyProperty ParticleAccentBrushProperty =
        DependencyProperty.Register(nameof(ParticleAccentBrush), typeof(Brush), typeof(SpoilerBlock), new PropertyMetadata(null, OnParticleBrushChanged));

    private static void OnIsRevealedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((SpoilerBlock)d).OnIsRevealedChanged((bool)e.NewValue);
    }

    private static void OnHintTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (SpoilerBlock)d;
        control.UpdateVisualState(false);
        control.RaiseAutomationChanges(false);
    }

    private static void OnAutomationTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((SpoilerBlock)d).RaiseAutomationChanges(false);
    }

    private static void OnCanUserHideChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((SpoilerBlock)d).UpdateTabStop();
    }

    private static void OnRevealModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((SpoilerBlock)d).OnRevealModeChanged();
    }

    private static void OnCoverStyleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (SpoilerBlock)d;
        control.UpdateVisualState(false);

        if (control._loaded && !control.IsRevealed)
        {
            control.RebuildParticles();
        }
    }

    private static void OnAutoHideDelayChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((SpoilerBlock)d).StartAutoHide();
    }

    private static void OnHideWhenWindowDeactivatedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((SpoilerBlock)d).UpdateWindowWatchers();
    }

    private static void OnParticleSettingsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (SpoilerBlock)d;

        if (control._loaded && !control.IsRevealed)
        {
            control.ScheduleRebuild();
        }
    }

    private static void OnParticleBrushChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((SpoilerBlock)d).OnParticleColorSourceChanged();
    }
}
