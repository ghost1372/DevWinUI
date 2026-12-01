using Microsoft.UI.Xaml.Automation.Peers;
using Windows.UI.ViewManagement;

namespace DevWinUI;

[TemplatePart(Name = BubblePartName, Type = typeof(Border))]
[TemplatePart(Name = DotsPanelPartName, Type = typeof(StackPanel))]
[TemplateVisualState(GroupName = ActivityStatesGroupName, Name = ActiveStateName)]
[TemplateVisualState(GroupName = ActivityStatesGroupName, Name = InactiveStateName)]
[TemplateVisualState(GroupName = ActivityStatesGroupName, Name = HiddenStateName)]
[TemplateVisualState(GroupName = BubbleStatesGroupName, Name = BubbleVisibleStateName)]
[TemplateVisualState(GroupName = BubbleStatesGroupName, Name = BubbleHiddenStateName)]
[TemplateVisualState(GroupName = TextStatesGroupName, Name = TextVisibleStateName)]
[TemplateVisualState(GroupName = TextStatesGroupName, Name = TextHiddenStateName)]
[TemplateVisualState(GroupName = TextPlacementStatesGroupName, Name = TextRightStateName)]
[TemplateVisualState(GroupName = TextPlacementStatesGroupName, Name = TextLeftStateName)]
public sealed partial class TypingIndicator : Control
{
    private const string BubblePartName = "PART_Bubble";
    private const string DotsPanelPartName = "PART_DotsPanel";

    private const string ActivityStatesGroupName = "ActivityStates";
    private const string ActiveStateName = "Active";
    private const string InactiveStateName = "Inactive";
    private const string HiddenStateName = "Hidden";

    private const string BubbleStatesGroupName = "BubbleStates";
    private const string BubbleVisibleStateName = "BubbleVisible";
    private const string BubbleHiddenStateName = "BubbleHidden";

    private const string TextStatesGroupName = "TextStates";
    private const string TextVisibleStateName = "TextVisible";
    private const string TextHiddenStateName = "TextHidden";

    private const string TextPlacementStatesGroupName = "TextPlacementStates";
    private const string TextRightStateName = "TextRight";
    private const string TextLeftStateName = "TextLeft";

    private const double FadeLowOpacity = 0.3;
    private const double PillRadius = 999;
    private const double MinCycleSeconds = 0.2;
    private const int MaxDotCount = 12;

    private Border? _bubble;
    private StackPanel? _dotsPanel;
    private Storyboard? _storyboard;

