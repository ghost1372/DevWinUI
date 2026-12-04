using System.Collections.Specialized;
using System.ComponentModel;
using Microsoft.UI.Xaml.Shapes;

namespace DevWinUI;

[TemplatePart(Name = HeaderPanelName, Type = typeof(StackPanel))]
[TemplatePart(Name = ScrollerName, Type = typeof(ScrollViewer))]
[TemplatePart(Name = SurfaceName, Type = typeof(Canvas))]
[TemplatePart(Name = PlayheadLineName, Type = typeof(FrameworkElement))]
[TemplatePart(Name = PlayheadHandleName, Type = typeof(FrameworkElement))]
[TemplatePart(Name = MarqueeName, Type = typeof(FrameworkElement))]
[TemplatePart(Name = SnapGuideName, Type = typeof(FrameworkElement))]
[TemplatePart(Name = WorkAreaStartName, Type = typeof(FrameworkElement))]
[TemplatePart(Name = WorkAreaEndName, Type = typeof(FrameworkElement))]
[TemplatePart(Name = WorkAreaShadeStartName, Type = typeof(FrameworkElement))]
[TemplatePart(Name = WorkAreaShadeEndName, Type = typeof(FrameworkElement))]
public sealed partial class KeyframeTimeline : Control
{
    public const double MinimumPixelsPerSecond = 20;
    public const double MaximumPixelsPerSecond = 600;

    private const string HeaderPanelName = "PART_HeaderPanel";
    private const string ScrollerName = "PART_Scroller";
    private const string SurfaceName = "PART_Surface";
    private const string PlayheadLineName = "PART_PlayheadLine";
    private const string PlayheadHandleName = "PART_PlayheadHandle";
    private const string MarqueeName = "PART_Marquee";
    private const string SnapGuideName = "PART_SnapGuide";
    private const string WorkAreaStartName = "PART_WorkAreaStart";
    private const string WorkAreaEndName = "PART_WorkAreaEnd";
    private const string WorkAreaShadeStartName = "PART_WorkAreaShadeStart";
    private const string WorkAreaShadeEndName = "PART_WorkAreaShadeEnd";

    private const double MinimumDuration = 0.1;
    private const double MinimumWorkAreaSpan = 0.01;
    private const double DefaultRulerHeight = 32;
    private const double DefaultTrackHeight = 40;
    private const double DefaultGroupHeight = 32;
    private const double DefaultHeaderWidth = 220;
    private const double MinimumRowHeight = 24;
    private const double MinimumHeaderWidth = 100;
    private const double SpanHeight = 6;
    private const double SummarySize = 8;
    private const double LeftPad = 14;
    private const double RightPad = 56;
    private const double KeyframeSize = 16;
    private const double MinimumMajorTickSpacing = 64;
    private const double DefaultViewportWidth = 1200;
    private const double ZoomFactor = 1.15;
    private const double TimeEpsilon = 1e-6;
    private const double MaximumFrameDelta = 0.25;

    private static readonly (double Major, double Minor)[] TickSteps =
    [
        (0.1, 0.02),
        (0.5, 0.1),
        (1, 0.2),
        (2, 0.5),
        (5, 1),
        (10, 2),
        (30, 5),
        (60, 10),
    ];

    private static readonly (int Major, int Minor)[] FrameTickSteps =
    [
        (1, 1),
        (2, 1),
        (5, 1),
        (10, 2),
        (20, 5),
        (50, 10),
        (100, 20),
        (200, 50),
        (500, 100),
        (1000, 200),
        (2000, 500),
        (5000, 1000),
        (10000, 2000),
    ];

    private readonly Dictionary<KeyframeTimelineKeyframe, KeyframeTimelineKeyframeThumb> _thumbs = [];
    private readonly List<KeyframeTimelineTrack> _watchedTracks = [];
    private readonly List<Rectangle> _stretchRects = [];

