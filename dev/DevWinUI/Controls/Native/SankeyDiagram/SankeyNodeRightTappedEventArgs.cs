namespace DevWinUI;

public sealed partial class SankeyNodeRightTappedEventArgs(SankeyNode node, Point position) : EventArgs
{
    public SankeyNode Node { get; } = node;

    public Point Position { get; } = position;
}
