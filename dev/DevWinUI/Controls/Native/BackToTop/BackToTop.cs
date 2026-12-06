using System.Collections.Specialized;
using System.Diagnostics;
using System.Globalization;
using System.Windows.Input;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Input;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace DevWinUI;

[TemplatePart(Name = RootPart, Type = typeof(FrameworkElement))]
[TemplatePart(Name = ButtonPart, Type = typeof(Button))]
[TemplatePart(Name = PercentTextPart, Type = typeof(TextBlock))]
[TemplatePart(Name = ActionTextPart, Type = typeof(TextBlock))]
[TemplatePart(Name = CustomLabelPart, Type = typeof(ContentPresenter))]
[TemplatePart(Name = StatusTextPart, Type = typeof(TextBlock))]
[TemplatePart(Name = ArcPart, Type = typeof(ArcSegment))]
[TemplatePart(Name = TicksPart, Type = typeof(Path))]
[TemplatePart(Name = SectionsFlyoutPart, Type = typeof(MenuFlyout))]
[TemplatePart(Name = CircleHostPart, Type = typeof(FrameworkElement))]
[TemplatePart(Name = ScrubTextPart, Type = typeof(TextBlock))]
[TemplateVisualState(GroupName = "ShowStates", Name = "Hidden")]
[TemplateVisualState(GroupName = "ShowStates", Name = "Shown")]
[TemplateVisualState(GroupName = "ContentStates", Name = "Arrow")]
[TemplateVisualState(GroupName = "ContentStates", Name = "Percentage")]
[TemplateVisualState(GroupName = "DirectionStates", Name = "ArrowUp")]
[TemplateVisualState(GroupName = "DirectionStates", Name = "ArrowDown")]
[TemplateVisualState(GroupName = "DirectionStates", Name = "ArrowLeft")]
[TemplateVisualState(GroupName = "DirectionStates", Name = "ArrowRight")]
[TemplateVisualState(GroupName = "ProgressStates", Name = "NoProgress")]
[TemplateVisualState(GroupName = "ProgressStates", Name = "HasProgress")]
[TemplateVisualState(GroupName = "ExpandStates", Name = "Collapsed")]
[TemplateVisualState(GroupName = "ExpandStates", Name = "Expanded")]
[TemplateVisualState(GroupName = "ExpandStates", Name = "ExpandedReturning")]
[TemplateVisualState(GroupName = "LabelStates", Name = "DefaultLabel")]
[TemplateVisualState(GroupName = "LabelStates", Name = "CustomLabel")]
[TemplateVisualState(GroupName = "PlacementStates", Name = "LabelEnd")]
[TemplateVisualState(GroupName = "PlacementStates", Name = "LabelStart")]
[TemplateVisualState(GroupName = "BadgeStates", Name = "NoBadge")]
[TemplateVisualState(GroupName = "BadgeStates", Name = "HasBadge")]
[TemplateVisualState(GroupName = "ScrubStates", Name = "NotScrubbing")]
[TemplateVisualState(GroupName = "ScrubStates", Name = "Scrubbing")]
[TemplateVisualState(GroupName = "IdleStates", Name = "Active")]
[TemplateVisualState(GroupName = "IdleStates", Name = "Idle")]
[TemplateVisualState(GroupName = "IdleStates", Name = "IdleHidden")]
public sealed partial class BackToTop : Control
{
    private const string RootPart = "PART_Root";
    private const string ButtonPart = "PART_Button";
    private const string PercentTextPart = "PART_PercentText";
    private const string ActionTextPart = "PART_ActionText";
    private const string CustomLabelPart = "PART_CustomLabel";
    private const string StatusTextPart = "PART_StatusText";
    private const string ArcPart = "PART_Arc";
    private const string TicksPart = "PART_Ticks";
    private const string SectionsFlyoutPart = "PART_SectionsFlyout";
    private const string CircleHostPart = "PART_CircleHost";
    private const string ScrubTextPart = "PART_ScrubText";
    private const string PulsePart = "PART_Pulse";

    private const double ButtonSize = 48;
    private const double LabelPadding = 24;
    private const double MaxExpandedWidth = 320;
    private const double Cx = 24;
    private const double Cy = 24;
    private const double Radius = 21;
    private const double TickInnerRadius = 17.5;
    private const double TickOuterRadius = 23.5;
    private const double SmallTickInnerRadius = 19.5;
    private const double SmallTickOuterRadius = 22.5;
    private const double DirectionDeadZone = 1;
    private const double EmptyProgress = 0.001;
    private const double ArrivalTolerance = 1.5;
    private const double SectionLookahead = 0.25;
    private const double RingSmoothingSeconds = 0.07;
    private const double ScrubStartDistance = 6;
    private const double ScrubSnapFraction = 0.02;
    private const double PulseSeconds = 0.45;
    private const float PulseScale = 1.18f;
    private const float PulseOpacity = 0.6f;

    private static readonly Dictionary<string, double> ResumeOffsets = [];
#if NET9_0_OR_GREATER
    private static readonly System.Threading.Lock ResumeLock = new();
#else
    private static readonly object ResumeLock = new();
#endif
    private static event EventHandler? SectionTitlesChanged;
    private readonly List<BackToTopSection> _hookedSections = [];
    private readonly List<BackToTopSection> _detectedSections = [];
    private readonly List<BackToTopSection> _activeSections = [];
    private readonly List<double> _sectionOffsets = [];
    private Dictionary<FrameworkElement, BackToTopSection> _detectedByElement = [];

    private FrameworkElement? _root;
    private Button? _button;
    private TextBlock? _percentText;
    private TextBlock? _actionText;
    private ContentPresenter? _customLabel;
    private TextBlock? _statusText;
    private ArcSegment? _progressArc;
    private Path? _ticksPath;
    private DoubleAnimation? _expandAnimation;
    private DoubleAnimation? _returnExpandAnimation;
    private Storyboard? _expandStoryboard;
    private Storyboard? _returnExpandStoryboard;
    private string? _expandState;
    private MenuFlyout? _sectionsFlyout;
    private FrameworkElement? _circleHost;
    private TextBlock? _scrubText;
    private FrameworkElement? _pulse;
    private List<double> _tickFractions = [];
    private long _lastPulse;
    private int _countedWords;
    private bool _isWordCountQueued;

    private BackToTopScrollSource? _scroll;
    private FrameworkElement? _watchedElement;
    private ICommand? _hookedCommand;
    private KeyboardAccelerator? _accelerator;
    private UIElement? _acceleratorOwner;
    private DispatcherQueueTimer? _returnTimer;
    private bool _isLoaded;
    private bool _isPointerOver;
    private bool _isExpanded;
    private bool _hasKeyboardFocus;
    private bool _towardsEdge;
    private bool _isDetectionQueued;
    private double _lastOffset;
    private double? _pendingScrollY;
    private double? _jumpOffset;
    private double? _returnOffset;
    private double? _returnAnchor;
    private int _milestone;

    private bool _isRenderingHooked;
    private long _lastFrame;
    private double _ringTarget;
    private double _ringDisplayed;

    private readonly PointerEventHandler _pointerPressedHandler;
    private readonly PointerEventHandler _pointerMovedHandler;
    private readonly PointerEventHandler _pointerReleasedHandler;
    private readonly PointerEventHandler _pointerCanceledHandler;
    private readonly PointerEventHandler _pointerCaptureLostHandler;
    private bool _isScrubPressed;
    private bool _isScrubbing;
    private uint _scrubPointerId;
    private Point _scrubPressPoint;
    private double _scrubFraction;
    private double _scrubRawFraction;
    private double _scrubStartOffset;
    private double _scrubTargetOffset;

    private DispatcherQueueTimer? _idleTimer;
    private bool _isIdle;

    private bool _hasNewContent;

    private double? _pendingResume;
    private double _resumeBaseOffset;
    private FrameworkElement? _sizeWaitedElement;

