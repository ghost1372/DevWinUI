using Microsoft.UI.Xaml.Input;
using System.Diagnostics;
using Windows.System;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace DevWinUI;

[TemplatePart(Name = PartRoot, Type = typeof(FrameworkElement))]
[TemplatePart(Name = PartDim, Type = typeof(Path))]
[TemplatePart(Name = PartBlocker, Type = typeof(Path))]
[TemplatePart(Name = PartRing, Type = typeof(Path))]
[TemplatePart(Name = PartCallout, Type = typeof(ContentPresenter))]
public sealed partial class SpotlightOverlay : Control
{
    private const string PartRoot = "PART_Root";
    private const string PartDim = "PART_Dim";
    private const string PartBlocker = "PART_Blocker";
    private const string PartRing = "PART_Ring";
    private const string PartCallout = "PART_Callout";
    private const string OpenStatesGroup = "OpenStates";
    private const string OpenState = "Open";
    private const string ClosedState = "Closed";
    private const string StaticState = "Static";
    private const string PulsingState = "Pulsing";
    private const string NoTargetState = "NoTarget";
    private const string BlockingState = "Blocking";
    private const string InteractiveState = "Interactive";
    private const double CalloutMargin = 12;
    private const double CalloutFollowSpeed = 14;

    private readonly GeometryGroup _group = new() { FillRule = FillRule.EvenOdd };
    private readonly RectangleGeometry _outer = new();
    private readonly RoundRect _dimCut = new();
    private readonly RoundRect _blockCut = new();
    private readonly RoundRect _ringCut = new();
    private readonly Stopwatch _clock = new();
    private readonly Stopwatch _life = new();

    private FrameworkElement? _root;
    private Path? _dim;
    private Path? _blocker;
    private Path? _ring;
    private ContentPresenter? _callout;
    private VisualStateGroup? _openGroup;
    private Rect _cur;
    private Rect _from;
    private Rect _tgt;
    private double _morph;
    private double _fromMorph;
    private double _toMorph;
    private bool _hasRect;
    private bool _animating;
    private bool _frames;
    private bool _calloutReady;
    private bool _closing;
    private Point _calloutPos;
    private Point _calloutGoal;
    private double _lastTick;
    private string? _appliedTargetState;
    private Control? _previousFocus;

