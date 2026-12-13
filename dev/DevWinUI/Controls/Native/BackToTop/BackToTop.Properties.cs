using System.Globalization;
using System.Windows.Input;

namespace DevWinUI;

public partial class BackToTop
{
    public FrameworkElement? Target
    {
        get { return (FrameworkElement?)GetValue(TargetProperty); }
        set { SetValue(TargetProperty, value); }
    }

    public static readonly DependencyProperty TargetProperty =
        DependencyProperty.Register(nameof(Target), typeof(FrameworkElement), typeof(BackToTop), new PropertyMetadata(null, (d, e) => ((BackToTop)d).Attach()));

    public FrameworkElement? TargetElement
    {
        get { return (FrameworkElement?)GetValue(TargetElementProperty); }
        set { SetValue(TargetElementProperty, value); }
    }

    public static readonly DependencyProperty TargetElementProperty =
        DependencyProperty.Register(nameof(TargetElement), typeof(FrameworkElement), typeof(BackToTop), new PropertyMetadata(null, (d, e) => ((BackToTop)d).Attach()));

    public Orientation Orientation
    {
        get { return (Orientation)GetValue(OrientationProperty); }
        set { SetValue(OrientationProperty, value); }
    }

    public static readonly DependencyProperty OrientationProperty =
        DependencyProperty.Register(nameof(Orientation), typeof(Orientation), typeof(BackToTop), new PropertyMetadata(Orientation.Vertical, OnOrientationChanged));

    public double ShowThreshold
    {
        get { return (double)GetValue(ShowThresholdProperty); }
        set { SetValue(ShowThresholdProperty, value); }
    }

    public static readonly DependencyProperty ShowThresholdProperty =
        DependencyProperty.Register(nameof(ShowThreshold), typeof(double), typeof(BackToTop), new PropertyMetadata(200.0, (d, e) => ((BackToTop)d).Update()));

    public double HideHysteresis
    {
        get { return (double)GetValue(HideHysteresisProperty); }
        set { SetValue(HideHysteresisProperty, value); }
    }

    public static readonly DependencyProperty HideHysteresisProperty =
        DependencyProperty.Register(nameof(HideHysteresis), typeof(double), typeof(BackToTop), new PropertyMetadata(40.0, (d, e) => ((BackToTop)d).Update()));

    public bool ShowOnlyWhenScrollingUp
    {
        get { return (bool)GetValue(ShowOnlyWhenScrollingUpProperty); }
        set { SetValue(ShowOnlyWhenScrollingUpProperty, value); }
    }

    public static readonly DependencyProperty ShowOnlyWhenScrollingUpProperty =
        DependencyProperty.Register(nameof(ShowOnlyWhenScrollingUp), typeof(bool), typeof(BackToTop), new PropertyMetadata(false, (d, e) => ((BackToTop)d).Update()));

    public bool AutoHiding
    {
        get { return (bool)GetValue(AutoHidingProperty); }
        set { SetValue(AutoHidingProperty, value); }
    }

    public static readonly DependencyProperty AutoHidingProperty =
        DependencyProperty.Register(nameof(AutoHiding), typeof(bool), typeof(BackToTop), new PropertyMetadata(true, (d, e) => ((BackToTop)d).Update()));

    public BackToTopScrollEdge Edge
    {
        get { return (BackToTopScrollEdge)GetValue(EdgeProperty); }
        set { SetValue(EdgeProperty, value); }
    }

    public static readonly DependencyProperty EdgeProperty =
        DependencyProperty.Register(nameof(Edge), typeof(BackToTopScrollEdge), typeof(BackToTop), new PropertyMetadata(BackToTopScrollEdge.Top, OnEdgeChanged));
    public double TargetOffset
    {
        get { return (double)GetValue(TargetOffsetProperty); }
        set { SetValue(TargetOffsetProperty, value); }
    }

