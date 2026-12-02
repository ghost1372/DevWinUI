namespace DevWinUI;

public sealed partial class GradientStopEventArgs(GradientEditorStop stop) : EventArgs
{
    public GradientEditorStop Stop { get; } = stop;
}
