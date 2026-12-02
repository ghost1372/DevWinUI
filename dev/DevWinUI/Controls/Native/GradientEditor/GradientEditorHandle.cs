using Microsoft.UI.Xaml.Input;

namespace DevWinUI;

public sealed partial class GradientEditorHandle : Control
{
    private bool _isPointerOver;

    public GradientEditorHandle()
    {
        DefaultStyleKey = typeof(GradientEditorHandle);
        IsEnabledChanged += OnIsEnabledChanged;
    }

    public GradientEditorStop? Stop { get; set; }

    public bool IsSelected
    {
        get { return (bool)GetValue(IsSelectedProperty); }
        set { SetValue(IsSelectedProperty, value); }
    }

    public static readonly DependencyProperty IsSelectedProperty =
        DependencyProperty.Register(nameof(IsSelected), typeof(bool), typeof(GradientEditorHandle), new PropertyMetadata(false, OnStateChanged));

    public bool IsDragging
    {
        get { return (bool)GetValue(IsDraggingProperty); }
        set { SetValue(IsDraggingProperty, value); }
    }

    public static readonly DependencyProperty IsDraggingProperty =
        DependencyProperty.Register(nameof(IsDragging), typeof(bool), typeof(GradientEditorHandle), new PropertyMetadata(false, OnStateChanged));

    public bool IsRemoving
    {
        get { return (bool)GetValue(IsRemovingProperty); }
        set { SetValue(IsRemovingProperty, value); }
    }

    public static readonly DependencyProperty IsRemovingProperty =
        DependencyProperty.Register(nameof(IsRemoving), typeof(bool), typeof(GradientEditorHandle), new PropertyMetadata(false, OnStateChanged));

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        UpdateVisualState(false);
    }

    protected override void OnPointerEntered(PointerRoutedEventArgs e)
    {
        base.OnPointerEntered(e);
        _isPointerOver = true;
        UpdateVisualState(true);
    }

    protected override void OnPointerExited(PointerRoutedEventArgs e)
    {
        base.OnPointerExited(e);
        _isPointerOver = false;
        UpdateVisualState(true);
    }

    protected override void OnPointerCaptureLost(PointerRoutedEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _isPointerOver = false;
        UpdateVisualState(true);
    }

    private static void OnStateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((GradientEditorHandle)d).UpdateVisualState(true);
    }

    private void OnIsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        UpdateVisualState(true);
    }

    private void UpdateVisualState(bool useTransitions)
    {
        var common = !IsEnabled ? "Disabled" : IsDragging ? "Pressed" : _isPointerOver ? "PointerOver" : "Normal";

        VisualStateManager.GoToState(this, common, useTransitions);
        VisualStateManager.GoToState(this, IsSelected ? "Selected" : "Unselected", useTransitions);
        VisualStateManager.GoToState(this, IsRemoving ? "Removing" : "Keep", useTransitions);
    }
}
