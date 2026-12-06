using Microsoft.UI.Xaml.Input;
using System.Diagnostics;
using Windows.System;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace DevWinUI;

[TemplatePart(Name = PartRoot, Type = typeof(FrameworkElement))]
[TemplatePart(Name = PartDim, Type = typeof(Path))]
[TemplatePart(Name = PartBlocker, Type = typeof(Path))]
[TemplatePart(Name = PartEffectRoot, Type = typeof(FrameworkElement))]
[TemplatePart(Name = PartOutline, Type = typeof(Path))]
[TemplatePart(Name = PartAnts, Type = typeof(Path))]
[TemplatePart(Name = PartFlash, Type = typeof(Path))]
[TemplatePart(Name = PartHalo, Type = typeof(Path))]
[TemplatePart(Name = PartOuterAnts, Type = typeof(Path))]
[TemplatePart(Name = PartInnerRipple, Type = typeof(Path))]
[TemplatePart(Name = PartMiddleRipple, Type = typeof(Path))]
[TemplatePart(Name = PartOuterRipple, Type = typeof(Path))]
[TemplatePart(Name = PartCallout, Type = typeof(ContentPresenter))]
public sealed partial class SpotlightOverlay : Control
{
    private const string PartRoot = "PART_Root";
    private const string PartDim = "PART_Dim";
    private const string PartBlocker = "PART_Blocker";
    private const string PartEffectRoot = "PART_EffectRoot";
    private const string PartOutline = "PART_OutlinePath";
    private const string PartAnts = "PART_AntsPath";
    private const string PartFlash = "PART_FlashPath";
    private const string PartHalo = "PART_HaloPath";
    private const string PartOuterAnts = "PART_OuterAntsPath";
    private const string PartInnerRipple = "PART_InnerRipplePath";
    private const string PartMiddleRipple = "PART_MiddleRipplePath";
    private const string PartOuterRipple = "PART_OuterRipplePath";
    private const string PartCallout = "PART_Callout";
    private const string OpenStatesGroup = "OpenStates";
    private const string OpenState = "Open";
    private const string ClosedState = "Closed";
    private const string NoTargetState = "NoTarget";
    private const string BlockingState = "Blocking";
    private const string InteractiveState = "Interactive";
    private const double HaloOffset = 6;
    private const double InnerRippleOffset = 5;
    private const double MiddleRippleOffset = 11;
    private const double OuterRippleOffset = 17;
    private const double StarInnerRatio = 0.45;
    private const double CalloutMargin = 12;
    private const double CalloutFollowSpeed = 14;

    private readonly GeometryGroup _group = new() { FillRule = FillRule.EvenOdd };
    private readonly RectangleGeometry _outer = new();
    private readonly ShapeCut _dimCut = new();
    private readonly ShapeCut _blockCut = new();
    private readonly List<(Path Path, double Offset, ShapeCut Cut)> _effects = [];
    private readonly Stopwatch _clock = new();
    private readonly Stopwatch _life = new();

    private FrameworkElement? _root;
    private Path? _dim;
    private Path? _blocker;
    private ContentPresenter? _callout;
    private VisualStateGroup? _openGroup;
    private Rect _cur;
    private Rect _from;
    private Rect _tgt;
    private double _morph;
    private double _fromMorph;
    private double _toMorph;
    private double _radius;
    private double _fromRadius;
    private double _toRadius;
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

    public event EventHandler? Dismissed;

    public event EventHandler? Opened;

    public event EventHandler? Closed;

    public event EventHandler? StepChanged;

    public event EventHandler? Finished;

    public List<SpotlightOverlayStep> Steps { get; } = [];

    public int StepIndex { get; private set; } = -1;

    public int StepCount
    {
        get { return Steps.Count; }
    }

    public SpotlightOverlayStep? CurrentStep { get; private set; }

    public bool CanGoBack
    {
        get { return CurrentStep != null && StepIndex > 0; }
    }

    public bool IsLastStep
    {
        get { return CurrentStep != null && StepIndex == Steps.Count - 1; }
    }

