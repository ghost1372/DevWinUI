namespace DevWinUI;

public sealed partial class BatteryStateChangedEventArgs(BatteryState oldState, BatteryState newState) : EventArgs
{
    public BatteryState OldState { get; } = oldState;

    public BatteryState NewState { get; } = newState;
}