    public static readonly DependencyProperty TargetOffsetProperty =
        DependencyProperty.Register(nameof(TargetOffset), typeof(double), typeof(BackToTop), new PropertyMetadata(0.0));

    public ICommand? Command
    {
        get { return (ICommand?)GetValue(CommandProperty); }
        set { SetValue(CommandProperty, value); }
    }

    public static readonly DependencyProperty CommandProperty =
        DependencyProperty.Register(nameof(Command), typeof(ICommand), typeof(BackToTop), new PropertyMetadata(null, (d, e) => ((BackToTop)d).HookCommand()));

    public object? CommandParameter
    {
        get { return GetValue(CommandParameterProperty); }
        set { SetValue(CommandParameterProperty, value); }
    }

    public static readonly DependencyProperty CommandParameterProperty =
        DependencyProperty.Register(nameof(CommandParameter), typeof(object), typeof(BackToTop), new PropertyMetadata(null, (d, e) => ((BackToTop)d).UpdateCanExecute()));
    public Control? FocusTarget
    {
        get { return (Control?)GetValue(FocusTargetProperty); }
        set { SetValue(FocusTargetProperty, value); }
    }

    public static readonly DependencyProperty FocusTargetProperty =
        DependencyProperty.Register(nameof(FocusTarget), typeof(Control), typeof(BackToTop), new PropertyMetadata(null));

    public bool ScrollAnimated
    {
        get { return (bool)GetValue(ScrollAnimatedProperty); }
        set { SetValue(ScrollAnimatedProperty, value); }
    }

    public static readonly DependencyProperty ScrollAnimatedProperty =
        DependencyProperty.Register(nameof(ScrollAnimated), typeof(bool), typeof(BackToTop), new PropertyMetadata(true));

    public double MaxAnimationDistance
    {
        get { return (double)GetValue(MaxAnimationDistanceProperty); }
        set { SetValue(MaxAnimationDistanceProperty, value); }
    }

    public static readonly DependencyProperty MaxAnimationDistanceProperty =
        DependencyProperty.Register(nameof(MaxAnimationDistance), typeof(double), typeof(BackToTop), new PropertyMetadata(3000.0));

    public bool ShowPercentage
    {
        get { return (bool)GetValue(ShowPercentageProperty); }
        set { SetValue(ShowPercentageProperty, value); }
    }

    public static readonly DependencyProperty ShowPercentageProperty =
        DependencyProperty.Register(nameof(ShowPercentage), typeof(bool), typeof(BackToTop), new PropertyMetadata(false, (d, e) => ((BackToTop)d).UpdateStates()));

    public IconSource? Icon
    {
        get { return (IconSource?)GetValue(IconProperty); }
        set { SetValue(IconProperty, value); }
    }

    public static readonly DependencyProperty IconProperty =
        DependencyProperty.Register(nameof(Icon), typeof(IconSource), typeof(BackToTop), new PropertyMetadata(null, (d, e) => ((BackToTop)d).UpdateStates()));
    public IconSource? ReturnIcon
    {
        get { return (IconSource?)GetValue(ReturnIconProperty); }
        set { SetValue(ReturnIconProperty, value); }
    }

    public static readonly DependencyProperty ReturnIconProperty =
        DependencyProperty.Register(nameof(ReturnIcon), typeof(IconSource), typeof(BackToTop), new PropertyMetadata(null, (d, e) => ((BackToTop)d).UpdateStates()));
    public bool ShowReadingTime
    {
        get { return (bool)GetValue(ShowReadingTimeProperty); }
        set { SetValue(ShowReadingTimeProperty, value); }
    }

    public static readonly DependencyProperty ShowReadingTimeProperty =
        DependencyProperty.Register(nameof(ShowReadingTime), typeof(bool), typeof(BackToTop), new PropertyMetadata(false, (d, e) => ((BackToTop)d).OnReadingTimeChanged()));

    public double WordsPerMinute
    {
        get { return (double)GetValue(WordsPerMinuteProperty); }
        set { SetValue(WordsPerMinuteProperty, value); }
    }

