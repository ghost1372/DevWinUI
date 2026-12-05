using System.Collections;
using Windows.ApplicationModel.DataTransfer;

namespace DevWinUI;

public partial class ChipGroup
{
    private static DragSession? _drag;

    private Border? _dropIndicator;
    private bool _ownsAllowDrop;

    public event EventHandler<ChipMovingEventArgs>? ChipMoving;

    internal Rect DropIndicatorRect { get; private set; } = ChipPanel.OffScreen;

    internal bool IsDragEnabled => CanReorderChips || AllowChipTransfer;

    private bool CanModifyItems => ItemsSource is null || ItemsSource is IList { IsReadOnly: false, IsFixedSize: false };

    internal bool BeginDrag(Chip chip)
    {
        var entry = GetChips().FirstOrDefault(e => ReferenceEquals(e.Chip, chip));
        if (!IsDragEnabled || !CanModifyItems || entry.Item is null)
        {
            return false;
        }

        _drag = new DragSession(this, entry.Item);
        return true;
    }

    internal static void EndDrag()
    {
        _drag?.Target?.HideDropIndicator();
        _drag = null;
    }

    protected override void OnDragEnter(DragEventArgs e)
    {
        base.OnDragEnter(e);
        TrackDrag(e);
    }

    protected override void OnDragOver(DragEventArgs e)
    {
        base.OnDragOver(e);
        TrackDrag(e);
    }

    protected override void OnDragLeave(DragEventArgs e)
    {
        base.OnDragLeave(e);
        HideDropIndicator();
    }

    protected override void OnDrop(DragEventArgs e)
    {
        base.OnDrop(e);
        HideDropIndicator();

        if (_drag is not { } drag || Root is null || !Accepts(drag))
        {
            return;
        }

        var (index, _) = FindDropPosition(e.GetPosition(Root));
        e.AcceptedOperation = DataPackageOperation.Move;
        e.Handled = true;
        MoveItem(drag.Source, drag.Item, index);
    }

    private void UpdateDragSupport(List<ChipEntry> chips)
    {
        if (IsDragEnabled)
        {
            _ownsAllowDrop = true;
            AllowDrop = true;
        }
        else if (_ownsAllowDrop)
        {
            _ownsAllowDrop = false;
            AllowDrop = false;
        }

        // An empty group still needs somewhere to drop onto.
        Root?.MinHeight = AllowChipTransfer ? 28 : 0;

        foreach (var entry in chips)
        {
            entry.Chip.SetGroupDrag(IsDragEnabled && CanModifyItems && !entry.Chip.IsEditing);
        }
    }

    private bool Accepts(DragSession drag)
    {
        if (!IsEnabled || !CanModifyItems)
        {
            return false;
        }

        if (ReferenceEquals(drag.Source, this))
        {
            return CanReorderChips;
        }

        // A chip declared in markup cannot become a data item of a bound group.
        return AllowChipTransfer && drag.Source.AllowChipTransfer && !(drag.Item is Chip && ItemsSource is not null);
    }

    private void TrackDrag(DragEventArgs e)
    {
        if (_drag is not { } drag || Root is null || !Accepts(drag))
        {
            return;
        }

        e.AcceptedOperation = DataPackageOperation.Move;
        e.DragUIOverride.IsCaptionVisible = false;
        e.Handled = true;

        if (!ReferenceEquals(drag.Target, this))
        {
            drag.Target?.HideDropIndicator();
            drag.Target = this;
        }

        var (_, indicator) = FindDropPosition(e.GetPosition(Root));
        ShowDropIndicator(indicator);
    }

