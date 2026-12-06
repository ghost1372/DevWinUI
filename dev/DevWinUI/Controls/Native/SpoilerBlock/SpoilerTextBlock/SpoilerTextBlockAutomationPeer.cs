using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;

namespace DevWinUI;

public sealed partial class SpoilerTextBlock
{
    private sealed partial class SpoilerTextBlockAutomationPeer(SpoilerTextBlock owner) : FrameworkElementAutomationPeer(owner), IInvokeProvider
    {
        private readonly SpoilerTextBlock _owner = owner;

        public void Invoke()
        {
            if (_owner.HasHiddenSpans)
            {
                _owner.RequestReveal(null, SpoilerBlockRevealSource.Automation, null);
            }
        }

        public void RaiseChanges()
        {
            RaisePropertyChangedEvent(AutomationElementIdentifiers.NameProperty, string.Empty, GetName());
        }

        protected override string GetClassNameCore()
        {
            return nameof(SpoilerTextBlock);
        }

        protected override string GetNameCore()
        {
            var name = AutomationProperties.GetName(_owner);

            return !string.IsNullOrEmpty(name) ? name : _owner.GetAccessibleText();
        }

        protected override IList<AutomationPeer>? GetChildrenCore()
        {
            return null;
        }

        protected override AutomationControlType GetAutomationControlTypeCore()
        {
            return AutomationControlType.Text;
        }

        protected override object GetPatternCore(PatternInterface patternInterface)
        {
            return patternInterface == PatternInterface.Invoke && _owner.HasHiddenSpans
                ? this
                : base.GetPatternCore(patternInterface);
        }
    }
}
