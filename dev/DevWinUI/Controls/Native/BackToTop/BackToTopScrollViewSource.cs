namespace DevWinUI;

internal sealed partial class BackToTopScrollViewSource(ScrollView scrollView) : BackToTopScrollSource
{
    private readonly ScrollView _scrollView = scrollView;

    public override FrameworkElement Element
    {
        get { return _scrollView; }
    }

    public override object? Content
    {
        get { return _scrollView.Content; }
    }

    public override double VerticalOffset
    {
        get { return _scrollView.VerticalOffset; }
    }

    public override double HorizontalOffset
    {
        get { return _scrollView.HorizontalOffset; }
    }

    public override double ScrollableHeight
    {
        get { return _scrollView.ScrollableHeight; }
    }

    public override double ScrollableWidth
    {
        get { return _scrollView.ScrollableWidth; }
    }

    public override double ViewportHeight
    {
        get { return _scrollView.ViewportHeight; }
    }

    public override double ViewportWidth
    {
        get { return _scrollView.ViewportWidth; }
    }

    public override void Hook()
    {
        _scrollView.ViewChanged += OnViewChanged;
        _scrollView.StateChanged += OnStateChanged;
        _scrollView.ExtentChanged += OnExtentChanged;
        _scrollView.SizeChanged += OnSizeChanged;
    }

    public override void Unhook()
    {
        _scrollView.ViewChanged -= OnViewChanged;
        _scrollView.StateChanged -= OnStateChanged;
        _scrollView.ExtentChanged -= OnExtentChanged;
        _scrollView.SizeChanged -= OnSizeChanged;
    }

    public override void ChangeView(double? horizontalOffset, double? verticalOffset, bool disableAnimation)
    {
        var animationMode = disableAnimation ? ScrollingAnimationMode.Disabled : ScrollingAnimationMode.Auto;
        _scrollView.ScrollTo(
            horizontalOffset ?? _scrollView.HorizontalOffset,
            verticalOffset ?? _scrollView.VerticalOffset,
            new ScrollingScrollOptions(animationMode, ScrollingSnapPointsMode.Ignore));
    }

    private void OnViewChanged(ScrollView sender, object args)
    {
        RaiseViewChanged(sender.State != ScrollingInteractionState.Idle);
    }

    private void OnStateChanged(ScrollView sender, object args)
    {
        if (sender.State == ScrollingInteractionState.Idle)
        {
            RaiseViewChanged(false);
        }
    }

    private void OnExtentChanged(ScrollView sender, object args)
    {
        RaiseScrollableSizeChanged();
    }

    private void OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        RaiseScrollableSizeChanged();
    }
}
