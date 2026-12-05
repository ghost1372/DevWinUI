namespace DevWinUI;

public sealed partial class ChipPanel
{
    private Size MeasureVertical(Size availableSize)
    {
        foreach (var child in Children)
        {
            child.Measure(new Size(availableSize.Width, double.PositiveInfinity));
        }

        return LayoutVertical(availableSize, arrange: false);
    }

    private Size LayoutVertical(Size bounds, bool arrange)
    {
        var group = Group!;
        var visible = group.MaxRows > 0 ? Math.Min(group.MaxRows, Children.Count) : Children.Count;
        var hasOverflow = visible < Children.Count;

        var slots = new List<Slot>();
        for (var i = 0; i < visible; i++)
        {
            var size = Children[i].DesiredSize;
            slots.Add(new Slot(i, size.Width, size.Height));
        }

        if (hasOverflow)
        {
            var overflow = group.Root?.Overflow;
            var isShown = overflow is { Visibility: Visibility.Visible };
            slots.Add(new Slot(
                Slot.Overflow,
                isShown ? Math.Max(OverflowMinWidth, overflow!.DesiredSize.Width) : OverflowMinWidth,
                isShown ? overflow!.DesiredSize.Height : 28));
        }

        if (group is { IsInputEnabled: true, Root.Input: { } input })
        {
            slots.Add(new Slot(Slot.Input, InputMinWidth, input.DesiredSize.Height));
        }

        if (arrange)
        {
            BeginArrange();
        }

        double x = 0, y = 0, columnWidth = 0, height = 0;
        var column = new List<(Slot Slot, double Y)>();
        var overflowRect = OffScreen;
        var inputRect = OffScreen;

        void PlaceColumn()
        {
            foreach (var (slot, top) in column)
            {
                var stretch = slot.Index == Slot.Input || (group.AreChipsStretched && slot.Index != Slot.Overflow);
                var rect = new Rect(x, top, stretch ? columnWidth : slot.Width, slot.Height);

                if (slot.Index == Slot.Overflow)
                {
                    overflowRect = rect;
                }
                else if (slot.Index == Slot.Input)
                {
                    inputRect = rect;
                }
                else if (arrange)
                {
                    ArrangeVisible(Children[slot.Index], rect);
                }
            }
        }

        foreach (var slot in slots)
        {
            if (group.IsWrapping && y > 0 && y + slot.Height > bounds.Height + 0.5)
            {
                PlaceColumn();
                column.Clear();
                x += columnWidth + Gap;
                y = 0;
                columnWidth = 0;
            }

            column.Add((slot, y));
            columnWidth = Math.Max(columnWidth, slot.Width);
            height = Math.Max(height, y + slot.Height);
            y += slot.Height + Gap;
        }

        PlaceColumn();
        CompleteLayout(visible, hasOverflow, overflowRect, inputRect, arrange);

        return new Size(Math.Min(x + columnWidth, bounds.Width), height);
    }
}
