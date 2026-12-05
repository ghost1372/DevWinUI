using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;

namespace DevWinUI;

public partial class TimeSpanPickerSegmentAutomationPeer(TimeSpanPickerSegment owner) : FrameworkElementAutomationPeer(owner), IRangeValueProvider
{
    private TimeSpanPickerSegment Segment => (TimeSpanPickerSegment)Owner;

    public bool IsReadOnly => !Segment.IsEnabled;

    public double LargeChange => Segment.LargeChange;

    public double Maximum => Segment.Maximum;

    public double Minimum => Segment.Minimum;

    public double SmallChange => Math.Max(1, Segment.Increment);

    public double Value => Segment.Value;

    public void SetValue(double value)
    {
        if (IsReadOnly)
        {
            return;
        }

        Segment.Value = (int)Math.Round(value);
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.Spinner;
    }

    protected override string GetClassNameCore()
    {
        return nameof(TimeSpanPickerSegment);
    }

    protected override string GetNameCore()
    {
        var name = base.GetNameCore();
        return string.IsNullOrEmpty(name) ? Segment.Header ?? string.Empty : name;
    }

    protected override object GetPatternCore(PatternInterface patternInterface)
    {
        return patternInterface == PatternInterface.RangeValue ? this : base.GetPatternCore(patternInterface);
    }

    internal void RaiseValueChanged(int oldValue, int newValue)
    {
        RaisePropertyChangedEvent(RangeValuePatternIdentifiers.ValueProperty, (double)oldValue, (double)newValue);
    }
}
