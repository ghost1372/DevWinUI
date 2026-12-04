using Microsoft.UI.Dispatching;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Input;
using Windows.System;
using CoreVirtualKeyStates = Windows.UI.Core.CoreVirtualKeyStates;
using DispatcherQueueTimer = Microsoft.UI.Dispatching.DispatcherQueueTimer;

namespace DevWinUI;

public sealed partial class KeyframeTimeline
{
    private const double AutoScrollEdge = 48;
    private const double AutoScrollMaxStep = 24;
    private const double AutoScrollInterval = 16;
    private const double MarqueeThreshold = 4;

    private readonly Dictionary<KeyframeTimelineKeyframe, double> _dragStartTimes = [];

    private DispatcherQueueTimer? _autoScrollTimer;
    private InteractionMode _mode;
    private KeyframeTimelineKeyframe? _dragLead;
    private KeyframeTimelineKeyframe? _collapseTarget;
    private double _dragPointerOffset;
    private double[] _magnets = [];
    private double _pointerViewportX;
    private double _pointerSurfaceY;
    private Point _marqueeOrigin;
    private bool _marqueeActive;
    private bool _marqueeAdditive;
    private HashSet<KeyframeTimelineKeyframe> _marqueeBase = [];

    private enum InteractionMode
    {
        None,
        DraggingKeyframes,
        Scrubbing,
        Marquee,
        WorkArea,
    }

    private bool IsSurfaceMode =>
        _mode is InteractionMode.Scrubbing or InteractionMode.Marquee or InteractionMode.WorkArea;

    private static bool IsKeyDown(VirtualKey key) =>
        InputKeyboardSource.GetKeyStateForCurrentThread(key).HasFlag(CoreVirtualKeyStates.Down);

    private static bool IsSnapSuppressed() => IsKeyDown(VirtualKey.Shift) || IsKeyDown(VirtualKey.Menu);

    private static bool IsOccupied(KeyframeTimelineTrack track, double time, ICollection<KeyframeTimelineKeyframe> ignored)
    {
        foreach (var other in track.Keyframes)
        {
            if (!ignored.Contains(other) && Math.Abs(other.Time - time) < TimeEpsilon)
            {
                return true;
            }
        }

        return false;
    }

    private void BeginInteraction(InteractionMode mode)
    {
        _mode = mode;

        if (_autoScrollTimer is null)
        {
            _autoScrollTimer = DispatcherQueue.CreateTimer();
            _autoScrollTimer.Interval = TimeSpan.FromMilliseconds(AutoScrollInterval);
            _autoScrollTimer.IsRepeating = true;
            _autoScrollTimer.Tick += AutoScrollTimer_Tick;
        }

        _autoScrollTimer.Start();
    }

    private void EndInteraction()
    {
        _mode = InteractionMode.None;
        _marqueeActive = false;
        _autoScrollTimer?.Stop();

        VisualStateManager.GoToState(this, "SnapInactive", false);
        VisualStateManager.GoToState(this, "MarqueeInactive", false);
    }

    private void CancelInteraction()
    {
        if (_mode == InteractionMode.DraggingKeyframes)
        {
            FinishDrag();
        }
        else if (_mode != InteractionMode.None)
        {
            EndInteraction();
        }
    }

    private void UpdatePointer(PointerRoutedEventArgs e)
    {
        if (_surface is null || _scroller is null)
        {
            return;
        }

        _pointerViewportX = e.GetCurrentPoint(_scroller).Position.X;
        _pointerSurfaceY = e.GetCurrentPoint(_surface).Position.Y;
    }

    private void ApplyPointer()
    {
        if (_scroller is null)
        {
            return;
        }

        var x = _scroller.HorizontalOffset + _pointerViewportX;

        switch (_mode)
        {
            case InteractionMode.DraggingKeyframes:
                DragTo(x);
                break;
            case InteractionMode.Scrubbing:
                ScrubTo(x);
                break;
            case InteractionMode.Marquee:
                UpdateMarquee(x, _pointerSurfaceY);
                break;
            case InteractionMode.WorkArea:
                DragWorkAreaTo(x);
                break;
        }
    }

