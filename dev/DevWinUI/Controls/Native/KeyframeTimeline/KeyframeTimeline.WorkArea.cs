using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Input;

namespace DevWinUI;

public sealed partial class KeyframeTimeline
{
    private const double MarkerHitTolerance = 4;

    private bool _workAreaDragsEnd;
    private bool _isOverWorkAreaMarker;
    private InputCursor? _resizeCursor;

    public void ResetWorkArea()
    {
        WorkAreaStart = 0;
        WorkAreaEnd = Duration;
    }

    protected override void OnPointerExited(PointerRoutedEventArgs e)
    {
        base.OnPointerExited(e);

        if (_isOverWorkAreaMarker && _mode == InteractionMode.None)
        {
            _isOverWorkAreaMarker = false;
            ProtectedCursor = null;
        }
    }

    private static void OnWorkAreaStartChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (KeyframeTimeline)d;
        var value = control.WorkAreaStart;
        var maximum = Math.Max(0, control.WorkAreaEnd - MinimumWorkAreaSpan);
        var clamped = double.IsNaN(value) ? 0 : Math.Clamp(value, 0, maximum);

        if (clamped != value)
        {
            control.WorkAreaStart = clamped;
            return;
        }

        control.UpdateWorkArea();
        control.WorkAreaChanged?.Invoke(control, EventArgs.Empty);
    }

    private static void OnWorkAreaEndChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (KeyframeTimeline)d;
        var value = control.WorkAreaEnd;
        var minimum = Math.Min(control.WorkAreaStart + MinimumWorkAreaSpan, control.Duration);
        var clamped = double.IsNaN(value) ? control.Duration : Math.Clamp(value, minimum, control.Duration);

        if (clamped != value)
        {
            control.WorkAreaEnd = clamped;
            return;
        }

        control.UpdateWorkArea();
        control.WorkAreaChanged?.Invoke(control, EventArgs.Empty);
    }

    private void UpdateWorkArea()
    {
        if (_workAreaStartMarker is null || _workAreaEndMarker is null)
        {
            return;
        }

        var startX = XAt(WorkAreaStart);
        var endX = XAt(WorkAreaEnd);

        _workAreaStartMarker.Height = RulerHeight;
        _workAreaEndMarker.Height = RulerHeight;

        Canvas.SetLeft(_workAreaStartMarker, startX);
        Canvas.SetLeft(_workAreaEndMarker, endX - _workAreaEndMarker.Width);

        if (_workAreaStartShade is not null)
        {
            Canvas.SetLeft(_workAreaStartShade, 0);
            _workAreaStartShade.Width = Math.Max(0, startX);
        }

        if (_workAreaEndShade is not null)
        {
            Canvas.SetLeft(_workAreaEndShade, endX);
            _workAreaEndShade.Width = Math.Max(0, (_surface?.Width ?? ContentWidth) - endX);
        }

        var isPartial = WorkAreaStart > TimeEpsilon || WorkAreaEnd < Duration - TimeEpsilon;
        VisualStateManager.GoToState(this, isPartial ? "WorkAreaPartial" : "WorkAreaFull", false);
    }

    private bool TryHitWorkAreaMarker(double surfaceX, out bool isEnd)
    {
        var width = _workAreaStartMarker?.Width ?? 8;
        var startX = XAt(WorkAreaStart);
        var endX = XAt(WorkAreaEnd);
        var hitsStart = surfaceX >= startX - MarkerHitTolerance && surfaceX <= startX + width + MarkerHitTolerance;
        var hitsEnd = surfaceX >= endX - width - MarkerHitTolerance && surfaceX <= endX + MarkerHitTolerance;

        isEnd = hitsEnd && (!hitsStart || Math.Abs(surfaceX - endX) < Math.Abs(surfaceX - startX));
        return hitsStart || hitsEnd;
    }

    private void DragWorkAreaTo(double surfaceX)
    {
        var time = SnapTime(TimeAt(surfaceX));

        if (_workAreaDragsEnd)
        {
            WorkAreaEnd = time;
        }
        else
        {
            WorkAreaStart = time;
        }
    }

    private void UpdateHoverCursor(PointerRoutedEventArgs e)
    {
        if (_surface is null)
        {
            return;
        }

        var point = e.GetCurrentPoint(_surface).Position;
        var isOver = point.Y < RulerHeight && TryHitWorkAreaMarker(point.X, out _);

        if (isOver == _isOverWorkAreaMarker)
        {
            return;
        }

        _isOverWorkAreaMarker = isOver;
        _resizeCursor ??= InputSystemCursor.Create(InputSystemCursorShape.SizeWestEast);
        ProtectedCursor = isOver ? _resizeCursor : null;
    }
}