    public SpotlightOverlay()
    {
        DefaultStyleKey = typeof(SpotlightOverlay);

        Visibility = Visibility.Collapsed;

        _group.Children.Add(_outer);
        _group.Children.Add(_dimCut.Geometry);

        SizeChanged += OnSizeChanged;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    public event EventHandler? DimmedClicked;

    public event EventHandler? TargetPressed;

    public event EventHandler? Opened;

    public event EventHandler? Closed;

    public event EventHandler? StepChanged;

    public event EventHandler? Finished;

    public FrameworkElement? Target
    {
        get { return (FrameworkElement?)GetValue(TargetProperty); }
        set { SetValue(TargetProperty, value); }
    }

    public static readonly DependencyProperty TargetProperty =
        DependencyProperty.Register(nameof(Target), typeof(FrameworkElement), typeof(SpotlightOverlay), new PropertyMetadata(null, OnTargetChanged));

    public bool IsOpen
    {
        get { return (bool)GetValue(IsOpenProperty); }
        set { SetValue(IsOpenProperty, value); }
    }

    public static readonly DependencyProperty IsOpenProperty =
        DependencyProperty.Register(nameof(IsOpen), typeof(bool), typeof(SpotlightOverlay), new PropertyMetadata(false, OnIsOpenChanged));

    public Thickness CutoutPadding
    {
        get { return (Thickness)GetValue(CutoutPaddingProperty); }
        set { SetValue(CutoutPaddingProperty, value); }
    }

    public static readonly DependencyProperty CutoutPaddingProperty =
        DependencyProperty.Register(nameof(CutoutPadding), typeof(Thickness), typeof(SpotlightOverlay), new PropertyMetadata(new Thickness(8), OnLookChanged));

    public double CutoutCornerRadius
    {
        get { return (double)GetValue(CutoutCornerRadiusProperty); }
        set { SetValue(CutoutCornerRadiusProperty, value); }
    }

    public static readonly DependencyProperty CutoutCornerRadiusProperty =
        DependencyProperty.Register(nameof(CutoutCornerRadius), typeof(double), typeof(SpotlightOverlay), new PropertyMetadata(8.0, OnLookChanged));

    public SpotlightShape CutoutShape
    {
        get { return (SpotlightShape)GetValue(CutoutShapeProperty); }
        set { SetValue(CutoutShapeProperty, value); }
    }

    public static readonly DependencyProperty CutoutShapeProperty =
        DependencyProperty.Register(nameof(CutoutShape), typeof(SpotlightShape), typeof(SpotlightOverlay), new PropertyMetadata(SpotlightShape.RoundedRectangle, OnTargetChanged));

    public Brush? DimBrush
    {
        get { return (Brush?)GetValue(DimBrushProperty); }
        set { SetValue(DimBrushProperty, value); }
    }

    public static readonly DependencyProperty DimBrushProperty =
        DependencyProperty.Register(nameof(DimBrush), typeof(Brush), typeof(SpotlightOverlay), new PropertyMetadata(null));

    public Brush? HighlightStroke
    {
        get { return (Brush?)GetValue(HighlightStrokeProperty); }
        set { SetValue(HighlightStrokeProperty, value); }
    }

    public static readonly DependencyProperty HighlightStrokeProperty =
        DependencyProperty.Register(nameof(HighlightStroke), typeof(Brush), typeof(SpotlightOverlay), new PropertyMetadata(null));

    public double HighlightThickness
    {
        get { return (double)GetValue(HighlightThicknessProperty); }
        set { SetValue(HighlightThicknessProperty, value); }
    }

    public static readonly DependencyProperty HighlightThicknessProperty =
        DependencyProperty.Register(nameof(HighlightThickness), typeof(double), typeof(SpotlightOverlay), new PropertyMetadata(2.0));

    public bool IsPulseEnabled
    {
        get { return (bool)GetValue(IsPulseEnabledProperty); }
        set { SetValue(IsPulseEnabledProperty, value); }
    }

    public static readonly DependencyProperty IsPulseEnabledProperty =
        DependencyProperty.Register(nameof(IsPulseEnabled), typeof(bool), typeof(SpotlightOverlay), new PropertyMetadata(false, OnPulseChanged));

    public bool AllowTargetInteraction
    {
        get { return (bool)GetValue(AllowTargetInteractionProperty); }
        set { SetValue(AllowTargetInteractionProperty, value); }
    }

    public static readonly DependencyProperty AllowTargetInteractionProperty =
        DependencyProperty.Register(nameof(AllowTargetInteraction), typeof(bool), typeof(SpotlightOverlay), new PropertyMetadata(false, OnLookChanged));

    public TimeSpan AnimationDuration
    {
        get { return (TimeSpan)GetValue(AnimationDurationProperty); }
        set { SetValue(AnimationDurationProperty, value); }
    }

    public static readonly DependencyProperty AnimationDurationProperty =
        DependencyProperty.Register(nameof(AnimationDuration), typeof(TimeSpan), typeof(SpotlightOverlay), new PropertyMetadata(TimeSpan.FromMilliseconds(350)));

    public bool BringTargetIntoView
    {
        get { return (bool)GetValue(BringTargetIntoViewProperty); }
        set { SetValue(BringTargetIntoViewProperty, value); }
    }

    public static readonly DependencyProperty BringTargetIntoViewProperty =
        DependencyProperty.Register(nameof(BringTargetIntoView), typeof(bool), typeof(SpotlightOverlay), new PropertyMetadata(true));

    public bool CloseOnEscape
    {
        get { return (bool)GetValue(CloseOnEscapeProperty); }
        set { SetValue(CloseOnEscapeProperty, value); }
    }

    public static readonly DependencyProperty CloseOnEscapeProperty =
        DependencyProperty.Register(nameof(CloseOnEscape), typeof(bool), typeof(SpotlightOverlay), new PropertyMetadata(true));

    public bool NavigateWithArrowKeys
    {
        get { return (bool)GetValue(NavigateWithArrowKeysProperty); }
        set { SetValue(NavigateWithArrowKeysProperty, value); }
    }

    public static readonly DependencyProperty NavigateWithArrowKeysProperty =
        DependencyProperty.Register(nameof(NavigateWithArrowKeys), typeof(bool), typeof(SpotlightOverlay), new PropertyMetadata(true));

    public object? CalloutContent
    {
        get { return (object?)GetValue(CalloutContentProperty); }
        set { SetValue(CalloutContentProperty, value); }
    }

    public static readonly DependencyProperty CalloutContentProperty =
        DependencyProperty.Register(nameof(CalloutContent), typeof(object), typeof(SpotlightOverlay), new PropertyMetadata(null, OnCalloutContentChanged));

    public double CalloutGap
    {
        get { return (double)GetValue(CalloutGapProperty); }
        set { SetValue(CalloutGapProperty, value); }
    }

    public static readonly DependencyProperty CalloutGapProperty =
        DependencyProperty.Register(nameof(CalloutGap), typeof(double), typeof(SpotlightOverlay), new PropertyMetadata(12.0, OnLookChanged));

    public double CalloutMaxWidth
    {
        get { return (double)GetValue(CalloutMaxWidthProperty); }
        set { SetValue(CalloutMaxWidthProperty, value); }
    }

    public static readonly DependencyProperty CalloutMaxWidthProperty =
        DependencyProperty.Register(nameof(CalloutMaxWidth), typeof(double), typeof(SpotlightOverlay), new PropertyMetadata(360.0, OnLookChanged));

    public SpotlightPlacement CalloutPlacement
    {
        get { return (SpotlightPlacement)GetValue(CalloutPlacementProperty); }
        set { SetValue(CalloutPlacementProperty, value); }
    }

    public static readonly DependencyProperty CalloutPlacementProperty =
        DependencyProperty.Register(nameof(CalloutPlacement), typeof(SpotlightPlacement), typeof(SpotlightOverlay), new PropertyMetadata(SpotlightPlacement.Auto, OnLookChanged));

    public List<SpotlightStep> Steps { get; } = [];

    public int StepIndex { get; private set; } = -1;

    public int StepCount
    {
        get { return Steps.Count; }
    }

    public SpotlightStep? CurrentStep { get; private set; }

    public bool CanGoBack
    {
        get { return CurrentStep != null && StepIndex > 0; }
    }

    public bool IsLastStep
    {
        get { return CurrentStep != null && StepIndex == Steps.Count - 1; }
    }

    private SpotlightShape EffectiveShape
    {
        get { return CurrentStep?.Shape ?? CutoutShape; }
    }

    private Thickness EffectivePadding
    {
        get { return CurrentStep?.Padding ?? CutoutPadding; }
    }

    private double EffectiveRadius
    {
        get { return CurrentStep?.CornerRadius ?? CutoutCornerRadius; }
    }

    private SpotlightPlacement EffectivePlacement
    {
        get { return CurrentStep?.Placement ?? CalloutPlacement; }
    }

    private bool UseTransitions
    {
        get { return AnimationDuration > TimeSpan.Zero && IsLoaded; }
    }

    private static void OnTargetChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((SpotlightOverlay)d).Retarget();
    }

