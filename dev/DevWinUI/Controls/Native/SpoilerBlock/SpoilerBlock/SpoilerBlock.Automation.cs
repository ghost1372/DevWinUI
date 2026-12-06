using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;

namespace DevWinUI;

public sealed partial class SpoilerBlock
{
    private sealed partial class SpoilerBlockAutomationPeer(SpoilerBlock owner) : FrameworkElementAutomationPeer(owner), IInvokeProvider
    {
        private readonly SpoilerBlock _owner = owner;

        public void Invoke()
        {
            if (!_owner.IsRevealed)
            {
                _owner.RequestReveal(SpoilerBlockRevealSource.Automation, null, _owner.RevealMode != SpoilerBlockRevealMode.Click);
            }
        }

        public void RaiseChanges(bool structureChanged)
        {
            RaisePropertyChangedEvent(AutomationElementIdentifiers.NameProperty, string.Empty, GetName());
            RaisePropertyChangedEvent(AutomationElementIdentifiers.HelpTextProperty, string.Empty, GetHelpText());

            if (structureChanged)
            {
                RaiseAutomationEvent(AutomationEvents.StructureChanged);
            }
        }

        protected override string GetClassNameCore()
        {
            return nameof(SpoilerBlock);
        }

        protected override string GetNameCore()
        {
            var name = AutomationProperties.GetName(_owner);

            if (!string.IsNullOrEmpty(name))
            {
                return name;
            }

            return _owner.IsRevealed ? base.GetNameCore() : _owner.HiddenAutomationName ?? string.Empty;
        }

        protected override string GetHelpTextCore()
        {
            var helpText = AutomationProperties.GetHelpText(_owner);

            if (!string.IsNullOrEmpty(helpText) || _owner.IsRevealed)
            {
                return helpText;
            }

            return _owner.HintText ?? string.Empty;
        }

        protected override IList<AutomationPeer>? GetChildrenCore()
        {
            return _owner.IsRevealed ? base.GetChildrenCore() : null;
        }

        protected override AutomationControlType GetAutomationControlTypeCore()
        {
            return _owner.IsRevealed ? AutomationControlType.Group : AutomationControlType.Button;
        }

        protected override object GetPatternCore(PatternInterface patternInterface)
        {
            return patternInterface == PatternInterface.Invoke && !_owner.IsRevealed
                ? this
                : base.GetPatternCore(patternInterface);
        }
    }
}
