namespace DevWinUI;

public sealed partial class SankeyLinkRightTappedEventArgs(SankeyLink link, Point position) : EventArgs
{
    public SankeyLink Link { get; } = link;

    public Point Position { get; } = position;
}
