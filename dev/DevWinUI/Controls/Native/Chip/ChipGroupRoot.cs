namespace DevWinUI;

public sealed partial class ChipGroupRoot : Panel
{
    private Size _overflowSize;
    private Size _inputSize;

    internal ChipGroup? Owner { get; set; }

    internal Chip? Overflow { get; set; }

    internal AutoSuggestBox? Input { get; set; }

    internal Border? DropIndicator { get; set; }

    protected override Size MeasureOverride(Size availableSize)
    {
        var unlimited = new Size(double.PositiveInfinity, double.PositiveInfinity);

        Overflow?.Measure(unlimited);
        Input?.Measure(new Size(ChipPanel.InputMinWidth, double.PositiveInfinity));

        var overflowSize = Overflow?.DesiredSize ?? default;
        var inputSize = Input?.DesiredSize ?? default;
        if (overflowSize != _overflowSize || inputSize != _inputSize)
        {
            _overflowSize = overflowSize;
            _inputSize = inputSize;
            Owner?.Panel?.InvalidateMeasure();
        }

        DropIndicator?.Measure(new Size(0, 0));

        var desired = default(Size);
        foreach (var child in Children)
        {
            if (child != Overflow && child != Input && child != DropIndicator)
            {
                child.Measure(availableSize);
                desired = child.DesiredSize;
            }
        }

        return desired;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        foreach (var child in Children)
        {
            if (child != Overflow && child != Input && child != DropIndicator)
            {
                child.Arrange(new Rect(0, 0, finalSize.Width, finalSize.Height));
            }
        }

        var panel = Owner?.Panel;
        Overflow?.Arrange(panel?.OverflowRect ?? ChipPanel.OffScreen);
        Input?.Arrange(panel?.InputRect ?? ChipPanel.OffScreen);

        DropIndicator?.Arrange(Owner?.DropIndicatorRect ?? ChipPanel.OffScreen);

        return finalSize;
    }
}
