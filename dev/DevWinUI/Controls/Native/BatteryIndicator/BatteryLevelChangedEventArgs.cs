namespace DevWinUI;

public sealed partial class BatteryLevelChangedEventArgs(double oldLevel, double newLevel) : EventArgs
{
    public double OldLevel { get; } = oldLevel;

    public double NewLevel { get; } = newLevel;
}