    private SpotlightOverlayShape EffectiveShape
    {
        get { return CurrentStep?.Shape ?? CutoutShape; }
    }

    private Thickness EffectivePadding
    {
        get { return CurrentStep?.Padding ?? CutoutPadding; }
    }

    private double EffectiveRadius
    {
        get
        {
            if (EffectiveShape == SpotlightOverlayShape.Rectangle)
            {
                return 0;
            }

            return CurrentStep?.CornerRadius ?? CutoutCornerRadius;
        }
    }

    private double EffectiveMorph
    {
        get { return EffectiveShape is SpotlightOverlayShape.Ellipse or SpotlightOverlayShape.Circle ? 1 : 0; }
    }

    private SpotlightOverlayPlacement EffectivePlacement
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

    private static void OnAnimationChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((SpotlightOverlay)d).UpdateAnimationState();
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
        if (!_animating)
        {
            _toMorph = EffectiveMorph;
            _toRadius = EffectiveRadius;
            _morph = _toMorph;
            _radius = _toRadius;
        }

        UpdateGeometry();
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        Detach();

        _root = GetTemplateChild(PartRoot) as FrameworkElement;
        _dim = GetTemplateChild(PartDim) as Path;
        _blocker = GetTemplateChild(PartBlocker) as Path;
        _callout = GetTemplateChild(PartCallout) as ContentPresenter;
        _openGroup = _root == null
            ? null
            : VisualStateManager.GetVisualStateGroups(_root).FirstOrDefault(group => group.Name == OpenStatesGroup);

        _effects.Clear();
        AddEffect(PartOutline, 0);
        AddEffect(PartAnts, 0);
        AddEffect(PartFlash, 0);
        AddEffect(PartHalo, HaloOffset);
        AddEffect(PartOuterAnts, HaloOffset);
        AddEffect(PartInnerRipple, InnerRippleOffset);
        AddEffect(PartMiddleRipple, MiddleRippleOffset);
        AddEffect(PartOuterRipple, OuterRippleOffset);

        _dim?.Data = _group;

        _blocker?.Data = _blockCut.Geometry;

        Attach();

        _appliedTargetState = null;
        GoToOpenState(false);
        UpdateAnimationState();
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

            case VirtualKey.Right when NavigateWithArrowKeys && CurrentStep != null && e.OriginalSource is not Microsoft.UI.Xaml.Controls.TextBox:
                e.Handled = true;
                Next();
                break;

