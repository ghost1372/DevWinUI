namespace DevWinUI;

public sealed partial class SpotlightOverlayStep
{
    public SpotlightOverlayStep()
    {
    }

    public SpotlightOverlayStep(FrameworkElement? target, string title = "", string message = "")
    {
        Target = target;
        Title = title;
        Message = message;
    }

    public FrameworkElement? Target { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public SpotlightOverlayShape? Shape { get; set; }

    public Thickness? Padding { get; set; }

    public double? CornerRadius { get; set; }

    public SpotlightOverlayPlacement? Placement { get; set; }

    public object? Tag { get; set; }
}
