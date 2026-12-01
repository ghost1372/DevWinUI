namespace DevWinUI;

public sealed partial class SignalLevelChangedEventArgs : EventArgs
{
    public SignalLevelChangedEventArgs(int oldLevel, int newLevel)
    {
        OldLevel = oldLevel;
        NewLevel = newLevel;
    }

    public int OldLevel { get; }

    public int NewLevel { get; }
}