    public static readonly DependencyProperty WordsPerMinuteProperty =
        DependencyProperty.Register(nameof(WordsPerMinute), typeof(double), typeof(BackToTop), new PropertyMetadata(230.0, (d, e) => ((BackToTop)d).OnReadingTimeChanged()));

    public int WordCount
    {
        get { return (int)GetValue(WordCountProperty); }
        set { SetValue(WordCountProperty, value); }
    }

    public static readonly DependencyProperty WordCountProperty =
        DependencyProperty.Register(nameof(WordCount), typeof(int), typeof(BackToTop), new PropertyMetadata(0, (d, e) => ((BackToTop)d).OnReadingTimeChanged()));

    public bool EnableTickPulse
    {
        get { return (bool)GetValue(EnableTickPulseProperty); }
        set { SetValue(EnableTickPulseProperty, value); }
    }

    public static readonly DependencyProperty EnableTickPulseProperty =
        DependencyProperty.Register(nameof(EnableTickPulse), typeof(bool), typeof(BackToTop), new PropertyMetadata(true));

    public object? ExpandedContent
    {
        get { return GetValue(ExpandedContentProperty); }
        set { SetValue(ExpandedContentProperty, value); }
    }

    public static readonly DependencyProperty ExpandedContentProperty =
        DependencyProperty.Register(nameof(ExpandedContent), typeof(object), typeof(BackToTop), new PropertyMetadata(null, (d, e) => ((BackToTop)d).UpdateStates()));

    public DataTemplate? ExpandedContentTemplate
    {
        get { return (DataTemplate?)GetValue(ExpandedContentTemplateProperty); }
        set { SetValue(ExpandedContentTemplateProperty, value); }
    }

    public static readonly DependencyProperty ExpandedContentTemplateProperty =
        DependencyProperty.Register(nameof(ExpandedContentTemplate), typeof(DataTemplate), typeof(BackToTop), new PropertyMetadata(null, (d, e) => ((BackToTop)d).UpdateStates()));

    public BackToTopExpandMode ExpandMode
    {
        get { return (BackToTopExpandMode)GetValue(ExpandModeProperty); }
        set { SetValue(ExpandModeProperty, value); }
    }

    public static readonly DependencyProperty ExpandModeProperty =
        DependencyProperty.Register(nameof(ExpandMode), typeof(BackToTopExpandMode), typeof(BackToTop), new PropertyMetadata(BackToTopExpandMode.OnHover, (d, e) => ((BackToTop)d).UpdateExpandState()));

    public bool EnableReturnToPosition
    {
        get { return (bool)GetValue(EnableReturnToPositionProperty); }
        set { SetValue(EnableReturnToPositionProperty, value); }
    }

    public static readonly DependencyProperty EnableReturnToPositionProperty =
        DependencyProperty.Register(nameof(EnableReturnToPosition), typeof(bool), typeof(BackToTop), new PropertyMetadata(true, OnEnableReturnToPositionChanged));

    public TimeSpan ReturnTimeout
    {
        get { return (TimeSpan)GetValue(ReturnTimeoutProperty); }
        set { SetValue(ReturnTimeoutProperty, value); }
    }

    public static readonly DependencyProperty ReturnTimeoutProperty =
        DependencyProperty.Register(nameof(ReturnTimeout), typeof(TimeSpan), typeof(BackToTop), new PropertyMetadata(TimeSpan.FromSeconds(6)));

    public bool EnableKeyboardShortcut
    {
        get { return (bool)GetValue(EnableKeyboardShortcutProperty); }
        set { SetValue(EnableKeyboardShortcutProperty, value); }
    }

    public static readonly DependencyProperty EnableKeyboardShortcutProperty =
        DependencyProperty.Register(nameof(EnableKeyboardShortcut), typeof(bool), typeof(BackToTop), new PropertyMetadata(false, OnEnableKeyboardShortcutChanged));