    private StackPanel? _headerPanel;
    private ScrollViewer? _scroller;
    private Canvas? _surface;
    private Canvas? _rulerLayer;
    private FrameworkElement? _playheadLine;
    private FrameworkElement? _playheadHandle;
    private FrameworkElement? _marquee;
    private FrameworkElement? _snapGuide;
    private FrameworkElement? _workAreaStartMarker;
    private FrameworkElement? _workAreaEndMarker;
    private FrameworkElement? _workAreaStartShade;
    private FrameworkElement? _workAreaEndShade;
    private bool _isLoaded;
    private bool _needsRebuild;
    private bool _isRendering;
    private int _rebuildSuspended;
    private TimeSpan? _lastRenderingTime;
    private double _rulerFrom;
    private double _rulerTo;

    public KeyframeTimeline()
    {
        DefaultStyleKey = typeof(KeyframeTimeline);

        SelectedKeyframes = new ReadOnlyObservableCollection<KeyframeTimelineKeyframe>(_selected);

        Tracks.CollectionChanged += OnTracksChanged;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        IsEnabledChanged += OnIsEnabledChanged;
    }

    public ObservableCollection<KeyframeTimelineTrack> Tracks { get; } = [];
    public double EffectiveSnapInterval => TimeFormat == KeyframeTimelineTimeFormat.Seconds ? SnapInterval : 1 / FramesPerSecond;

    public event TypedEventHandler<KeyframeTimeline, double>? PositionChanged;

    public event TypedEventHandler<KeyframeTimeline, EventArgs>? WorkAreaChanged;

    public event TypedEventHandler<KeyframeTimeline, KeyframeTimelineMovingEventArgs>? KeyframeMoving;

    public event TypedEventHandler<KeyframeTimeline, KeyframeTimelineMovedEventArgs>? KeyframeMoved;

    public event TypedEventHandler<KeyframeTimeline, KeyframeTimelineKeyframesMovedEventArgs>? KeyframesMoved;

    public event TypedEventHandler<KeyframeTimeline, KeyframeTimelineEventArgs>? KeyframeAdded;

    public event TypedEventHandler<KeyframeTimeline, KeyframeTimelineKeyframesEventArgs>? KeyframesAdded;

    public event TypedEventHandler<KeyframeTimeline, KeyframeTimelineEventArgs>? KeyframeRemoved;

    public event TypedEventHandler<KeyframeTimeline, KeyframeTimelineKeyframesEventArgs>? KeyframesRemoved;

    public event TypedEventHandler<KeyframeTimeline, KeyframeTimelineEasingChangedEventArgs>? KeyframesEasingChanged;

    public void Play() => IsPlaying = true;

    public void Pause() => IsPlaying = false;

    public void Stop()
    {
        IsPlaying = false;
        Position = WorkAreaStart;
    }

    public KeyframeTimelineKeyframe AddKeyframe(KeyframeTimelineTrack track, double time) => AddKeyframeCore(track, time, null);

    public KeyframeTimelineKeyframe AddKeyframe(KeyframeTimelineTrack track, double time, double value) => AddKeyframeCore(track, time, value);

    public bool RemoveKeyframe(KeyframeTimelineKeyframe keyframe)
    {
        ArgumentNullException.ThrowIfNull(keyframe);
        return RemoveKeyframes((KeyframeTimelineKeyframe[])[keyframe]) > 0;
    }

    public bool RemoveSelectedKeyframe() => RemoveSelectedKeyframes() > 0;

    public int RemoveSelectedKeyframes() => RemoveKeyframes(_selected);

