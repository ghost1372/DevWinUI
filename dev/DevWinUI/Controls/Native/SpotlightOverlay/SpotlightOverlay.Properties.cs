namespace DevWinUI;

public sealed partial class SpotlightOverlay
{
    public FrameworkElement? Target
    {
        get { return (FrameworkElement?)GetValue(TargetProperty); }
        set { SetValue(TargetProperty, value); }
    }

    public static readonly DependencyProperty TargetProperty =
        DependencyProperty.Register(nameof(Target), typeof(FrameworkElement), typeof(SpotlightOverlay), new PropertyMetadata(null, OnTargetChanged));

    public bool IsOpen
    {
        get { return (bool)GetValue(IsOpenProperty); }
        set { SetValue(IsOpenProperty, value); }
    }

    public static readonly DependencyProperty IsOpenProperty =
        DependencyProperty.Register(nameof(IsOpen), typeof(bool), typeof(SpotlightOverlay), new PropertyMetadata(false, OnIsOpenChanged));

    public Thickness CutoutPadding
    {
        get { return (Thickness)GetValue(CutoutPaddingProperty); }
        set { SetValue(CutoutPaddingProperty, value); }
    }

    public static readonly DependencyProperty CutoutPaddingProperty =
        DependencyProperty.Register(nameof(CutoutPadding), typeof(Thickness), typeof(SpotlightOverlay), new PropertyMetadata(new Thickness(8), OnLookChanged));

    public double CutoutCornerRadius
    {
        get { return (double)GetValue(CutoutCornerRadiusProperty); }
        set { SetValue(CutoutCornerRadiusProperty, value); }
    }

    public static readonly DependencyProperty CutoutCornerRadiusProperty =
        DependencyProperty.Register(nameof(CutoutCornerRadius), typeof(double), typeof(SpotlightOverlay), new PropertyMetadata(8.0, OnLookChanged));

    public SpotlightOverlayShape CutoutShape
    {
        get { return (SpotlightOverlayShape)GetValue(CutoutShapeProperty); }
        set { SetValue(CutoutShapeProperty, value); }
    }

    public static readonly DependencyProperty CutoutShapeProperty =
        DependencyProperty.Register(nameof(CutoutShape), typeof(SpotlightOverlayShape), typeof(SpotlightOverlay), new PropertyMetadata(SpotlightOverlayShape.RoundedRectangle, OnTargetChanged));

    public Brush? OverlayBrush
    {
        get { return (Brush?)GetValue(OverlayBrushProperty); }
        set { SetValue(OverlayBrushProperty, value); }
    }

    public static readonly DependencyProperty OverlayBrushProperty =
        DependencyProperty.Register(nameof(OverlayBrush), typeof(Brush), typeof(SpotlightOverlay), new PropertyMetadata(null));

    public Brush? OutlineBrush
    {
        get { return (Brush?)GetValue(OutlineBrushProperty); }
        set { SetValue(OutlineBrushProperty, value); }
    }

    public static readonly DependencyProperty OutlineBrushProperty =
        DependencyProperty.Register(nameof(OutlineBrush), typeof(Brush), typeof(SpotlightOverlay), new PropertyMetadata(null));

    public double OutlineThickness
    {
        get { return (double)GetValue(OutlineThicknessProperty); }
        set { SetValue(OutlineThicknessProperty, value); }
    }

    public static readonly DependencyProperty OutlineThicknessProperty =
        DependencyProperty.Register(nameof(OutlineThickness), typeof(double), typeof(SpotlightOverlay), new PropertyMetadata(2.0));

    public SpotlightOverlayAnimation TargetAnimation
    {
        get { return (SpotlightOverlayAnimation)GetValue(TargetAnimationProperty); }
        set { SetValue(TargetAnimationProperty, value); }
    }

    public static readonly DependencyProperty TargetAnimationProperty =
        DependencyProperty.Register(nameof(TargetAnimation), typeof(SpotlightOverlayAnimation), typeof(SpotlightOverlay), new PropertyMetadata(SpotlightOverlayAnimation.None, OnAnimationChanged));

    public SpotlightOverlayAnimationLayer AnimationLayer
    {
        get { return (SpotlightOverlayAnimationLayer)GetValue(AnimationLayerProperty); }
        set { SetValue(AnimationLayerProperty, value); }
    }