    public int BadgeCount
    {
        get { return (int)GetValue(BadgeCountProperty); }
        set { SetValue(BadgeCountProperty, value); }
    }

    public static readonly DependencyProperty BadgeCountProperty =
        DependencyProperty.Register(nameof(BadgeCount), typeof(int), typeof(BackToTop), new PropertyMetadata(0, OnBadgeCountChanged));

    public bool EnableAnnouncements
    {
        get { return (bool)GetValue(EnableAnnouncementsProperty); }
        set { SetValue(EnableAnnouncementsProperty, value); }
    }

    public static readonly DependencyProperty EnableAnnouncementsProperty =
        DependencyProperty.Register(nameof(EnableAnnouncements), typeof(bool), typeof(BackToTop), new PropertyMetadata(true));

    public Brush? RingBrush
    {
        get { return (Brush?)GetValue(RingBrushProperty); }
        set { SetValue(RingBrushProperty, value); }
    }

    public static readonly DependencyProperty RingBrushProperty =
        DependencyProperty.Register(nameof(RingBrush), typeof(Brush), typeof(BackToTop), new PropertyMetadata(null));

    public Brush? TrackBrush
    {
        get { return (Brush?)GetValue(TrackBrushProperty); }
        set { SetValue(TrackBrushProperty, value); }
    }

    public static readonly DependencyProperty TrackBrushProperty =
        DependencyProperty.Register(nameof(TrackBrush), typeof(Brush), typeof(BackToTop), new PropertyMetadata(null));

    public Brush? TickBrush
    {
        get { return (Brush?)GetValue(TickBrushProperty); }
        set { SetValue(TickBrushProperty, value); }
    }

    public static readonly DependencyProperty TickBrushProperty =
        DependencyProperty.Register(nameof(TickBrush), typeof(Brush), typeof(BackToTop), new PropertyMetadata(null));

    public bool ShowTicks
    {
        get { return (bool)GetValue(ShowTicksProperty); }
        set { SetValue(ShowTicksProperty, value); }
    }

    public static readonly DependencyProperty ShowTicksProperty =
        DependencyProperty.Register(nameof(ShowTicks), typeof(bool), typeof(BackToTop), new PropertyMetadata(true, (d, e) => ((BackToTop)d).UpdateTicks()));

    public BackToTopTickSize TickSize
    {
        get { return (BackToTopTickSize)GetValue(TickSizeProperty); }
        set { SetValue(TickSizeProperty, value); }
    }

    public static readonly DependencyProperty TickSizeProperty =
        DependencyProperty.Register(nameof(TickSize), typeof(BackToTopTickSize), typeof(BackToTop), new PropertyMetadata(BackToTopTickSize.Large, (d, e) => ((BackToTop)d).UpdateTicks()));

    public int TickCount
    {
        get { return (int)GetValue(TickCountProperty); }
        set { SetValue(TickCountProperty, value); }
    }

    public static readonly DependencyProperty TickCountProperty =
        DependencyProperty.Register(nameof(TickCount), typeof(int), typeof(BackToTop), new PropertyMetadata(0, (d, e) => ((BackToTop)d).UpdateTicks()));

    public Brush? ButtonBackground
    {
        get { return (Brush?)GetValue(ButtonBackgroundProperty); }
        set { SetValue(ButtonBackgroundProperty, value); }
    }

    public static readonly DependencyProperty ButtonBackgroundProperty =
        DependencyProperty.Register(nameof(ButtonBackground), typeof(Brush), typeof(BackToTop), new PropertyMetadata(null));

    public bool EnableScrubbing
    {
        get { return (bool)GetValue(EnableScrubbingProperty); }
        set { SetValue(EnableScrubbingProperty, value); }
    }

    public static readonly DependencyProperty EnableScrubbingProperty =
        DependencyProperty.Register(nameof(EnableScrubbing), typeof(bool), typeof(BackToTop), new PropertyMetadata(true, (d, e) => ((BackToTop)d).OnEnableScrubbingChanged()));

