namespace DevWinUI;

public partial class TreemapChartToolTipContent : Control
{
    public TreemapChartToolTipContent()
    {
        DefaultStyleKey = typeof(TreemapChartToolTipContent);
    }

    public TreemapChartToolTipInfo? Info
    {
        get { return (TreemapChartToolTipInfo?)GetValue(InfoProperty); }
        set { SetValue(InfoProperty, value); }
    }

    public static readonly DependencyProperty InfoProperty =
        DependencyProperty.Register(nameof(Info), typeof(TreemapChartToolTipInfo), typeof(TreemapChartToolTipContent), new PropertyMetadata(null, OnInfoChanged));

    public string? Label
    {
        get { return (string?)GetValue(LabelProperty); }
        private set { SetValue(LabelProperty, value); }
    }

    public static readonly DependencyProperty LabelProperty =
        DependencyProperty.Register(nameof(Label), typeof(string), typeof(TreemapChartToolTipContent), new PropertyMetadata(null));

    public string? ValueText
    {
        get { return (string?)GetValue(ValueTextProperty); }
        private set { SetValue(ValueTextProperty, value); }
    }

    public static readonly DependencyProperty ValueTextProperty =
        DependencyProperty.Register(nameof(ValueText), typeof(string), typeof(TreemapChartToolTipContent), new PropertyMetadata(null));

    public string? PercentText
    {
        get { return (string?)GetValue(PercentTextProperty); }
        private set { SetValue(PercentTextProperty, value); }
    }

    public static readonly DependencyProperty PercentTextProperty =
        DependencyProperty.Register(nameof(PercentText), typeof(string), typeof(TreemapChartToolTipContent), new PropertyMetadata(null));

    public string? GroupPercentCaption
    {
        get { return (string?)GetValue(GroupPercentCaptionProperty); }
        private set { SetValue(GroupPercentCaptionProperty, value); }
    }

    public static readonly DependencyProperty GroupPercentCaptionProperty =
        DependencyProperty.Register(nameof(GroupPercentCaption), typeof(string), typeof(TreemapChartToolTipContent), new PropertyMetadata(null));

    public string? GroupPercentText
    {
        get { return (string?)GetValue(GroupPercentTextProperty); }
        private set { SetValue(GroupPercentTextProperty, value); }
    }

    public static readonly DependencyProperty GroupPercentTextProperty =
        DependencyProperty.Register(nameof(GroupPercentText), typeof(string), typeof(TreemapChartToolTipContent), new PropertyMetadata(null));

    public string? ColorValueText
    {
        get { return (string?)GetValue(ColorValueTextProperty); }
        private set { SetValue(ColorValueTextProperty, value); }
    }

    public static readonly DependencyProperty ColorValueTextProperty =
        DependencyProperty.Register(nameof(ColorValueText), typeof(string), typeof(TreemapChartToolTipContent), new PropertyMetadata(null));

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        UpdateVisualStates(false);
    }

    private static void OnInfoChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var content = (TreemapChartToolTipContent)d;
        var info = content.Info;

        content.Label = info?.Label;
        content.ValueText = info?.ValueText;
        content.PercentText = info?.PercentText;
        content.GroupPercentText = info?.GroupPercentText;
        content.GroupPercentCaption = info?.GroupLabel is null ? null : Strings.TreemapChart_ShareOfFormat.GetLocalized(info.GroupLabel);
        content.ColorValueText = info?.ColorValueText;
        content.UpdateVisualStates(false);
    }

    private void UpdateVisualStates(bool useTransitions)
    {
        VisualStateManager.GoToState(this, PercentText is null ? "PercentHidden" : "PercentVisible", useTransitions);
        VisualStateManager.GoToState(this, GroupPercentText is null ? "GroupPercentHidden" : "GroupPercentVisible", useTransitions);
        VisualStateManager.GoToState(this, ColorValueText is null ? "ColorValueHidden" : "ColorValueVisible", useTransitions);
    }
}
