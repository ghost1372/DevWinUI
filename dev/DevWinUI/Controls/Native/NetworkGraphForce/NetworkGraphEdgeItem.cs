using Microsoft.UI.Xaml.Shapes;

namespace DevWinUI;

[TemplatePart(Name = PartLine, Type = typeof(Line))]
[TemplateVisualState(Name = "Normal", GroupName = "HighlightStates")]
[TemplateVisualState(Name = "Highlighted", GroupName = "HighlightStates")]
[TemplateVisualState(Name = "Dimmed", GroupName = "HighlightStates")]
public sealed partial class NetworkGraphEdgeItem : Control
{
    private const string PartLine = "PART_Line";

    private static readonly string[] HighlightStateNames = ["Normal", "Highlighted", "Dimmed"];

    private Line? _line;
    private NetworkGraphHighlightState _highlight;
    private double _x1;
    private double _y1;
    private double _x2;
    private double _y2;

    public NetworkGraphEdgeItem()
    {
        DefaultStyleKey = typeof(NetworkGraphEdgeItem);
    }

    public double StrokeThickness
    {
        get { return (double)GetValue(StrokeThicknessProperty); }
        set { SetValue(StrokeThicknessProperty, value); }
    }

    public static readonly DependencyProperty StrokeThicknessProperty =
        DependencyProperty.Register(nameof(StrokeThickness), typeof(double), typeof(NetworkGraphEdgeItem), new PropertyMetadata(1.0));

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _line = GetTemplateChild(PartLine) as Line;
        ApplyPoints();
        VisualStateManager.GoToState(this, HighlightStateNames[(int)_highlight], false);
    }

    internal void SetPoints(double x1, double y1, double x2, double y2)
    {
        _x1 = x1;
        _y1 = y1;
        _x2 = x2;
        _y2 = y2;
        ApplyPoints();
    }

    internal void SetHighlight(NetworkGraphHighlightState state)
    {
        if (_highlight == state)
        {
            return;
        }

        _highlight = state;
        VisualStateManager.GoToState(this, HighlightStateNames[(int)state], false);
    }

    private void ApplyPoints()
    {
        if (_line == null)
        {
            return;
        }

        _line.X1 = _x1;
        _line.Y1 = _y1;
        _line.X2 = _x2;
        _line.Y2 = _y2;
    }
}