    public TypingIndicator()
    {
        DefaultStyleKey = typeof(TypingIndicator);

        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    public event TypedEventHandler<TypingIndicator, bool>? IsActiveChanged;

    public event TypedEventHandler<TypingIndicator, object?>? Completed;

    public bool IsActive
    {
        get { return (bool)GetValue(IsActiveProperty); }
        set { SetValue(IsActiveProperty, value); }
    }

    public static readonly DependencyProperty IsActiveProperty =
        DependencyProperty.Register(nameof(IsActive), typeof(bool), typeof(TypingIndicator), new PropertyMetadata(true, OnIsActiveChanged));

    public int DotCount
    {
        get { return (int)GetValue(DotCountProperty); }
        set { SetValue(DotCountProperty, value); }
    }

    public static readonly DependencyProperty DotCountProperty =
        DependencyProperty.Register(nameof(DotCount), typeof(int), typeof(TypingIndicator), new PropertyMetadata(3, OnStructureChanged));

    public double DotSize
    {
        get { return (double)GetValue(DotSizeProperty); }
        set { SetValue(DotSizeProperty, value); }
    }

    public static readonly DependencyProperty DotSizeProperty =
        DependencyProperty.Register(nameof(DotSize), typeof(double), typeof(TypingIndicator), new PropertyMetadata(8.0, OnStructureChanged));

    public double DotSpacing
    {
        get { return (double)GetValue(DotSpacingProperty); }
        set { SetValue(DotSpacingProperty, value); }
    }

    public static readonly DependencyProperty DotSpacingProperty =
        DependencyProperty.Register(nameof(DotSpacing), typeof(double), typeof(TypingIndicator), new PropertyMetadata(5.0));

    public Brush? DotBrush
    {
        get { return (Brush?)GetValue(DotBrushProperty); }
        set { SetValue(DotBrushProperty, value); }
    }

    public static readonly DependencyProperty DotBrushProperty =
        DependencyProperty.Register(nameof(DotBrush), typeof(Brush), typeof(TypingIndicator), new PropertyMetadata(null));

    public double BounceHeight
    {
        get { return (double)GetValue(BounceHeightProperty); }
        set { SetValue(BounceHeightProperty, value); }
    }

    public static readonly DependencyProperty BounceHeightProperty =
        DependencyProperty.Register(nameof(BounceHeight), typeof(double), typeof(TypingIndicator), new PropertyMetadata(6.0, OnStructureChanged));

    public TimeSpan CycleDuration
    {
        get { return (TimeSpan)GetValue(CycleDurationProperty); }
        set { SetValue(CycleDurationProperty, value); }
    }

    public static readonly DependencyProperty CycleDurationProperty =
        DependencyProperty.Register(nameof(CycleDuration), typeof(TimeSpan), typeof(TypingIndicator), new PropertyMetadata(TimeSpan.FromMilliseconds(1100), OnStructureChanged));

    public TimeSpan StaggerDelay
    {
        get { return (TimeSpan)GetValue(StaggerDelayProperty); }
        set { SetValue(StaggerDelayProperty, value); }
    }

    public static readonly DependencyProperty StaggerDelayProperty =
        DependencyProperty.Register(nameof(StaggerDelay), typeof(TimeSpan), typeof(TypingIndicator), new PropertyMetadata(TimeSpan.FromMilliseconds(150), OnStructureChanged));

    public TypingIndicatorAnimation AnimationKind
    {
        get { return (TypingIndicatorAnimation)GetValue(AnimationKindProperty); }
        set { SetValue(AnimationKindProperty, value); }
    }

    public static readonly DependencyProperty AnimationKindProperty =
        DependencyProperty.Register(nameof(AnimationKind), typeof(TypingIndicatorAnimation), typeof(TypingIndicator), new PropertyMetadata(TypingIndicatorAnimation.Bounce, OnStructureChanged));

    public int RepeatCount
    {
        get { return (int)GetValue(RepeatCountProperty); }
        set { SetValue(RepeatCountProperty, value); }
    }

    public static readonly DependencyProperty RepeatCountProperty =
        DependencyProperty.Register(nameof(RepeatCount), typeof(int), typeof(TypingIndicator), new PropertyMetadata(0, OnStructureChanged));

    public TypingDotShape DotShape
    {
        get { return (TypingDotShape)GetValue(DotShapeProperty); }
        set { SetValue(DotShapeProperty, value); }
    }

    public static readonly DependencyProperty DotShapeProperty =
        DependencyProperty.Register(nameof(DotShape), typeof(TypingDotShape), typeof(TypingIndicator), new PropertyMetadata(TypingDotShape.Circle, OnStructureChanged));

    public bool ShowBubble
    {
        get { return (bool)GetValue(ShowBubbleProperty); }
        set { SetValue(ShowBubbleProperty, value); }
    }

    public static readonly DependencyProperty ShowBubbleProperty =
        DependencyProperty.Register(nameof(ShowBubble), typeof(bool), typeof(TypingIndicator), new PropertyMetadata(true, OnChromeChanged));

    public TypingBubbleShape BubbleShape
    {
        get { return (TypingBubbleShape)GetValue(BubbleShapeProperty); }
        set { SetValue(BubbleShapeProperty, value); }
    }

    public static readonly DependencyProperty BubbleShapeProperty =
        DependencyProperty.Register(nameof(BubbleShape), typeof(TypingBubbleShape), typeof(TypingIndicator), new PropertyMetadata(TypingBubbleShape.TailBottomLeft, OnChromeChanged));

    public double BubbleRadius
    {
        get { return (double)GetValue(BubbleRadiusProperty); }
        set { SetValue(BubbleRadiusProperty, value); }
    }

    public static readonly DependencyProperty BubbleRadiusProperty =
        DependencyProperty.Register(nameof(BubbleRadius), typeof(double), typeof(TypingIndicator), new PropertyMetadata(18.0, OnChromeChanged));

    public double TailRadius
    {
        get { return (double)GetValue(TailRadiusProperty); }
        set { SetValue(TailRadiusProperty, value); }
    }

    public static readonly DependencyProperty TailRadiusProperty =
        DependencyProperty.Register(nameof(TailRadius), typeof(double), typeof(TypingIndicator), new PropertyMetadata(4.0, OnChromeChanged));

    public Thickness BubblePadding
    {
        get { return (Thickness)GetValue(BubblePaddingProperty); }
        set { SetValue(BubblePaddingProperty, value); }
    }

    public static readonly DependencyProperty BubblePaddingProperty =
        DependencyProperty.Register(nameof(BubblePadding), typeof(Thickness), typeof(TypingIndicator), new PropertyMetadata(new Thickness(16, 14, 16, 14)));

    public string Text
    {
        get { return (string)GetValue(TextProperty); }
        set { SetValue(TextProperty, value); }
    }

    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(nameof(Text), typeof(string), typeof(TypingIndicator), new PropertyMetadata(string.Empty, OnChromeChanged));

    public bool ShowText
    {
        get { return (bool)GetValue(ShowTextProperty); }
        set { SetValue(ShowTextProperty, value); }
    }

    public static readonly DependencyProperty ShowTextProperty =
        DependencyProperty.Register(nameof(ShowText), typeof(bool), typeof(TypingIndicator), new PropertyMetadata(true, OnChromeChanged));

    public Brush? TextBrush
    {
        get { return (Brush?)GetValue(TextBrushProperty); }
        set { SetValue(TextBrushProperty, value); }
    }

    public static readonly DependencyProperty TextBrushProperty =
        DependencyProperty.Register(nameof(TextBrush), typeof(Brush), typeof(TypingIndicator), new PropertyMetadata(null));

    public double TextFontSize
    {
        get { return (double)GetValue(TextFontSizeProperty); }
        set { SetValue(TextFontSizeProperty, value); }
    }

    public static readonly DependencyProperty TextFontSizeProperty =
        DependencyProperty.Register(nameof(TextFontSize), typeof(double), typeof(TypingIndicator), new PropertyMetadata(12.0));

    public TypingTextPlacement TextPlacement
    {
        get { return (TypingTextPlacement)GetValue(TextPlacementProperty); }
        set { SetValue(TextPlacementProperty, value); }
    }

    public static readonly DependencyProperty TextPlacementProperty =
        DependencyProperty.Register(nameof(TextPlacement), typeof(TypingTextPlacement), typeof(TypingIndicator), new PropertyMetadata(TypingTextPlacement.Right, OnChromeChanged));

    public bool HideWhenInactive
    {
        get { return (bool)GetValue(HideWhenInactiveProperty); }
        set { SetValue(HideWhenInactiveProperty, value); }
    }

    public static readonly DependencyProperty HideWhenInactiveProperty =
        DependencyProperty.Register(nameof(HideWhenInactive), typeof(bool), typeof(TypingIndicator), new PropertyMetadata(false, OnStateChanged));

    public bool RespectSystemAnimations
    {
        get { return (bool)GetValue(RespectSystemAnimationsProperty); }
        set { SetValue(RespectSystemAnimationsProperty, value); }
    }

    public static readonly DependencyProperty RespectSystemAnimationsProperty =
        DependencyProperty.Register(nameof(RespectSystemAnimations), typeof(bool), typeof(TypingIndicator), new PropertyMetadata(true, OnStateChanged));

    public bool IsAnimating { get; internal set; }

    public void Start()
    {
        IsActive = true;
    }

    public void Stop()
    {
        IsActive = false;
    }

    public void Restart()
    {
        if (_storyboard is null)
        {
            return;
        }

        if (IsAnimating)
        {
            IsAnimating = false;
            _storyboard.Stop();
        }

        UpdateState();
    }

    public void Play(int cycles)
    {
        RepeatCount = Math.Max(cycles, 1);

        if (IsActive)
        {
            Restart();
        }
        else
        {
            IsActive = true;
        }
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _bubble = GetTemplateChild(BubblePartName) as Border;
        _dotsPanel = GetTemplateChild(DotsPanelPartName) as StackPanel;

        UpdateChrome();
        Rebuild();
        UpdateVisualStates(false);
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new TypingIndicatorAutomationPeer(this);
    }

    private static void OnIsActiveChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var indicator = (TypingIndicator)d;
        indicator.UpdateState();
        indicator.IsActiveChanged?.Invoke(indicator, (bool)e.NewValue);
    }

