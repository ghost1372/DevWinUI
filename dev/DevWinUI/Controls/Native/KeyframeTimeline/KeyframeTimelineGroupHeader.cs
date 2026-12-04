using Microsoft.UI.Xaml.Automation.Peers;

namespace DevWinUI;

[TemplatePart(Name = ExpandButtonName, Type = typeof(Button))]
internal sealed partial class KeyframeTimelineGroupHeader : Control
{
    private const string ExpandButtonName = "PART_ExpandButton";

    private Button? _expandButton;

    public KeyframeTimelineGroupHeader(KeyframeTimelineTrackGroup group)
    {
        DefaultStyleKey = typeof(KeyframeTimelineGroupHeader);
        DataContext = group;
        Group = group;
    }

    public KeyframeTimelineTrackGroup Group { get; }

    protected override AutomationPeer OnCreateAutomationPeer() => new KeyframeTimelineGroupHeaderAutomationPeer(this);

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _expandButton?.Click -= ExpandButton_Click;

        _expandButton = GetTemplateChild(ExpandButtonName) as Button;

        _expandButton?.Click += ExpandButton_Click;

        VisualStateManager.GoToState(this, Group.IsExpanded ? "Expanded" : "Collapsed", false);
    }

    private void ExpandButton_Click(object sender, RoutedEventArgs e)
    {
        Group.IsExpanded = !Group.IsExpanded;
    }
}