    public BackToTop()
    {
        DefaultStyleKey = typeof(BackToTop);

        _pointerPressedHandler = OnRootPointerPressed;
        _pointerMovedHandler = OnRootPointerMoved;
        _pointerReleasedHandler = OnRootPointerReleased;
        _pointerCanceledHandler = OnRootPointerCanceled;
        _pointerCaptureLostHandler = OnRootPointerCaptureLost;

        Sections = [];
        Sections.CollectionChanged += OnSectionsChanged;

        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        RegisterPropertyChangedCallback(HorizontalAlignmentProperty, OnPlacementPropertyChanged);
        RegisterPropertyChangedCallback(FlowDirectionProperty, OnPlacementPropertyChanged);
    }

    public event TypedEventHandler<BackToTop, BackToTopInvokingEventArgs>? Invoking;

    public event EventHandler? Invoked;

    public event EventHandler? ScrollCompleted;

    public event TypedEventHandler<BackToTop, bool>? IsShownChanged;

    public event TypedEventHandler<BackToTop, BackToTopSection?>? CurrentSectionChanged;

    #region Attached properties

    /// <summary>
    /// Marks any element inside the scrolled content as the start of a section with this title.
    /// The button finds these elements itself (see AutoDetectSections). Elements that are collapsed,
    /// inside a nested ScrollViewer or not realized (virtualized) are not found.
    /// </summary>
    public static string? GetSectionTitle(DependencyObject obj)
    {
        return (string?)obj.GetValue(SectionTitleProperty);
    }

    public static void SetSectionTitle(DependencyObject obj, string? value)
    {
        obj.SetValue(SectionTitleProperty, value);
    }

    public static readonly DependencyProperty SectionTitleProperty =
        DependencyProperty.RegisterAttached("SectionTitle", typeof(string), typeof(BackToTop), new PropertyMetadata(null, OnSectionTitleChanged));