    public int RemoveKeyframes(IEnumerable<KeyframeTimelineKeyframe> keyframes)
    {
        ArgumentNullException.ThrowIfNull(keyframes);

        var removed = new List<KeyframeTimelineEventArgs>();

        foreach (var keyframe in keyframes.Distinct().ToList())
        {
            var track = FindTrack(keyframe);
            if (track is not null)
            {
                removed.Add(new KeyframeTimelineEventArgs(keyframe, track));
            }
        }

        if (removed.Count == 0)
        {
            return 0;
        }

        FinishDrag();

        var removedSet = removed.Select(item => item.Keyframe).ToHashSet();
        SetSelection([.. _selected.Where(keyframe => !removedSet.Contains(keyframe))], _primary);

        _rebuildSuspended++;

        try
        {
            foreach (var item in removed)
            {
                item.Track.Keyframes.Remove(item.Keyframe);
            }
        }
        finally
        {
            ResumeRebuild();
        }

        foreach (var item in removed)
        {
            KeyframeRemoved?.Invoke(this, item);
        }

        KeyframesRemoved?.Invoke(this, new KeyframeTimelineKeyframesEventArgs(removed));
        return removed.Count;
    }

    public KeyframeTimelineTrack? FindTrack(KeyframeTimelineKeyframe keyframe) =>
        Tracks.FirstOrDefault(track => track.Keyframes.Contains(keyframe));

    public void ZoomToFit()
    {
        if (_scroller is null || _scroller.ActualWidth <= 0)
        {
            return;
        }

        PixelsPerSecond = (_scroller.ActualWidth - LeftPad - RightPad) / Duration;
        _scroller.ChangeView(0, null, null, true);
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        DetachTemplate();

        _headerPanel = GetTemplateChild(HeaderPanelName) as StackPanel;
        _scroller = GetTemplateChild(ScrollerName) as ScrollViewer;
        _surface = GetTemplateChild(SurfaceName) as Canvas;
        _playheadLine = GetTemplateChild(PlayheadLineName) as FrameworkElement;
        _playheadHandle = GetTemplateChild(PlayheadHandleName) as FrameworkElement;
        _marquee = GetTemplateChild(MarqueeName) as FrameworkElement;
        _snapGuide = GetTemplateChild(SnapGuideName) as FrameworkElement;
        _workAreaStartMarker = GetTemplateChild(WorkAreaStartName) as FrameworkElement;
        _workAreaEndMarker = GetTemplateChild(WorkAreaEndName) as FrameworkElement;
        _workAreaStartShade = GetTemplateChild(WorkAreaShadeStartName) as FrameworkElement;
        _workAreaEndShade = GetTemplateChild(WorkAreaShadeEndName) as FrameworkElement;

        if (_scroller is not null)
        {
            _scroller.ViewChanged += Scroller_ViewChanged;
            _scroller.SizeChanged += Scroller_SizeChanged;
        }

        if (_surface is not null)
        {
            _surface.PointerPressed += Surface_PointerPressed;
            _surface.PointerMoved += Surface_PointerMoved;
            _surface.PointerReleased += Surface_PointerReleased;
            _surface.PointerCaptureLost += Surface_PointerCaptureLost;
            _surface.PointerWheelChanged += Surface_PointerWheelChanged;
            _surface.DoubleTapped += Surface_DoubleTapped;
        }

        UpdateVisualState(false);
        Rebuild(true);
    }

    private static void OnDurationChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (KeyframeTimeline)d;
        var duration = control.Duration;

        if (double.IsNaN(duration) || double.IsInfinity(duration) || duration < MinimumDuration)
        {
            control.Duration = MinimumDuration;
            return;
        }

        var oldDuration = e.OldValue is double previous ? previous : duration;

        if (control.Position > duration)
        {
            control.Position = duration;
        }

        if (Math.Abs(control.WorkAreaEnd - oldDuration) < TimeEpsilon || control.WorkAreaEnd > duration)
        {
            control.WorkAreaEnd = duration;
        }

        if (control.WorkAreaStart > control.WorkAreaEnd - MinimumWorkAreaSpan)
        {
            control.WorkAreaStart = Math.Max(0, control.WorkAreaEnd - MinimumWorkAreaSpan);
        }

