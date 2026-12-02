using Microsoft.UI.Xaml.Input;

namespace DevWinUI;

public sealed partial class NetworkGraphForce
{
    private void OnCanvasPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (_canvas == null || _transform == null)
        {
            return;
        }

        var point = e.GetCurrentPoint(_canvas);
        if (!point.Properties.IsLeftButtonPressed)
        {
            return;
        }

        _panning = true;
        _panMoved = false;
        _panStart = point.Position;
        _panOriginX = _transform.TranslateX;
        _panOriginY = _transform.TranslateY;
        _canvas.CapturePointer(e.Pointer);
        e.Handled = true;
    }

    private void OnCanvasPointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (!_panning || _canvas == null || _transform == null)
        {
            return;
        }

        var p = e.GetCurrentPoint(_canvas).Position;
        var mx = p.X - _panStart.X;
        var my = p.Y - _panStart.Y;
        _panMoved |= mx * mx + my * my >= DragThreshold * DragThreshold;
        _transform.TranslateX = _panOriginX + mx;
        _transform.TranslateY = _panOriginY + my;
        _viewTouched = true;
    }

    private void OnCanvasPointerReleased(object sender, PointerRoutedEventArgs e)
    {
        if (!_panning || _canvas == null)
        {
            return;
        }

        _panning = false;
        _canvas.ReleasePointerCapture(e.Pointer);

        if (!_panMoved)
        {
            ClearSelection();
        }
    }

    private void OnCanvasPointerCaptureLost(object sender, PointerRoutedEventArgs e)
    {
        _panning = false;
    }

    private void OnCanvasPointerWheelChanged(object sender, PointerRoutedEventArgs e)
    {
        if (_canvas == null || _transform == null)
        {
            return;
        }

        var point = e.GetCurrentPoint(_canvas);
        var scale = _transform.ScaleX;
        var next = Math.Clamp(scale * Math.Pow(1.0015, point.Properties.MouseWheelDelta), MinZoom, MaxZoom);

        if (next != scale)
        {
            var k = next / scale;
            _transform.TranslateX = point.Position.X - (point.Position.X - _transform.TranslateX) * k;
            _transform.TranslateY = point.Position.Y - (point.Position.Y - _transform.TranslateY) * k;
            _transform.ScaleX = next;
            _transform.ScaleY = next;
            _viewTouched = true;
        }

        e.Handled = true;
    }

    private void OnCanvasDoubleTapped(object sender, DoubleTappedRoutedEventArgs e)
    {
        ZoomToFit();
    }

    private void OnNodeDoubleTapped(object sender, DoubleTappedRoutedEventArgs e)
    {
        e.Handled = true;
    }

    private void OnNodePointerEntered(object sender, PointerRoutedEventArgs e)
    {
        _pointerNode = ((NetworkGraphNodeItem)sender).Node;

        if (_dragNode == null)
        {
            SetHovered(_pointerNode);
        }
    }

    private void OnNodePointerExited(object sender, PointerRoutedEventArgs e)
    {
        if (ReferenceEquals(((NetworkGraphNodeItem)sender).Node, _pointerNode))
        {
            _pointerNode = null;
        }

        if (_dragNode == null)
        {
            SetHovered(null);
        }
    }

    private void OnNodePointerPressed(object sender, PointerRoutedEventArgs e)
    {
        var item = (NetworkGraphNodeItem)sender;
        var node = item.Node;

        if (_canvas == null || _world == null || node == null)
        {
            return;
        }

        var local = e.GetCurrentPoint(_world);
        if (!local.Properties.IsLeftButtonPressed)
        {
            return;
        }

        _dragNode = node;
        _dragMoved = false;
        _wasPinned = node.IsPinned;
        _pressPoint = e.GetCurrentPoint(_canvas).Position;
        _grabX = node.X - (local.Position.X - _canvas.ActualWidth / 2);
        _grabY = node.Y - (local.Position.Y - _canvas.ActualHeight / 2);
        node.IsPinned = true;
        item.CapturePointer(e.Pointer);
        e.Handled = true;
    }

    private void OnNodePointerMoved(object sender, PointerRoutedEventArgs e)
    {
        var item = (NetworkGraphNodeItem)sender;
        if (_canvas == null || _world == null || _dragNode == null || !ReferenceEquals(item.Node, _dragNode))
        {
            return;
        }

        if (!_dragMoved)
        {
            var screen = e.GetCurrentPoint(_canvas).Position;
            var mx = screen.X - _pressPoint.X;
            var my = screen.Y - _pressPoint.Y;
            if (mx * mx + my * my < DragThreshold * DragThreshold)
            {
                return;
            }

            _dragMoved = true;
        }

        var p = e.GetCurrentPoint(_world).Position;
        _dragNode.X = p.X - _canvas.ActualWidth / 2 + _grabX;
        _dragNode.Y = p.Y - _canvas.ActualHeight / 2 + _grabY;
        Reheat(0.3);
        UpdatePositions();
    }

    private void OnNodePointerReleased(object sender, PointerRoutedEventArgs e)
    {
        if (_dragNode == null)
        {
            return;
        }

        var node = _dragNode;
        var moved = _dragMoved;
        EndDrag();
        ((NetworkGraphNodeItem)sender).ReleasePointerCapture(e.Pointer);

        if (!moved)
        {
            var now = Environment.TickCount64;

            if (ReferenceEquals(node, _lastClickNode) && now - _lastClickTicks <= DoubleClickMilliseconds)
            {
                _lastClickNode = null;
                SetPinned(node, false);
                return;
            }

            _lastClickNode = node;
            _lastClickTicks = now;
            ToggleSelection(node);
            NodeInvoked?.Invoke(this, node);
        }

        Reheat(0.3);
    }

    private void OnNodePointerCaptureLost(object sender, PointerRoutedEventArgs e)
    {
        EndDrag();
    }

    private void EndDrag()
    {
        var node = _dragNode;
        if (node == null)
        {
            return;
        }

        _dragNode = null;
        node.IsPinned = _wasPinned || (PinOnDrag && _dragMoved);
        RefreshNode(node);
        SetHovered(_pointerNode);
    }

    private void SetHovered(NetworkGraphNode? node)
    {
        if (ReferenceEquals(node, _hoveredNode))
        {
            return;
        }

        _hoveredNode = node;
        UpdateHighlight();
        NodeHovered?.Invoke(this, node);
    }

    private void UpdateHighlight()
    {
        if (_hoveredNode != null)
        {
            ApplyHighlight([_hoveredNode]);
        }
        else if (_selection.Count > 0)
        {
            ApplyHighlight(_selection);
        }
        else
        {
            ClearHighlight();
        }
    }

    private void ApplyHighlight(List<NetworkGraphNode> focus)
    {
        var focusSet = new HashSet<NetworkGraphNode>(focus);
        var visible = new HashSet<NetworkGraphNode>(focus);

        for (var i = 0; i < _links.Count && i < _edgeItems.Count; i++)
        {
            var link = _links[i];
            var hit = focusSet.Contains(link.A) || focusSet.Contains(link.B);

            if (hit)
            {
                visible.Add(link.A);
                visible.Add(link.B);
            }

            _edgeItems[i].SetHighlight(hit ? NetworkGraphHighlightState.Highlighted : NetworkGraphHighlightState.Dimmed);
        }

        foreach (var pair in _nodeItems)
        {
            pair.Value.SetHighlight(visible.Contains(pair.Key) ? NetworkGraphHighlightState.Highlighted : NetworkGraphHighlightState.Dimmed);
        }
    }

    private void ClearHighlight()
    {
        foreach (var edge in _edgeItems)
        {
            edge.SetHighlight(NetworkGraphHighlightState.Normal);
        }

        foreach (var item in _nodeItems.Values)
        {
            item.SetHighlight(NetworkGraphHighlightState.Normal);
        }
    }
}
