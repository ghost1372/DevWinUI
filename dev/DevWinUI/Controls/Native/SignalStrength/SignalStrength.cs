using Microsoft.UI.Xaml.Automation.Peers;

namespace DevWinUI;

[TemplatePart(Name = BarsGridPartName, Type = typeof(Grid))]
[TemplatePart(Name = BrushSourcePartName, Type = typeof(Border))]
[TemplatePart(Name = OfflineIconPartName, Type = typeof(FontIcon))]
[TemplateVisualState(GroupName = ConnectionStatesGroupName, Name = OnlineStateName)]
[TemplateVisualState(GroupName = ConnectionStatesGroupName, Name = OfflineStateName)]
[TemplateVisualState(GroupName = ColorStatesGroupName, Name = DefaultStateName)]
[TemplateVisualState(GroupName = ColorStatesGroupName, Name = NoneStateName)]
[TemplateVisualState(GroupName = ColorStatesGroupName, Name = WeakStateName)]
[TemplateVisualState(GroupName = ColorStatesGroupName, Name = FairStateName)]
[TemplateVisualState(GroupName = ColorStatesGroupName, Name = GoodStateName)]
public sealed partial class SignalStrength : Control
{
    private const string BarsGridPartName = "PART_BarsGrid";
    private const string BrushSourcePartName = "PART_BrushSource";
    private const string OfflineIconPartName = "PART_OfflineIcon";

    private const string ConnectionStatesGroupName = "ConnectionStates";
    private const string OnlineStateName = "Online";
    private const string OfflineStateName = "Offline";

    private const string ColorStatesGroupName = "ColorStates";
    private const string DefaultStateName = "Default";
    private const string NoneStateName = "None";
    private const string WeakStateName = "Weak";
    private const string FairStateName = "Fair";
    private const string GoodStateName = "Good";

    private const double BarCornerRadius = 1.5;
    private const double MinBarHeight = 2;
    private const double MinOfflineIconSize = 6;
    private const double OfflineIconScale = 0.45;
    private const double ThresholdTolerance = 1e-9;

    private static readonly TimeSpan OpacityDuration = TimeSpan.FromMilliseconds(180);
    private static readonly TimeSpan BrushDuration = TimeSpan.FromMilliseconds(250);

    private readonly List<Border> _bars = [];
    private Grid? _barsGrid;
    private Border? _brushSource;
    private FontIcon? _offlineIcon;
    private bool _isTemplateApplied;
    private int _lastLevel = 4;

    public SignalStrength()
    {
        DefaultStyleKey = typeof(SignalStrength);
    }

    public event TypedEventHandler<SignalStrength, SignalLevelChangedEventArgs>? LevelChanged;

    public event TypedEventHandler<SignalStrength, SignalQualityChangedEventArgs>? QualityChanged;

    public event TypedEventHandler<SignalStrength, bool>? IsOfflineChanged;

    public int Level
    {
        get { return (int)GetValue(LevelProperty); }
        set { SetValue(LevelProperty, value); }
    }

    public static readonly DependencyProperty LevelProperty =
        DependencyProperty.Register(nameof(Level), typeof(int), typeof(SignalStrength), new PropertyMetadata(4, OnVisualPropertyChanged));

    public int BarCount
    {
        get { return (int)GetValue(BarCountProperty); }
        set { SetValue(BarCountProperty, value); }
    }

    public static readonly DependencyProperty BarCountProperty =
        DependencyProperty.Register(nameof(BarCount), typeof(int), typeof(SignalStrength), new PropertyMetadata(4, OnVisualPropertyChanged));

    public double InactiveOpacity
    {
        get { return (double)GetValue(InactiveOpacityProperty); }
        set { SetValue(InactiveOpacityProperty, value); }
    }

    public static readonly DependencyProperty InactiveOpacityProperty =
        DependencyProperty.Register(nameof(InactiveOpacity), typeof(double), typeof(SignalStrength), new PropertyMetadata(0.28, OnVisualPropertyChanged));

    public double BarSpacing
    {
        get { return (double)GetValue(BarSpacingProperty); }
        set { SetValue(BarSpacingProperty, value); }
    }

