namespace DevWinUIGallery.Views;

public sealed partial class TypingIndicatorPage : Page
{
    public TypingIndicatorPage()
    {
        InitializeComponent();
    }

    public TimeSpan ToTimeSpan(double seconds) => TimeSpan.FromSeconds(seconds);

    private void PlayButton_Click(object sender, RoutedEventArgs e)
    {
        Indicator.Play(3);
    }

    private void RestartButton_Click(object sender, RoutedEventArgs e)
    {
        Indicator.RepeatCount = 0;
        Indicator.Start();
        Indicator.Restart();
    }

    private void Indicator_IsActiveChanged(TypingIndicator sender, bool isActive)
    {
        if (StatusText is not null)
        {
            StatusText.Text = isActive ? "Typing…" : "Stopped";
        }
    }

    private void Indicator_Completed(TypingIndicator sender, object? args)
    {
        StatusText.Text = "Finished playing";
    }

    private void ControlExample_ResetRequested(object? sender, EventArgs e)
    {
        Indicator.RepeatCount = 0;
        Indicator.IsActive = true;
        Indicator.Text = "Alex is typing";
        Indicator.ShowText = true;
        Indicator.TextPlacement = TypingTextPlacement.Right;
        Indicator.TextFontSize = 12;
        Indicator.AnimationKind = TypingIndicatorAnimation.Bounce;
        Indicator.BounceHeight = 6;
        Indicator.HideWhenInactive = false;
        Indicator.RespectSystemAnimations = true;
        Indicator.ShowBubble = true;
        Indicator.BubbleShape = TypingBubbleShape.TailBottomLeft;
        Indicator.BubbleRadius = 18;
        Indicator.TailRadius = 4;
        Indicator.DotShape = TypingDotShape.Circle;
        Indicator.DotSize = 8;
        Indicator.DotSpacing = 5;
        SldDotCount.Value = 3;
        SldCycle.Value = 1.1;
        StatusText.Text = "Typing…";
    }
}
