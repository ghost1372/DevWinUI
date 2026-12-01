using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace DevWinUI;

public sealed partial class SunburstChartHierarchy
{
    internal string? DescribeSelection()
    {
        var node = SelectedItem;
        if (node is null)
        {
            return null;
        }

        var total = GetTotal(node);
        var percent = _grandTotal > 0 ? $", {total / _grandTotal:P0}" : string.Empty;
        return $"{node.Label}, {total:0.##}{percent}";
    }

    protected override void OnGotFocus(RoutedEventArgs e)
    {
        base.OnGotFocus(e);

        if (SelectedItem is null && _topSegments.Count > 0)
        {
            SelectedItem = _topSegments[0].Node;
        }
    }

    protected override void OnKeyDown(KeyRoutedEventArgs e)
    {
        base.OnKeyDown(e);

        if (e.Handled)
        {
            return;
        }

        var current = SelectedItem is not null && _byNode.TryGetValue(SelectedItem, out var found) ? found : null;
        var handled = true;

        switch (e.Key)
        {
            case VirtualKey.Right:
                MoveTo(current, s => Sibling(s, +1));
                break;
            case VirtualKey.Left:
                MoveTo(current, s => Sibling(s, -1));
                break;
            case VirtualKey.Up:
                MoveTo(current, s => s.Parent);
                break;
            case VirtualKey.Down:
                MoveTo(current, s => s.Children.FirstOrDefault());
                break;
            case VirtualKey.Home:
                MoveTo(current, s => SiblingList(s).FirstOrDefault());
                break;
            case VirtualKey.End:
                MoveTo(current, s => SiblingList(s).LastOrDefault());
                break;
            case VirtualKey.Space:
                if (current is not null)
                {
                    Invoke(current.Node);
                }

                break;
            case VirtualKey.Enter:
                if (current is not null && !(DrillDownEnabled && ZoomIn(current.Node)))
                {
                    Invoke(current.Node);
                }

                break;
            case VirtualKey.Back:
            case VirtualKey.Escape:
                handled = DrillDownEnabled && ZoomOut();
                break;
            default:
                handled = false;
                break;
        }

        e.Handled = handled;
    }

    private void OnSegmentPointerEntered(object sender, PointerRoutedEventArgs e)
    {
        if (sender is SunburstSegment { Node: { } node })
        {
            HoveredItem = node;
        }
    }

    private void OnSegmentPointerExited(object sender, PointerRoutedEventArgs e)
    {
        if (sender is SunburstSegment { Node: { } node } && ReferenceEquals(HoveredItem, node))
        {
            HoveredItem = null;
        }
    }

    private void OnSegmentTapped(object sender, TappedRoutedEventArgs e)
    {
        Focus(FocusState.Pointer);

        if (sender is SunburstSegment { Node: { } node })
        {
            Invoke(node);
        }

        e.Handled = true;
    }

    private void OnSegmentDoubleTapped(object sender, DoubleTappedRoutedEventArgs e)
    {
        if (DrillDownEnabled && sender is SunburstSegment { Node: { } node })
        {
            ZoomIn(node);
        }

        e.Handled = true;
    }

    private void Invoke(SunburstNode node)
    {
        SelectedItem = node;
        ItemInvoked?.Invoke(this, node);
    }

    private void UpdateSelectionVisuals()
    {
        foreach (var segment in _segments)
        {
            ApplySelectionStyle(segment);
        }
    }

    private void ApplySelectionStyle(Segment segment)
    {
        var selected = ReferenceEquals(segment.Node, SelectedItem);
        segment.Visual.IsSelected = selected;
        Canvas.SetZIndex(segment.Visual, selected ? 1 : 0);
    }

    private void MoveTo(Segment? current, Func<Segment, Segment?> pick)
    {
        var target = current is null ? _topSegments.FirstOrDefault() : pick(current);
        if (target is not null)
        {
            SelectedItem = target.Node;
        }
    }

    private List<Segment> SiblingList(Segment segment)
    {
        return segment.Parent is not null ? segment.Parent.Children : _topSegments;
    }

    private Segment? Sibling(Segment segment, int step)
    {
        var list = SiblingList(segment);
        var index = list.IndexOf(segment);
        if (index < 0 || list.Count == 0)
        {
            return null;
        }

        return list[(index + step + list.Count) % list.Count];
    }

    private void AnnounceSelection()
    {
        var text = DescribeSelection();
        if (text is null)
        {
            return;
        }

        FrameworkElementAutomationPeer.FromElement(this)?.RaiseNotificationEvent(
            AutomationNotificationKind.ActionCompleted,
            AutomationNotificationProcessing.MostRecent,
            text,
            "SunburstSelection");
    }
}
