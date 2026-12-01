using Microsoft.UI.Xaml.Automation.Peers;

namespace DevWinUI;

[TemplatePart(Name = TrackPartName, Type = typeof(FrameworkElement))]
[TemplatePart(Name = FillBarPartName, Type = typeof(Border))]
[TemplatePart(Name = SegmentsHostPartName, Type = typeof(Grid))]
[TemplatePart(Name = BesideBoltPartName, Type = typeof(IconElement))]
[TemplatePart(Name = PercentTextPartName, Type = typeof(TextBlock))]
[TemplateVisualState(Name = "Horizontal", GroupName = "OrientationStates")]
[TemplateVisualState(Name = "Vertical", GroupName = "OrientationStates")]
[TemplateVisualState(Name = "Bar", GroupName = "DisplayModeStates")]
[TemplateVisualState(Name = "Segments", GroupName = "DisplayModeStates")]
[TemplateVisualState(Name = "NotCharging", GroupName = "ChargingStates")]
[TemplateVisualState(Name = "ChargingBeside", GroupName = "ChargingStates")]
[TemplateVisualState(Name = "ChargingCenter", GroupName = "ChargingStates")]
[TemplateVisualState(Name = "ChargingTop", GroupName = "ChargingStates")]
[TemplateVisualState(Name = "PercentageHidden", GroupName = "PercentageStates")]
[TemplateVisualState(Name = "PercentageVisible", GroupName = "PercentageStates")]
public sealed partial class BatteryIndicator : Control
{
    private const string TrackPartName = "PART_Track";
    private const string FillBarPartName = "PART_FillBar";
    private const string SegmentsHostPartName = "PART_SegmentsHost";
    private const string BesideBoltPartName = "PART_BesideBolt";
    private const string PercentTextPartName = "PART_PercentText";

    private const double EmptySegmentOpacity = 0.25;

    private readonly SolidColorBrush _fillBrush = new();
    private readonly List<Border> _segmentFills = new();

    private FrameworkElement? _track;
    private Border? _fillBar;
    private Grid? _segmentsHost;
    private IconElement? _besideBolt;
    private TextBlock? _percentText;
    private Brush _fillTarget;
    private Storyboard? _storyboard;
    private BatteryState _lastState = BatteryState.Good;
    private bool _isTemplateApplied;

