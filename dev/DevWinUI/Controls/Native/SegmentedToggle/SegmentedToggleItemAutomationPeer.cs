using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;

namespace DevWinUI;

public partial class SegmentedToggleItemAutomationPeer(SegmentedToggleItem owner) : FrameworkElementAutomationPeer(owner), ISelectionItemProvider
{
    private SegmentedToggleItem Item
    {
        get { return (SegmentedToggleItem)Owner; }
    }

    public bool IsSelected
    {
        get { return Item.IsSelected; }
    }

    public IRawElementProviderSimple? SelectionContainer
    {
        get
        {
            if (ItemsControl.ItemsControlFromItemContainer(Item) is UIElement owner &&
                CreatePeerForElement(owner) is AutomationPeer peer)
            {
                return ProviderFromPeer(peer);
            }

            return null;
        }
    }

    public void AddToSelection()
    {
        Select();
    }

    public void RemoveFromSelection()
    {
    }

    public void Select()
    {
        if (IsEnabled())
        {
            Item.IsSelected = true;
        }
    }

    internal void RaiseIsSelectedChanged(bool oldValue, bool newValue)
    {
        RaisePropertyChangedEvent(SelectionItemPatternIdentifiers.IsSelectedProperty, oldValue, newValue);

        if (newValue)
        {
            RaiseAutomationEvent(AutomationEvents.SelectionItemPatternOnElementSelected);
        }
    }

    protected override object GetPatternCore(PatternInterface patternInterface)
    {
        if (patternInterface == PatternInterface.SelectionItem)
        {
            return this;
        }

        return base.GetPatternCore(patternInterface);
    }

    protected override AutomationControlType GetAutomationControlTypeCore()
    {
        return AutomationControlType.ListItem;
    }

    protected override string GetClassNameCore()
    {
        return nameof(SegmentedToggleItem);
    }

    protected override string GetNameCore()
    {
        var name = base.GetNameCore();
        if (!string.IsNullOrEmpty(name))
        {
            return name;
        }

        var content = Item.Content switch
        {
            null => string.Empty,
            UIElement => string.Empty,
            object value => value.ToString() ?? string.Empty
        };

        if (!Item.TryGetBadge(out var badge))
        {
            return content;
        }

        var badgeText = badge < 0 ? Strings.SegmentedToggle_NewBadge.GetLocalized() : badge.ToString(CultureInfo.CurrentCulture);
        return content.Length == 0 ? badgeText : $"{content}, {badgeText}";
    }
}
