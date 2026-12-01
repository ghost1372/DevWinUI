using Microsoft.UI.Xaml.Input;

namespace DevWinUI;

[TemplateVisualState(GroupName = CommonStatesGroupName, Name = NormalStateName)]
[TemplateVisualState(GroupName = CommonStatesGroupName, Name = PointerOverStateName)]
[TemplateVisualState(GroupName = SelectionStatesGroupName, Name = UnselectedStateName)]
[TemplateVisualState(GroupName = SelectionStatesGroupName, Name = SelectedStateName)]
public sealed partial class SunburstSegment : Control
{
    private const string CommonStatesGroupName = "CommonStates";
    private const string NormalStateName = "Normal";
    private const string PointerOverStateName = "PointerOver";
    private const string SelectionStatesGroupName = "SelectionStates";
    private const string UnselectedStateName = "Unselected";
    private const string SelectedStateName = "Selected";

    private bool _isPointerOver;

    public SunburstSegment()
    {
        DefaultStyleKey = typeof(SunburstSegment);
    }

    public Geometry? Data
    {
        get { return (Geometry?)GetValue(DataProperty); }
        set { SetValue(DataProperty, value); }
    }

    public static readonly DependencyProperty DataProperty =
        DependencyProperty.Register(nameof(Data), typeof(Geometry), typeof(SunburstSegment), new PropertyMetadata(null));

    public double StrokeThickness
    {
        get { return (double)GetValue(StrokeThicknessProperty); }
        set { SetValue(StrokeThicknessProperty, value); }
    }

    public static readonly DependencyProperty StrokeThicknessProperty =
        DependencyProperty.Register(nameof(StrokeThickness), typeof(double), typeof(SunburstSegment), new PropertyMetadata(0.0));

    public bool IsSelected
    {
        get { return (bool)GetValue(IsSelectedProperty); }
        set { SetValue(IsSelectedProperty, value); }
    }

    public static readonly DependencyProperty IsSelectedProperty =
        DependencyProperty.Register(nameof(IsSelected), typeof(bool), typeof(SunburstSegment), new PropertyMetadata(false, OnIsSelectedChanged));

    internal SunburstNode? Node { get; set; }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        UpdateVisualStates(false);
    }

    protected override void OnPointerEntered(PointerRoutedEventArgs e)
    {
        base.OnPointerEntered(e);
        SetPointerOver(true);
    }

    protected override void OnPointerExited(PointerRoutedEventArgs e)
    {
        base.OnPointerExited(e);
        SetPointerOver(false);
    }

    protected override void OnPointerCanceled(PointerRoutedEventArgs e)
    {
        base.OnPointerCanceled(e);
        SetPointerOver(false);
    }

    protected override void OnPointerCaptureLost(PointerRoutedEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        SetPointerOver(false);
    }

    private static void OnIsSelectedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((SunburstSegment)d).UpdateVisualStates(true);
    }

    private void SetPointerOver(bool value)
    {
        _isPointerOver = value;
        UpdateVisualStates(true);
    }

    private void UpdateVisualStates(bool useTransitions)
    {
        VisualStateManager.GoToState(this, _isPointerOver ? PointerOverStateName : NormalStateName, useTransitions);
        VisualStateManager.GoToState(this, IsSelected ? SelectedStateName : UnselectedStateName, useTransitions);
    }
}
