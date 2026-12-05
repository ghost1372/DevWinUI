using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace DevWinUI;

public partial class TreemapChartLegendItem : ToggleButton
{
    public TreemapChartLegendItem()
    {
        DefaultStyleKey = typeof(TreemapChartLegendItem);
    }

    public object? Key { get; internal set; }

    internal bool CanToggle { get; set; } = true;

    public string? Label
    {
        get { return (string?)GetValue(LabelProperty); }
        set { SetValue(LabelProperty, value); }
    }

    public static readonly DependencyProperty LabelProperty =
        DependencyProperty.Register(nameof(Label), typeof(string), typeof(TreemapChartLegendItem), new PropertyMetadata(null, OnTextChanged));

    public string? ValueText
    {
        get { return (string?)GetValue(ValueTextProperty); }
        set { SetValue(ValueTextProperty, value); }
    }

    public static readonly DependencyProperty ValueTextProperty =
        DependencyProperty.Register(nameof(ValueText), typeof(string), typeof(TreemapChartLegendItem), new PropertyMetadata(null, OnTextChanged));

    public Brush? Fill
    {
        get { return (Brush?)GetValue(FillProperty); }
        set { SetValue(FillProperty, value); }
    }

    public static readonly DependencyProperty FillProperty =
        DependencyProperty.Register(nameof(Fill), typeof(Brush), typeof(TreemapChartLegendItem), new PropertyMetadata(null, OnVisualStateChanged));

    public int PaletteIndex
    {
        get { return (int)GetValue(PaletteIndexProperty); }
        set { SetValue(PaletteIndexProperty, value); }
    }

    public static readonly DependencyProperty PaletteIndexProperty =
        DependencyProperty.Register(nameof(PaletteIndex), typeof(int), typeof(TreemapChartLegendItem), new PropertyMetadata(0, OnVisualStateChanged));

    public TreemapChartPaletteMode PaletteMode
    {
        get { return (TreemapChartPaletteMode)GetValue(PaletteModeProperty); }
        set { SetValue(PaletteModeProperty, value); }
    }

    public static readonly DependencyProperty PaletteModeProperty =
        DependencyProperty.Register(nameof(PaletteMode), typeof(TreemapChartPaletteMode), typeof(TreemapChartLegendItem), new PropertyMetadata(TreemapChartPaletteMode.Default, OnVisualStateChanged));

    public bool ShowSwatch
    {
        get { return (bool)GetValue(ShowSwatchProperty); }
        set { SetValue(ShowSwatchProperty, value); }
    }

    public static readonly DependencyProperty ShowSwatchProperty =
        DependencyProperty.Register(nameof(ShowSwatch), typeof(bool), typeof(TreemapChartLegendItem), new PropertyMetadata(true, OnVisualStateChanged));

    public bool ShowValue
    {
        get { return (bool)GetValue(ShowValueProperty); }
        set { SetValue(ShowValueProperty, value); }
    }

    public static readonly DependencyProperty ShowValueProperty =
        DependencyProperty.Register(nameof(ShowValue), typeof(bool), typeof(TreemapChartLegendItem), new PropertyMetadata(false, OnVisualStateChanged));

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        UpdateVisualStates(false);
    }

    protected override void OnToggle()
    {
        if (CanToggle)
        {
            base.OnToggle();
        }
    }

    private static void OnTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var item = (TreemapChartLegendItem)d;
        var name = string.IsNullOrEmpty(item.ValueText) ? item.Label ?? string.Empty : $"{item.Label}: {item.ValueText}";
        AutomationProperties.SetName(item, name);
    }

    private static void OnVisualStateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((TreemapChartLegendItem)d).UpdateVisualStates(true);
    }

    private void UpdateVisualStates(bool useTransitions)
    {
        var fillState = Fill is not null ? "CustomFill" : TreemapChartTile.GetPaletteStateName(PaletteIndex, PaletteMode);

        VisualStateManager.GoToState(this, fillState, useTransitions);
        VisualStateManager.GoToState(this, ShowSwatch ? "SwatchVisible" : "SwatchHidden", useTransitions);
        VisualStateManager.GoToState(this, ShowValue && !string.IsNullOrEmpty(ValueText) ? "ValueVisible" : "ValueHidden", useTransitions);
    }
}