    private static void OnStateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((TypingIndicator)d).UpdateState();
    }

    private static void OnStructureChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((TypingIndicator)d).Rebuild();
    }

    private static void OnChromeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((TypingIndicator)d).UpdateChrome();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        UpdateState();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        StopStoryboard();
    }

    private void OnStoryboardCompleted(object? sender, object e)
    {
        StopStoryboard();
        IsActive = false;
        Completed?.Invoke(this, null);
    }

    private void StopStoryboard()
    {
        if (IsAnimating && _storyboard is not null)
        {
            IsAnimating = false;
            _storyboard.Stop();
        }
    }

    private bool AnimationsAllowed()
    {
        return !RespectSystemAnimations || SystemAnimationsEnabled();
    }

    private static bool SystemAnimationsEnabled()
    {
        try
        {
            return new UISettings().AnimationsEnabled;
        }
        catch
        {
            return true;
        }
    }

    private void UpdateState()
    {
        UpdateVisualStates(true);

        if (_storyboard is null)
        {
            return;
        }

        var shouldRun = IsActive && IsLoaded && AnimationsAllowed();

        if (shouldRun && !IsAnimating)
        {
            IsAnimating = true;
            _storyboard.Begin();
        }
        else if (!shouldRun && IsAnimating)
        {
            IsAnimating = false;
            _storyboard.Stop();
        }
    }

    private void UpdateChrome()
    {
        _bubble?.CornerRadius = ResolveBubbleRadius();

        UpdateVisualStates(true);
    }

    private void UpdateVisualStates(bool useTransitions)
    {
        var activityState = IsActive ? ActiveStateName : HideWhenInactive ? HiddenStateName : InactiveStateName;

        VisualStateManager.GoToState(this, activityState, useTransitions);
        VisualStateManager.GoToState(this, ShowBubble ? BubbleVisibleStateName : BubbleHiddenStateName, useTransitions);
        VisualStateManager.GoToState(this, ShowText && !string.IsNullOrEmpty(Text) ? TextVisibleStateName : TextHiddenStateName, useTransitions);
        VisualStateManager.GoToState(this, TextPlacement == TypingTextPlacement.Left ? TextLeftStateName : TextRightStateName, useTransitions);
    }

    private CornerRadius ResolveBubbleRadius()
    {
        var r = Math.Max(BubbleRadius, 0);
        var t = Math.Max(TailRadius, 0);

        return BubbleShape switch
        {
            TypingBubbleShape.TailBottomRight => new CornerRadius(r, r, t, r),
            TypingBubbleShape.TailTopLeft => new CornerRadius(t, r, r, r),
            TypingBubbleShape.TailTopRight => new CornerRadius(r, t, r, r),
            TypingBubbleShape.Rounded => new CornerRadius(r),
            TypingBubbleShape.Pill => new CornerRadius(PillRadius),
            TypingBubbleShape.Rectangle => new CornerRadius(t),
            _ => new CornerRadius(r, r, r, t),
        };
    }
}