    public BatteryIndicator()
    {
        DefaultStyleKey = typeof(BatteryIndicator);
        _fillTarget = _fillBrush;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    public event TypedEventHandler<BatteryIndicator, BatteryLevelChangedEventArgs>? LevelChanged;

    public event TypedEventHandler<BatteryIndicator, BatteryStateChangedEventArgs>? StateChanged;

    public event TypedEventHandler<BatteryIndicator, bool>? IsChargingChanged;

    public double Level
    {
        get { return (double)GetValue(LevelProperty); }
        set { SetValue(LevelProperty, value); }
    }

    public static readonly DependencyProperty LevelProperty =
        DependencyProperty.Register(nameof(Level), typeof(double), typeof(BatteryIndicator), new PropertyMetadata(100.0, OnLevelPropertyChanged));

    public double LowThreshold
    {
        get { return (double)GetValue(LowThresholdProperty); }
        set { SetValue(LowThresholdProperty, value); }
    }

    public static readonly DependencyProperty LowThresholdProperty =
        DependencyProperty.Register(nameof(LowThreshold), typeof(double), typeof(BatteryIndicator), new PropertyMetadata(20.0, OnThresholdPropertyChanged));

    public double MediumThreshold
    {
        get { return (double)GetValue(MediumThresholdProperty); }
        set { SetValue(MediumThresholdProperty, value); }
    }

    public static readonly DependencyProperty MediumThresholdProperty =
        DependencyProperty.Register(nameof(MediumThreshold), typeof(double), typeof(BatteryIndicator), new PropertyMetadata(50.0, OnThresholdPropertyChanged));

    public bool IsCharging
    {
        get { return (bool)GetValue(IsChargingProperty); }
        set { SetValue(IsChargingProperty, value); }
    }

    public static readonly DependencyProperty IsChargingProperty =
        DependencyProperty.Register(nameof(IsCharging), typeof(bool), typeof(BatteryIndicator), new PropertyMetadata(false, OnIsChargingPropertyChanged));

    public bool GreenWhenCharging
    {
        get { return (bool)GetValue(GreenWhenChargingProperty); }
        set { SetValue(GreenWhenChargingProperty, value); }
    }

    public static readonly DependencyProperty GreenWhenChargingProperty =
        DependencyProperty.Register(nameof(GreenWhenCharging), typeof(bool), typeof(BatteryIndicator), new PropertyMetadata(true, OnAppearancePropertyChanged));

    public bool ShowPercentage
    {
        get { return (bool)GetValue(ShowPercentageProperty); }
        set { SetValue(ShowPercentageProperty, value); }
    }

    public static readonly DependencyProperty ShowPercentageProperty =
        DependencyProperty.Register(nameof(ShowPercentage), typeof(bool), typeof(BatteryIndicator), new PropertyMetadata(false, OnAppearancePropertyChanged));

    public BatteryDisplayMode DisplayMode
    {
        get { return (BatteryDisplayMode)GetValue(DisplayModeProperty); }
        set { SetValue(DisplayModeProperty, value); }
    }

    public static readonly DependencyProperty DisplayModeProperty =
        DependencyProperty.Register(nameof(DisplayMode), typeof(BatteryDisplayMode), typeof(BatteryIndicator), new PropertyMetadata(BatteryDisplayMode.Bar, OnLayoutPropertyChanged));

    public int SegmentCount
    {
        get { return (int)GetValue(SegmentCountProperty); }
        set { SetValue(SegmentCountProperty, value); }
    }

    public static readonly DependencyProperty SegmentCountProperty =
        DependencyProperty.Register(nameof(SegmentCount), typeof(int), typeof(BatteryIndicator), new PropertyMetadata(5, OnLayoutPropertyChanged));

    public BatteryBoltPosition BoltPosition
    {
        get { return (BatteryBoltPosition)GetValue(BoltPositionProperty); }
        set { SetValue(BoltPositionProperty, value); }
    }

    public static readonly DependencyProperty BoltPositionProperty =
        DependencyProperty.Register(nameof(BoltPosition), typeof(BatteryBoltPosition), typeof(BatteryIndicator), new PropertyMetadata(BatteryBoltPosition.Beside, OnAppearancePropertyChanged));

    public Orientation Orientation
    {
        get { return (Orientation)GetValue(OrientationProperty); }
        set { SetValue(OrientationProperty, value); }
    }

    public static readonly DependencyProperty OrientationProperty =
        DependencyProperty.Register(nameof(Orientation), typeof(Orientation), typeof(BatteryIndicator), new PropertyMetadata(Orientation.Horizontal, OnLayoutPropertyChanged));

    public Brush? LowBrush
    {
        get { return (Brush?)GetValue(LowBrushProperty); }
        set { SetValue(LowBrushProperty, value); }
    }

    public static readonly DependencyProperty LowBrushProperty =
        DependencyProperty.Register(nameof(LowBrush), typeof(Brush), typeof(BatteryIndicator), new PropertyMetadata(null, OnAppearancePropertyChanged));

    public Brush? MediumBrush
    {
        get { return (Brush?)GetValue(MediumBrushProperty); }
        set { SetValue(MediumBrushProperty, value); }
    }

    public static readonly DependencyProperty MediumBrushProperty =
        DependencyProperty.Register(nameof(MediumBrush), typeof(Brush), typeof(BatteryIndicator), new PropertyMetadata(null, OnAppearancePropertyChanged));

    public Brush? GoodBrush
    {
        get { return (Brush?)GetValue(GoodBrushProperty); }
        set { SetValue(GoodBrushProperty, value); }
    }

    public static readonly DependencyProperty GoodBrushProperty =
        DependencyProperty.Register(nameof(GoodBrush), typeof(Brush), typeof(BatteryIndicator), new PropertyMetadata(null, OnAppearancePropertyChanged));

    public BatteryState State
    {
        get
        {
            double level = NormalizedLevel;
            if (level <= LowThreshold) return BatteryState.Low;
            if (level <= MediumThreshold) return BatteryState.Medium;
            return BatteryState.Good;
        }
    }

    internal double NormalizedLevel => Normalize(Level);

    private bool IsVertical => Orientation == Orientation.Vertical;

    private int EffectiveSegmentCount => Math.Max(1, SegmentCount);

    private int FilledSegments =>
        (int)Math.Clamp(Math.Ceiling(NormalizedLevel * EffectiveSegmentCount / 100.0 - 1e-9), 0, EffectiveSegmentCount);

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        if (_track is not null)
        {
            _track.SizeChanged -= OnTrackSizeChanged;
        }

        _track = GetTemplateChild(TrackPartName) as FrameworkElement;
        _fillBar = GetTemplateChild(FillBarPartName) as Border;
        _segmentsHost = GetTemplateChild(SegmentsHostPartName) as Grid;
        _besideBolt = GetTemplateChild(BesideBoltPartName) as IconElement;
        _percentText = GetTemplateChild(PercentTextPartName) as TextBlock;

        _track?.SizeChanged += OnTrackSizeChanged;

        AssignFillTarget();

        _isTemplateApplied = true;
        _lastState = State;
        ApplyLayout();
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new BatteryIndicatorAutomationPeer(this);
    }

