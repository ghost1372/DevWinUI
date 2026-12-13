using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Input;

namespace DevWinUI;

public sealed partial class MinimapScrollViewer
{
    private void ScrollToMapY(double y)
    {
        if (ScrollViewer == null || _scaleY <= 0)
        {
            return;
        }

        var target = (y + _mapOffset) / _scaleY - ScrollViewer.ViewportHeight / 2;
        target = Math.Clamp(target, 0, Math.Max(0, ScrollViewer.ExtentHeight - ScrollViewer.ViewportHeight));
        ScrollViewer.ChangeView(null, target, null, true);
    }

    private void ShowPreview(double y)
    {
        if (Mode != MinimapScrollViewerMinimapMode.VisualStudio || _previewSurface == null || _previewSprite == null || _previewClip == null ||
            _contentHost == null || _mapHost == null || _root == null || _popup == null || _hoverBand == null || _badgeText == null || _scaleY <= 0)
        {
            return;
        }

        _popup.Visibility = Visibility.Visible;
        _hoverBand.Visibility = Visibility.Visible;

        var contentWidth = Math.Max(_contentHost.ActualWidth, 1);
        var contentHeight = Math.Max(_contentHost.ActualHeight, 1);
        var width = Math.Min(PreviewWidth, contentWidth);
        var height = Math.Min(PreviewHeight, contentHeight);

        var contentY = (y + _mapOffset) / _scaleY;
        var top = Math.Clamp(contentY - height / 2, 0, Math.Max(0, contentHeight - height));

        _previewSurface.SourceOffset = new Vector2(0, (float)top);
        _previewSurface.SourceSize = new Vector2((float)width, (float)height);
        _previewSprite.Size = new Vector2((float)width, (float)height);
        _previewClip.Size = new Vector2((float)width, (float)height);

        _popup.Width = width + 2;
        _popup.Height = height + 2;
        var popupTop = Math.Clamp(y + _mapHost.Margin.Top - height / 2, 0, Math.Max(0, _root.ActualHeight - height - 2));
        _popup.Margin = new Thickness(0, popupTop, _mapHost.ActualWidth + _mapHost.Margin.Right + 1 + PopupGap, 0);

        if (_lineHeight > 0)
        {
            var firstVisible = (int)Math.Floor((top - _padTop) / _lineHeight) + 1;
            var lastVisible = (int)Math.Ceiling((top + height - _padTop) / _lineHeight);
            _badgeText.Text = Strings.Minimap_LineRangeFormat.GetLocalized(Math.Max(firstVisible, 1), Math.Min(lastVisible, _lines.Length));
            VisualStateManager.GoToState(this, "BadgeVisible", false);
        }
        else
        {
            VisualStateManager.GoToState(this, "BadgeCollapsed", false);
        }

        _hoverBand.Height = Math.Max(height * _scaleY, 2);
        Canvas.SetTop(_hoverBand, top * _scaleY - _mapOffset);
        VisualStateManager.GoToState(this, "PreviewVisible", false);
    }

    private void HidePreview()
    {
        VisualStateManager.GoToState(this, "PreviewHidden", false);

        _popup?.Visibility = Visibility.Collapsed;

        _hoverBand?.Visibility = Visibility.Collapsed;
    }

    private void OnMapPointerCanceled(object sender, PointerRoutedEventArgs e)
    {
        _dragging = false;
        _hovering = false;
        UpdateSliderState();
        HidePreview();
    }

    private void OnMapPointerEntered(object sender, PointerRoutedEventArgs e)
    {
        _hovering = true;
        UpdateSliderState();
    }

    private void OnMapPointerExited(object sender, PointerRoutedEventArgs e)
    {
        _hovering = false;
        UpdateSliderState();

        if (!_dragging)
        {
            HidePreview();
        }
    }

    private void OnMapPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (_mapHost == null)
        {
            return;
        }

        var point = e.GetCurrentPoint(_mapHost);
        if (e.Pointer.PointerDeviceType == PointerDeviceType.Mouse && !point.Properties.IsLeftButtonPressed)
        {
            return;
        }

        _dragging = true;
        _mapHost.CapturePointer(e.Pointer);
        HidePreview();
        UpdateSliderState();
        ScrollToMapY(point.Position.Y);
        e.Handled = true;
    }

    private void OnMapPointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (_mapHost == null)
        {
            return;
        }

        var y = e.GetCurrentPoint(_mapHost).Position.Y;

        if (_dragging)
        {
            ScrollToMapY(y);
        }
        else
        {
            ShowPreview(y);
        }
    }

    private void OnMapPointerReleased(object sender, PointerRoutedEventArgs e)
    {
        if (!_dragging || _mapHost == null)
        {
            return;
        }

        _dragging = false;
        _mapHost.ReleasePointerCapture(e.Pointer);
        UpdateSliderState();

        if (!_hovering)
        {
            HidePreview();
        }

        e.Handled = true;
    }

    private void OnMapPointerCaptureLost(object sender, PointerRoutedEventArgs e)
    {
        _dragging = false;
        UpdateSliderState();

        if (!_hovering)
        {
            HidePreview();
        }
    }

    private void OnMapPointerWheelChanged(object sender, PointerRoutedEventArgs e)
    {
        if (_mapHost == null || ScrollViewer == null)
        {
            return;
        }

        var point = e.GetCurrentPoint(_mapHost);
        if (point.Properties.IsHorizontalMouseWheel)
        {
            return;
        }

        ScrollViewer.ChangeView(null, ScrollViewer.VerticalOffset - point.Properties.MouseWheelDelta, null, true);

        if (!_dragging)
        {
            ShowPreview(point.Position.Y);
        }

        e.Handled = true;
    }
}