    public static readonly DependencyProperty BarSpacingProperty =
        DependencyProperty.Register(nameof(BarSpacing), typeof(double), typeof(SignalStrength), new PropertyMetadata(2.0, OnVisualPropertyChanged));

    public bool IsOffline
    {
        get { return (bool)GetValue(IsOfflineProperty); }
        set { SetValue(IsOfflineProperty, value); }
    }

    public static readonly DependencyProperty IsOfflineProperty =
        DependencyProperty.Register(nameof(IsOffline), typeof(bool), typeof(SignalStrength), new PropertyMetadata(false, OnVisualPropertyChanged));

    public bool ColorByLevel
    {
        get { return (bool)GetValue(ColorByLevelProperty); }
        set { SetValue(ColorByLevelProperty, value); }
    }

    public static readonly DependencyProperty ColorByLevelProperty =
        DependencyProperty.Register(nameof(ColorByLevel), typeof(bool), typeof(SignalStrength), new PropertyMetadata(false, OnVisualPropertyChanged));

    public double WeakThreshold
    {
        get { return (double)GetValue(WeakThresholdProperty); }
        set { SetValue(WeakThresholdProperty, value); }
    }

    public static readonly DependencyProperty WeakThresholdProperty =
        DependencyProperty.Register(nameof(WeakThreshold), typeof(double), typeof(SignalStrength), new PropertyMetadata(0.25, OnVisualPropertyChanged));

    public double FairThreshold
    {
        get { return (double)GetValue(FairThresholdProperty); }
        set { SetValue(FairThresholdProperty, value); }
    }

    public static readonly DependencyProperty FairThresholdProperty =
        DependencyProperty.Register(nameof(FairThreshold), typeof(double), typeof(SignalStrength), new PropertyMetadata(0.5, OnVisualPropertyChanged));

    public bool IsAnimated
    {
        get { return (bool)GetValue(IsAnimatedProperty); }
        set { SetValue(IsAnimatedProperty, value); }
    }

    public static readonly DependencyProperty IsAnimatedProperty =
        DependencyProperty.Register(nameof(IsAnimated), typeof(bool), typeof(SignalStrength), new PropertyMetadata(true, OnIsAnimatedChanged));

    public SignalQuality Quality
    {
        get { return (SignalQuality)GetValue(QualityProperty); }
        private set { SetValue(QualityProperty, value); }
    }

    public static readonly DependencyProperty QualityProperty =
        DependencyProperty.Register(nameof(Quality), typeof(SignalQuality), typeof(SignalStrength), new PropertyMetadata(SignalQuality.Good, OnQualityChanged));

    internal int EffectiveBarCount
    {
        get { return Math.Max(1, BarCount); }
    }

    internal int EffectiveLevel
    {
        get { return Math.Clamp(Level, 0, EffectiveBarCount); }
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _isTemplateApplied = false;

        _barsGrid?.SizeChanged -= OnBarsGridSizeChanged;

        _barsGrid = GetTemplateChild(BarsGridPartName) as Grid;
        _brushSource = GetTemplateChild(BrushSourcePartName) as Border;
        _offlineIcon = GetTemplateChild(OfflineIconPartName) as FontIcon;

        _barsGrid?.SizeChanged += OnBarsGridSizeChanged;

        _lastLevel = EffectiveLevel;
        Quality = CalculateQuality();

        ApplyBarSpacing();
        Rebuild();
        UpdateVisualStates(false);

        _isTemplateApplied = true;
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new SignalStrengthAutomationPeer(this);
    }