    private static double Normalize(double value)
    {
        return Math.Clamp(double.IsNaN(value) ? 0 : value, 0, 100);
    }

    private static void OnLevelPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((BatteryIndicator)d).HandleLevelChanged((double)e.OldValue);
    }

    private static void OnThresholdPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (BatteryIndicator)d;
        control.NotifyStateIfChanged();
        control.UpdateVisuals(animate: true);
    }

    private static void OnIsChargingPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (BatteryIndicator)d;
        if (control.IsLoaded)
        {
            control.IsChargingChanged?.Invoke(control, (bool)e.NewValue);
        }

        control.UpdateVisuals(animate: true);
    }

    private static void OnAppearancePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((BatteryIndicator)d).UpdateVisuals(animate: true);
    }

    private static void OnLayoutPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((BatteryIndicator)d).ApplyLayout();
    }

    private void HandleLevelChanged(double previousValue)
    {
        var oldLevel = Normalize(previousValue);
        var newLevel = NormalizedLevel;

        if (oldLevel != newLevel)
        {
            if (IsLoaded)
            {
                LevelChanged?.Invoke(this, new BatteryLevelChangedEventArgs(oldLevel, newLevel));
            }

            if (AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged) &&
                FrameworkElementAutomationPeer.FromElement(this) is BatteryIndicatorAutomationPeer peer)
            {
                peer.RaiseValueChanged(oldLevel, newLevel);
            }
        }

        NotifyStateIfChanged();
        UpdateVisuals(animate: true);
    }

    private void NotifyStateIfChanged()
    {
        var newState = State;
        if (newState == _lastState)
        {
            return;
        }

        var oldState = _lastState;
        _lastState = newState;

        if (IsLoaded)
        {
            StateChanged?.Invoke(this, new BatteryStateChangedEventArgs(oldState, newState));
        }
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        UpdateVisuals(animate: false);
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _storyboard?.Stop();
    }

    private void OnTrackSizeChanged(object sender, SizeChangedEventArgs e)
    {
        UpdateVisuals(animate: false);
    }

    private void ApplyLayout()
    {
        if (!_isTemplateApplied)
        {
            return;
        }

        _storyboard?.Stop();

        if (_fillBar is not null)
        {
            if (IsVertical)
            {
                _fillBar.Width = double.NaN;
                _fillBar.Height = 0;
                _fillBar.HorizontalAlignment = HorizontalAlignment.Stretch;
                _fillBar.VerticalAlignment = VerticalAlignment.Bottom;
            }
            else
            {
                _fillBar.Height = double.NaN;
                _fillBar.Width = 0;
                _fillBar.HorizontalAlignment = HorizontalAlignment.Left;
                _fillBar.VerticalAlignment = VerticalAlignment.Stretch;
            }
        }

        RebuildSegments();
        UpdateVisuals(animate: false);
    }

    private void RebuildSegments()
    {
        _segmentFills.Clear();

        if (_segmentsHost is null)
        {
            return;
        }

        _segmentsHost.Children.Clear();
        _segmentsHost.ColumnDefinitions.Clear();
        _segmentsHost.RowDefinitions.Clear();

        var count = EffectiveSegmentCount;

        for (var i = 0; i < count; i++)
        {
            var empty = new Border
            {
                CornerRadius = new CornerRadius(2),
                Opacity = EmptySegmentOpacity,
            };
            empty.SetBinding(Border.BackgroundProperty, new Binding
            {
                Source = this,
                Path = new PropertyPath(nameof(BorderBrush)),
            });

            var fill = new Border
            {
                Background = _fillTarget,
                CornerRadius = new CornerRadius(2),
                Opacity = 0,
            };

            var segment = new Grid();
            segment.Children.Add(empty);
            segment.Children.Add(fill);

            if (IsVertical)
            {
                var row = count - 1 - i;
                _segmentsHost.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
                segment.Margin = new Thickness(0, row == 0 ? 0 : 1, 0, row == count - 1 ? 0 : 1);
                Grid.SetRow(segment, row);
            }
            else
            {
                _segmentsHost.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                segment.Margin = new Thickness(i == 0 ? 0 : 1, 0, i == count - 1 ? 0 : 1, 0);
                Grid.SetColumn(segment, i);
            }

            _segmentsHost.Children.Add(segment);
            _segmentFills.Add(fill);
        }
    }

    private void UpdateVisualStates()
    {
        VisualStateManager.GoToState(this, IsVertical ? "Vertical" : "Horizontal", false);
        VisualStateManager.GoToState(this, DisplayMode == BatteryDisplayMode.Segments ? "Segments" : "Bar", false);
        VisualStateManager.GoToState(this, ShowPercentage ? "PercentageVisible" : "PercentageHidden", false);

        var chargingState = !IsCharging
            ? "NotCharging"
            : BoltPosition switch
            {
                BatteryBoltPosition.Center => "ChargingCenter",
                BatteryBoltPosition.Top => "ChargingTop",
                _ => "ChargingBeside",
            };
        VisualStateManager.GoToState(this, chargingState, false);
    }

    private Brush? BrushForLevel()
    {
        if (IsCharging && GreenWhenCharging)
        {
            return GoodBrush;
        }

        return State switch
        {
            BatteryState.Low => LowBrush,
            BatteryState.Medium => MediumBrush,
            _ => GoodBrush,
        };
    }

    private void AssignFillTarget()
    {
        _fillBar?.Background = _fillTarget;

        _besideBolt?.Foreground = _fillTarget;

        foreach (var fill in _segmentFills)
        {
            fill.Background = _fillTarget;
        }
    }

    private bool ApplyFillTarget(Brush target)
    {
        if (ReferenceEquals(_fillTarget, target))
        {
            return false;
        }

        _fillTarget = target;
        AssignFillTarget();
        return true;
    }

    private void UpdateVisuals(bool animate)
    {
        if (!_isTemplateApplied)
        {
            return;
        }

        UpdateVisualStates();

        var segmented = DisplayMode == BatteryDisplayMode.Segments;
        var vertical = IsVertical;
        var level = NormalizedLevel;
        var extent = _track is null ? 0 : (vertical ? _track.ActualHeight : _track.ActualWidth);
        var targetSize = extent * level / 100.0;
        var filled = FilledSegments;

        var source = BrushForLevel();
        Brush target = _fillBrush;
        var targetColor = Color.FromArgb(0, 0, 0, 0);
        if (source is SolidColorBrush solid)
        {
            targetColor = solid.Color;
        }
        else if (source is not null)
        {
            target = source;
        }

        if (ApplyFillTarget(target))
        {
            animate = false;
        }

        var animateColor = ReferenceEquals(target, _fillBrush);

        _percentText?.Text = $"{level:0}%";

        if (!animate || !IsLoaded)
        {
            _storyboard?.Stop();

            if (_fillBar is not null)
            {
                if (vertical)
                {
                    _fillBar.Height = targetSize;
                }
                else
                {
                    _fillBar.Width = targetSize;
                }
            }

            if (animateColor)
            {
                _fillBrush.Color = targetColor;
            }

            for (var i = 0; i < _segmentFills.Count; i++)
            {
                _segmentFills[i].Opacity = i < filled ? 1 : 0;
            }

            return;
        }

        var storyboard = new Storyboard();

        if (segmented)
        {
            for (var i = 0; i < _segmentFills.Count; i++)
            {
                var opacityAnimation = new DoubleAnimation
                {
                    To = i < filled ? 1 : 0,
                    Duration = TimeSpan.FromMilliseconds(250),
                };
                Storyboard.SetTarget(opacityAnimation, _segmentFills[i]);
                Storyboard.SetTargetProperty(opacityAnimation, nameof(UIElement.Opacity));
                storyboard.Children.Add(opacityAnimation);
            }
        }
        else if (_fillBar is not null)
        {
            var sizeAnimation = new DoubleAnimation
            {
                To = targetSize,
                Duration = TimeSpan.FromMilliseconds(350),
                EnableDependentAnimation = true,
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
            };
            Storyboard.SetTarget(sizeAnimation, _fillBar);
            Storyboard.SetTargetProperty(sizeAnimation, vertical ? nameof(FrameworkElement.Height) : nameof(FrameworkElement.Width));
            storyboard.Children.Add(sizeAnimation);
        }

        if (animateColor)
        {
            var colorAnimation = new ColorAnimation
            {
                To = targetColor,
                Duration = TimeSpan.FromMilliseconds(350),
            };
            Storyboard.SetTarget(colorAnimation, _fillBrush);
            Storyboard.SetTargetProperty(colorAnimation, nameof(SolidColorBrush.Color));
            storyboard.Children.Add(colorAnimation);
        }

        _storyboard = storyboard;
        storyboard.Begin();
    }
}