    public bool SnapToTicks
    {
        get { return (bool)GetValue(SnapToTicksProperty); }
        set { SetValue(SnapToTicksProperty, value); }
    }

    public static readonly DependencyProperty SnapToTicksProperty =
        DependencyProperty.Register(nameof(SnapToTicks), typeof(bool), typeof(BackToTop), new PropertyMetadata(true));

    public BackToTopIdleMode IdleMode
    {
        get { return (BackToTopIdleMode)GetValue(IdleModeProperty); }
        set { SetValue(IdleModeProperty, value); }
    }

    public static readonly DependencyProperty IdleModeProperty =
        DependencyProperty.Register(nameof(IdleMode), typeof(BackToTopIdleMode), typeof(BackToTop), new PropertyMetadata(BackToTopIdleMode.None, (d, e) => ((BackToTop)d).RestartIdleTimer()));

    public TimeSpan IdleTimeout
    {
        get { return (TimeSpan)GetValue(IdleTimeoutProperty); }
        set { SetValue(IdleTimeoutProperty, value); }
    }

    public static readonly DependencyProperty IdleTimeoutProperty =
        DependencyProperty.Register(nameof(IdleTimeout), typeof(TimeSpan), typeof(BackToTop), new PropertyMetadata(TimeSpan.FromSeconds(3), (d, e) => ((BackToTop)d).RestartIdleTimer()));

    public string? ResumeKey
    {
        get { return (string?)GetValue(ResumeKeyProperty); }
        set { SetValue(ResumeKeyProperty, value); }
    }

    public static readonly DependencyProperty ResumeKeyProperty =
        DependencyProperty.Register(nameof(ResumeKey), typeof(string), typeof(BackToTop), new PropertyMetadata(null, (d, e) => ((BackToTop)d).BeginResume()));

    public bool AutoDetectSections
    {
        get { return (bool)GetValue(AutoDetectSectionsProperty); }
        set { SetValue(AutoDetectSectionsProperty, value); }
    }

    public static readonly DependencyProperty AutoDetectSectionsProperty =
        DependencyProperty.Register(nameof(AutoDetectSections), typeof(bool), typeof(BackToTop), new PropertyMetadata(true, (d, e) => ((BackToTop)d).OnAutoDetectSectionsChanged()));
    public BackToTopSectionCollection Sections
    {
        get { return (BackToTopSectionCollection)GetValue(SectionsProperty); }
        private set { SetValue(SectionsProperty, value); }
    }

    public static readonly DependencyProperty SectionsProperty =
        DependencyProperty.Register(nameof(Sections), typeof(BackToTopSectionCollection), typeof(BackToTop), new PropertyMetadata(null));

    public BackToTopSection? CurrentSection
    {
        get { return (BackToTopSection?)GetValue(CurrentSectionProperty); }
        private set { SetValue(CurrentSectionProperty, value); }
    }

    public static readonly DependencyProperty CurrentSectionProperty =
        DependencyProperty.Register(nameof(CurrentSection), typeof(BackToTopSection), typeof(BackToTop), new PropertyMetadata(null, (d, e) => ((BackToTop)d).OnCurrentSectionChanged((BackToTopSection?)e.NewValue)));

    public double Progress
    {
        get { return (double)GetValue(ProgressProperty); }
        private set { SetValue(ProgressProperty, value); }
    }

    public static readonly DependencyProperty ProgressProperty =
        DependencyProperty.Register(nameof(Progress), typeof(double), typeof(BackToTop), new PropertyMetadata(0.0));

    public bool IsShown
    {
        get { return (bool)GetValue(IsShownProperty); }
        private set { SetValue(IsShownProperty, value); }
    }

    public static readonly DependencyProperty IsShownProperty =
        DependencyProperty.Register(nameof(IsShown), typeof(bool), typeof(BackToTop), new PropertyMetadata(false, (d, e) => ((BackToTop)d).OnIsShownChanged((bool)e.NewValue)));