    private void AutoScrollTimer_Tick(DispatcherQueueTimer sender, object args)
    {
        if (_mode == InteractionMode.None || _scroller is null)
        {
            sender.Stop();
            return;
        }

        var viewport = _scroller.ViewportWidth;
        if (viewport <= 0)
        {
            return;
        }

        var leftDepth = AutoScrollEdge - _pointerViewportX;
        var rightDepth = _pointerViewportX - (viewport - AutoScrollEdge);
        var step = 0.0;

        if (leftDepth > 0)
        {
            step = -Math.Min(leftDepth, AutoScrollEdge) / AutoScrollEdge * AutoScrollMaxStep;
        }
        else if (rightDepth > 0)
        {
            step = Math.Min(rightDepth, AutoScrollEdge) / AutoScrollEdge * AutoScrollMaxStep;
        }

        if (step == 0)
        {
            return;
        }

        var target = Math.Clamp(_scroller.HorizontalOffset + step, 0, _scroller.ScrollableWidth);
        if (Math.Abs(target - _scroller.HorizontalOffset) >= 0.5)
        {
            _scroller.ChangeView(target, null, null, true);
        }
    }

    private double[] BuildMagnets(ICollection<KeyframeTimelineKeyframe>? ignored) =>
        [.. Tracks
            .Where(IsDisplayed)
            .SelectMany(track => track.Keyframes)
            .Where(keyframe => ignored is null || !ignored.Contains(keyframe))
            .Select(keyframe => keyframe.Time)
            .Distinct()
            .OrderBy(time => time)];

    private bool TryFindMagnet(double time, double threshold, bool includePlayhead, out double target)
    {
        target = 0;
        var distance = double.MaxValue;

        if (SnapToKeyframes && _magnets.Length > 0)
        {
            var index = Array.BinarySearch(_magnets, time);
            if (index < 0)
            {
                index = ~index;
            }

            for (var i = Math.Max(0, index - 1); i <= Math.Min(_magnets.Length - 1, index); i++)
            {
                var candidate = Math.Abs(_magnets[i] - time);
                if (candidate < distance)
                {
                    distance = candidate;
                    target = _magnets[i];
                }
            }
        }

        if (includePlayhead && SnapToPlayhead)
        {
            var candidate = Math.Abs(Position - time);
            if (candidate < distance)
            {
                distance = candidate;
                target = Position;
            }
        }

        return distance <= threshold;
    }

    private void UpdateSnapGuide(double? time)
    {
        if (_snapGuide is null)
        {
            return;
        }

        if (time is { } value)
        {
            Canvas.SetLeft(_snapGuide, XAt(value) - _snapGuide.Width / 2);
            VisualStateManager.GoToState(this, "SnapActive", false);
        }
        else
        {
            VisualStateManager.GoToState(this, "SnapInactive", false);
        }
    }

    private (double Lower, double Upper) GetDeltaBounds(Dictionary<KeyframeTimelineKeyframe, double> starts)
    {
        var lower = -starts.Values.Min();
        var upper = Math.Max(lower, Duration - starts.Values.Max());
        return (lower, upper);
    }

    private double ResolveDragDelta(double rawDelta)
    {
        var (lower, upper) = GetDeltaBounds(_dragStartTimes);
        rawDelta = Math.Clamp(rawDelta, lower, upper);

        if (IsSnapSuppressed())
        {
            UpdateSnapGuide(null);
            return rawDelta;
        }

        var threshold = SnapThreshold / PixelsPerSecond;
        var bestDistance = double.MaxValue;
        var bestAdjustment = 0.0;
        double? guide = null;

        foreach (var start in _dragStartTimes.Values)
        {
            var candidate = start + rawDelta;

            if (!TryFindMagnet(candidate, threshold, true, out var target))
            {
                continue;
            }

            var distance = Math.Abs(target - candidate);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                bestAdjustment = target - candidate;
                guide = target;
            }
        }

        UpdateSnapGuide(guide);

        if (guide is not null)
        {
            return Math.Clamp(rawDelta + bestAdjustment, lower, upper);
        }

