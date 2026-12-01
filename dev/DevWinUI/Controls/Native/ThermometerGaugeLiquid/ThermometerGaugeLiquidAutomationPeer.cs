using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;

namespace DevWinUI;

public partial class ThermometerGaugeLiquidAutomationPeer(ThermometerGaugeLiquid owner) : FrameworkElementAutomationPeer(owner), IRangeValueProvider
{
    private readonly ThermometerGaugeLiquid _owner = owner;

    public bool IsReadOnly => true;

    public double LargeChange => double.NaN;

    public double SmallChange => double.NaN;

    public double Maximum => _owner.Maximum;

    public double Minimum => _owner.Minimum;

    public double Value => _owner.Value;

    public void SetValue(double value)
    {
        throw new InvalidOperationException("The thermometer gauge is read-only.");
    }

    internal void RaiseValueChanged(double oldValue, double newValue)
    {
        RaisePropertyChangedEvent(RangeValuePatternIdentifiers.ValueProperty, oldValue, newValue);
    }

    protected override string GetClassNameCore()
    {
        return nameof(ThermometerGaugeLiquid);
    }

    protected override string GetNameCore()
    {
        var name = base.GetNameCore();
        return string.IsNullOrEmpty(name) ? _owner.Caption : name;
    }

    protected override string GetHelpTextCore()
    {
        var helpText = base.GetHelpTextCore();
        return string.IsNullOrEmpty(helpText) ? _owner.Description : helpText;
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.ProgressBar;
    }

    protected override IList<AutomationPeer> GetChildrenCore()
    {
        return [];
    }

    protected override object GetPatternCore(PatternInterface patternInterface)
    {
        return patternInterface == PatternInterface.RangeValue ? this : base.GetPatternCore(patternInterface);
    }
}
