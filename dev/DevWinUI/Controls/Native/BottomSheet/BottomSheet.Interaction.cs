using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Input;
using System.Diagnostics.CodeAnalysis;
using Windows.System;

namespace DevWinUI;

public partial class BottomSheet
{
    private const double DragThreshold = 4;
    private const double BodyDragThreshold = 10;
    private const double FlingVelocity = 250;
    private const double SnapTravel = 24;
    private const double VelocityProjection = 0.18;
    private const double SampleWindow = 0.12;
    private const double StaleSampleAge = 0.08;
    private const double TapDuration = 0.4;

    private readonly List<(double Time, double Position)> _samples = new();

    private PointerEventHandler _bodyPressed;
    private PointerEventHandler _bodyMoved;
    private PointerEventHandler _released;
    private PointerEventHandler _canceled;
    private PointerEventHandler _captureLost;
    private UIElement? _dragSource;
    private uint _pointerId;
    private double _dragStartPosition;
    private double _dragStartSize;
    private double _dragStartTime;
    private double _pendingPosition;
    private bool _isDragging;
    private bool _hasMoved;
    private bool _isBodyPending;
    private bool _isShrinkOnly;

    private int GrowSign => Edge is BottomSheetEdge.Bottom or BottomSheetEdge.Right ? -1 : 1;

    protected override void OnKeyDown(KeyRoutedEventArgs e)
    {
        base.OnKeyDown(e);

        if (!e.Handled && e.Key == VirtualKey.Escape && IsDraggable && (SnapIndex > 0 || (IsOpen && IsHideable)))
        {
            e.Handled = TryClose();
        }
    }

    [MemberNotNull(nameof(_bodyPressed), nameof(_bodyMoved), nameof(_released), nameof(_canceled), nameof(_captureLost))]
    private void InitializeInteraction()
    {
        _bodyPressed = OnBodyPressed;
        _bodyMoved = OnBodyMoved;
        _released = OnDragReleased;
        _canceled = OnDragCanceled;
        _captureLost = OnDragCaptureLost;
    }

    private void AttachInteraction()
    {
        if (_scrim != null)
        {
            _scrim.PointerPressed += OnScrimPressed;
            _scrim.Tapped += OnScrimTapped;
        }

        if (_handle != null)
        {
            _handle.PointerPressed += OnDragSourcePressed;
            _handle.PointerMoved += OnDragMoved;
            _handle.KeyDown += OnHandleKeyDown;
            _handle.Invoked += OnHandleInvoked;
            AttachDragEnd(_handle);
        }

        if (_header != null)
        {
            _header.PointerPressed += OnDragSourcePressed;
            _header.PointerMoved += OnDragMoved;
            AttachDragEnd(_header);
        }

        if (_body != null)
        {
            _body.AddHandler(PointerPressedEvent, _bodyPressed, true);
            _body.AddHandler(PointerMovedEvent, _bodyMoved, true);
            AttachDragEnd(_body);
        }

        UpdateDraggable();
    }

    private void DetachInteraction()
    {
        if (_scrim != null)
        {
            _scrim.PointerPressed -= OnScrimPressed;
            _scrim.Tapped -= OnScrimTapped;
        }

        if (_handle != null)
        {
            _handle.PointerPressed -= OnDragSourcePressed;
            _handle.PointerMoved -= OnDragMoved;
            _handle.KeyDown -= OnHandleKeyDown;
            _handle.Invoked -= OnHandleInvoked;
            DetachDragEnd(_handle);
        }

        if (_header != null)
        {
            _header.PointerPressed -= OnDragSourcePressed;
            _header.PointerMoved -= OnDragMoved;
            DetachDragEnd(_header);
        }

        if (_body != null)
        {
            _body.RemoveHandler(PointerPressedEvent, _bodyPressed);
            _body.RemoveHandler(PointerMovedEvent, _bodyMoved);
            DetachDragEnd(_body);
        }
    }

    private void AttachDragEnd(UIElement element)
    {
        element.AddHandler(PointerReleasedEvent, _released, true);
        element.AddHandler(PointerCanceledEvent, _canceled, true);
        element.AddHandler(PointerCaptureLostEvent, _captureLost, true);
    }

    private void DetachDragEnd(UIElement element)
    {
        element.RemoveHandler(PointerReleasedEvent, _released);
        element.RemoveHandler(PointerCanceledEvent, _canceled);
        element.RemoveHandler(PointerCaptureLostEvent, _captureLost);
    }

    private static void OnIsDraggableChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var sheet = (BottomSheet)d;

        if (!(bool)e.NewValue && sheet._isDragging)
        {
            sheet.CancelDrag();
            sheet.StartSpring(sheet.SizeOf(sheet.SnapIndex));
        }

