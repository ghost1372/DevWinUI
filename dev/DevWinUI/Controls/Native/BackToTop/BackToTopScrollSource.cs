namespace DevWinUI;

internal abstract partial class BackToTopScrollSource
{
    public abstract FrameworkElement Element { get; }

    public abstract object? Content { get; }

    public abstract double VerticalOffset { get; }

    public abstract double HorizontalOffset { get; }

    public abstract double ScrollableHeight { get; }

    public abstract double ScrollableWidth { get; }

    public abstract double ViewportHeight { get; }

    public abstract double ViewportWidth { get; }

    public event Action<bool>? ViewChanged;

    public event Action? ScrollableSizeChanged;

    public abstract void Hook();

    public abstract void Unhook();

    public abstract void ChangeView(double? horizontalOffset, double? verticalOffset, bool disableAnimation);

    protected void RaiseViewChanged(bool isIntermediate)
    {
        ViewChanged?.Invoke(isIntermediate);
    }

    protected void RaiseScrollableSizeChanged()
    {
        ScrollableSizeChanged?.Invoke();
    }

    public static BackToTopScrollSource? Find(DependencyObject? root)
    {
        if (root is null)
        {
            return null;
        }

        var source = Create(root);
        if (source is not null)
        {
            return source;
        }

        if (root is Control control)
        {
            control.ApplyTemplate();
        }

        return FindDescendant(root);
    }

    private static BackToTopScrollSource? FindDescendant(DependencyObject parent)
    {
        var count = VisualTreeHelper.GetChildrenCount(parent);
        for (var i = 0; i < count; i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            var source = Create(child) ?? FindDescendant(child);
            if (source is not null)
            {
                return source;
            }
        }

        return null;
    }

    private static BackToTopScrollSource? Create(DependencyObject element)
    {
        return element switch
        {
            ScrollViewer scrollViewer => new BackToTopScrollViewerSource(scrollViewer),
            ScrollView scrollView => new BackToTopScrollViewSource(scrollView),
            _ => null
        };
    }
}
