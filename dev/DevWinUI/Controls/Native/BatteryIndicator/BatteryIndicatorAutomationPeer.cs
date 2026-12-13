using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;

namespace DevWinUI;

public sealed partial class BatteryIndicatorAutomationPeer(BatteryIndicator owner) : FrameworkElementAutomationPeer(owner), IRangeValueProvider
{
    private BatteryIndicator Indicator => (BatteryIndicator)Owner;

    public bool IsReadOnly => true;

    public double LargeChange => 10;

    public double SmallChange => 1;

    public double Maximum => 100;

    public double Minimum => 0;

    public double Value => Indicator.NormalizedLevel;

    public void SetValue(double value) => throw new ElementNotEnabledException();

    protected override string GetClassNameCore() => nameof(BatteryIndicator);

    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ProgressBar;

    protected override string GetNameCore()
    {
        var name = base.GetNameCore();
        if (!string.IsNullOrEmpty(name))
        {
            return name;
        }

        return Indicator.IsCharging ? Strings.BatteryIndicator_Charging.GetLocalized() : Strings.BatteryIndicator_Name.GetLocalized();
    }

    protected override object GetPatternCore(PatternInterface patternInterface)
    {
        return patternInterface == PatternInterface.RangeValue
            ? this
            : base.GetPatternCore(patternInterface);
    }

    internal void RaiseValueChanged(double oldValue, double newValue)
    {
        RaisePropertyChangedEvent(RangeValuePatternIdentifiers.ValueProperty, oldValue, newValue);
    }
}
