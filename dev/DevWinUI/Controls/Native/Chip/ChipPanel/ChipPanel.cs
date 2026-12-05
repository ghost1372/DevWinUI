namespace DevWinUI;

public sealed partial class ChipPanel : Panel
{
    internal const double InputMinWidth = 140;

    private const double DefaultGap = 6;
    private const double OverflowMinWidth = 48;

    internal static readonly Rect OffScreen = new(-10000, -10000, 0, 0);

    public bool IsWrapping
    {
        get { return (bool)GetValue(IsWrappingProperty); }
        set { SetValue(IsWrappingProperty, value); }
    }

    public static readonly DependencyProperty IsWrappingProperty =
        DependencyProperty.Register(nameof(IsWrapping), typeof(bool), typeof(ChipPanel), new PropertyMetadata(false, OnIsWrappingChanged));

    internal int FirstHiddenIndex { get; private set; } = int.MaxValue;

    internal Rect OverflowRect { get; private set; } = OffScreen;

    internal Rect InputRect { get; private set; } = OffScreen;

    private ChipGroup? Group => ItemsControl.GetItemsOwner(this) as ChipGroup;

    private double Gap => Group?.ChipSpacing ?? DefaultGap;

    // Inside a ChipGroup, the group's setting wins.
    private bool ShouldWrap => Group?.IsWrapping ?? IsWrapping;

    private static void OnIsWrappingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((ChipPanel)d).InvalidateMeasure();
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (Group is { IsVertical: true })
        {
            return MeasureVertical(availableSize);
        }

        var limit = (double)availableSize.Width;
        var wrap = ShouldWrap;
        var maxRows = Group?.MaxRows ?? 0;
        var unlimited = new Size(double.PositiveInfinity, double.PositiveInfinity);

        foreach (var child in Children)
        {
            child.Measure(wrap ? new Size(limit, double.PositiveInfinity) : unlimited);
        }

        // Without an overflow limit, a single row shrinks its widest chips to fit.
        if (!wrap && maxRows <= 0 && !double.IsInfinity(limit))
        {
            var reserved = Group is { IsInputEnabled: true } ? InputMinWidth + Gap : 0;
            var cap = WidthCap(Math.Max(0, limit - reserved));
            if (!double.IsInfinity(cap))
            {
                foreach (var child in Children)
                {
                    child.Measure(new Size(cap, double.PositiveInfinity));
                }
            }
        }