        control.Rebuild();
    }

    private static void OnPositionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (KeyframeTimeline)d;
        var position = control.Position;
        var clamped = double.IsNaN(position) ? 0 : Math.Clamp(position, 0, control.Duration);

        if (clamped != position)
        {
            control.Position = clamped;
            return;
        }

        control.UpdatePlayhead();

        if (control.FollowPlayhead && control._mode != InteractionMode.Scrubbing)
        {
            control.EnsurePlayheadVisible();
        }

        control.NotifyPositionAutomation((double)e.OldValue, position);
        control.PositionChanged?.Invoke(control, position);
    }

    private static void OnPixelsPerSecondChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (KeyframeTimeline)d;
        var value = control.PixelsPerSecond;
        var clamped = double.IsNaN(value) ? 100 : Math.Clamp(value, MinimumPixelsPerSecond, MaximumPixelsPerSecond);

        if (clamped != value)
        {
            control.PixelsPerSecond = clamped;
            return;
        }

        control.Relayout();
    }

    private static void OnTimeFormatChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((KeyframeTimeline)d).UpdateRuler(true);
    }

    private static void OnFramesPerSecondChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (KeyframeTimeline)d;
        var value = control.FramesPerSecond;
        var clamped = double.IsNaN(value) || double.IsInfinity(value) ? 30 : Math.Clamp(value, 1, 1000);

        if (clamped != value)
        {
            control.FramesPerSecond = clamped;
            return;
        }

        control.UpdateRuler(true);
    }

    private static void OnIsPlayingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (KeyframeTimeline)d;

        if (control.IsPlaying)
        {
            var start = control.WorkAreaStart;
            var end = control.WorkAreaEnd;

            if (control.PlaybackRate >= 0 && (control.Position >= end || control.Position < start))
            {
                control.Position = start;
            }
            else if (control.PlaybackRate < 0 && (control.Position <= start || control.Position > end))
            {
                control.Position = end;
            }
        }

        control.UpdateRenderingSubscription();
    }

    private static void OnPlaybackRateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (KeyframeTimeline)d;
        var rate = control.PlaybackRate;

        if (double.IsNaN(rate) || double.IsInfinity(rate))
        {
            control.PlaybackRate = 1;
        }
    }

    private static double ClampSize(double value, double fallback, double minimum) =>
        double.IsNaN(value) || double.IsInfinity(value) ? fallback : Math.Max(minimum, value);

    private static void OnTrackHeightChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (KeyframeTimeline)d;
        var value = control.TrackHeight;
        var clamped = ClampSize(value, DefaultTrackHeight, MinimumRowHeight);

        if (clamped != value)
        {
            control.TrackHeight = clamped;
            return;
        }

        control.Rebuild(true);
    }

    private static void OnGroupHeightChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (KeyframeTimeline)d;
        var value = control.GroupHeight;
        var clamped = ClampSize(value, DefaultGroupHeight, MinimumRowHeight);

        if (clamped != value)
        {
            control.GroupHeight = clamped;
            return;
        }

        control.Rebuild(true);
    }

    private static void OnRulerHeightChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (KeyframeTimeline)d;
        var value = control.RulerHeight;
        var clamped = ClampSize(value, DefaultRulerHeight, MinimumRowHeight);

        if (clamped != value)
        {
            control.RulerHeight = clamped;
            return;
        }

        control.Rebuild(true);
    }

    private static void OnHeaderWidthChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (KeyframeTimeline)d;
        var value = control.HeaderWidth;
        var clamped = ClampSize(value, DefaultHeaderWidth, MinimumHeaderWidth);

        if (clamped != value)
        {
            control.HeaderWidth = clamped;
        }
    }

    private double ContentWidth => LeftPad + RightPad + Duration * PixelsPerSecond;

    private double XAt(double time) => LeftPad + time * PixelsPerSecond;

    private double TimeAt(double x) => (x - LeftPad) / PixelsPerSecond;

    private double Snap(double time)
    {
        var interval = EffectiveSnapInterval;

        if (interval > 0)
        {
            time = Math.Round(time / interval) * interval;
        }

        return Math.Clamp(Math.Round(time, 6), 0, Duration);
    }

    private KeyframeTimelineTrack? GetTrack(KeyframeTimelineKeyframe keyframe) =>
        _thumbs.TryGetValue(keyframe, out var thumb) ? thumb.Track : FindTrack(keyframe);

    private KeyframeTimelineKeyframe AddKeyframeCore(KeyframeTimelineTrack track, double time, double? value)
    {
        ArgumentNullException.ThrowIfNull(track);

        time = Snap(time);

        var existing = track.GetKeyframeAt(time);
        if (existing is not null)
        {
            if (value is { } newValue)
            {
                existing.Value = newValue;
            }

            SelectedKeyframe = existing;
            return existing;
        }

        var keyframe = new KeyframeTimelineKeyframe(time, value ?? track.EvaluateCurve(time), DefaultEasing);
        track.Keyframes.Add(keyframe);
        SelectedKeyframe = keyframe;

        var args = new KeyframeTimelineEventArgs(keyframe, track);
        KeyframeAdded?.Invoke(this, args);
        List<KeyframeTimelineEventArgs> added = [args];
        KeyframesAdded?.Invoke(this, new KeyframeTimelineKeyframesEventArgs(added));
        return keyframe;
    }

    private void ResumeRebuild()
    {
        if (--_rebuildSuspended == 0 && _needsRebuild)
        {
            Rebuild();
        }
    }

    private void UpdateRenderingSubscription()
    {
        var shouldRender = IsPlaying && _isLoaded;
        if (shouldRender == _isRendering)
        {
            return;
        }

        _isRendering = shouldRender;
        _lastRenderingTime = null;

        if (shouldRender)
        {
            CompositionTarget.Rendering += OnRendering;
        }
        else
        {
            CompositionTarget.Rendering -= OnRendering;
        }
    }

    private void OnRendering(object? sender, object e)
    {
        if (e is not RenderingEventArgs args)
        {
            return;
        }

        var now = args.RenderingTime;
        var last = _lastRenderingTime;
        _lastRenderingTime = now;

        if (last is null || _mode == InteractionMode.Scrubbing)
        {
            return;
        }

        var elapsed = (now - last.Value).TotalSeconds;
        if (elapsed <= 0)
        {
            return;
        }

        Advance(Math.Min(elapsed, MaximumFrameDelta) * PlaybackRate);
    }

    private void Advance(double delta)
    {
        if (delta == 0)
        {
            return;
        }

        var start = WorkAreaStart;
        var end = WorkAreaEnd;
        var next = Position + delta;

        if ((delta > 0 && next < start) || (delta < 0 && next >= end))
        {
            Position = next;
            return;
        }

        if (next >= start && next < end)
        {
            Position = next;
            return;
        }

        if (IsLooping && end > start)
        {
            var span = end - start;
            Position = start + (next - start) - span * Math.Floor((next - start) / span);
            return;
        }

        Position = delta > 0 ? end : start;
        IsPlaying = false;
    }

    private void Bind(DependencyObject target, DependencyProperty property, string path)
    {
        BindingOperations.SetBinding(target, property, new Binding
        {
            Source = this,
            Path = new PropertyPath(path),
            Mode = BindingMode.OneWay,
        });
    }

    private void UpdateVisualState(bool useTransitions)
    {
        VisualStateManager.GoToState(this, IsEnabled ? "Normal" : "Disabled", useTransitions);
    }

    private void DetachTemplate()
    {
        if (_scroller is not null)
        {
            _scroller.ViewChanged -= Scroller_ViewChanged;
            _scroller.SizeChanged -= Scroller_SizeChanged;
        }

        if (_surface is not null)
        {
            _surface.PointerPressed -= Surface_PointerPressed;
            _surface.PointerMoved -= Surface_PointerMoved;
            _surface.PointerReleased -= Surface_PointerReleased;
            _surface.PointerCaptureLost -= Surface_PointerCaptureLost;
            _surface.PointerWheelChanged -= Surface_PointerWheelChanged;
            _surface.DoubleTapped -= Surface_DoubleTapped;
        }
    }

    private void DetachModel()
    {
        foreach (var keyframe in _thumbs.Keys)
        {
            keyframe.PropertyChanged -= OnKeyframePropertyChanged;
        }

        foreach (var track in _watchedTracks)
        {
            track.Keyframes.CollectionChanged -= OnKeyframesChanged;
            track.PropertyChanged -= OnTrackPropertyChanged;
        }

        foreach (var group in _watchedGroups)
        {
            group.PropertyChanged -= OnGroupPropertyChanged;
        }

        _watchedTracks.Clear();
        _watchedGroups.Clear();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _isLoaded = true;
        UpdateRenderingSubscription();

        if (_needsRebuild)
        {
            Rebuild();
        }
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _isLoaded = false;
        UpdateRenderingSubscription();
        _needsRebuild = true;
        CancelInteraction();
        DetachModel();
    }

    private void OnIsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (!IsEnabled)
        {
            CancelInteraction();
        }

        UpdateVisualState(true);
    }

    private void OnTracksChanged(object? sender, NotifyCollectionChangedEventArgs e) => Rebuild(true);

    private void OnKeyframesChanged(object? sender, NotifyCollectionChangedEventArgs e) => Rebuild();

    private void OnTrackPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(KeyframeTimelineTrack.Group):
                QueueRebuild(true);
                break;
            case nameof(KeyframeTimelineTrack.IsVisible):
            case nameof(KeyframeTimelineTrack.IsLocked):
                QueueRebuild(false);
                break;
        }
    }

    private void OnGroupPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(KeyframeTimelineTrackGroup.IsExpanded))
        {
            QueueRebuild(true);
        }
    }

    private void OnKeyframePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is not KeyframeTimelineKeyframe keyframe || !_thumbs.TryGetValue(keyframe, out var thumb))
        {
            return;
        }

        Canvas.SetLeft(thumb, XAt(keyframe.Time) - KeyframeSize / 2);
        Canvas.SetZIndex(thumb, keyframe.IsSelected ? 5 : 1);
        thumb.IsSelected = keyframe.IsSelected;
        thumb.Easing = keyframe.Easing;

        if (e.PropertyName is null or nameof(KeyframeTimelineKeyframe.Time))
        {
            UpdateSpans(thumb.Track);
        }
    }

    private void EnsurePlayheadVisible()
    {
        var scroller = _scroller;
        if (scroller is null || scroller.ViewportWidth <= 0)
        {
            return;
        }

        var x = XAt(Position);
        var left = scroller.HorizontalOffset;
        var right = left + scroller.ViewportWidth;

        if (x < left || x > right)
        {
            scroller.ChangeView(Math.Max(0, x - scroller.ViewportWidth * 0.1), null, null, true);
        }
    }

    private void EnsureKeyframeVisible(KeyframeTimelineKeyframe keyframe)
    {
        const double margin = 24;

        var scroller = _scroller;
        if (scroller is null || scroller.ViewportWidth <= 0)
        {
            return;
        }

        var x = XAt(keyframe.Time);
        var left = scroller.HorizontalOffset;
        var right = left + scroller.ViewportWidth;

        if (x - margin < left)
        {
            scroller.ChangeView(Math.Max(0, x - margin), null, null, true);
        }
        else if (x + margin > right)
        {
            scroller.ChangeView(x + margin - scroller.ViewportWidth, null, null, true);
        }
    }

    private void Scroller_ViewChanged(object? sender, ScrollViewerViewChangedEventArgs e)
    {
        UpdateRuler(false);

        if (_mode != InteractionMode.None)
        {
            ApplyPointer();
        }
    }

    private void Scroller_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        UpdateSurfaceWidth();
        UpdateRuler(false);
    }
}