            case VirtualKey.Left when NavigateWithArrowKeys && CurrentStep != null && e.OriginalSource is not Microsoft.UI.Xaml.Controls.TextBox:
                e.Handled = true;
                Previous();
                break;
        }
    }

    private void AddEffect(string name, double offset)
    {
        if (GetTemplateChild(name) is Path path)
        {
            var cut = new ShapeCut();
            path.Data = cut.Geometry;
            _effects.Add((path, offset, cut));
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

        UpdateAnimationState();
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

        if (IsOpen && IsLightDismissEnabled)
        {
            IsOpen = false;
            Dismissed?.Invoke(this, EventArgs.Empty);
        }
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

    private void UpdateTargetState()
    {
        var state = !_hasRect ? NoTargetState : IsTargetInteractive ? InteractiveState : BlockingState;
        if (state == _appliedTargetState)
        {
            return;
        }

        _appliedTargetState = state;
        VisualStateManager.GoToState(this, state, false);
    }

    private void UpdateAnimationState()
    {
        VisualStateManager.GoToState(this, "NoneBorder", false);
        VisualStateManager.GoToState(this, "NoneExtra", false);

        if (!IsOpen || !IsLoaded || Target == null)
        {
            return;
        }

        if (AnimationLayer != SpotlightOverlayAnimationLayer.Extra)
        {
            VisualStateManager.GoToState(this, $"{TargetAnimation}Border", false);
        }

        if (AnimationLayer != SpotlightOverlayAnimationLayer.MainBorder)
        {
            VisualStateManager.GoToState(this, $"{TargetAnimation}Extra", false);
        }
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
        _toMorph = EffectiveMorph;
        _toRadius = EffectiveRadius;

        UpdateAnimationState();

        if (!IsOpen)
        {
            _morph = _toMorph;
            _radius = _toRadius;
            return;
        }

        RequestBringIntoView();

        if (_hasRect && AnimationDuration > TimeSpan.Zero && TryGetTargetRect(out var rect))
        {
            _from = _cur;
            _fromMorph = _morph;
            _fromRadius = _radius;
            _tgt = rect;
            _clock.Restart();
            _animating = true;
        }
        else
        {
            _animating = false;
            _morph = _toMorph;
            _radius = _toRadius;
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
            _toMorph = EffectiveMorph;
            _toRadius = EffectiveRadius;
            _morph = _toMorph;
            _radius = _toRadius;

            if (_previousFocus == null && XamlRoot != null)
            {
                _previousFocus = FocusManager.GetFocusedElement(XamlRoot) as Control;
            }

            Visibility = Visibility.Visible;
            UpdateGeometry();
            StartFrames();
            GoToOpenState(UseTransitions);
            UpdateAnimationState();
            RequestBringIntoView();
            DispatcherQueue.TryEnqueue(FocusCallout);
            Opened?.Invoke(this, EventArgs.Empty);
        }
        else
        {
            _closing = true;
            UpdateAnimationState();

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
            _radius = _fromRadius + (_toRadius - _fromRadius) * eased;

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
            _radius = _toRadius;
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

            if (EffectiveShape == SpotlightOverlayShape.Circle)
            {
                var side = Math.Max(rect.Width, rect.Height);
                rect = new Rect(rect.X + (rect.Width - side) / 2, rect.Y + (rect.Height - side) / 2, side, side);
            }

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

        var shape = EffectiveShape;
        var rect = _hasRect ? _cur : new Rect(0, 0, 0, 0);

        SetCut(_dimCut, rect, 0, shape);
        SetCut(_blockCut, rect, 0, shape);

        if (_hasRect)
        {
            foreach (var (_, offset, cut) in _effects)
            {
                SetCut(cut, rect, offset, shape);
            }
        }

        UpdateTargetState();
        PlaceCallout();
    }

    private void SetCut(ShapeCut cut, Rect rect, double offset, SpotlightOverlayShape shape)
    {
        var area = new Rect(rect.X - offset, rect.Y - offset, rect.Width + offset * 2, rect.Height + offset * 2);
        var radius = Math.Max(0, Math.Min(_radius + offset, Math.Min(area.Width, area.Height) / 2));
        var rx = radius + (area.Width / 2 - radius) * _morph;
        var ry = radius + (area.Height / 2 - radius) * _morph;

        cut.Set(area, shape, rx, ry);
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

        Point At(SpotlightOverlayPlacement side)
        {
            return side switch
            {
                SpotlightOverlayPlacement.Top => new Point(cx - size.Width / 2, rect.Y - gap - size.Height),
                SpotlightOverlayPlacement.Left => new Point(rect.X - gap - size.Width, cy - size.Height / 2),
                SpotlightOverlayPlacement.Right => new Point(rect.Right + gap, cy - size.Height / 2),
                _ => new Point(cx - size.Width / 2, rect.Bottom + gap)
            };
        }

        bool Fits(SpotlightOverlayPlacement side, Point p)
        {
            return side switch
            {
                SpotlightOverlayPlacement.Top => p.Y >= CalloutMargin,
                SpotlightOverlayPlacement.Left => p.X >= CalloutMargin,
                SpotlightOverlayPlacement.Right => p.X + size.Width <= w - CalloutMargin,
                _ => p.Y + size.Height <= h - CalloutMargin
            };
        }

        var order = EffectivePlacement switch
        {
            SpotlightOverlayPlacement.Top => [SpotlightOverlayPlacement.Top, SpotlightOverlayPlacement.Bottom, SpotlightOverlayPlacement.Right, SpotlightOverlayPlacement.Left],
            SpotlightOverlayPlacement.Left => [SpotlightOverlayPlacement.Left, SpotlightOverlayPlacement.Right, SpotlightOverlayPlacement.Bottom, SpotlightOverlayPlacement.Top],
            SpotlightOverlayPlacement.Right => [SpotlightOverlayPlacement.Right, SpotlightOverlayPlacement.Left, SpotlightOverlayPlacement.Bottom, SpotlightOverlayPlacement.Top],
            _ => new[] { SpotlightOverlayPlacement.Bottom, SpotlightOverlayPlacement.Top, SpotlightOverlayPlacement.Right, SpotlightOverlayPlacement.Left }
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

    private sealed partial class ShapeCut
    {
        private readonly PathFigure _round = new() { IsClosed = true, IsFilled = true };
        private readonly PathFigure _polygon = new() { IsClosed = true, IsFilled = true };
        private readonly LineSegment _l1 = new();
        private readonly LineSegment _l2 = new();
        private readonly LineSegment _l3 = new();
        private readonly LineSegment _l4 = new();
        private readonly ArcSegment _a1 = new() { SweepDirection = SweepDirection.Clockwise };
        private readonly ArcSegment _a2 = new() { SweepDirection = SweepDirection.Clockwise };
        private readonly ArcSegment _a3 = new() { SweepDirection = SweepDirection.Clockwise };
        private readonly ArcSegment _a4 = new() { SweepDirection = SweepDirection.Clockwise };
        private bool _isPolygon;
        private int _vertexCount;

        public ShapeCut()
        {
            _round.Segments.Add(_l1);
            _round.Segments.Add(_a1);
            _round.Segments.Add(_l2);
            _round.Segments.Add(_a2);
            _round.Segments.Add(_l3);
            _round.Segments.Add(_a3);
            _round.Segments.Add(_l4);
            _round.Segments.Add(_a4);
            Geometry.Figures.Add(_round);
        }

        public PathGeometry Geometry { get; } = new();

        public void Set(Rect rect, SpotlightOverlayShape shape, double rx, double ry)
        {
            if (shape is SpotlightOverlayShape.Diamond or SpotlightOverlayShape.Hexagon or SpotlightOverlayShape.Star)
            {
                SetPolygon(rect, shape);
                return;
            }

            if (_isPolygon)
            {
                _isPolygon = false;
                Geometry.Figures.Clear();
                Geometry.Figures.Add(_round);
            }

            SetRound(rect, rx, ry);
        }

        private void SetRound(Rect r, double rx, double ry)
        {
            var size = new Size(rx, ry);

            _round.StartPoint = new Point(r.Left + rx, r.Top);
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

        private void SetPolygon(Rect rect, SpotlightOverlayShape shape)
        {
            var isStar = shape == SpotlightOverlayShape.Star;
            var count = shape switch
            {
                SpotlightOverlayShape.Diamond => 4,
                SpotlightOverlayShape.Hexagon => 6,
                _ => 10
            };

            if (!_isPolygon || count != _vertexCount)
            {
                _isPolygon = true;
                _vertexCount = count;

                _polygon.Segments.Clear();
                for (var i = 1; i < count; i++)
                {
                    _polygon.Segments.Add(new LineSegment());
                }

                Geometry.Figures.Clear();
                Geometry.Figures.Add(_polygon);
            }

            var centerX = rect.X + rect.Width / 2;
            var centerY = rect.Y + rect.Height / 2;
            var radiusX = rect.Width / 2;
            var radiusY = rect.Height / 2;

            for (var i = 0; i < count; i++)
            {
                var angle = -Math.PI / 2 + i * 2 * Math.PI / count;
                var scale = isStar && i % 2 == 1 ? StarInnerRatio : 1;
                var point = new Point(centerX + radiusX * scale * Math.Cos(angle), centerY + radiusY * scale * Math.Sin(angle));

                if (i == 0)
                {
                    _polygon.StartPoint = point;
                }
                else
                {
                    ((LineSegment)_polygon.Segments[i - 1]).Point = point;
                }
            }
        }
    }
}
