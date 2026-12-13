using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;

namespace DevWinUI;

public sealed partial class KeyframeTimelineAutomationPeer(KeyframeTimeline owner) : FrameworkElementAutomationPeer(owner), ISelectionProvider, IRangeValueProvider
{
    private readonly KeyframeTimeline _owner = owner;

    public bool CanSelectMultiple => true;

    public bool IsSelectionRequired => false;

    public bool IsReadOnly => !_owner.IsEnabled;

    public double Minimum => 0;

    public double Maximum => _owner.Duration;

    public double Value => _owner.Position;

    public double SmallChange => Step;

    public double LargeChange => Step * 10;

    private double Step => _owner.EffectiveSnapInterval > 0 ? _owner.EffectiveSnapInterval : 0.1;

    public IRawElementProviderSimple[] GetSelection()
    {
        var thumbs = _owner.GetSelectedThumbs();
        var providers = new IRawElementProviderSimple[thumbs.Count];

        for (var i = 0; i < thumbs.Count; i++)
        {
            providers[i] = ProviderFromPeer(CreatePeerForElement(thumbs[i]));
        }

        return providers;
    }

    public void SetValue(double value)
    {
        if (!IsEnabled())
        {
            throw new ElementNotEnabledException();
        }

        _owner.Position = value;
    }

    internal void RaisePositionChanged(double oldValue, double newValue)
    {
        RaisePropertyChangedEvent(RangeValuePatternIdentifiers.ValueProperty, oldValue, newValue);
    }

    protected override object? GetPatternCore(PatternInterface patternInterface) => patternInterface switch
    {
        PatternInterface.Selection or PatternInterface.RangeValue => this,
        _ => base.GetPatternCore(patternInterface),
    };

    protected override string GetClassNameCore() => nameof(KeyframeTimeline);

    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Custom;

    protected override string GetLocalizedControlTypeCore() => Strings.KeyframeTimeline_ControlType.GetLocalized();

    protected override string GetNameCore()
    {
        var name = base.GetNameCore();
        return string.IsNullOrEmpty(name) ? Strings.KeyframeTimeline_Name.GetLocalized() : name;
    }
}
