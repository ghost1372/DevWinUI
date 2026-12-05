namespace DevWinUI;

public sealed partial class BackToTopInvokingEventArgs(BackToTopScrollEdge edge, bool isReturn) : EventArgs
{
    public BackToTopScrollEdge Edge { get; } = edge;

    public bool IsReturn { get; } = isReturn;

    public bool Cancel { get; set; }
}
