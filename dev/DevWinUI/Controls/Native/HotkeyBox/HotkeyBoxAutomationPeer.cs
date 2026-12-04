using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;

namespace DevWinUI;

public sealed partial class HotkeyBoxAutomationPeer(HotkeyBox owner) : FrameworkElementAutomationPeer(owner), IValueProvider
{
    private readonly HotkeyBox _owner = owner;

    public bool IsReadOnly => !_owner.IsEnabled;

    public string Value => _owner.Hotkey;

    public void SetValue(string value)
    {
        if (!_owner.IsEnabled)
        {
            throw new ElementNotEnabledException();
        }

        if (!HotkeyBox.TryParse(value, out var key, out var modifiers))
        {
            throw new ArgumentException("Invalid hotkey.", nameof(value));
        }

        _owner.SetHotkey(key, modifiers);
    }

    internal void RaiseValueChanged(string oldValue, string newValue)
    {
        RaisePropertyChangedEvent(ValuePatternIdentifiers.ValueProperty, oldValue, newValue);
    }

    protected override string GetClassNameCore()
    {
        return nameof(HotkeyBox);
    }

    protected override string GetNameCore()
    {
        var name = base.GetNameCore();
        return string.IsNullOrEmpty(name) ? _owner.PlaceholderText : name;
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.Edit;
    }

    protected override object GetPatternCore(PatternInterface patternInterface)
    {
        return patternInterface == PatternInterface.Value ? this : base.GetPatternCore(patternInterface);
    }
}