    private static void OnIsOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((SpotlightOverlay)d).SetOpen((bool)e.NewValue);
    }

    private static void OnLookChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((SpotlightOverlay)d).Refresh();
    }

    private static void OnPulseChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((SpotlightOverlay)d).UpdatePulseState();
    }

    private static void OnCalloutContentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((SpotlightOverlay)d).PlaceCallout();
    }

    public void Show(FrameworkElement target, object? callout = null)
    {
        CurrentStep = null;
        StepIndex = -1;

        if (callout != null)
        {
            CalloutContent = callout;
        }

        if (ReferenceEquals(Target, target))
        {
            Retarget();
        }
        else
        {
            Target = target;
        }

        IsOpen = true;
    }

    public void Close()
    {
        IsOpen = false;
    }

    public void Start(int index = 0)
    {
        if (Steps.Count == 0)
        {
            return;
        }

        ApplyStep(Math.Clamp(index, 0, Steps.Count - 1));
        IsOpen = true;
    }

    public void Next()
    {
        if (!IsOpen || CurrentStep == null)
        {
            return;
        }

        if (StepIndex >= Steps.Count - 1)
        {
            Finished?.Invoke(this, EventArgs.Empty);
            Close();
            return;
        }

        ApplyStep(StepIndex + 1);
    }

    public void Previous()
    {
        if (IsOpen && CurrentStep != null && StepIndex > 0)
        {
            ApplyStep(StepIndex - 1);
        }
    }

    public void GoTo(int index)
    {
        if (IsOpen && index >= 0 && index < Steps.Count)
        {
            ApplyStep(index);
        }
    }

    public void Refresh()
    {
        UpdateGeometry();
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        Detach();

        _root = GetTemplateChild(PartRoot) as FrameworkElement;
        _dim = GetTemplateChild(PartDim) as Path;
        _blocker = GetTemplateChild(PartBlocker) as Path;
        _ring = GetTemplateChild(PartRing) as Path;
        _callout = GetTemplateChild(PartCallout) as ContentPresenter;
        _openGroup = _root == null
            ? null
            : VisualStateManager.GetVisualStateGroups(_root).FirstOrDefault(group => group.Name == OpenStatesGroup);

        _dim?.Data = _group;

        _blocker?.Data = _blockCut.Geometry;

        _ring?.Data = _ringCut.Geometry;

        Attach();

        _appliedTargetState = null;
        GoToOpenState(false);
        UpdatePulseState();
        UpdateGeometry();
    }

    protected override void OnKeyDown(KeyRoutedEventArgs e)
    {
        base.OnKeyDown(e);

        if (!IsOpen || e.Handled)
        {
            return;
        }

        switch (e.Key)
        {
            case VirtualKey.Escape when CloseOnEscape:
                e.Handled = true;
                Close();
                break;

            case VirtualKey.Right when NavigateWithArrowKeys && CurrentStep != null && e.OriginalSource is not TextBox:
                e.Handled = true;
                Next();
                break;

            case VirtualKey.Left when NavigateWithArrowKeys && CurrentStep != null && e.OriginalSource is not TextBox:
                e.Handled = true;
                Previous();
                break;
        }
    }

    private void Attach()
    {
        _dim?.PointerPressed += OnDimPointerPressed;

        _blocker?.PointerPressed += OnBlockerPointerPressed;

        _callout?.SizeChanged += OnCalloutSizeChanged;

        _openGroup?.CurrentStateChanged += OnOpenStateChanged;
    }

    private void Detach()
    {
        _dim?.PointerPressed -= OnDimPointerPressed;

        _blocker?.PointerPressed -= OnBlockerPointerPressed;

        _callout?.SizeChanged -= OnCalloutSizeChanged;

        _openGroup?.CurrentStateChanged -= OnOpenStateChanged;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (IsOpen)
        {
            StartFrames();
        }
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        StopFrames();
    }

    private void OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        UpdateGeometry();
    }

    private void OnCalloutSizeChanged(object sender, SizeChangedEventArgs e)
    {
        PlaceCallout();
    }

    private void OnDimPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        e.Handled = true;
        FocusCallout();
        DimmedClicked?.Invoke(this, EventArgs.Empty);
    }

    private void OnBlockerPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        e.Handled = true;
        FocusCallout();
        TargetPressed?.Invoke(this, EventArgs.Empty);
    }

    private void OnOpenStateChanged(object sender, VisualStateChangedEventArgs e)
    {
        if (e.NewState?.Name == ClosedState && _closing && !IsOpen)
        {
            FinishClose();
        }
    }

    private void GoToOpenState(bool useTransitions)
    {
        VisualStateManager.GoToState(this, IsOpen ? OpenState : ClosedState, useTransitions);
    }

    private void UpdatePulseState()
    {
        VisualStateManager.GoToState(this, IsOpen && IsPulseEnabled ? PulsingState : StaticState, true);
    }

    private void UpdateTargetState()
    {
        var state = !_hasRect ? NoTargetState : AllowTargetInteraction ? InteractiveState : BlockingState;
        if (state == _appliedTargetState)
        {
            return;
        }

        _appliedTargetState = state;
        VisualStateManager.GoToState(this, state, false);
    }

    private void ApplyStep(int index)
    {
        StepIndex = index;
        CurrentStep = Steps[index];

        if (ReferenceEquals(Target, CurrentStep.Target))
        {
            Retarget();
        }
        else
        {
            Target = CurrentStep.Target;
        }

        StepChanged?.Invoke(this, EventArgs.Empty);
    }

    private void Retarget()
    {
        _toMorph = EffectiveShape == SpotlightShape.Ellipse ? 1 : 0;

        if (!IsOpen)
        {
            _morph = _toMorph;
            return;
        }

        RequestBringIntoView();

        if (_hasRect && AnimationDuration > TimeSpan.Zero && TryGetTargetRect(out var rect))
        {
            _from = _cur;
            _fromMorph = _morph;
            _tgt = rect;
            _clock.Restart();
            _animating = true;
        }
        else
        {
            _animating = false;
            _morph = _toMorph;
            UpdateGeometry();
        }
    }

    private void RequestBringIntoView()
    {
        var target = Target;
        if (!BringTargetIntoView || target == null || target.XamlRoot == null)
        {
            return;
        }

        target.StartBringIntoView(new BringIntoViewOptions { AnimationDesired = true });
    }

    private void SetOpen(bool open)
    {
        if (open)
        {
            _closing = false;
            _animating = false;
            _hasRect = false;
            _calloutReady = false;
            _toMorph = EffectiveShape == SpotlightShape.Ellipse ? 1 : 0;
            _morph = _toMorph;

            if (_previousFocus == null && XamlRoot != null)
            {
                _previousFocus = FocusManager.GetFocusedElement(XamlRoot) as Control;
            }

            Visibility = Visibility.Visible;
            UpdateGeometry();
            StartFrames();
            GoToOpenState(UseTransitions);
            UpdatePulseState();
            RequestBringIntoView();
            DispatcherQueue.TryEnqueue(FocusCallout);
            Opened?.Invoke(this, EventArgs.Empty);
        }
        else
        {
            _closing = true;
            UpdatePulseState();

            if (_openGroup == null || _openGroup.CurrentState?.Name == ClosedState)
            {
                FinishClose();
                return;
            }

            GoToOpenState(UseTransitions);
        }
    }

    private void FinishClose()
    {
        _closing = false;
        Visibility = Visibility.Collapsed;
        StopFrames();
        _animating = false;
        _hasRect = false;
        _calloutReady = false;
        CurrentStep = null;
        StepIndex = -1;

        _previousFocus?.Focus(FocusState.Programmatic);
        _previousFocus = null;

        Closed?.Invoke(this, EventArgs.Empty);
    }

    private void FocusCallout()
    {
        if (!IsOpen || _callout?.Content == null)
        {
            return;
        }

        (FocusManager.FindFirstFocusableElement(_callout) as Control)?.Focus(FocusState.Programmatic);
    }

    private void StartFrames()
    {
        if (_frames)
        {
            return;
        }

        _frames = true;
        _life.Start();
        CompositionTarget.Rendering += OnFrame;
    }

    private void StopFrames()
    {
        if (!_frames)
        {
            return;
        }

        _frames = false;
        CompositionTarget.Rendering -= OnFrame;
    }

    private void OnFrame(object? sender, object e)
    {
        var now = _life.Elapsed.TotalSeconds;
        var dt = Math.Min(0.05, now - _lastTick);
        _lastTick = now;

        if (!TryGetTargetRect(out var rect))
        {
            if (_hasRect)
            {
                _hasRect = false;
                _animating = false;
                UpdateGeometry();
            }
        }
        else if (_animating)
        {
            _tgt = rect;
            var progress = Math.Min(1.0, _clock.Elapsed.TotalMilliseconds / Math.Max(1.0, AnimationDuration.TotalMilliseconds));
            var eased = 1 - Math.Pow(1 - progress, 3);

            _cur = new Rect(
                _from.X + (_tgt.X - _from.X) * eased,
                _from.Y + (_tgt.Y - _from.Y) * eased,
                _from.Width + (_tgt.Width - _from.Width) * eased,
                _from.Height + (_tgt.Height - _from.Height) * eased);
            _morph = _fromMorph + (_toMorph - _fromMorph) * eased;

            UpdateGeometry();
            if (progress >= 1.0)
            {
                _animating = false;
            }
        }
        else if (!_hasRect || !Near(rect, _cur))
        {
            _cur = _tgt = rect;
            _hasRect = true;
            _morph = _toMorph;
            UpdateGeometry();
        }

        StepCallout(dt);
    }

    private static bool Near(Rect a, Rect b)
    {
        return Math.Abs(a.X - b.X) < 0.5 && Math.Abs(a.Y - b.Y) < 0.5 &&
               Math.Abs(a.Width - b.Width) < 0.5 && Math.Abs(a.Height - b.Height) < 0.5;
    }

    private bool TryGetTargetRect(out Rect rect)
    {
        rect = default;

        var target = Target;
        if (target == null || !IsLoaded || target.XamlRoot == null)
        {
            return false;
        }

        if (target.ActualWidth <= 0 || target.ActualHeight <= 0 || target.Visibility != Visibility.Visible)
        {
            return false;
        }

        try
        {
            var bounds = target.TransformToVisual(this).TransformBounds(new Rect(0, 0, target.ActualWidth, target.ActualHeight));
            var padding = EffectivePadding;
            rect = new Rect(
                bounds.X - padding.Left,
                bounds.Y - padding.Top,
                Math.Max(0, bounds.Width + padding.Left + padding.Right),
                Math.Max(0, bounds.Height + padding.Top + padding.Bottom));
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private void UpdateGeometry()
    {
        var w = ActualWidth;
        var h = ActualHeight;
        _outer.Rect = new Rect(0, 0, w, h);

        var rect = _hasRect ? _cur : new Rect(0, 0, 0, 0);
        var cornerRadius = Math.Max(0, Math.Min(EffectiveRadius, Math.Min(rect.Width, rect.Height) / 2));
        var rx = cornerRadius + (rect.Width / 2 - cornerRadius) * _morph;
        var ry = cornerRadius + (rect.Height / 2 - cornerRadius) * _morph;

        _dimCut.Set(rect, rx, ry);
        _blockCut.Set(rect, rx, ry);
        _ringCut.Set(rect, rx, ry);

        UpdateTargetState();
        PlaceCallout();
    }

    private void PlaceCallout()
    {
        if (_callout == null)
        {
            return;
        }

        if (_callout.Content == null)
        {
            _callout.Visibility = Visibility.Collapsed;
            return;
        }

        _callout.Visibility = Visibility.Visible;

        var w = ActualWidth;
        var h = ActualHeight;

        var maxWidth = Math.Max(0, Math.Min(CalloutMaxWidth, w - 2 * CalloutMargin));
        if (Math.Abs(_callout.MaxWidth - maxWidth) > 0.5)
        {
            _callout.MaxWidth = maxWidth;
        }

        _callout.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        var size = _callout.DesiredSize;

        var goal = _hasRect
            ? ChooseSide(_cur, size, w, h)
            : new Point((w - size.Width) / 2, (h - size.Height) / 2);

        goal.X = Math.Clamp(goal.X, CalloutMargin, Math.Max(CalloutMargin, w - CalloutMargin - size.Width));
        goal.Y = Math.Clamp(goal.Y, CalloutMargin, Math.Max(CalloutMargin, h - CalloutMargin - size.Height));
        _calloutGoal = goal;

        if (!_calloutReady || AnimationDuration <= TimeSpan.Zero || !_frames)
        {
            _calloutPos = goal;
            ApplyCallout();
        }

        _calloutReady = _hasRect || Target == null;
    }

    private Point ChooseSide(Rect rect, Size size, double w, double h)
    {
        var gap = CalloutGap;
        var cx = rect.X + rect.Width / 2;
        var cy = rect.Y + rect.Height / 2;

        Point At(SpotlightPlacement side)
        {
            return side switch
            {
                SpotlightPlacement.Top => new Point(cx - size.Width / 2, rect.Y - gap - size.Height),
                SpotlightPlacement.Left => new Point(rect.X - gap - size.Width, cy - size.Height / 2),
                SpotlightPlacement.Right => new Point(rect.Right + gap, cy - size.Height / 2),
                _ => new Point(cx - size.Width / 2, rect.Bottom + gap)
            };
        }

        bool Fits(SpotlightPlacement side, Point p)
        {
            return side switch
            {
                SpotlightPlacement.Top => p.Y >= CalloutMargin,
                SpotlightPlacement.Left => p.X >= CalloutMargin,
                SpotlightPlacement.Right => p.X + size.Width <= w - CalloutMargin,
                _ => p.Y + size.Height <= h - CalloutMargin
            };
        }

        var order = EffectivePlacement switch
        {
            SpotlightPlacement.Top => [SpotlightPlacement.Top, SpotlightPlacement.Bottom, SpotlightPlacement.Right, SpotlightPlacement.Left],
            SpotlightPlacement.Left => [SpotlightPlacement.Left, SpotlightPlacement.Right, SpotlightPlacement.Bottom, SpotlightPlacement.Top],
            SpotlightPlacement.Right => [SpotlightPlacement.Right, SpotlightPlacement.Left, SpotlightPlacement.Bottom, SpotlightPlacement.Top],
            _ => new[] { SpotlightPlacement.Bottom, SpotlightPlacement.Top, SpotlightPlacement.Right, SpotlightPlacement.Left }
        };

        foreach (var side in order)
        {
            var point = At(side);
            if (Fits(side, point))
            {
                return point;
            }
        }

        return At(order[0]);
    }

    private void StepCallout(double dt)
    {
        if (_callout?.Content == null)
        {
            return;
        }

        var dx = _calloutGoal.X - _calloutPos.X;
        var dy = _calloutGoal.Y - _calloutPos.Y;

        if (Math.Abs(dx) < 0.25 && Math.Abs(dy) < 0.25)
        {
            if (dx != 0 || dy != 0)
            {
                _calloutPos = _calloutGoal;
                ApplyCallout();
            }

            return;
        }

        var factor = 1 - Math.Exp(-dt * CalloutFollowSpeed);
        _calloutPos = new Point(_calloutPos.X + dx * factor, _calloutPos.Y + dy * factor);
        ApplyCallout();
    }

    private void ApplyCallout()
    {
        if (_callout == null)
        {
            return;
        }

        Canvas.SetLeft(_callout, _calloutPos.X);
        Canvas.SetTop(_callout, _calloutPos.Y);
    }

    private sealed partial class RoundRect
    {
        private readonly PathFigure _figure = new() { IsClosed = true, IsFilled = true };
        private readonly LineSegment _l1 = new();
        private readonly LineSegment _l2 = new();
        private readonly LineSegment _l3 = new();
        private readonly LineSegment _l4 = new();
        private readonly ArcSegment _a1 = new() { SweepDirection = SweepDirection.Clockwise };
        private readonly ArcSegment _a2 = new() { SweepDirection = SweepDirection.Clockwise };
        private readonly ArcSegment _a3 = new() { SweepDirection = SweepDirection.Clockwise };
        private readonly ArcSegment _a4 = new() { SweepDirection = SweepDirection.Clockwise };

        public RoundRect()
        {
            _figure.Segments.Add(_l1);
            _figure.Segments.Add(_a1);
            _figure.Segments.Add(_l2);
            _figure.Segments.Add(_a2);
            _figure.Segments.Add(_l3);
            _figure.Segments.Add(_a3);
            _figure.Segments.Add(_l4);
            _figure.Segments.Add(_a4);
            Geometry.Figures.Add(_figure);
        }

        public PathGeometry Geometry { get; } = new();

        public void Set(Rect r, double rx, double ry)
        {
            var size = new Size(rx, ry);

            _figure.StartPoint = new Point(r.Left + rx, r.Top);
            _l1.Point = new Point(r.Right - rx, r.Top);
            _a1.Point = new Point(r.Right, r.Top + ry);
            _a1.Size = size;
            _l2.Point = new Point(r.Right, r.Bottom - ry);
            _a2.Point = new Point(r.Right - rx, r.Bottom);
            _a2.Size = size;
            _l3.Point = new Point(r.Left + rx, r.Bottom);
            _a3.Point = new Point(r.Left, r.Bottom - ry);
            _a3.Size = size;
            _l4.Point = new Point(r.Left, r.Top + ry);
            _a4.Point = new Point(r.Left + rx, r.Top);
            _a4.Size = size;
        }
    }
}
