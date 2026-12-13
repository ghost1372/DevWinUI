using Microsoft.UI.Xaml.Automation.Peers;

namespace DevWinUI;

public sealed partial class SignalStrengthAutomationPeer(SignalStrength owner) : FrameworkElementAutomationPeer(owner)
{
    protected override string GetClassNameCore()
    {
        return nameof(SignalStrength);
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.Image;
    }

    protected override string GetNameCore()
    {
        var name = base.GetNameCore();
        if (!string.IsNullOrEmpty(name))
        {
            return name;
        }

        var owner = (SignalStrength)Owner;
        return owner.IsOffline
            ? Strings.SignalStrength_Offline.GetLocalized()
            : Strings.SignalStrength_LevelFormat.GetLocalized(owner.EffectiveLevel, owner.EffectiveBarCount);
    }
}
