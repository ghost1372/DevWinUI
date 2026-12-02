namespace DevWinUI;

public sealed partial class SpeedDialNavigationChangedEventArgs(SpeedDialItem? oldGroup, SpeedDialItem? newGroup, int depth) : EventArgs
{
    public SpeedDialItem? OldGroup { get; } = oldGroup;

    public SpeedDialItem? NewGroup { get; } = newGroup;

    public int Depth { get; } = depth;
}
