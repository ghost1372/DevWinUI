namespace DevWinUI;

internal sealed partial class BackToTopScrollViewerSource(ScrollViewer scrollViewer) : BackToTopScrollSource
{
    private readonly ScrollViewer _scrollViewer = scrollViewer;
    private long _heightToken;
    private long _widthToken;

    public override FrameworkElement Element
    {
        get { return _scrollViewer; }
    }

    public override object? Content
    {
        get { return _scrollViewer.Content; }
    }

    public override double VerticalOffset
    {
        get { return _scrollViewer.VerticalOffset; }
    }

    public override double HorizontalOffset
    {
        get { return _scrollViewer.HorizontalOffset; }
    }

    public override double ScrollableHeight
    {
        get { return _scrollViewer.ScrollableHeight; }
    }

    public override double ScrollableWidth
    {
        get { return _scrollViewer.ScrollableWidth; }
    }

    public override double ViewportHeight
    {
        get { return _scrollViewer.ViewportHeight; }
    }

    public override double ViewportWidth
    {
        get { return _scrollViewer.ViewportWidth; }
    }

    public override void Hook()
    {
        _scrollViewer.ViewChanged += OnViewChanged;
        _heightToken = _scrollViewer.RegisterPropertyChangedCallback(ScrollViewer.ScrollableHeightProperty, OnScrollableSizeChanged);
        _widthToken = _scrollViewer.RegisterPropertyChangedCallback(ScrollViewer.ScrollableWidthProperty, OnScrollableSizeChanged);
    }

    public override void Unhook()
    {
        _scrollViewer.ViewChanged -= OnViewChanged;
        _scrollViewer.UnregisterPropertyChangedCallback(ScrollViewer.ScrollableHeightProperty, _heightToken);
        _scrollViewer.UnregisterPropertyChangedCallback(ScrollViewer.ScrollableWidthProperty, _widthToken);
    }

    public override void ChangeView(double? horizontalOffset, double? verticalOffset, bool disableAnimation)
    {
        _scrollViewer.ChangeView(horizontalOffset, verticalOffset, null, disableAnimation);
    }

    private void OnViewChanged(object? sender, ScrollViewerViewChangedEventArgs e)
    {
        RaiseViewChanged(e.IsIntermediate);
    }

    private void OnScrollableSizeChanged(DependencyObject sender, DependencyProperty dp)
    {
        RaiseScrollableSizeChanged();
    }
}