    private static void OnSectionTitleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        SectionTitlesChanged?.Invoke(d, EventArgs.Empty);
    }

    #endregion

    #region Public methods

    /// <summary>
    /// Does exactly what a click does: raises Invoking (which can cancel), runs Command, raises Invoked
    /// and scrolls to the edge, or back to the previous position while IsReturning.
    /// </summary>
    /// <param name="animated">Null uses ScrollAnimated.</param>
    /// <returns>True if a scroll was started or the view was already at the destination.</returns>
    public bool ScrollToEdge(bool? animated = null)
    {
        return Invoke(animated);
    }

    /// <summary>Scrolls to a section (from Sections or detected from XAML). Does not run Command or raise Invoking.</summary>
    /// <returns>True if a scroll was started or the view was already at the section.</returns>
    public bool ScrollToSection(BackToTopSection section, bool? animated = null)
    {
        RefreshSections();

        var index = _activeSections.IndexOf(section);
        var scroll = _scroll ?? ResolveTarget();
        if (index < 0 || index >= _sectionOffsets.Count || double.IsNaN(_sectionOffsets[index]) || scroll is null)
        {
            return false;
        }

        return ScrollTo(scroll, _sectionOffsets[index] - Math.Max(0, TargetOffset), animated, true);
    }

    /// <summary>
    /// Call when new content arrives at the chosen Edge (for example a new chat message with Edge Bottom).
    /// If the user is scrolled away (at least ShowThreshold from the edge), BadgeCount grows by count and is reset
    /// automatically when the user reaches the edge.
    /// </summary>
    /// <returns>True if the user was away and the badge was raised; false if the user is at the edge, so the app can follow the new content.</returns>
    public bool NotifyNewContent(int count = 1)
    {
        var scroll = _scroll;
        if (count <= 0 || scroll is null)
        {
            return false;
        }

        var range = GetRange(scroll);
        var offset = GetOffset(scroll);
        var distance = Edge == BackToTopScrollEdge.Top ? offset : range - offset;
        if (range <= 0 || distance < Math.Max(0, ShowThreshold))
        {
            return false;
        }

        _hasNewContent = true;
        BadgeCount += count;
        RestartIdleTimer();

        var format = NewContentAnnouncementFormat;
        if (EnableAnnouncements && !string.IsNullOrEmpty(format))
        {
            Announce(FormatText(format, BadgeCount), "BackToTopNewContent");
        }

        return true;
    }

    /// <summary>Gets the remembered offset for a ResumeKey.</summary>
    public static bool TryGetResumeOffset(string key, out double offset)
    {
        lock (ResumeLock)
        {
            return ResumeOffsets.TryGetValue(key, out offset);
        }
    }

    /// <summary>Sets the offset restored for a ResumeKey, for example one loaded from app settings.</summary>
    public static void SetResumeOffset(string key, double offset)
    {
        lock (ResumeLock)
        {
            ResumeOffsets[key] = Math.Max(0, offset);
        }
    }

    /// <summary>Forgets the remembered offset for a ResumeKey.</summary>
    public static void ClearResumeOffset(string key)
    {
        lock (ResumeLock)
        {
            ResumeOffsets.Remove(key);
        }
    }

    /// <summary>Re-resolves the target, detects XAML sections again and recomputes the state and section positions.</summary>
    public void Refresh()
    {
        Attach();
    }

    #endregion

    #region Template

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        if (_root is not null)
        {
            _root.PointerEntered -= OnRootPointerEntered;
            _root.PointerExited -= OnRootPointerExited;
            _root.PointerCanceled -= OnRootPointerExited;
            _root.RemoveHandler(PointerPressedEvent, _pointerPressedHandler);
            _root.RemoveHandler(PointerMovedEvent, _pointerMovedHandler);
            _root.RemoveHandler(PointerReleasedEvent, _pointerReleasedHandler);
            _root.RemoveHandler(PointerCanceledEvent, _pointerCanceledHandler);
            _root.RemoveHandler(PointerCaptureLostEvent, _pointerCaptureLostHandler);
        }

        if (_button is not null)
        {
            _button.Click -= OnButtonClick;
            _button.GotFocus -= OnButtonFocusChanged;
            _button.LostFocus -= OnButtonFocusChanged;
        }

        _sectionsFlyout?.Opening -= OnSectionsFlyoutOpening;

        _root = GetTemplateChild(RootPart) as FrameworkElement;
        _button = GetTemplateChild(ButtonPart) as Button;
        _percentText = GetTemplateChild(PercentTextPart) as TextBlock;
        _actionText = GetTemplateChild(ActionTextPart) as TextBlock;
        _customLabel = GetTemplateChild(CustomLabelPart) as ContentPresenter;
        _statusText = GetTemplateChild(StatusTextPart) as TextBlock;
        _progressArc = GetTemplateChild(ArcPart) as ArcSegment;
        _ticksPath = GetTemplateChild(TicksPart) as Path;
        _sectionsFlyout = GetTemplateChild(SectionsFlyoutPart) as MenuFlyout;
        _circleHost = GetTemplateChild(CircleHostPart) as FrameworkElement;
        _scrubText = GetTemplateChild(ScrubTextPart) as TextBlock;
        _pulse = GetTemplateChild(PulsePart) as FrameworkElement;
        _isScrubPressed = false;
        _isScrubbing = false;
        _expandAnimation = FindExpandAnimation("Expanded", out _expandStoryboard);
        _returnExpandAnimation = FindExpandAnimation("ExpandedReturning", out _returnExpandStoryboard);
        _expandState = null;

        if (_root is not null)
        {
            _root.PointerEntered += OnRootPointerEntered;
            _root.PointerExited += OnRootPointerExited;
            _root.PointerCanceled += OnRootPointerExited;
            _root.AddHandler(PointerPressedEvent, _pointerPressedHandler, true);
            _root.AddHandler(PointerMovedEvent, _pointerMovedHandler, true);
            _root.AddHandler(PointerReleasedEvent, _pointerReleasedHandler, true);
            _root.AddHandler(PointerCanceledEvent, _pointerCanceledHandler, true);
            _root.AddHandler(PointerCaptureLostEvent, _pointerCaptureLostHandler, true);
        }

        if (_button is not null)
        {
            _button.Click += OnButtonClick;
            _button.GotFocus += OnButtonFocusChanged;
            _button.LostFocus += OnButtonFocusChanged;
        }

        _sectionsFlyout?.Opening += OnSectionsFlyoutOpening;

        ConfigureAnimations();
        ApplySectionsFlyout();
        ApplyTexts();
        UpdateCanExecute();
        _ringDisplayed = _ringTarget = Progress;
        UpdateRing(Progress);
        UpdateStatusText();
        UpdateTicks();
        UpdateStates();
    }

    private void UpdateStates()
    {
        VisualStateManager.GoToState(this, IsShown ? "Shown" : "Hidden", false);
        VisualStateManager.GoToState(this, ShowPercentage ? "Percentage" : "Arrow", false);
        VisualStateManager.GoToState(this, HasCustomLabel ? "CustomLabel" : "DefaultLabel", false);
        VisualStateManager.GoToState(this, GetIconState(), false);
        VisualStateManager.GoToState(this, GetDirectionState(), false);
        VisualStateManager.GoToState(this, BadgeCount > 0 ? "HasBadge" : "NoBadge", false);
        VisualStateManager.GoToState(this, _isScrubbing ? "Scrubbing" : "NotScrubbing", false);
        VisualStateManager.GoToState(this, GetIdleState(), false);
        UpdatePlacementState();
        UpdateExpandState();
    }

    private bool HasCustomLabel
    {
        get { return ExpandedContent is not null || ExpandedContentTemplate is not null; }
    }

    private string GetIconState()
    {
        if (IsReturning && ReturnIcon is not null)
        {
            return "ReturnIcon";
        }

        return Icon is not null ? "CustomIcon" : "DefaultIcon";
    }

    private string GetDirectionState()
    {
        var towardsStart = (Edge == BackToTopScrollEdge.Top) != IsReturning;

        if (Orientation == Orientation.Vertical)
        {
            return towardsStart ? "ArrowUp" : "ArrowDown";
        }

        var pointsLeft = towardsStart != (FlowDirection == FlowDirection.RightToLeft);
        return pointsLeft ? "ArrowLeft" : "ArrowRight";
    }

    private void UpdatePlacementState()
    {
        var isRightToLeft = FlowDirection == FlowDirection.RightToLeft;
        var isOnRight = isRightToLeft
            ? HorizontalAlignment == HorizontalAlignment.Left
            : HorizontalAlignment == HorizontalAlignment.Right;

        VisualStateManager.GoToState(this, isOnRight ? "LabelStart" : "LabelEnd", false);
    }

    private void UpdateExpandState()
    {
        var expanded = IsShown && ExpandMode switch
        {
            BackToTopExpandMode.Always => true,
            BackToTopExpandMode.OnHover => _isPointerOver || _hasKeyboardFocus,
            _ => false
        };
        var state = !expanded ? "Collapsed" : IsReturning ? "ExpandedReturning" : "Expanded";

        if (state == _expandState)
        {
            return;
        }

        if (expanded)
        {
            var animation = IsReturning ? _returnExpandAnimation : _expandAnimation;
            var textWidth = MeasureLabelWidth(IsReturning);

            if (animation is not null && textWidth > 0)
            {
                animation.To = Math.Min(ButtonSize + LabelPadding + textWidth, MaxExpandedWidth);
            }
        }

        var changed = _isExpanded != expanded;
        _isExpanded = expanded;
        _expandState = state;
        VisualStateManager.GoToState(this, state, true);

        if (changed)
        {
            ApplyTexts();
        }
    }

    private DoubleAnimation? FindExpandAnimation(string stateName, out Storyboard? storyboard)
    {
        storyboard = null;

        if (_root is null)
        {
            return null;
        }

        foreach (var group in VisualStateManager.GetVisualStateGroups(_root))
        {
            if (group.Name != "ExpandStates")
            {
                continue;
            }

            foreach (var state in group.States)
            {
                if (state.Name != stateName || state.Storyboard is null)
                {
                    continue;
                }

                foreach (var timeline in state.Storyboard.Children)
                {
                    if (timeline is DoubleAnimation animation && Storyboard.GetTargetProperty(animation) == "Width")
                    {
                        storyboard = state.Storyboard;
                        return animation;
                    }
                }
            }
        }

        return null;
    }

    private void UpdateExpandedWidth()
    {
        if (!_isExpanded)
        {
            return;
        }

        var returning = _expandState == "ExpandedReturning";
        var animation = returning ? _returnExpandAnimation : _expandAnimation;
        var storyboard = returning ? _returnExpandStoryboard : _expandStoryboard;
        var textWidth = MeasureLabelWidth(returning);

        if (animation is null || storyboard is null || textWidth <= 0)
        {
            return;
        }

        var width = Math.Min(ButtonSize + LabelPadding + textWidth, MaxExpandedWidth);
        if (animation.To is double current && Math.Abs(current - width) < 1)
        {
            return;
        }

        animation.To = width;
        storyboard.Begin();
    }

    private double MeasureLabelWidth(bool returning)
    {
        if (HasCustomLabel && _customLabel is not null)
        {
            _customLabel.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            return Math.Ceiling(_customLabel.DesiredSize.Width);
        }

        if (_actionText is null || _statusText is null)
        {
            return 0;
        }

        var widest = Math.Max(MeasureText(_actionText, GetActionText(returning)), MeasureText(_statusText, _statusText.Text));

        return Math.Ceiling(widest);
    }

    private static double MeasureText(TextBlock source, string text)
    {
        TextBlock probe = new()
        {
            Text = text,
            FontFamily = source.FontFamily,
            FontSize = source.FontSize,
            FontStyle = source.FontStyle,
            FontWeight = source.FontWeight
        };
        probe.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        return probe.DesiredSize.Width;
    }

    private string GetActionText()
    {
        return GetActionText(IsReturning);
    }

    private string GetActionText(bool returning)
    {
        if (returning)
        {
            return ReturnToolTipText ?? string.Empty;
        }

        if (ToolTipText is not null)
        {
            return ToolTipText;
        }

        if (Orientation == Orientation.Vertical)
        {
            return (Edge == BackToTopScrollEdge.Top ? BackToTopText : GoToBottomText) ?? string.Empty;
        }

        return (Edge == BackToTopScrollEdge.Top ? BackToStartText : GoToEndText) ?? string.Empty;
    }

    private string? GetShortcutText()
    {
        if (!EnableKeyboardShortcut || IsReturning)
        {
            return null;
        }

        var text = Edge == BackToTopScrollEdge.Top ? TopShortcutText : BottomShortcutText;
        return string.IsNullOrEmpty(text) ? null : text;
    }

    private void ApplyTexts()
    {
        var action = GetActionText();
        var shortcut = GetShortcutText();

        if (_button is not null)
        {
            AutomationProperties.SetName(_button, BadgeCount > 0 ? FormatText(BadgeNameFormat, action, BadgeCount) : action);
            AutomationProperties.SetAcceleratorKey(_button, shortcut ?? string.Empty);
            ToolTipService.SetToolTip(_button, shortcut is not null ? FormatText(ShortcutToolTipFormat, action, shortcut) : _isExpanded ? null : action);
        }

        _actionText?.Text = action;

        UpdateExpandedWidth();
    }

    private bool HasReadingTime
    {
        get { return ShowReadingTime && GetTotalWords() > 0 && WordsPerMinute > 0; }
    }

    private int GetTotalWords()
    {
        return WordCount > 0 ? WordCount : _countedWords;
    }

    private string GetProgressText(double progress)
    {
        if (!HasReadingTime || progress >= 1)
        {
            return progress.ToString("P0", CultureInfo.CurrentCulture);
        }

        var minutes = GetTotalWords() * (1 - progress) / WordsPerMinute;
        if (minutes < 0.5)
        {
            return ReadingTimeLessThanMinuteText ?? string.Empty;
        }

        return FormatText(ReadingTimeFormat, (int)Math.Round(minutes));
    }

    private void OnReadingTimeChanged()
    {
        QueueWordCount();
        UpdateStatusText();
    }

    private void QueueWordCount()
    {
        if (_isWordCountQueued || !_isLoaded || !ShowReadingTime || WordCount > 0)
        {
            return;
        }

        _isWordCountQueued = DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, () =>
        {
            _isWordCountQueued = false;

            if (_isLoaded)
            {
                UpdateWordCount();
            }
        });
    }

    private void UpdateWordCount()
    {
        var words = ShowReadingTime && WordCount <= 0 && _scroll?.Content is DependencyObject content ? CountWords(content) : 0;
        if (words == _countedWords)
        {
            return;
        }

        _countedWords = words;
        UpdateStatusText();
    }

    private static int CountWords(DependencyObject element)
    {
        if (element is UIElement { Visibility: Visibility.Collapsed })
        {
            return 0;
        }

        if (element is TextBlock textBlock)
        {
            return CountWords(textBlock.Text);
        }

        if (element is RichTextBlock richTextBlock)
        {
            var total = 0;
            foreach (var block in richTextBlock.Blocks)
            {
                if (block is Paragraph paragraph)
                {
                    total += CountWords(paragraph.Inlines);
                }
            }

            return total;
        }

        var words = 0;
        var count = VisualTreeHelper.GetChildrenCount(element);
        for (var i = 0; i < count; i++)
        {
            words += CountWords(VisualTreeHelper.GetChild(element, i));
        }

        return words;
    }

    private static int CountWords(InlineCollection inlines)
    {
        var words = 0;

        foreach (var inline in inlines)
        {
            switch (inline)
            {
                case Run run:
                    words += CountWords(run.Text);
                    break;
                case Span span:
                    words += CountWords(span.Inlines);
                    break;
            }
        }

        return words;
    }

    private static int CountWords(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return 0;
        }

        var words = 0;
        var inWord = false;

        foreach (var ch in text)
        {
            if (char.IsWhiteSpace(ch))
            {
                inWord = false;
            }
            else if (!inWord)
            {
                inWord = true;
                words++;
            }
        }

        return words;
    }

    private void UpdateStatusText()
    {
        if (_statusText is null)
        {
            return;
        }

        var percent = GetProgressText(Progress);
        var title = CurrentSection?.Title;
        _statusText.Text = string.IsNullOrEmpty(title) ? percent : FormatText(SectionStatusFormat, title, percent);
        UpdateExpandedWidth();
    }

    private static void OnOrientationChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (BackToTop)d;
        control.ApplyTexts();
        control.UpdateStates();
        control.ResetDirection();
        control.RefreshSections();
        control.Update();
    }

    private static void OnEdgeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (BackToTop)d;
        control.ApplyTexts();
        control.UpdateStates();
        control.UpdateAccelerator();
        control.ResetDirection();
        control.Update();
    }

    private static void OnBadgeCountChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (BackToTop)d;
        if ((int)e.NewValue <= 0)
        {
            control._hasNewContent = false;
        }

        control.ApplyTexts();
        control.UpdateStates();
    }

    private static void OnEnableKeyboardShortcutChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (BackToTop)d;
        control.UpdateAccelerator();
        control.ApplyTexts();
    }

    private static void OnEnableReturnToPositionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (!(bool)e.NewValue)
        {
            ((BackToTop)d).EndReturn();
        }
    }

    private void OnPlacementPropertyChanged(DependencyObject sender, DependencyProperty dp)
    {
        UpdatePlacementState();
        VisualStateManager.GoToState(this, GetDirectionState(), false);
    }

    #endregion

    #region Pointer, focus and loading

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _isLoaded = true;
        SectionTitlesChanged += OnSectionTitlesChanged;
        HookCommand();
        ConfigureAnimations();
        Attach();
        RestartIdleTimer();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _isLoaded = false;
        _isPointerOver = false;
        _hasKeyboardFocus = false;
        SectionTitlesChanged -= OnSectionTitlesChanged;
        UnhookCommand();
        StopReturnTimer();
        StopRingAnimation();
        EndScrub();
        _idleTimer?.Stop();
        SetIdle(false);
        Detach();
    }

    private void OnRootPointerEntered(object sender, PointerRoutedEventArgs e)
    {
        RestartIdleTimer();

        if (e.Pointer.PointerDeviceType == Microsoft.UI.Input.PointerDeviceType.Touch)
        {
            return;
        }

        _isPointerOver = true;
        UpdateExpandState();
    }

    private void OnRootPointerExited(object sender, PointerRoutedEventArgs e)
    {
        _isPointerOver = false;
        UpdateExpandState();
        RestartIdleTimer();
    }

    private void OnButtonFocusChanged(object sender, RoutedEventArgs e)
    {
        _hasKeyboardFocus = _button?.FocusState == FocusState.Keyboard;
        UpdateExpandState();
        RestartIdleTimer();
    }

    #endregion

    #region Command

    private void HookCommand()
    {
        UnhookCommand();

        if (_isLoaded && Command is not null)
        {
            _hookedCommand = Command;
            _hookedCommand.CanExecuteChanged += OnCanExecuteChanged;
        }

        UpdateCanExecute();
    }

    private void UnhookCommand()
    {
        if (_hookedCommand is null)
        {
            return;
        }

        _hookedCommand.CanExecuteChanged -= OnCanExecuteChanged;
        _hookedCommand = null;
    }

    private void OnCanExecuteChanged(object? sender, EventArgs e)
    {
        UpdateCanExecute();
    }

    private void UpdateCanExecute()
    {
        _button?.IsEnabled = Command?.CanExecute(CommandParameter) ?? true;
    }

    #endregion

    #region Attaching to the scroller

    private BackToTopScrollSource? ResolveTarget()
    {
        return BackToTopScrollSource.Find(Target ?? TargetElement);
    }

    private void Attach()
    {
        Detach();

        if (!_isLoaded)
        {
            Update();
            return;
        }

        var root = Target ?? TargetElement;
        if (root is not null)
        {
            _watchedElement = root;
            _watchedElement.Loaded += OnTargetElementLoaded;
        }

        var scroll = ResolveTarget();
        if (scroll is null)
        {
            if (root is not null && root.IsLoaded)
            {
                _sizeWaitedElement = root;
                _sizeWaitedElement.SizeChanged += OnTargetElementSizeChanged;
            }

            RefreshSections();
            Update();
            return;
        }

        _scroll = scroll;
        ResetDirection();
        _scroll.ViewChanged += OnViewChanged;
        _scroll.ScrollableSizeChanged += OnScrollableSizeChanged;
        _scroll.Hook();
        UpdateAccelerator();
        DetectSections();
        RefreshSections();
        BeginResume();
        Update();
        QueueWordCount();
    }

    private void Detach()
    {
        _watchedElement?.Loaded -= OnTargetElementLoaded;
        _watchedElement = null;

        _sizeWaitedElement?.SizeChanged -= OnTargetElementSizeChanged;
        _sizeWaitedElement = null;

        if (_scroll is not null && _pendingResume is null)
        {
            SaveResumeOffset(GetOffset(_scroll));
        }

        _pendingResume = null;
        _pendingScrollY = null;
        _jumpOffset = null;
        EndReturn();

        _detectedSections.Clear();
        _detectedByElement.Clear();
        _activeSections.Clear();
        _sectionOffsets.Clear();

        if (_scroll is null)
        {
            return;
        }

        RemoveAccelerator();
        _scroll.Unhook();
        _scroll.ViewChanged -= OnViewChanged;
        _scroll.ScrollableSizeChanged -= OnScrollableSizeChanged;
        _scroll = null;
    }

    private void OnTargetElementLoaded(object sender, RoutedEventArgs e)
    {
        var scroll = ResolveTarget();
        if (_scroll is null || scroll is null || !ReferenceEquals(scroll.Element, _scroll.Element))
        {
            Attach();
        }
    }

    private void OnTargetElementSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (ResolveTarget() is not null)
        {
            Attach();
        }
    }

    private void OnScrollableSizeChanged()
    {
        TryResume();
        RefreshSections();
        Update();
        QueueSectionDetection();
        QueueWordCount();
    }

    private void OnViewChanged(bool isIntermediate)
    {
        RestartIdleTimer();
        Update();

        if (isIntermediate || _scroll is null)
        {
            return;
        }

        var offset = GetOffset(_scroll);

        if (_pendingResume is not null)
        {
            if (Math.Abs(offset - _resumeBaseOffset) >= ArrivalTolerance)
            {
                _pendingResume = null;
            }
        }
        else
        {
            SaveResumeOffset(offset);
        }

        if (_jumpOffset is double jump)
        {
            _jumpOffset = null;

            if (Math.Abs(offset - jump) < ArrivalTolerance && _pendingScrollY is double destination)
            {
                ChangeViewTo(_scroll, destination, false);
            }
            else
            {
                CancelScroll();
            }

            return;
        }

        if (_pendingScrollY is double target)
        {
            _pendingScrollY = null;

            if (Math.Abs(offset - target) < ArrivalTolerance)
            {
                OnScrollReached(offset);
            }
            else
            {
                CancelScroll();
            }

            return;
        }

        if (_returnAnchor is double anchor && Math.Abs(offset - anchor) >= ArrivalTolerance)
        {
            EndReturn();
        }
    }

    private void OnScrollReached(double offset)
    {
        if (_returnOffset is not null)
        {
            _returnAnchor = offset;
            StartReturnTimer();
        }

        ScrollCompleted?.Invoke(this, EventArgs.Empty);
    }

    private void CancelScroll()
    {
        _pendingScrollY = null;
        _jumpOffset = null;

        if (_returnAnchor is null)
        {
            EndReturn();
        }
    }

    private void ResetDirection()
    {
        _lastOffset = GetOffset(_scroll);
        _towardsEdge = false;
    }

    private double GetOffset(BackToTopScrollSource? scroll)
    {
        if (scroll is null)
        {
            return 0;
        }

        return Orientation == Orientation.Vertical ? scroll.VerticalOffset : scroll.HorizontalOffset;
    }

    private double GetRange(BackToTopScrollSource? scroll)
    {
        if (scroll is null)
        {
            return 0;
        }

        return Orientation == Orientation.Vertical ? scroll.ScrollableHeight : scroll.ScrollableWidth;
    }

    private double GetViewport(BackToTopScrollSource scroll)
    {
        return Orientation == Orientation.Vertical ? scroll.ViewportHeight : scroll.ViewportWidth;
    }

    private void ChangeViewTo(BackToTopScrollSource scroll, double value, bool disableAnimation)
    {
        if (Orientation == Orientation.Vertical)
        {
            scroll.ChangeView(null, value, disableAnimation);
        }
        else
        {
            scroll.ChangeView(value, null, disableAnimation);
        }
    }

    #endregion

    #region Logic

    private void Update()
    {
        var scroll = _scroll;
        var range = GetRange(scroll);
        var offset = GetOffset(scroll);
        var progress = range > 0 ? Math.Clamp(offset / range, 0, 1) : 0;

        if (progress != Progress)
        {
            var previous = Progress;
            Progress = progress;
            SetRingTarget(progress);
            UpdateStatusText();
            PulseIfTickCrossed(previous, progress);
        }

        var moved = offset - _lastOffset;
        if (Math.Abs(moved) >= DirectionDeadZone)
        {
            _towardsEdge = Edge == BackToTopScrollEdge.Top ? moved < 0 : moved > 0;
            _lastOffset = offset;
        }

        var distance = Edge == BackToTopScrollEdge.Top ? offset : range - offset;
        var threshold = Math.Max(0, ShowThreshold);
        var limit = IsShown ? Math.Max(0, threshold - Math.Max(0, HideHysteresis)) : threshold;

        var show = range > 0 && distance >= limit;
        if (show && ShowOnlyWhenScrollingUp)
        {
            show = _towardsEdge;
        }

        if (_returnOffset is not null)
        {
            show = range > 0;
        }

        if (_isScrubbing || !AutoHiding)
        {
            show = true;
        }

        IsShown = show;

        if (_hasNewContent && distance <= ArrivalTolerance)
        {
            _hasNewContent = false;
            BadgeCount = 0;
        }

        UpdateCurrentSection();
        AnnounceMilestone(progress);
    }

    private void OnIsShownChanged(bool shown)
    {
        var releaseFocus = !shown && _button?.FocusState == FocusState.Keyboard;

        VisualStateManager.GoToState(this, shown ? "Shown" : "Hidden", false);

        if (!shown)
        {
            _isPointerOver = false;
            _hasKeyboardFocus = false;
        }

        UpdateExpandState();

        if (shown)
        {
            RestartIdleTimer();
        }

        if (releaseFocus)
        {
            var target = FocusTarget ?? _scroll?.Element as Control;
            target?.Focus(FocusState.Keyboard);
        }

        IsShownChanged?.Invoke(this, shown);
    }

    private void OnIsReturningChanged(bool isReturning)
    {
        UpdateStates();
        ApplyTexts();

        if (isReturning && EnableAnnouncements)
        {
            var text = GetActionText();
            if (!string.IsNullOrEmpty(text))
            {
                Announce(text, "BackToTopReturn");
            }
        }
    }

    private void OnCurrentSectionChanged(BackToTopSection? section)
    {
        UpdateStatusText();
        CurrentSectionChanged?.Invoke(this, section);
    }

    private void OnButtonClick(object sender, RoutedEventArgs e)
    {
        if (_isScrubbing)
        {
            return;
        }

        if (_isIdle && IdleMode == BackToTopIdleMode.Hide)
        {
            RestartIdleTimer();
            return;
        }

        Invoke(null);
    }

    private bool Invoke(bool? animated)
    {
        var returnTarget = _returnOffset;
        BackToTopInvokingEventArgs args = new(Edge, returnTarget is not null);
        Invoking?.Invoke(this, args);
        if (args.Cancel)
        {
            return false;
        }

        if (returnTarget is null)
        {
            var command = Command;
            if (command is not null)
            {
                if (!command.CanExecute(CommandParameter))
                {
                    return false;
                }

                command.Execute(CommandParameter);
            }
        }

        Invoked?.Invoke(this, EventArgs.Empty);

        var scroll = _scroll ?? ResolveTarget();
        if (scroll is null)
        {
            return false;
        }

        if (returnTarget is double previous)
        {
            EndReturn();
            return ScrollTo(scroll, previous, animated, false);
        }

        var margin = Math.Max(0, TargetOffset);
        var destination = Edge == BackToTopScrollEdge.Top ? margin : GetRange(scroll) - margin;
        return ScrollTo(scroll, destination, animated, true);
    }

    private bool ScrollTo(BackToTopScrollSource scroll, double destination, bool? animated, bool recordReturn)
    {
        destination = Math.Clamp(destination, 0, GetRange(scroll));
        var current = GetOffset(scroll);

        if (Math.Abs(current - destination) < 1)
        {
            _pendingScrollY = null;
            _jumpOffset = null;
            ScrollCompleted?.Invoke(this, EventArgs.Empty);
            return true;
        }

        var tracked = _scroll is not null && scroll.Element == _scroll.Element;
        var animate = (animated ?? ScrollAnimated);

        if (recordReturn && EnableReturnToPosition && tracked)
        {
            BeginReturn(current);
        }

        _pendingScrollY = tracked ? destination : (double?)null;
        _jumpOffset = null;

        var maxDistance = MaxAnimationDistance;
        if (tracked && animate && maxDistance > 0 && Math.Abs(destination - current) > maxDistance)
        {
            _jumpOffset = destination > current ? destination - maxDistance : destination + maxDistance;
            ChangeViewTo(scroll, _jumpOffset.Value, true);
        }
        else
        {
            ChangeViewTo(scroll, destination, !animate);
        }

        return true;
    }

    #endregion

    #region Return to previous position

    private void BeginReturn(double offset)
    {
        StopReturnTimer();
        _returnOffset = offset;
        _returnAnchor = null;
        IsReturning = true;
        Update();
    }

    private void EndReturn()
    {
        if (_returnOffset is null)
        {
            return;
        }

        StopReturnTimer();
        _returnOffset = null;
        _returnAnchor = null;
        IsReturning = false;
        Update();
    }

    private void StartReturnTimer()
    {
        var timeout = ReturnTimeout;
        if (timeout <= TimeSpan.Zero)
        {
            return;
        }

        if (_returnTimer is null)
        {
            _returnTimer = DispatcherQueue.CreateTimer();
            _returnTimer.IsRepeating = false;
            _returnTimer.Tick += OnReturnTimerTick;
        }

        _returnTimer.Interval = timeout;
        _returnTimer.Start();
    }

    private void StopReturnTimer()
    {
        _returnTimer?.Stop();
    }

    private void OnReturnTimerTick(DispatcherQueueTimer sender, object args)
    {
        EndReturn();
    }

    #endregion

    #region Sections

    private void OnSectionsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        foreach (var section in _hookedSections)
        {
            section.Changed -= OnSectionChanged;
        }

        _hookedSections.Clear();

        foreach (var section in Sections)
        {
            section.Changed += OnSectionChanged;
            _hookedSections.Add(section);
        }

        DetectSections();
        RefreshSections();
        Update();
    }

    private void OnSectionChanged(object? sender, EventArgs e)
    {
        DetectSections();
        RefreshSections();
        Update();
    }

    private void OnAutoDetectSectionsChanged()
    {
        DetectSections();
        RefreshSections();
        Update();
    }

    private void OnSectionTitlesChanged(object? sender, EventArgs e)
    {
        QueueSectionDetection();
    }

    private void QueueSectionDetection()
    {
        if (_isDetectionQueued || !_isLoaded || !AutoDetectSections)
        {
            return;
        }

        _isDetectionQueued = DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, () =>
        {
            _isDetectionQueued = false;

            if (_isLoaded)
            {
                DetectSections();
                RefreshSections();
                Update();
            }
        });
    }

    private void DetectSections()
    {
        var previous = _detectedByElement;
        _detectedByElement = [];
        _detectedSections.Clear();

        if (!AutoDetectSections || _scroll?.Content is not DependencyObject content)
        {
            return;
        }

        HashSet<FrameworkElement> claimed = [];
        foreach (var section in Sections)
        {
            if (section.Element is not null)
            {
                claimed.Add(section.Element);
            }
        }

        CollectSections(content, claimed, previous);
    }

    private void CollectSections(DependencyObject node, HashSet<FrameworkElement> claimed, Dictionary<FrameworkElement, BackToTopSection> previous)
    {
        if (node is UIElement { Visibility: Visibility.Collapsed })
        {
            return;
        }

        if (node is FrameworkElement element && !claimed.Contains(element))
        {
            var title = GetSectionTitle(element);
            if (!string.IsNullOrWhiteSpace(title))
            {
                if (!previous.TryGetValue(element, out var section))
                {
                    section = new BackToTopSection { Element = element };
                }

                section.Title = title;
                _detectedByElement[element] = section;
                _detectedSections.Add(section);
            }
        }

        if (node is ScrollViewer or ScrollView)
        {
            return;
        }

        var count = VisualTreeHelper.GetChildrenCount(node);
        for (var i = 0; i < count; i++)
        {
            CollectSections(VisualTreeHelper.GetChild(node, i), claimed, previous);
        }
    }

    private void ApplySectionsFlyout()
    {
        _button?.ContextFlyout = _activeSections.Count > 0 ? _sectionsFlyout : null;
    }

    private void RefreshSections()
    {
        List<(BackToTopSection Section, double Offset)> entries = [];

        foreach (var section in Sections)
        {
            entries.Add((section, ResolveSectionOffset(section)));
        }

        foreach (var section in _detectedSections)
        {
            entries.Add((section, ResolveSectionOffset(section)));
        }

        _activeSections.Clear();
        _sectionOffsets.Clear();

        foreach (var (section, offset) in entries.OrderBy(entry => double.IsNaN(entry.Offset) ? double.PositiveInfinity : entry.Offset))
        {
            _activeSections.Add(section);
            _sectionOffsets.Add(offset);
        }

        ApplySectionsFlyout();
        UpdateTicks();
        UpdateCurrentSection();
        UpdateStatusText();
    }

    private double ResolveSectionOffset(BackToTopSection section)
    {
        var scroll = _scroll;
        if (scroll is null)
        {
            return double.NaN;
        }

        if (section.Element is FrameworkElement element && scroll.Content is UIElement content)
        {
            if (!element.IsLoaded)
            {
                return double.NaN;
            }

            try
            {
                var position = element.TransformToVisual(content).TransformPoint(new Point(0, 0));
                return Orientation == Orientation.Vertical ? position.Y : position.X;
            }
            catch (ArgumentException)
            {
                return double.NaN;
            }
        }

        return section.Offset;
    }

    private void UpdateCurrentSection()
    {
        var scroll = _scroll;
        BackToTopSection? current = null;

        if (scroll is not null && _activeSections.Count > 0)
        {
            var range = GetRange(scroll);
            var offset = GetOffset(scroll);
            var reference = range > 0 && offset >= range - 1
                ? double.MaxValue
                : offset + GetViewport(scroll) * SectionLookahead;
            var best = double.NegativeInfinity;

            for (var i = 0; i < _activeSections.Count && i < _sectionOffsets.Count; i++)
            {
                var sectionOffset = _sectionOffsets[i];
                if (!double.IsNaN(sectionOffset) && sectionOffset <= reference && sectionOffset >= best)
                {
                    best = sectionOffset;
                    current = _activeSections[i];
                }
            }
        }

        CurrentSection = current;
    }

    private void UpdateTicks()
    {
        if (_ticksPath is null)
        {
            return;
        }

        var fractions = ShowTicks ? GetTickFractions(GetRange(_scroll)) : [];
        _tickFractions = fractions;

        if (fractions.Count == 0)
        {
            _ticksPath.Data = null;
            return;
        }

        PathGeometry geometry = new();
        var isSmall = TickSize == BackToTopTickSize.Small;
        var innerRadius = isSmall ? SmallTickInnerRadius : TickInnerRadius;
        var outerRadius = isSmall ? SmallTickOuterRadius : TickOuterRadius;

        foreach (var fraction in fractions)
        {
            var angle = fraction * 2 * Math.PI;
            var sin = Math.Sin(angle);
            var cos = Math.Cos(angle);

            PathFigure figure = new()
            {
                IsClosed = false,
                StartPoint = new Point(Cx + innerRadius * sin, Cy - innerRadius * cos)
            };
            figure.Segments.Add(new LineSegment { Point = new Point(Cx + outerRadius * sin, Cy - outerRadius * cos) });
            geometry.Figures.Add(figure);
        }

        _ticksPath.Data = geometry;
    }

    private List<double> GetTickFractions(double range)
    {
        List<double> fractions = [];
        if (range <= 0)
        {
            return fractions;
        }

        if (TickCount <= 0 && _activeSections.Count > 0)
        {
            foreach (var offset in _sectionOffsets)
            {
                if (!double.IsNaN(offset) && offset > 0 && offset < range)
                {
                    fractions.Add(offset / range);
                }
            }
        }
        else
        {
            var count = Math.Max(0, TickCount);
            for (var i = 1; i <= count; i++)
            {
                fractions.Add(i / (double)(count + 1));
            }
        }

        return fractions;
    }

    private void OnSectionsFlyoutOpening(object? sender, object e)
    {
        if (_sectionsFlyout is null)
        {
            return;
        }

        DetectSections();
        RefreshSections();
        _sectionsFlyout.Items.Clear();

        for (var i = 0; i < _activeSections.Count && i < _sectionOffsets.Count; i++)
        {
            if (double.IsNaN(_sectionOffsets[i]))
            {
                continue;
            }

            var section = _activeSections[i];
            ToggleMenuFlyoutItem item = new()
            {
                Text = section.Title ?? string.Empty,
                IsChecked = section == CurrentSection,
                Tag = section
            };
            item.Click += OnSectionItemClick;
            _sectionsFlyout.Items.Add(item);
        }
    }

    private void OnSectionItemClick(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: BackToTopSection section })
        {
            ScrollToSection(section);
        }
    }

    #endregion

    #region Keyboard shortcut

    private void UpdateAccelerator()
    {
        RemoveAccelerator();

        if (!EnableKeyboardShortcut || _scroll is null)
        {
            return;
        }

        _accelerator = new KeyboardAccelerator
        {
            Key = Edge == BackToTopScrollEdge.Top ? Windows.System.VirtualKey.Home : Windows.System.VirtualKey.End,
            Modifiers = Windows.System.VirtualKeyModifiers.Control
        };
        _accelerator.Invoked += OnAcceleratorInvoked;
        _scroll.Element.KeyboardAccelerators.Add(_accelerator);
        _acceleratorOwner = _scroll.Element;
    }

    private void RemoveAccelerator()
    {
        if (_accelerator is null)
        {
            return;
        }

        _accelerator.Invoked -= OnAcceleratorInvoked;
        _acceleratorOwner?.KeyboardAccelerators.Remove(_accelerator);
        _accelerator = null;
        _acceleratorOwner = null;
    }

    private void OnAcceleratorInvoked(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        if (XamlRoot is not null && FocusManager.GetFocusedElement(XamlRoot) is Microsoft.UI.Xaml.Controls.TextBox or PasswordBox or RichEditBox)
        {
            return;
        }

        args.Handled = true;
        Invoke(null);
    }

    #endregion

    #region Ring

    private void SetRingTarget(double target)
    {
        _ringTarget = target;

        if (!_isLoaded || _progressArc is null || _isScrubbing)
        {
            StopRingAnimation();
            _ringDisplayed = target;
            UpdateRing(target);
            return;
        }

        if (!_isRenderingHooked)
        {
            _isRenderingHooked = true;
            _lastFrame = Stopwatch.GetTimestamp();
            CompositionTarget.Rendering += OnRendering;
        }
    }

    private void OnRendering(object? sender, object e)
    {
        var now = Stopwatch.GetTimestamp();
        var seconds = (now - _lastFrame) / (double)Stopwatch.Frequency;
        _lastFrame = now;

        _ringDisplayed += (_ringTarget - _ringDisplayed) * (1 - Math.Exp(-seconds / RingSmoothingSeconds));

        if (Math.Abs(_ringTarget - _ringDisplayed) < 0.0005)
        {
            StopRingAnimation();
            _ringDisplayed = _ringTarget;
        }

        UpdateRing(_ringDisplayed);
    }

    private void StopRingAnimation()
    {
        if (_isRenderingHooked)
        {
            CompositionTarget.Rendering -= OnRendering;
            _isRenderingHooked = false;
        }

        if (_ringDisplayed != _ringTarget)
        {
            _ringDisplayed = _ringTarget;
            UpdateRing(_ringDisplayed);
        }
    }

    private void PulseIfTickCrossed(double from, double to)
    {
        if (!EnableTickPulse || !IsShown || _pulse is null || _tickFractions.Count == 0)
        {
            return;
        }

        var low = Math.Min(from, to);
        var high = Math.Max(from, to);

        foreach (var fraction in _tickFractions)
        {
            if (fraction > low && fraction <= high)
            {
                Pulse();
                return;
            }
        }
    }

    private void Pulse()
    {
        if (_pulse is null)
        {
            return;
        }

        var now = Stopwatch.GetTimestamp();
        if ((now - _lastPulse) / (double)Stopwatch.Frequency < PulseSeconds)
        {
            return;
        }

        _lastPulse = now;

        var visual = ElementCompositionPreview.GetElementVisual(_pulse);
        var compositor = visual.Compositor;
        var ease = compositor.CreateCubicBezierEasingFunction(new Vector2(0.1f, 0.9f), new Vector2(0.2f, 1f));
        var duration = TimeSpan.FromSeconds(PulseSeconds);

        visual.CenterPoint = new Vector3((float)(_pulse.ActualWidth / 2), (float)(_pulse.ActualHeight / 2), 0f);

        var scale = compositor.CreateVector3KeyFrameAnimation();
        scale.Duration = duration;
        scale.InsertKeyFrame(0f, Vector3.One);
        scale.InsertKeyFrame(1f, new Vector3(PulseScale, PulseScale, 1f), ease);

        var fade = compositor.CreateScalarKeyFrameAnimation();
        fade.Duration = duration;
        fade.InsertKeyFrame(0f, PulseOpacity);
        fade.InsertKeyFrame(1f, 0f, ease);

        visual.StartAnimation("Scale", scale);
        visual.StartAnimation("Opacity", fade);
    }

    private void UpdateRing(double progress)
    {
        if (_progressArc is not null)
        {
            var angle = Math.Min(progress, 0.9999) * 2 * Math.PI;
            _progressArc.Point = new Point(Cx + Radius * Math.Sin(angle), Cy - Radius * Math.Cos(angle));
            _progressArc.IsLargeArc = angle > Math.PI;
        }

        var percent = progress.ToString("P0", CultureInfo.CurrentCulture);

        _percentText?.Text = percent;

        _scrubText?.Text = percent;

        VisualStateManager.GoToState(this, progress <= EmptyProgress ? "NoProgress" : "HasProgress", false);
    }

    #endregion

    #region Scrubbing

    private void OnEnableScrubbingChanged()
    {
        if (!EnableScrubbing)
        {
            EndScrub();
        }
    }

    private void OnRootPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        _isScrubPressed = false;

        if (!EnableScrubbing || !IsShown || _circleHost is null || _scroll is null || GetRange(_scroll) <= 0)
        {
            return;
        }

        var point = e.GetCurrentPoint(_circleHost);
        if (e.Pointer.PointerDeviceType == Microsoft.UI.Input.PointerDeviceType.Mouse && !point.Properties.IsLeftButtonPressed)
        {
            return;
        }

        var dx = point.Position.X - Cx;
        var dy = point.Position.Y - Cy;
        if (dx * dx + dy * dy > TickOuterRadius * TickOuterRadius)
        {
            return;
        }

        _isScrubPressed = true;
        _scrubPointerId = e.Pointer.PointerId;
        _scrubPressPoint = point.Position;
    }

    private void OnRootPointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (!_isScrubPressed || e.Pointer.PointerId != _scrubPointerId || _circleHost is null || _scroll is null)
        {
            return;
        }

        var position = e.GetCurrentPoint(_circleHost).Position;

        if (!_isScrubbing)
        {
            var dx = position.X - _scrubPressPoint.X;
            var dy = position.Y - _scrubPressPoint.Y;
            if (dx * dx + dy * dy < ScrubStartDistance * ScrubStartDistance)
            {
                return;
            }

            BeginScrub(e.Pointer, position);
        }

        ScrubTo(position);
        e.Handled = true;
    }

    private void OnRootPointerReleased(object sender, PointerRoutedEventArgs e)
    {
        if (e.Pointer.PointerId != _scrubPointerId)
        {
            return;
        }

        if (_isScrubbing)
        {
            e.Handled = true;
        }

        EndScrub();
    }

    private void OnRootPointerCanceled(object sender, PointerRoutedEventArgs e)
    {
        if (e.Pointer.PointerId == _scrubPointerId)
        {
            EndScrub();
        }
    }

    private void OnRootPointerCaptureLost(object sender, PointerRoutedEventArgs e)
    {
        if (ReferenceEquals(e.OriginalSource, _root) && e.Pointer.PointerId == _scrubPointerId)
        {
            EndScrub();
        }
    }

    private void BeginScrub(Pointer pointer, Point position)
    {
        _isScrubbing = true;
        _scrubStartOffset = GetOffset(_scroll);
        _scrubTargetOffset = _scrubStartOffset;
        _pendingScrollY = null;
        _jumpOffset = null;
        EndReturn();

        _scrubRawFraction = GetAngleFraction(position);
        _scrubFraction = _scrubRawFraction;

        _root?.CapturePointer(pointer);
        VisualStateManager.GoToState(this, "Scrubbing", true);
        RestartIdleTimer();
    }

    private void ScrubTo(Point position)
    {
        var scroll = _scroll;
        if (scroll is null)
        {
            return;
        }

        var raw = GetAngleFraction(position);
        var delta = raw - _scrubRawFraction;
        if (delta > 0.5)
        {
            delta -= 1;
        }
        else if (delta < -0.5)
        {
            delta += 1;
        }

        _scrubRawFraction = raw;
        _scrubFraction = Math.Clamp(_scrubFraction + delta, 0, 1);

        var range = GetRange(scroll);
        _scrubTargetOffset = SnapScrubFraction(_scrubFraction, range) * range;
        ChangeViewTo(scroll, _scrubTargetOffset, true);
    }

    private void EndScrub()
    {
        var wasScrubbing = _isScrubbing;
        _isScrubPressed = false;
        _isScrubbing = false;

        if (!wasScrubbing)
        {
            return;
        }

        _root?.ReleasePointerCaptures();
        VisualStateManager.GoToState(this, "NotScrubbing", true);

        if (_scroll is not null && EnableReturnToPosition && Math.Abs(_scrubTargetOffset - _scrubStartOffset) >= ArrivalTolerance)
        {
            BeginReturn(_scrubStartOffset);
            _returnAnchor = _scrubTargetOffset;
            StartReturnTimer();
        }

        Update();
        RestartIdleTimer();
    }

    private double SnapScrubFraction(double fraction, double range)
    {
        if (!SnapToTicks || !ShowTicks)
        {
            return fraction;
        }

        var best = fraction;
        var bestDistance = ScrubSnapFraction;

        foreach (var tick in GetTickFractions(range))
        {
            var distance = Math.Abs(tick - fraction);
            if (distance <= bestDistance)
            {
                best = tick;
                bestDistance = distance;
            }
        }

        return best;
    }

    private static double GetAngleFraction(Point position)
    {
        var fraction = Math.Atan2(position.X - Cx, Cy - position.Y) / (2 * Math.PI);
        return fraction < 0 ? fraction + 1 : fraction;
    }

    #endregion

    #region Idle

    private string GetIdleState()
    {
        if (!_isIdle)
        {
            return "Active";
        }

        return IdleMode == BackToTopIdleMode.Hide ? "IdleHidden" : "Idle";
    }

    private void SetIdle(bool idle)
    {
        if (_isIdle == idle)
        {
            return;
        }

        _isIdle = idle;
        VisualStateManager.GoToState(this, GetIdleState(), true);
    }

    private void RestartIdleTimer()
    {
        SetIdle(false);
        _idleTimer?.Stop();

        var timeout = IdleTimeout;
        if (!_isLoaded || IdleMode == BackToTopIdleMode.None || timeout <= TimeSpan.Zero)
        {
            return;
        }

        if (_idleTimer is null)
        {
            _idleTimer = DispatcherQueue.CreateTimer();
            _idleTimer.IsRepeating = false;
            _idleTimer.Tick += OnIdleTimerTick;
        }

        _idleTimer.Interval = timeout;
        _idleTimer.Start();
    }

    private void OnIdleTimerTick(DispatcherQueueTimer sender, object args)
    {
        if (_isPointerOver || _hasKeyboardFocus || _isScrubPressed || _sectionsFlyout?.IsOpen == true)
        {
            sender.Start();
            return;
        }

        SetIdle(true);
    }

    #endregion

    #region Resume position

    private void BeginResume()
    {
        _pendingResume = null;

        var key = ResumeKey;
        if (_scroll is null || string.IsNullOrEmpty(key) || !TryGetResumeOffset(key, out var offset) || offset <= 0)
        {
            return;
        }

        _pendingResume = offset;
        _resumeBaseOffset = GetOffset(_scroll);
        TryResume();
    }

    private void TryResume()
    {
        var scroll = _scroll;
        if (_pendingResume is not double target || scroll is null || GetRange(scroll) + ArrivalTolerance < target)
        {
            return;
        }

        _pendingResume = null;
        ChangeViewTo(scroll, target, true);
    }

    private void SaveResumeOffset(double offset)
    {
        var key = ResumeKey;
        if (!string.IsNullOrEmpty(key))
        {
            SetResumeOffset(key, offset);
        }
    }

    #endregion

    #region Accessibility

    private void AnnounceMilestone(double progress)
    {
        var milestone = (int)Math.Floor(progress * 4);
        if (milestone == _milestone)
        {
            return;
        }

        _milestone = milestone;

        var format = ProgressAnnouncementFormat;
        if (milestone > 0 && IsShown && EnableAnnouncements && !string.IsNullOrEmpty(format))
        {
            Announce(FormatText(format, milestone / 4.0), "BackToTopProgress");
        }
    }

    private void Announce(string text, string activityId)
    {
        var peer = FrameworkElementAutomationPeer.FromElement(this) ?? FrameworkElementAutomationPeer.CreatePeerForElement(this);
        peer?.RaiseNotificationEvent(AutomationNotificationKind.Other, AutomationNotificationProcessing.ImportantMostRecent, text, activityId);
    }

    #endregion

    #region Show / hide animation

    private void ConfigureAnimations()
    {
        if (_root is null)
        {
            return;
        }

        var compositor = ElementCompositionPreview.GetElementVisual(_root).Compositor;
        var ease = compositor.CreateCubicBezierEasingFunction(new Vector2(0.1f, 0.9f), new Vector2(0.2f, 1f));
        var duration = TimeSpan.FromMilliseconds(180);

        var showFade = compositor.CreateScalarKeyFrameAnimation();
        showFade.Target = "Opacity";
        showFade.Duration = duration;
        showFade.InsertKeyFrame(0f, 0f);
        showFade.InsertKeyFrame(1f, 1f, ease);

        var showSlide = compositor.CreateVector3KeyFrameAnimation();
        showSlide.Target = "Offset";
        showSlide.Duration = duration;
        showSlide.InsertExpressionKeyFrame(0f, "this.FinalValue + Vector3(0, 16, 0)");
        showSlide.InsertExpressionKeyFrame(1f, "this.FinalValue", ease);

        var show = compositor.CreateAnimationGroup();
        show.Add(showFade);
        show.Add(showSlide);

        var hideFade = compositor.CreateScalarKeyFrameAnimation();
        hideFade.Target = "Opacity";
        hideFade.Duration = duration;
        hideFade.InsertKeyFrame(1f, 0f, ease);

        var hideSlide = compositor.CreateVector3KeyFrameAnimation();
        hideSlide.Target = "Offset";
        hideSlide.Duration = duration;
        hideSlide.InsertExpressionKeyFrame(1f, "this.StartingValue + Vector3(0, 16, 0)", ease);

        var hide = compositor.CreateAnimationGroup();
        hide.Add(hideFade);
        hide.Add(hideSlide);

        ElementCompositionPreview.SetImplicitShowAnimation(_root, show);
        ElementCompositionPreview.SetImplicitHideAnimation(_root, hide);
    }

    #endregion
}