    public bool IsReturning
    {
        get { return (bool)GetValue(IsReturningProperty); }
        private set { SetValue(IsReturningProperty, value); }
    }

    public static readonly DependencyProperty IsReturningProperty =
        DependencyProperty.Register(nameof(IsReturning), typeof(bool), typeof(BackToTop), new PropertyMetadata(false, (d, e) => ((BackToTop)d).OnIsReturningChanged((bool)e.NewValue)));


    #region Localizable strings

    public string? ToolTipText
    {
        get { return (string?)GetValue(ToolTipTextProperty); }
        set { SetValue(ToolTipTextProperty, value); }
    }

    public static readonly DependencyProperty ToolTipTextProperty =
        DependencyProperty.Register(nameof(ToolTipText), typeof(string), typeof(BackToTop), new PropertyMetadata(null, OnTextChanged));

    public string? BackToTopText
    {
        get { return (string?)GetValue(BackToTopTextProperty); }
        set { SetValue(BackToTopTextProperty, value); }
    }

    public static readonly DependencyProperty BackToTopTextProperty =
        DependencyProperty.Register(nameof(BackToTopText), typeof(string), typeof(BackToTop), new PropertyMetadata(Strings.BackToTop_BackToTopText.GetLocalized(), OnTextChanged));

    public string? GoToBottomText
    {
        get { return (string?)GetValue(GoToBottomTextProperty); }
        set { SetValue(GoToBottomTextProperty, value); }
    }

    public static readonly DependencyProperty GoToBottomTextProperty =
        DependencyProperty.Register(nameof(GoToBottomText), typeof(string), typeof(BackToTop), new PropertyMetadata(Strings.BackToTop_GoToBottomText.GetLocalized(), OnTextChanged));

    public string? BackToStartText
    {
        get { return (string?)GetValue(BackToStartTextProperty); }
        set { SetValue(BackToStartTextProperty, value); }
    }

    public static readonly DependencyProperty BackToStartTextProperty =
        DependencyProperty.Register(nameof(BackToStartText), typeof(string), typeof(BackToTop), new PropertyMetadata(Strings.BackToTop_BackToStartText.GetLocalized(), OnTextChanged));

    public string? GoToEndText
    {
        get { return (string?)GetValue(GoToEndTextProperty); }
        set { SetValue(GoToEndTextProperty, value); }
    }

    public static readonly DependencyProperty GoToEndTextProperty =
        DependencyProperty.Register(nameof(GoToEndText), typeof(string), typeof(BackToTop), new PropertyMetadata(Strings.BackToTop_GoToEndText.GetLocalized(), OnTextChanged));

    public string? ReturnToolTipText
    {
        get { return (string?)GetValue(ReturnToolTipTextProperty); }
        set { SetValue(ReturnToolTipTextProperty, value); }
    }

    public static readonly DependencyProperty ReturnToolTipTextProperty =
        DependencyProperty.Register(nameof(ReturnToolTipText), typeof(string), typeof(BackToTop), new PropertyMetadata(Strings.BackToTop_ReturnToolTipText.GetLocalized(), OnTextChanged));

    public string? ProgressAnnouncementFormat
    {
        get { return (string?)GetValue(ProgressAnnouncementFormatProperty); }
        set { SetValue(ProgressAnnouncementFormatProperty, value); }
    }

    public static readonly DependencyProperty ProgressAnnouncementFormatProperty =
        DependencyProperty.Register(nameof(ProgressAnnouncementFormat), typeof(string), typeof(BackToTop), new PropertyMetadata(Strings.BackToTop_ProgressAnnouncementFormat.GetLocalized()));

    public string? TopShortcutText
    {
        get { return (string?)GetValue(TopShortcutTextProperty); }
        set { SetValue(TopShortcutTextProperty, value); }
    }