        if (EffectiveSnapInterval > 0 && _dragLead is not null)
        {
            var leadStart = _dragStartTimes[_dragLead];
            return Math.Clamp(Snap(leadStart + rawDelta) - leadStart, lower, upper);
        }

        return rawDelta;
    }

    private void DragTo(double surfaceX)
    {
        if (_dragLead is null || !_dragStartTimes.TryGetValue(_dragLead, out var leadStart))
        {
            return;
        }

        var rawTime = TimeAt(surfaceX) + _dragPointerOffset;
        MoveGroup(_dragStartTimes, ResolveDragDelta(rawTime - leadStart));
    }

    private void MoveGroup(Dictionary<KeyframeTimelineKeyframe, double> starts, double delta)
    {
        if (starts.Count == 0)
        {
            return;
        }

        var entries = new List<(KeyframeTimelineKeyframe Keyframe, double Start, KeyframeTimelineTrack Track)>(starts.Count);
        var isMoving = false;

        foreach (var (keyframe, start) in starts)
        {
            var track = GetTrack(keyframe);
            if (track is null)
            {
                return;
            }

            entries.Add((keyframe, start, track));
            isMoving |= Math.Abs(Math.Round(start + delta, 6) - keyframe.Time) >= TimeEpsilon;
        }

        if (!isMoving)
        {
            return;
        }

        var applied = delta;

        foreach (var (keyframe, start, track) in entries)
        {
            var proposed = Math.Clamp(Math.Round(start + delta, 6), 0, Duration);
            var args = new KeyframeTimelineMovingEventArgs(keyframe, track, keyframe.Time, proposed);
            KeyframeMoving?.Invoke(this, args);

            if (args.Cancel || double.IsNaN(args.NewTime))
            {
                return;
            }

            var resolved = args.NewTime - start;
            applied = delta > 0
                ? Math.Max(0, Math.Min(applied, resolved))
                : Math.Min(0, Math.Max(applied, resolved));
        }

        var targets = new List<(KeyframeTimelineKeyframe Keyframe, double Time)>(entries.Count);

        foreach (var (keyframe, start, track) in entries)
        {
            var time = Math.Clamp(Math.Round(start + applied, 6), 0, Duration);

            if (IsOccupied(track, time, starts.Keys))
            {
                return;
            }

            targets.Add((keyframe, time));
        }

        foreach (var (keyframe, time) in targets)
        {
            if (Math.Abs(keyframe.Time - time) >= TimeEpsilon)
            {
                keyframe.Time = time;
            }
        }
    }

    private bool CommitMoves(Dictionary<KeyframeTimelineKeyframe, double> starts)
    {
        var moves = new List<KeyframeTimelineMovedEventArgs>();

        foreach (var (keyframe, start) in starts)
        {
            if (Math.Abs(keyframe.Time - start) < TimeEpsilon)
            {
                continue;
            }

            var track = GetTrack(keyframe);
            if (track is not null)
            {
                moves.Add(new KeyframeTimelineMovedEventArgs(keyframe, track, start, keyframe.Time));
            }
        }

        if (moves.Count == 0)
        {
            return false;
        }

        foreach (var move in moves)
        {
            KeyframeMoved?.Invoke(this, move);
        }

        KeyframesMoved?.Invoke(this, new KeyframeTimelineKeyframesMovedEventArgs(moves));
        return true;
    }

    private void FinishDrag()
    {
        if (_mode != InteractionMode.DraggingKeyframes)
        {
            return;
        }

        var starts = new Dictionary<KeyframeTimelineKeyframe, double>(_dragStartTimes);
        var collapse = _collapseTarget;

        _collapseTarget = null;
        _dragStartTimes.Clear();
        _dragLead = null;
        EndInteraction();

        if (!CommitMoves(starts) && collapse is not null)
        {
            SetSelection([collapse], collapse);
        }
    }

    private double SnapTime(double time)
    {
        if (IsSnapSuppressed())
        {
            return Math.Clamp(Math.Round(time, 6), 0, Duration);
        }

        if (TryFindMagnet(time, SnapThreshold / PixelsPerSecond, false, out var target))
        {
            return Math.Clamp(target, 0, Duration);
        }

        return Snap(time);
    }

    private void ScrubTo(double surfaceX)
    {
        Position = SnapTime(TimeAt(surfaceX));
    }

    private void UpdateMarquee(double x, double y)
    {
        if (_surface is null || _marquee is null)
        {
            return;
        }

        var currentX = Math.Clamp(x, 0, _surface.Width);
        var currentY = Math.Clamp(y, RulerHeight, Math.Max(RulerHeight, _surface.Height));

        if (!_marqueeActive)
        {
            if (Math.Abs(currentX - _marqueeOrigin.X) < MarqueeThreshold && Math.Abs(currentY - _marqueeOrigin.Y) < MarqueeThreshold)
            {
                return;
            }

            _marqueeActive = true;
            VisualStateManager.GoToState(this, "MarqueeActive", false);
        }

        var left = Math.Min(_marqueeOrigin.X, currentX);
        var right = Math.Max(_marqueeOrigin.X, currentX);
        var top = Math.Min(_marqueeOrigin.Y, currentY);
        var bottom = Math.Max(_marqueeOrigin.Y, currentY);

        Canvas.SetLeft(_marquee, left);
        Canvas.SetTop(_marquee, top);
        _marquee.Width = right - left;
        _marquee.Height = bottom - top;

        var hits = new List<KeyframeTimelineKeyframe>(_marqueeBase);

        foreach (var (keyframe, thumb) in _thumbs)
        {
            if (_marqueeBase.Contains(keyframe) || thumb.Track.IsLocked)
            {
                continue;
            }

            var thumbX = XAt(keyframe.Time);
            var thumbTop = Canvas.GetTop(thumb);

            if (thumbX + KeyframeSize / 2 >= left
                && thumbX - KeyframeSize / 2 <= right
                && thumbTop + KeyframeSize >= top
                && thumbTop <= bottom)
            {
                hits.Add(keyframe);
            }
        }

        SetSelection(hits, _primary);
    }

    private void FinishSurfaceInteraction()
    {
        if (_mode == InteractionMode.Marquee && !_marqueeActive && !_marqueeAdditive)
        {
            ClearSelection();
        }

        _marqueeBase = [];
        EndInteraction();
    }

    private void Thumb_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (!IsEnabled
            || _surface is null
            || _scroller is null
            || _mode != InteractionMode.None
            || sender is not KeyframeTimelineKeyframeThumb thumb)
        {
            return;
        }

        var point = e.GetCurrentPoint(_surface);
        if (!point.Properties.IsLeftButtonPressed)
        {
            return;
        }

        Focus(FocusState.Pointer);
        e.Handled = true;

        var keyframe = thumb.Keyframe;

        if ((e.KeyModifiers & VirtualKeyModifiers.Control) != 0)
        {
            ToggleSelection(keyframe);
            return;
        }

        if ((e.KeyModifiers & VirtualKeyModifiers.Shift) != 0)
        {
            ExtendSelectionTo(keyframe);
            return;
        }

        if (keyframe.IsSelected)
        {
            _collapseTarget = _selected.Count > 1 ? keyframe : null;
            SetSelection([.. _selected], keyframe);
        }
        else
        {
            _collapseTarget = null;
            SetSelection([keyframe], keyframe);
        }

        _dragStartTimes.Clear();

        foreach (var selected in _selected)
        {
            _dragStartTimes[selected] = selected.Time;
        }

        _dragLead = keyframe;
        _dragPointerOffset = keyframe.Time - TimeAt(point.Position.X);
        _magnets = BuildMagnets(_dragStartTimes.Keys);

        UpdatePointer(e);
        thumb.CapturePointer(e.Pointer);
        BeginInteraction(InteractionMode.DraggingKeyframes);
    }

    private void Thumb_PointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (_mode != InteractionMode.DraggingKeyframes
            || sender is not KeyframeTimelineKeyframeThumb thumb
            || !ReferenceEquals(thumb.Keyframe, _dragLead))
        {
            return;
        }

        UpdatePointer(e);
        ApplyPointer();
    }

    private void Thumb_PointerReleased(object sender, PointerRoutedEventArgs e)
    {
        FinishDrag();

        if (sender is KeyframeTimelineKeyframeThumb thumb)
        {
            thumb.ReleasePointerCapture(e.Pointer);
        }

        e.Handled = true;
    }

    private void Thumb_PointerCaptureLost(object sender, PointerRoutedEventArgs e) => FinishDrag();

    private void Thumb_DoubleTapped(object sender, DoubleTappedRoutedEventArgs e) => e.Handled = true;

    private void Thumb_ContextRequested(UIElement sender, ContextRequestedEventArgs e)
    {
        if (sender is not KeyframeTimelineKeyframeThumb thumb)
        {
            return;
        }

        var keyframe = thumb.Keyframe;
        SetSelection(keyframe.IsSelected ? [.. _selected] : [keyframe], keyframe);
    }

    private void Surface_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (!IsEnabled || _surface is null || _scroller is null || _mode != InteractionMode.None)
        {
            return;
        }

        var point = e.GetCurrentPoint(_surface);
        if (!point.Properties.IsLeftButtonPressed)
        {
            return;
        }

        Focus(FocusState.Pointer);
        UpdatePointer(e);

        if (point.Position.Y < RulerHeight)
        {
            _magnets = BuildMagnets(null);
            _surface.CapturePointer(e.Pointer);

            if (TryHitWorkAreaMarker(point.Position.X, out var isEnd))
            {
                _workAreaDragsEnd = isEnd;
                BeginInteraction(InteractionMode.WorkArea);
            }
            else
            {
                BeginInteraction(InteractionMode.Scrubbing);
            }

            ApplyPointer();
            return;
        }

        _marqueeAdditive = (e.KeyModifiers & (VirtualKeyModifiers.Control | VirtualKeyModifiers.Shift)) != 0;
        _marqueeBase = _marqueeAdditive ? [.. _selected] : [];
        _marqueeOrigin = point.Position;
        _marqueeActive = false;
        _surface.CapturePointer(e.Pointer);
        BeginInteraction(InteractionMode.Marquee);
    }

    private void Surface_PointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (_mode == InteractionMode.None)
        {
            UpdateHoverCursor(e);
            return;
        }

        if (!IsSurfaceMode)
        {
            return;
        }

        UpdatePointer(e);
        ApplyPointer();
    }

    private void Surface_PointerReleased(object sender, PointerRoutedEventArgs e)
    {
        if (!IsSurfaceMode)
        {
            return;
        }

        FinishSurfaceInteraction();
        _surface?.ReleasePointerCapture(e.Pointer);
    }

    private void Surface_PointerCaptureLost(object sender, PointerRoutedEventArgs e)
    {
        if (IsSurfaceMode)
        {
            FinishSurfaceInteraction();
        }
    }

    private void Surface_PointerWheelChanged(object sender, PointerRoutedEventArgs e)
    {
        if (!IsEnabled
            || _surface is null
            || _scroller is null
            || (e.KeyModifiers & VirtualKeyModifiers.Control) == 0)
        {
            return;
        }

        var point = e.GetCurrentPoint(_surface);
        var viewportX = point.Position.X - _scroller.HorizontalOffset;
        var time = TimeAt(point.Position.X);

        PixelsPerSecond *= point.Properties.MouseWheelDelta > 0 ? ZoomFactor : 1 / ZoomFactor;

        _scroller.UpdateLayout();
        _scroller.ChangeView(Math.Max(0, XAt(time) - viewportX), null, null, true);
        e.Handled = true;
    }

    private void Surface_DoubleTapped(object sender, DoubleTappedRoutedEventArgs e)
    {
        if (!IsEnabled || _surface is null)
        {
            return;
        }

        var point = e.GetPosition(_surface);
        if (point.Y < RulerHeight)
        {
            return;
        }

        foreach (var row in _rows)
        {
            if (point.Y < row.Top || point.Y >= row.Top + row.Height)
            {
                continue;
            }

            if (row.Track is { } track && IsInteractiveTrack(track))
            {
                AddKeyframe(track, TimeAt(point.X));
            }

            return;
        }
    }
}
