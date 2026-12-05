namespace DevWinUI;

public partial class TimeSpanPickerValueChangedEventArgs(TimeSpan? oldValue, TimeSpan? newValue) : EventArgs
{
    public TimeSpan? OldValue { get; } = oldValue;

    public TimeSpan? NewValue { get; } = newValue;
}
