namespace DevWinUI;

public partial class ThermometerGaugeValueChangedEventArgs(double oldValue, double newValue) : EventArgs
{
    public double OldValue { get; } = oldValue;

    public double NewValue { get; } = newValue;
}