        return Layout(limit, arrange: false);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Group is { IsVertical: true })
        {
            LayoutVertical(finalSize, arrange: true);
        }
        else
        {
            Layout(finalSize.Width, arrange: true);
        }

        return finalSize;
    }

    private double WidthCap(double limit)
    {
        var widths = Children.Select(c => (double)c.DesiredSize.Width).OrderBy(w => w).ToList();
        var remaining = limit - Gap * Math.Max(0, widths.Count - 1);

        for (var i = 0; i < widths.Count; i++)
        {
            var share = Math.Max(0, remaining / (widths.Count - i));
            if (widths[i] > share)
            {
                return share;
            }
            remaining -= widths[i];
        }

        return double.PositiveInfinity;
    }

    private Size Layout(double limit, bool arrange)
    {
        var group = Group;
        var wrap = ShouldWrap;
        var maxRows = group?.MaxRows ?? 0;
        if (maxRows > 0 && !wrap)
        {
            maxRows = 1;
        }

        var overflowWidth = OverflowMinWidth;
        var overflowHeight = 28d;
        if (group?.Root?.Overflow is { Visibility: Visibility.Visible } overflow)
        {
            overflowWidth = Math.Max(overflowWidth, overflow.DesiredSize.Width);
            overflowHeight = overflow.DesiredSize.Height;
        }

        // First see whether everything fits; only then give up room for the "+N" chip.
        var visible = Children.Count;
        if (maxRows > 0 && CountFitting(limit, wrap, maxRows, 0) < Children.Count)
        {
            visible = CountFitting(limit, wrap, maxRows, overflowWidth);
        }

        var slots = new List<Slot>();
        for (var i = 0; i < visible; i++)
        {
            var size = Children[i].DesiredSize;
            slots.Add(new Slot(i, size.Width, size.Height));
        }

        var hasOverflow = visible < Children.Count;
        if (hasOverflow)
        {
            slots.Add(new Slot(Slot.Overflow, overflowWidth, overflowHeight));
        }

        double x = 0, y = 0, rowHeight = 0, width = 0;
        var row = new List<(Slot Slot, double X)>();
        var overflowRect = OffScreen;
        var inputRect = OffScreen;

        if (arrange)
        {
            BeginArrange();
        }

        void PlaceRow()
        {
            foreach (var (slot, left) in row)
            {
                var rect = new Rect(left, y + (rowHeight - slot.Height) / 2, slot.Width, slot.Height);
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

        void NewRow()
        {
            PlaceRow();
            row.Clear();
            y += rowHeight + Gap;
            x = 0;
            rowHeight = 0;
        }

        void Add(Slot slot)
        {
            row.Add((slot, x));
            width = Math.Max(width, x + slot.Width);
            rowHeight = Math.Max(rowHeight, slot.Height);
            x += slot.Width + Gap;
        }

        foreach (var slot in slots)
        {
            // The "+N" chip already has room reserved on the last row.
            if (wrap && x > 0 && slot.Index != Slot.Overflow && x + slot.Width > limit + 0.5)
            {
                NewRow();
            }

            Add(slot);
        }

        if (group is { IsInputEnabled: true, Root.Input: { } input })
        {
            if (wrap && x > 0 && x + InputMinWidth > limit + 0.5)
            {
                NewRow();
            }

            var inputWidth = double.IsInfinity(limit) ? InputMinWidth : Math.Max(0, limit - x);
            Add(new Slot(Slot.Input, inputWidth, input.DesiredSize.Height));
        }

        PlaceRow();
        CompleteLayout(visible, hasOverflow, overflowRect, inputRect, arrange);

        return new Size(Math.Min(width, limit), y + rowHeight);
    }

    private void CompleteLayout(int visible, bool hasOverflow, Rect overflowRect, Rect inputRect, bool arrange)
    {
        var group = Group;

        if (arrange)
        {
            for (var i = visible; i < Children.Count; i++)
            {
                ArrangeHidden(Children[i], Children[i].DesiredSize);
            }

            EndArrange();
        }

        var firstHidden = hasOverflow ? visible : int.MaxValue;
        if (firstHidden != FirstHiddenIndex)
        {
            FirstHiddenIndex = firstHidden;
            group?.QueueRefresh();
        }

        if (overflowRect != OverflowRect || inputRect != InputRect)
        {
            OverflowRect = overflowRect;
            InputRect = inputRect;
            group?.Root?.InvalidateArrange();
        }
    }

    // How many leading children fit in maxRows, keeping reservedWidth free on the last row.
    private int CountFitting(double limit, bool wrap, int maxRows, double reservedWidth)
    {
        double x = 0;
        var row = 1;
        var reserve = reservedWidth > 0 ? reservedWidth + Gap : 0;

        for (var i = 0; i < Children.Count; i++)
        {
            var width = Children[i].DesiredSize.Width;

            if (wrap && x > 0 && row < maxRows && x + width > (double)limit + 0.5)
            {
                row++;
                x = 0;
            }

            var rowLimit = row == maxRows ? limit - reserve : limit;
            if (row == maxRows && x + width > rowLimit + 0.5)
            {
                return i;
            }

            x += width + Gap;
        }

        return Children.Count;
    }

    private readonly record struct Slot(int Index, double Width, double Height)
    {
        public const int Overflow = -1;
        public const int Input = -2;
    }
}