    public static readonly DependencyProperty AnimationLayerProperty =
        DependencyProperty.Register(nameof(AnimationLayer), typeof(SpotlightOverlayAnimationLayer), typeof(SpotlightOverlay), new PropertyMetadata(SpotlightOverlayAnimationLayer.Extra, OnAnimationChanged));

    public bool IsTargetInteractive
    {
        get { return (bool)GetValue(IsTargetInteractiveProperty); }
        set { SetValue(IsTargetInteractiveProperty, value); }
    }

    public static readonly DependencyProperty IsTargetInteractiveProperty =
        DependencyProperty.Register(nameof(IsTargetInteractive), typeof(bool), typeof(SpotlightOverlay), new PropertyMetadata(true, OnLookChanged));

    public bool IsLightDismissEnabled
    {
        get { return (bool)GetValue(IsLightDismissEnabledProperty); }
        set { SetValue(IsLightDismissEnabledProperty, value); }
    }

    public static readonly DependencyProperty IsLightDismissEnabledProperty =
        DependencyProperty.Register(nameof(IsLightDismissEnabled), typeof(bool), typeof(SpotlightOverlay), new PropertyMetadata(true));

    public TimeSpan AnimationDuration
    {
        get { return (TimeSpan)GetValue(AnimationDurationProperty); }
        set { SetValue(AnimationDurationProperty, value); }
    }

    public static readonly DependencyProperty AnimationDurationProperty =
        DependencyProperty.Register(nameof(AnimationDuration), typeof(TimeSpan), typeof(SpotlightOverlay), new PropertyMetadata(TimeSpan.FromMilliseconds(350)));

    public bool BringTargetIntoView
    {
        get { return (bool)GetValue(BringTargetIntoViewProperty); }
        set { SetValue(BringTargetIntoViewProperty, value); }
    }

    public static readonly DependencyProperty BringTargetIntoViewProperty =
        DependencyProperty.Register(nameof(BringTargetIntoView), typeof(bool), typeof(SpotlightOverlay), new PropertyMetadata(true));

    public bool CloseOnEscape
    {
        get { return (bool)GetValue(CloseOnEscapeProperty); }
        set { SetValue(CloseOnEscapeProperty, value); }
    }

    public static readonly DependencyProperty CloseOnEscapeProperty =
        DependencyProperty.Register(nameof(CloseOnEscape), typeof(bool), typeof(SpotlightOverlay), new PropertyMetadata(true));

    public bool NavigateWithArrowKeys
    {
        get { return (bool)GetValue(NavigateWithArrowKeysProperty); }
        set { SetValue(NavigateWithArrowKeysProperty, value); }
    }

    public static readonly DependencyProperty NavigateWithArrowKeysProperty =
        DependencyProperty.Register(nameof(NavigateWithArrowKeys), typeof(bool), typeof(SpotlightOverlay), new PropertyMetadata(true));

    public object? CalloutContent
    {
        get { return (object?)GetValue(CalloutContentProperty); }
        set { SetValue(CalloutContentProperty, value); }
    }

    public static readonly DependencyProperty CalloutContentProperty =
        DependencyProperty.Register(nameof(CalloutContent), typeof(object), typeof(SpotlightOverlay), new PropertyMetadata(null, OnCalloutContentChanged));

    public double CalloutGap
    {
        get { return (double)GetValue(CalloutGapProperty); }
        set { SetValue(CalloutGapProperty, value); }
    }

    public static readonly DependencyProperty CalloutGapProperty =
        DependencyProperty.Register(nameof(CalloutGap), typeof(double), typeof(SpotlightOverlay), new PropertyMetadata(12.0, OnLookChanged));

    public double CalloutMaxWidth
    {
        get { return (double)GetValue(CalloutMaxWidthProperty); }
        set { SetValue(CalloutMaxWidthProperty, value); }
    }

    public static readonly DependencyProperty CalloutMaxWidthProperty =
        DependencyProperty.Register(nameof(CalloutMaxWidth), typeof(double), typeof(SpotlightOverlay), new PropertyMetadata(360.0, OnLookChanged));

    public SpotlightOverlayPlacement CalloutPlacement
    {
        get { return (SpotlightOverlayPlacement)GetValue(CalloutPlacementProperty); }
        set { SetValue(CalloutPlacementProperty, value); }
    }

    public static readonly DependencyProperty CalloutPlacementProperty =
        DependencyProperty.Register(nameof(CalloutPlacement), typeof(SpotlightOverlayPlacement), typeof(SpotlightOverlay), new PropertyMetadata(SpotlightOverlayPlacement.Auto, OnLookChanged));
}