        sheet.UpdateDraggable();
    }

    private static void OnDragFromContentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (!(bool)e.NewValue)
        {
            ((BottomSheet)d)._isBodyPending = false;
        }
    }

    private void UpdateDraggable()
    {
        _isBodyPending = false;

        if (_handle != null)
        {
            _handle.IsEnabled = IsDraggable;
        }
    }

    private void OnScrimPressed(object sender, PointerRoutedEventArgs e)
    {
        e.Handled = true;
    }

    private void OnScrimTapped(object sender, TappedRoutedEventArgs e)
    {
        e.Handled = true;
        ScrimTapped?.Invoke(this, EventArgs.Empty);

        if (DismissOnScrimTap)
        {
            TryClose();
        }
    }

    private void OnHandleInvoked(object? sender, EventArgs e)
    {
        CycleSnap();
    }

    private double PointerPosition(PointerRoutedEventArgs e)
    {
        var position = e.GetCurrentPoint(this).Position;
        return IsSide ? position.X : position.Y;
    }

    private bool IsPrimaryPointer(PointerRoutedEventArgs e)
    {
        return e.Pointer.PointerDeviceType != PointerDeviceType.Mouse || e.GetCurrentPoint(this).Properties.IsLeftButtonPressed;
    }

    private void OnDragSourcePressed(object sender, PointerRoutedEventArgs e)
    {
        if (IsDraggable && !_isDragging && IsPrimaryPointer(e) && BeginDrag((UIElement)sender, e, PointerPosition(e)))
        {
            e.Handled = true;
        }
    }

    private void OnBodyPressed(object sender, PointerRoutedEventArgs e)
    {
        _isBodyPending = false;

        if (!IsDraggable || !DragFromContent || _isDragging || _snapPoints.Count == 0 || !IsPrimaryPointer(e))
        {
            return;
        }

        if (IsExpanded && (!ScrollHandoff || !IsAtScrollEdge()))
        {
            return;
        }

        _isShrinkOnly = IsExpanded;
        _isBodyPending = true;
        _pointerId = e.Pointer.PointerId;
        _pendingPosition = PointerPosition(e);
    }

    private void OnBodyMoved(object sender, PointerRoutedEventArgs e)
    {
        if (_isBodyPending && !_isDragging && e.Pointer.PointerId == _pointerId)
        {
            if (!e.Pointer.IsInContact)
            {
                _isBodyPending = false;
                return;
            }

            double delta = GrowSign * (PointerPosition(e) - _pendingPosition);

            if (Math.Abs(delta) < BodyDragThreshold)
            {
                return;
            }

            _isBodyPending = false;

            if ((_isShrinkOnly && delta > 0) || !BeginDrag((UIElement)sender, e, _pendingPosition))
            {
                return;
            }
        }

        OnDragMoved(sender, e);
    }

    private bool BeginDrag(UIElement source, PointerRoutedEventArgs e, double startPosition)
    {
        if (!source.CapturePointer(e.Pointer))
        {
            return false;
        }

        StopAnimation();
        _dragSource = source;
        _pointerId = e.Pointer.PointerId;
        _isDragging = true;
        _hasMoved = false;
        _velocity = 0;
        _dragStartSize = _size;
        _dragStartPosition = startPosition;
        _dragStartTime = _clock.Elapsed.TotalSeconds;

        _samples.Clear();
        _samples.Add((_dragStartTime, startPosition));
        return true;
    }

    private bool IsActiveDrag(object sender, PointerRoutedEventArgs e)
    {
        return _isDragging && ReferenceEquals(sender, _dragSource) && e.Pointer.PointerId == _pointerId;
    }

    private void OnDragMoved(object sender, PointerRoutedEventArgs e)
    {
        if (!IsActiveDrag(sender, e))
        {
            return;
        }

        double position = PointerPosition(e);
        double delta = GrowSign * (position - _dragStartPosition);

        if (!_hasMoved && Math.Abs(delta) > DragThreshold)
        {
            _hasMoved = true;
            DragStarted?.Invoke(this, EventArgs.Empty);
        }

        if (_hasMoved)
        {
            _size = Rubber(_dragStartSize + delta);
            ApplySize();
        }

        double now = _clock.Elapsed.TotalSeconds;
        _samples.Add((now, position));
        _samples.RemoveAll(sample => now - sample.Time > SampleWindow);
        e.Handled = true;
    }

    private void OnDragReleased(object sender, PointerRoutedEventArgs e)
    {
        _isBodyPending = false;

        if (!IsActiveDrag(sender, e))
        {
            return;
        }

        UIElement? source = _dragSource;
        bool isTap = !_hasMoved && ReferenceEquals(source, _handle) && _clock.Elapsed.TotalSeconds - _dragStartTime < TapDuration;

        EndDrag(false, GrowVelocity(), isTap);
        source?.ReleasePointerCapture(e.Pointer);
    }

    private void OnDragCanceled(object sender, PointerRoutedEventArgs e)
    {
        _isBodyPending = false;

        if (IsActiveDrag(sender, e))
        {
            EndDrag(true, 0, false);
        }
    }

    private void OnDragCaptureLost(object sender, PointerRoutedEventArgs e)
    {
        if (ReferenceEquals(e.OriginalSource, sender))
        {
            OnDragCanceled(sender, e);
        }
    }

    private void CancelDrag()
    {
        _isBodyPending = false;

        if (!_isDragging)
        {
            return;
        }

        UIElement? source = _dragSource;
        _isDragging = false;
        _dragSource = null;
        source?.ReleasePointerCaptures();

        if (_hasMoved)
        {
            DragCompleted?.Invoke(this, EventArgs.Empty);
        }
    }

    private void EndDrag(bool isCanceled, double velocity, bool isTap)
    {
        _isDragging = false;
        _dragSource = null;

        if (_hasMoved)
        {
            DragCompleted?.Invoke(this, EventArgs.Empty);
        }

        if (isTap)
        {
            CycleSnap();
            return;
        }

        var candidates = new List<double>(_snapPoints);

        if (IsHideable || SnapIndex < 0)
        {
            candidates.Insert(0, 0);
        }

        if (candidates.Count == 0)
        {
            ApplySize();
            return;
        }

        int nearest = NearestIndex(candidates, _size + velocity * VelocityProjection);
        int start = NearestIndex(candidates, _dragStartSize);
        double travelled = _size - _dragStartSize;
        int direction = 0;

        if (!isCanceled)
        {
            if (Math.Abs(velocity) > FlingVelocity)
            {
                direction = Math.Sign(velocity);
            }
            else if (Math.Abs(travelled) > SnapTravel)
            {
                direction = Math.Sign(travelled);
            }
        }

        int pick = direction switch
        {
            > 0 => Math.Max(nearest, Math.Min(start + 1, candidates.Count - 1)),
            < 0 => Math.Min(nearest, Math.Max(start - 1, 0)),
            _ => nearest
        };

        int index = _snapPoints.IndexOf(candidates[pick]);

        if (index < 0 && SnapIndex >= 0 && !RaiseClosing())
        {
            index = 0;
        }

        _velocity = velocity;
        SnapTo(index);
    }

    private double GrowVelocity()
    {
        if (_samples.Count < 2)
        {
            return 0;
        }

        var first = _samples[0];
        var last = _samples[^1];
        double duration = last.Time - first.Time;

        if (_clock.Elapsed.TotalSeconds - last.Time > StaleSampleAge || duration < 0.01)
        {
            return 0;
        }

        return GrowSign * (last.Position - first.Position) / duration;
    }

    private double Rubber(double size)
    {
        if (_snapPoints.Count == 0)
        {
            return 0;
        }

        if (size > _maxSize)
        {
            return _maxSize + Overscroll * Math.Tanh((size - _maxSize) / Overscroll * 0.6);
        }

        double lower = IsHideable ? 0 : _snapPoints[0];

        if (size >= lower)
        {
            return size;
        }

        return IsHideable ? 0 : Math.Max(lower - Overscroll * Math.Tanh((lower - size) / Overscroll * 0.6), 0);
    }

    private bool IsAtScrollEdge()
    {
        if (IsSide)
        {
            return true;
        }

        ScrollViewer? viewer = FindScrollViewer(SheetContent as DependencyObject);

        if (viewer == null || viewer.ScrollableHeight <= 0.5)
        {
            return true;
        }

        return Edge == BottomSheetEdge.Bottom
            ? viewer.VerticalOffset <= 0.5
            : viewer.VerticalOffset >= viewer.ScrollableHeight - 0.5;
    }

    private static ScrollViewer? FindScrollViewer(DependencyObject? root)
    {
        if (root is null or ScrollViewer)
        {
            return root as ScrollViewer;
        }

        int count = VisualTreeHelper.GetChildrenCount(root);

        for (int i = 0; i < count; i++)
        {
            ScrollViewer? viewer = FindScrollViewer(VisualTreeHelper.GetChild(root, i));

            if (viewer != null)
            {
                return viewer;
            }
        }

        return null;
    }

    private void OnHandleKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (!IsDraggable)
        {
            return;
        }

        (VirtualKey grow, VirtualKey shrink) = Edge switch
        {
            BottomSheetEdge.Bottom => (VirtualKey.Up, VirtualKey.Down),
            BottomSheetEdge.Top => (VirtualKey.Down, VirtualKey.Up),
            BottomSheetEdge.Left => (VirtualKey.Right, VirtualKey.Left),
            _ => (VirtualKey.Left, VirtualKey.Right)
        };

        if (e.Key == grow)
        {
            SnapTo(SnapIndex + 1);
        }
        else if (e.Key == shrink && SnapIndex > 0)
        {
            SnapTo(SnapIndex - 1);
        }
        else if (e.Key == shrink || e.Key == VirtualKey.Escape)
        {
            TryClose();
        }
        else if (e.Key == VirtualKey.Home)
        {
            Collapse();
        }
        else if (e.Key == VirtualKey.End)
        {
            Expand();
        }
        else if (e.Key is VirtualKey.Enter or VirtualKey.Space)
        {
            CycleSnap();
        }
        else
        {
            return;
        }

        e.Handled = true;
    }
}
