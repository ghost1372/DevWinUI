using System.Globalization;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;

namespace DevWinUI;

internal sealed partial class KeyframeTimelineKeyframeThumbAutomationPeer(KeyframeTimelineKeyframeThumb owner) : FrameworkElementAutomationPeer(owner), ISelectionItemProvider
{
    private readonly KeyframeTimelineKeyframeThumb _owner = owner;

    public bool IsSelected => _owner.IsSelected;

    public IRawElementProviderSimple SelectionContainer => ProviderFromPeer(CreatePeerForElement(_owner.Timeline));

    public void Select()
    {
        EnsureEnabled();
        _owner.Timeline.SelectFromAutomation(_owner.Keyframe, false);
    }

    public void AddToSelection()
    {
        EnsureEnabled();
        _owner.Timeline.SelectFromAutomation(_owner.Keyframe, true);
    }

    public void RemoveFromSelection()
    {
        EnsureEnabled();
        _owner.Timeline.DeselectFromAutomation(_owner.Keyframe);
    }

    internal void RaiseIsSelectedChanged(bool oldValue, bool newValue)
    {
        RaisePropertyChangedEvent(SelectionItemPatternIdentifiers.IsSelectedProperty, oldValue, newValue);
    }

    protected override object? GetPatternCore(PatternInterface patternInterface) => patternInterface switch
    {
        PatternInterface.SelectionItem => this,
        _ => base.GetPatternCore(patternInterface),
    };

    protected override string GetClassNameCore() => nameof(KeyframeTimelineKeyframeThumb);

    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ListItem;

    protected override string GetNameCore()
    {
        var name = base.GetNameCore();

        if (!string.IsNullOrEmpty(name))
        {
            return name;
        }

        var keyframe = _owner.Keyframe;

        return string.Format(
            CultureInfo.CurrentCulture,
            Strings.KeyframeTimeline_KeyframeNameFormat.GetLocalized(),
            _owner.Track.Name,
            _owner.Timeline.FormatTime(keyframe.Time),
            keyframe.Value,
            KeyframeTimeline.GetEasingDisplayName(keyframe.Easing));
    }

    private void EnsureEnabled()
    {
        if (!IsEnabled())
        {
            throw new ElementNotEnabledException();
        }
    }
}