    private (int Index, Rect Indicator) FindDropPosition(Point point)
    {
        var visible = GetChips().Where(entry => !entry.IsHidden).ToList();
        var last = new Rect(0, 0, 0, 28);

        foreach (var entry in visible)
        {
            var bounds = entry.Chip.TransformToVisual(Root).TransformBounds(new Rect(0, 0, entry.Chip.ActualWidth, entry.Chip.ActualHeight));

            var isBefore = IsVertical
                ? point.X < bounds.X || (point.X <= bounds.X + bounds.Width && point.Y < bounds.Y + bounds.Height / 2)
                : point.Y < bounds.Y || (point.Y <= bounds.Y + bounds.Height && point.X < bounds.X + bounds.Width / 2);

            if (isBefore)
            {
                var line = IsVertical
                    ? new Rect(bounds.X, Math.Max(0, bounds.Y - ChipSpacing / 2 - 1), bounds.Width, 2)
                    : new Rect(Math.Max(0, bounds.X - ChipSpacing / 2 - 1), bounds.Y, 2, bounds.Height);
                return (entry.Index, line);
            }

            last = bounds;
        }

        var index = visible.Count > 0 ? visible[^1].Index + 1 : 0;
        if (IsVertical)
        {
            var bottom = visible.Count > 0 ? last.Y + last.Height + ChipSpacing / 2 - 1 : 0;
            return (index, new Rect(last.X, bottom, visible.Count > 0 ? last.Width : 80, 2));
        }

        return (index, new Rect(last.X + last.Width + (visible.Count > 0 ? ChipSpacing / 2 - 1 : 0), last.Y, 2, last.Height));
    }

    private void ShowDropIndicator(Rect rect)
    {
        _dropIndicator?.Visibility = Visibility.Visible;
        DropIndicatorRect = rect;
        Root?.InvalidateArrange();
    }

    private void HideDropIndicator()
    {
        _dropIndicator?.Visibility = Visibility.Collapsed;
        DropIndicatorRect = ChipPanel.OffScreen;
        Root?.InvalidateArrange();
    }

    // insertAt is a position in the target as it looks before anything moves.
    private bool MoveItem(ChipGroup source, object item, int insertAt)
    {
        var oldIndex = source.Items.IndexOf(item);
        if (oldIndex < 0)
        {
            return false;
        }

        var isSameGroup = ReferenceEquals(source, this);
        var newIndex = isSameGroup && insertAt > oldIndex ? insertAt - 1 : insertAt;
        newIndex = Math.Clamp(newIndex, 0, isSameGroup ? Items.Count - 1 : Items.Count);

        if (isSameGroup && newIndex == oldIndex)
        {
            return false;
        }

        var args = new ChipMovingEventArgs(item, source, this, oldIndex, newIndex);
        ChipMoving?.Invoke(this, args);

        if (args.Cancel)
        {
            return false;
        }

        if (args.Handled)
        {
            return true;
        }

        if (isSameGroup || item is Chip)
        {
            // An element can only have one parent, so it has to leave before it arrives.
            // An exit animation would keep the element attached while it is being re-added.
            if (item is UIElement element)
            {
                ChipAnimator.SetExit(element, false);
            }

            source.RemoveItemAt(oldIndex);
            InsertItem(newIndex, item);
        }
        else
        {
            try
            {
                InsertItem(newIndex, item);
            }
            catch (ArgumentException)
            {
                // The target list holds another type; leave the item where it is.
                return false;
            }

            source.RemoveItemAt(oldIndex);
        }

        return true;
    }

    private void InsertItem(int index, object item)
    {
        if (ItemsSource is IList list)
        {
            list.Insert(index, item);
        }
        else
        {
            Items.Insert(index, item);
        }
    }

    private void RemoveItemAt(int index)
    {
        if (ItemsSource is IList list)
        {
            list.RemoveAt(index);
        }
        else
        {
            Items.RemoveAt(index);
        }
    }

    private bool MoveByKeyboard(Chip chip, int step)
    {
        var entry = GetChips().FirstOrDefault(e => ReferenceEquals(e.Chip, chip));
        if (!CanReorderChips || !CanModifyItems || entry.Item is null)
        {
            return false;
        }

        var target = entry.Index + step;
        if (target < 0 || target >= Items.Count)
        {
            return false;
        }

        _pendingFocusIndex = target;

        if (!MoveItem(this, entry.Item, step > 0 ? target + 1 : target))
        {
            _pendingFocusIndex = -1;
            return false;
        }

        QueueRefresh();
        return true;
    }

    private sealed partial class DragSession(ChipGroup source, object item)
    {
        public ChipGroup Source { get; } = source;

        public object Item { get; } = item;

        public ChipGroup? Target { get; set; }
    }
}
