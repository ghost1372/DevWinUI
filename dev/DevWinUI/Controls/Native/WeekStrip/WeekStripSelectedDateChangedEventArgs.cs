namespace DevWinUI;

public sealed partial class WeekStripSelectedDateChangedEventArgs(DateTimeOffset? oldDate, DateTimeOffset? newDate) : EventArgs
{
    public DateTimeOffset? OldDate { get; } = oldDate;

    public DateTimeOffset? NewDate { get; } = newDate;
}
