using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Windows.Foundation;

namespace DevWinUI;

public partial class SegmentedTogglePanel : Panel
{
    public double Spacing
    {
        get { return (double)GetValue(SpacingProperty); }
        set { SetValue(SpacingProperty, value); }
    }

    public static readonly DependencyProperty SpacingProperty =
        DependencyProperty.Register(nameof(Spacing), typeof(double), typeof(SegmentedTogglePanel), new PropertyMetadata(0.0, OnLayoutPropertyChanged));

    public Orientation Orientation
    {
        get { return (Orientation)GetValue(OrientationProperty); }
        set { SetValue(OrientationProperty, value); }
    }

    public static readonly DependencyProperty OrientationProperty =
        DependencyProperty.Register(nameof(Orientation), typeof(Orientation), typeof(SegmentedTogglePanel), new PropertyMetadata(Orientation.Horizontal, OnLayoutPropertyChanged));

    private static void OnLayoutPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((SegmentedTogglePanel)d).InvalidateMeasure();
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var count = GetVisibleChildCount();
        if (count == 0)
        {
            return new Size(0, 0);
        }

        var isVertical = ResolveOrientation() == Orientation.Vertical;
        var totalSpacing = Spacing * (count - 1);
        var available = isVertical ? availableSize.Height : availableSize.Width;
        var slot = double.IsInfinity(available)
            ? double.PositiveInfinity
            : Math.Max(0, (available - totalSpacing) / count);

        var childAvailableSize = isVertical
            ? new Size(availableSize.Width, slot)
            : new Size(slot, availableSize.Height);

        double maxWidth = 0;
        double maxHeight = 0;

        foreach (var child in Children)
        {
            if (child.Visibility != Visibility.Visible)
            {
                continue;
            }

            child.Measure(childAvailableSize);
            maxWidth = Math.Max(maxWidth, child.DesiredSize.Width);
            maxHeight = Math.Max(maxHeight, child.DesiredSize.Height);
        }

        return isVertical
            ? new Size(maxWidth, (maxHeight * count) + totalSpacing)
            : new Size((maxWidth * count) + totalSpacing, maxHeight);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var count = GetVisibleChildCount();
        if (count == 0)
        {
            return finalSize;
        }

        var isVertical = ResolveOrientation() == Orientation.Vertical;
        var totalSpacing = Spacing * (count - 1);
        var slot = Math.Max(0, ((isVertical ? finalSize.Height : finalSize.Width) - totalSpacing) / count);
        double position = 0;

        foreach (var child in Children)
        {
            if (child.Visibility != Visibility.Visible)
            {
                continue;
            }

            child.Arrange(isVertical
                ? new Rect(0, position, finalSize.Width, slot)
                : new Rect(position, 0, slot, finalSize.Height));

            position += slot + Spacing;
        }

        return finalSize;
    }

    private Orientation ResolveOrientation()
    {
        return ItemsControl.GetItemsOwner(this) is SegmentedToggle owner ? owner.Orientation : Orientation;
    }

    private int GetVisibleChildCount()
    {
        var count = 0;
        foreach (var child in Children)
        {
            if (child.Visibility == Visibility.Visible)
            {
                count++;
            }
        }

        return count;
    }
}
