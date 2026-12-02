namespace DevWinUI;

[TemplateVisualState(Name = "Normal", GroupName = "HighlightStates")]
[TemplateVisualState(Name = "Highlighted", GroupName = "HighlightStates")]
[TemplateVisualState(Name = "Dimmed", GroupName = "HighlightStates")]
[TemplateVisualState(Name = "Unselected", GroupName = "SelectionStates")]
[TemplateVisualState(Name = "Selected", GroupName = "SelectionStates")]
[TemplateVisualState(Name = "Unpinned", GroupName = "PinStates")]
[TemplateVisualState(Name = "Pinned", GroupName = "PinStates")]
[TemplateVisualState(Name = "Group0", GroupName = "GroupStates")]
[TemplateVisualState(Name = "Group1", GroupName = "GroupStates")]
[TemplateVisualState(Name = "Group2", GroupName = "GroupStates")]
[TemplateVisualState(Name = "Group3", GroupName = "GroupStates")]
[TemplateVisualState(Name = "Group4", GroupName = "GroupStates")]
[TemplateVisualState(Name = "Group5", GroupName = "GroupStates")]
[TemplateVisualState(Name = "Group6", GroupName = "GroupStates")]
[TemplateVisualState(Name = "Group7", GroupName = "GroupStates")]
[TemplateVisualState(Name = "GroupCustom", GroupName = "GroupStates")]
[TemplateVisualState(Name = "LabelCollapsed", GroupName = "LabelStates")]
[TemplateVisualState(Name = "LabelVisible", GroupName = "LabelStates")]
public sealed partial class NetworkGraphNodeItem : Control
{
    private const int GroupCount = 8;

    private static readonly string[] HighlightStateNames = ["Normal", "Highlighted", "Dimmed"];

    private static readonly string[] GroupStateNames =
    [
        "Group0", "Group1", "Group2", "Group3", "Group4", "Group5", "Group6", "Group7"
    ];

    private bool _isTemplateApplied;
    private NetworkGraphHighlightState _highlight;
    private int _group;
    private bool _hasCustomFill;
    private bool _showLabel;
    private bool _isSelected;
    private bool _isPinned;

    public NetworkGraphNodeItem()
    {
        DefaultStyleKey = typeof(NetworkGraphNodeItem);
    }

    public double Diameter
    {
        get { return (double)GetValue(DiameterProperty); }
        set { SetValue(DiameterProperty, value); }
    }

    public static readonly DependencyProperty DiameterProperty =
        DependencyProperty.Register(nameof(Diameter), typeof(double), typeof(NetworkGraphNodeItem), new PropertyMetadata(16.0));

    public string Label
    {
        get { return (string)GetValue(LabelProperty); }
        set { SetValue(LabelProperty, value); }
    }

    public static readonly DependencyProperty LabelProperty =
        DependencyProperty.Register(nameof(Label), typeof(string), typeof(NetworkGraphNodeItem), new PropertyMetadata(string.Empty, OnLabelChanged));

    internal NetworkGraphNode? Node { get; set; }

    private static void OnLabelChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((NetworkGraphNodeItem)d).UpdateStates();
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _isTemplateApplied = true;
        UpdateStates();
    }

    internal void Configure(int group, bool hasCustomFill, bool showLabel)
    {
        _group = ((group % GroupCount) + GroupCount) % GroupCount;
        _hasCustomFill = hasCustomFill;
        _showLabel = showLabel;
        UpdateStates();
    }

    internal void SetMarkers(bool isSelected, bool isPinned)
    {
        _isSelected = isSelected;
        _isPinned = isPinned;
        UpdateStates();
    }

    internal void SetHighlight(NetworkGraphHighlightState state)
    {
        if (_highlight == state)
        {
            return;
        }

        _highlight = state;
        UpdateStates();
    }

    private void UpdateStates()
    {
        if (!_isTemplateApplied)
        {
            return;
        }

        VisualStateManager.GoToState(this, HighlightStateNames[(int)_highlight], false);
        VisualStateManager.GoToState(this, _isSelected ? "Selected" : "Unselected", false);
        VisualStateManager.GoToState(this, _isPinned ? "Pinned" : "Unpinned", false);
        VisualStateManager.GoToState(this, _hasCustomFill ? "GroupCustom" : GroupStateNames[_group], false);
        VisualStateManager.GoToState(this, _showLabel && !string.IsNullOrEmpty(Label) ? "LabelVisible" : "LabelCollapsed", false);
    }
}
