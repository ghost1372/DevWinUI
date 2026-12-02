namespace DevWinUI;

public sealed partial class StopDragEventArgs(GradientEditorStop stop, double startOffset, double endOffset, bool wasRemoved) : EventArgs
{
    public GradientEditorStop Stop { get; } = stop;
    public double StartOffset { get; } = startOffset;
    public double EndOffset { get; } = endOffset;
    public bool WasRemoved { get; } = wasRemoved;
}
