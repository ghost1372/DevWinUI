namespace DevWinUI;

public sealed partial class SpotlightStep
{
    public SpotlightStep()
    {
    }

    public SpotlightStep(FrameworkElement? target, string title = "", string message = "")
    {
        Target = target;
        Title = title;
        Message = message;
    }

    public FrameworkElement? Target { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public SpotlightShape? Shape { get; set; }

    public Thickness? Padding { get; set; }

    public double? CornerRadius { get; set; }

    public SpotlightPlacement? Placement { get; set; }

    public object? Tag { get; set; }
}
