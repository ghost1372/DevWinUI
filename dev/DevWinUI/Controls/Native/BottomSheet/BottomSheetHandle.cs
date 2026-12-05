using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Input;

namespace DevWinUI;

[TemplateVisualState(GroupName = "CommonStates", Name = "Normal")]
[TemplateVisualState(GroupName = "CommonStates", Name = "PointerOver")]
[TemplateVisualState(GroupName = "CommonStates", Name = "Pressed")]
[TemplateVisualState(GroupName = "CommonStates", Name = "Disabled")]
[TemplateVisualState(GroupName = "OrientationStates", Name = "Horizontal")]
[TemplateVisualState(GroupName = "OrientationStates", Name = "Vertical")]
[TemplateVisualState(GroupName = "GripStates", Name = "GripVisible")]
[TemplateVisualState(GroupName = "GripStates", Name = "GripHidden")]
public partial class BottomSheetHandle : Control
{
    private bool _isPointerOver;
    private bool _isPressed;

    public BottomSheetHandle()
    {
        DefaultStyleKey = typeof(BottomSheetHandle);
        IsEnabledChanged += (s, e) =>
        {
            _isPointerOver = false;
            _isPressed = false;
            UpdateStates(true);
        };
    }

    internal event EventHandler? Invoked;

    public double GripLength
    {
        get { return (double)GetValue(GripLengthProperty); }
        set { SetValue(GripLengthProperty, value); }
    }

    public static readonly DependencyProperty GripLengthProperty =
        DependencyProperty.Register(nameof(GripLength), typeof(double), typeof(BottomSheetHandle), new PropertyMetadata(36.0));

    public double GripThickness
    {
        get { return (double)GetValue(GripThicknessProperty); }
        set { SetValue(GripThicknessProperty, value); }
    }

    public static readonly DependencyProperty GripThicknessProperty =
        DependencyProperty.Register(nameof(GripThickness), typeof(double), typeof(BottomSheetHandle), new PropertyMetadata(4.0));

    public CornerRadius GripCornerRadius
    {
        get { return (CornerRadius)GetValue(GripCornerRadiusProperty); }
        set { SetValue(GripCornerRadiusProperty, value); }
    }

    public static readonly DependencyProperty GripCornerRadiusProperty =
        DependencyProperty.Register(nameof(GripCornerRadius), typeof(CornerRadius), typeof(BottomSheetHandle), new PropertyMetadata(default(CornerRadius)));

    public Brush? GripBrush
    {
        get { return (Brush?)GetValue(GripBrushProperty); }
        set { SetValue(GripBrushProperty, value); }
    }

    public static readonly DependencyProperty GripBrushProperty =
        DependencyProperty.Register(nameof(GripBrush), typeof(Brush), typeof(BottomSheetHandle), new PropertyMetadata(null));
    public bool IsGripVisible
    {
        get { return (bool)GetValue(IsGripVisibleProperty); }
        set { SetValue(IsGripVisibleProperty, value); }
    }

    public static readonly DependencyProperty IsGripVisibleProperty =
        DependencyProperty.Register(nameof(IsGripVisible), typeof(bool), typeof(BottomSheetHandle), new PropertyMetadata(true, OnStateChanged));

    public Orientation Orientation
    {
        get { return (Orientation)GetValue(OrientationProperty); }
        set { SetValue(OrientationProperty, value); }
    }

    public static readonly DependencyProperty OrientationProperty =
        DependencyProperty.Register(nameof(Orientation), typeof(Orientation), typeof(BottomSheetHandle), new PropertyMetadata(Orientation.Horizontal, OnStateChanged));

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        UpdateStates(false);
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new BottomSheetHandleAutomationPeer(this);
    }

    protected override void OnPointerEntered(PointerRoutedEventArgs e)
    {
        base.OnPointerEntered(e);
        _isPointerOver = true;
        ProtectedCursor = InputSystemCursor.Create(Orientation == Orientation.Horizontal
            ? InputSystemCursorShape.SizeNorthSouth
            : InputSystemCursorShape.SizeWestEast);
        UpdateStates(true);
    }

    protected override void OnPointerExited(PointerRoutedEventArgs e)
    {
        base.OnPointerExited(e);
        _isPointerOver = false;
        UpdateStates(true);
    }

    protected override void OnPointerPressed(PointerRoutedEventArgs e)
    {
        base.OnPointerPressed(e);
        _isPressed = true;
        UpdateStates(true);
    }

    protected override void OnPointerReleased(PointerRoutedEventArgs e)
    {
        base.OnPointerReleased(e);
        ReleasePressed();
    }

    protected override void OnPointerCanceled(PointerRoutedEventArgs e)
    {
        base.OnPointerCanceled(e);
        ReleasePressed();
    }

    protected override void OnPointerCaptureLost(PointerRoutedEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        ReleasePressed();
    }

    internal void Invoke()
    {
        Invoked?.Invoke(this, EventArgs.Empty);
    }

    private static void OnStateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((BottomSheetHandle)d).UpdateStates(false);
    }

    private void ReleasePressed()
    {
        _isPressed = false;
        UpdateStates(true);
    }

    private void UpdateStates(bool useTransitions)
    {
        string common = !IsEnabled ? "Disabled" : _isPressed ? "Pressed" : _isPointerOver ? "PointerOver" : "Normal";

        VisualStateManager.GoToState(this, common, useTransitions);
        VisualStateManager.GoToState(this, Orientation.ToString(), useTransitions);
        VisualStateManager.GoToState(this, IsGripVisible ? "GripVisible" : "GripHidden", useTransitions);
    }
}