    public static readonly DependencyProperty TopShortcutTextProperty =
        DependencyProperty.Register(nameof(TopShortcutText), typeof(string), typeof(BackToTop), new PropertyMetadata("Ctrl+Home", OnTextChanged));

    public string? BottomShortcutText
    {
        get { return (string?)GetValue(BottomShortcutTextProperty); }
        set { SetValue(BottomShortcutTextProperty, value); }
    }

    public static readonly DependencyProperty BottomShortcutTextProperty =
        DependencyProperty.Register(nameof(BottomShortcutText), typeof(string), typeof(BackToTop), new PropertyMetadata("Ctrl+End", OnTextChanged));

    public string? ShortcutToolTipFormat
    {
        get { return (string?)GetValue(ShortcutToolTipFormatProperty); }
        set { SetValue(ShortcutToolTipFormatProperty, value); }
    }

    public static readonly DependencyProperty ShortcutToolTipFormatProperty =
        DependencyProperty.Register(nameof(ShortcutToolTipFormat), typeof(string), typeof(BackToTop), new PropertyMetadata("{0} ({1})", OnTextChanged));

    public string? BadgeNameFormat
    {
        get { return (string?)GetValue(BadgeNameFormatProperty); }
        set { SetValue(BadgeNameFormatProperty, value); }
    }

    public static readonly DependencyProperty BadgeNameFormatProperty =
        DependencyProperty.Register(nameof(BadgeNameFormat), typeof(string), typeof(BackToTop), new PropertyMetadata("{0}, {1}", OnTextChanged));

    public string? SectionStatusFormat
    {
        get { return (string?)GetValue(SectionStatusFormatProperty); }
        set { SetValue(SectionStatusFormatProperty, value); }
    }

    public static readonly DependencyProperty SectionStatusFormatProperty =
        DependencyProperty.Register(nameof(SectionStatusFormat), typeof(string), typeof(BackToTop), new PropertyMetadata("{0} \u00B7 {1}", OnTextChanged));

    public string? ReadingTimeFormat
    {
        get { return (string?)GetValue(ReadingTimeFormatProperty); }
        set { SetValue(ReadingTimeFormatProperty, value); }
    }

    public static readonly DependencyProperty ReadingTimeFormatProperty =
        DependencyProperty.Register(nameof(ReadingTimeFormat), typeof(string), typeof(BackToTop), new PropertyMetadata(Strings.BackToTop_ReadingTimeFormat.GetLocalized(), OnTextChanged));

    public string? ReadingTimeLessThanMinuteText
    {
        get { return (string?)GetValue(ReadingTimeLessThanMinuteTextProperty); }
        set { SetValue(ReadingTimeLessThanMinuteTextProperty, value); }
    }

    public static readonly DependencyProperty ReadingTimeLessThanMinuteTextProperty =
        DependencyProperty.Register(nameof(ReadingTimeLessThanMinuteText), typeof(string), typeof(BackToTop), new PropertyMetadata(Strings.BackToTop_ReadingTimeLessThanMinuteText.GetLocalized(), OnTextChanged));

    public string? NewContentAnnouncementFormat
    {
        get { return (string?)GetValue(NewContentAnnouncementFormatProperty); }
        set { SetValue(NewContentAnnouncementFormatProperty, value); }
    }

    public static readonly DependencyProperty NewContentAnnouncementFormatProperty =
        DependencyProperty.Register(nameof(NewContentAnnouncementFormat), typeof(string), typeof(BackToTop), new PropertyMetadata(Strings.BackToTop_NewContentAnnouncementFormat.GetLocalized()));

    private static void OnTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (BackToTop)d;
        control.ApplyTexts();
        control.UpdateStatusText();
    }

    private static string FormatText(string? format, params object[] args)
    {
        if (!string.IsNullOrEmpty(format))
        {
            try
            {
                return string.Format(CultureInfo.CurrentCulture, format, args);
            }
            catch (FormatException)
            {
            }
        }

        return string.Join(" ", args);
    }

    #endregion
}