    private static void OnVisualPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((SignalStrength)d).OnVisualPropertyChanged(e.Property, e.NewValue);
    }

    private static void OnIsAnimatedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((SignalStrength)d).ApplyTransitions();
    }

    private static void OnQualityChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (SignalStrength)d;
        if (!control._isTemplateApplied)
        {
            return;
        }

        control.QualityChanged?.Invoke(control, new SignalQualityChangedEventArgs((SignalQuality)e.OldValue, (SignalQuality)e.NewValue));
    }

    private void OnVisualPropertyChanged(DependencyProperty property, object newValue)
    {
        if (property == IsOfflineProperty && _isTemplateApplied)
        {
            IsOfflineChanged?.Invoke(this, (bool)newValue);
        }

        RaiseLevelChanged();
        Quality = CalculateQuality();

        if (!_isTemplateApplied)
        {
            return;
        }

        if (property == BarSpacingProperty)
        {
            ApplyBarSpacing();
            return;
        }

        if (property == BarCountProperty)
        {
            Rebuild();
        }
        else
        {
            UpdateBars();
        }

        UpdateVisualStates(true);
    }

    private void OnBarsGridSizeChanged(object sender, SizeChangedEventArgs e)
    {
        UpdateLayoutMetrics();
    }

    private void RaiseLevelChanged()
    {
        var level = EffectiveLevel;
        if (level == _lastLevel)
        {
            return;
        }

        var oldLevel = _lastLevel;
        _lastLevel = level;

        if (_isTemplateApplied)
        {
            LevelChanged?.Invoke(this, new SignalLevelChangedEventArgs(oldLevel, level));
        }
    }

    private SignalQuality CalculateQuality()
    {
        var level = EffectiveLevel;
        if (IsOffline || level == 0)
        {
            return SignalQuality.None;
        }

        var ratio = (double)level / EffectiveBarCount;
        if (ratio <= WeakThreshold + ThresholdTolerance)
        {
            return SignalQuality.Weak;
        }

        if (ratio <= FairThreshold + ThresholdTolerance)
        {
            return SignalQuality.Fair;
        }

        return SignalQuality.Good;
    }

    private void UpdateVisualStates(bool useTransitions)
    {
        VisualStateManager.GoToState(this, IsOffline ? OfflineStateName : OnlineStateName, useTransitions);

        var colorState = ColorByLevel && !IsOffline
            ? Quality switch
            {
                SignalQuality.Good => GoodStateName,
                SignalQuality.Fair => FairStateName,
                SignalQuality.Weak => WeakStateName,
                _ => NoneStateName,
            }
            : DefaultStateName;

        VisualStateManager.GoToState(this, colorState, useTransitions);
    }

    private void ApplyBarSpacing()
    {
        _barsGrid?.ColumnSpacing = Math.Max(0, BarSpacing);
    }

    private void Rebuild()
    {
        if (_barsGrid is null)
        {
            return;
        }

        _barsGrid.Children.Clear();
        _barsGrid.ColumnDefinitions.Clear();
        _bars.Clear();

        for (var i = 0; i < EffectiveBarCount; i++)
        {
            _barsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Border bar = new()
            {
                CornerRadius = new CornerRadius(BarCornerRadius),
                VerticalAlignment = VerticalAlignment.Bottom,
                HorizontalAlignment = HorizontalAlignment.Stretch,
            };

            if (_brushSource is not null)
            {
                bar.SetBinding(Border.BackgroundProperty, new Binding
                {
                    Source = _brushSource,
                    Path = new PropertyPath(nameof(Border.Background)),
                });
            }

            Grid.SetColumn(bar, i);
            _barsGrid.Children.Add(bar);
            _bars.Add(bar);
        }

        UpdateBars();
        UpdateLayoutMetrics();
        ApplyTransitions();
    }

    private void UpdateBars()
    {
        var level = IsOffline ? 0 : EffectiveLevel;
        for (var i = 0; i < _bars.Count; i++)
        {
            _bars[i].Opacity = i < level ? 1.0 : InactiveOpacity;
        }
    }

    private void UpdateLayoutMetrics()
    {
        if (_barsGrid is null)
        {
            return;
        }

        var total = _barsGrid.ActualHeight;
        for (var i = 0; i < _bars.Count; i++)
        {
            _bars[i].Height = Math.Max(MinBarHeight, total * (i + 1) / _bars.Count);
        }

        _offlineIcon?.FontSize = Math.Max(MinOfflineIconSize, total * OfflineIconScale);
    }

    private void ApplyTransitions()
    {
        foreach (var bar in _bars)
        {
            bar.OpacityTransition = IsAnimated ? new ScalarTransition { Duration = OpacityDuration } : null;
            bar.BackgroundTransition = IsAnimated ? new BrushTransition { Duration = BrushDuration } : null;
        }
    }
}
