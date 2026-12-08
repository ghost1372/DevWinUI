using System.Windows.Input;

namespace DevWinUI;

public partial class SegmentedToggle
{
    public int SelectedIndex
    {
        get { return (int)GetValue(SelectedIndexProperty); }
        set { SetValue(SelectedIndexProperty, value); }
    }

    public static readonly DependencyProperty SelectedIndexProperty =
        DependencyProperty.Register(nameof(SelectedIndex), typeof(int), typeof(SegmentedToggle), new PropertyMetadata(-1, OnSelectedIndexChanged));

    public object? SelectedItem
    {
        get { return (object?)GetValue(SelectedItemProperty); }
        set { SetValue(SelectedItemProperty, value); }
    }

    public static readonly DependencyProperty SelectedItemProperty =
        DependencyProperty.Register(nameof(SelectedItem), typeof(object), typeof(SegmentedToggle), new PropertyMetadata(null, OnSelectedItemChanged));

    public Brush? SelectionIndicatorBrush
    {
        get { return (Brush?)GetValue(SelectionIndicatorBrushProperty); }
        set { SetValue(SelectionIndicatorBrushProperty, value); }
    }

    public static readonly DependencyProperty SelectionIndicatorBrushProperty =
        DependencyProperty.Register(nameof(SelectionIndicatorBrush), typeof(Brush), typeof(SegmentedToggle), new PropertyMetadata(null));

    public SegmentedToggleAnimationKind AnimationKind
    {
        get { return (SegmentedToggleAnimationKind)GetValue(AnimationKindProperty); }
        set { SetValue(AnimationKindProperty, value); }
    }

    public static readonly DependencyProperty AnimationKindProperty =
        DependencyProperty.Register(nameof(AnimationKind), typeof(SegmentedToggleAnimationKind), typeof(SegmentedToggle), new PropertyMetadata(SegmentedToggleAnimationKind.Elastic));

    public bool IsSpotlightEnabled
    {
        get { return (bool)GetValue(IsSpotlightEnabledProperty); }
        set { SetValue(IsSpotlightEnabledProperty, value); }
    }

    public static readonly DependencyProperty IsSpotlightEnabledProperty =
        DependencyProperty.Register(nameof(IsSpotlightEnabled), typeof(bool), typeof(SegmentedToggle), new PropertyMetadata(false, OnIsSpotlightEnabledChanged));

    public bool IsDragSelectionEnabled
    {
        get { return (bool)GetValue(IsDragSelectionEnabledProperty); }
        set { SetValue(IsDragSelectionEnabledProperty, value); }
    }

    public static readonly DependencyProperty IsDragSelectionEnabledProperty =
        DependencyProperty.Register(nameof(IsDragSelectionEnabled), typeof(bool), typeof(SegmentedToggle), new PropertyMetadata(false));

    public bool IsCompact
    {
        get { return (bool)GetValue(IsCompactProperty); }
        set { SetValue(IsCompactProperty, value); }
    }

    public static readonly DependencyProperty IsCompactProperty =
        DependencyProperty.Register(nameof(IsCompact), typeof(bool), typeof(SegmentedToggle), new PropertyMetadata(false, OnDisplayOptionChanged));

    public SegmentedToggleKind Kind
    {
        get { return (SegmentedToggleKind)GetValue(KindProperty); }
        set { SetValue(KindProperty, value); }
    }

    public static readonly DependencyProperty KindProperty =
        DependencyProperty.Register(nameof(Kind), typeof(SegmentedToggleKind), typeof(SegmentedToggle), new PropertyMetadata(SegmentedToggleKind.Fill, OnDisplayOptionChanged));

    public SegmentedToggleBackgroundStyle BackgroundStyle
    {
        get { return (SegmentedToggleBackgroundStyle)GetValue(BackgroundStyleProperty); }
        set { SetValue(BackgroundStyleProperty, value); }
    }

    public static readonly DependencyProperty BackgroundStyleProperty =
        DependencyProperty.Register(nameof(BackgroundStyle), typeof(SegmentedToggleBackgroundStyle), typeof(SegmentedToggle), new PropertyMetadata(SegmentedToggleBackgroundStyle.Soft, OnDisplayOptionChanged));

    public SegmentedToggleIconPlacement IconPlacement
    {
        get { return (SegmentedToggleIconPlacement)GetValue(IconPlacementProperty); }
        set { SetValue(IconPlacementProperty, value); }
    }

    public static readonly DependencyProperty IconPlacementProperty =
        DependencyProperty.Register(nameof(IconPlacement), typeof(SegmentedToggleIconPlacement), typeof(SegmentedToggle), new PropertyMetadata(SegmentedToggleIconPlacement.Left, OnDisplayOptionChanged));

    public SegmentedToggleIndicatorPlacement IndicatorPlacement
    {
        get { return (SegmentedToggleIndicatorPlacement)GetValue(IndicatorPlacementProperty); }
        set { SetValue(IndicatorPlacementProperty, value); }
    }

    public static readonly DependencyProperty IndicatorPlacementProperty =
        DependencyProperty.Register(nameof(IndicatorPlacement), typeof(SegmentedToggleIndicatorPlacement), typeof(SegmentedToggle), new PropertyMetadata(SegmentedToggleIndicatorPlacement.Bottom, OnDisplayOptionChanged));

    public SegmentedToggleIndicatorSize IndicatorSize
    {
        get { return (SegmentedToggleIndicatorSize)GetValue(IndicatorSizeProperty); }
        set { SetValue(IndicatorSizeProperty, value); }
    }

    public static readonly DependencyProperty IndicatorSizeProperty =
        DependencyProperty.Register(nameof(IndicatorSize), typeof(SegmentedToggleIndicatorSize), typeof(SegmentedToggle), new PropertyMetadata(SegmentedToggleIndicatorSize.Small, OnDisplayOptionChanged));

    public bool ShowUnderlineTrack
    {
        get { return (bool)GetValue(ShowUnderlineTrackProperty); }
        set { SetValue(ShowUnderlineTrackProperty, value); }
    }

    public static readonly DependencyProperty ShowUnderlineTrackProperty =
        DependencyProperty.Register(nameof(ShowUnderlineTrack), typeof(bool), typeof(SegmentedToggle), new PropertyMetadata(true, OnDisplayOptionChanged));

    public bool ShowSelectionIndicator
    {
        get { return (bool)GetValue(ShowSelectionIndicatorProperty); }
        set { SetValue(ShowSelectionIndicatorProperty, value); }
    }

    public static readonly DependencyProperty ShowSelectionIndicatorProperty =
        DependencyProperty.Register(nameof(ShowSelectionIndicator), typeof(bool), typeof(SegmentedToggle), new PropertyMetadata(true, OnDisplayOptionChanged));

    public Orientation Orientation
    {
        get { return (Orientation)GetValue(OrientationProperty); }
        set { SetValue(OrientationProperty, value); }
    }

    public static readonly DependencyProperty OrientationProperty =
        DependencyProperty.Register(nameof(Orientation), typeof(Orientation), typeof(SegmentedToggle), new PropertyMetadata(Orientation.Horizontal, OnOrientationChanged));

    public object? SelectedValue
    {
        get { return (object?)GetValue(SelectedValueProperty); }
        set { SetValue(SelectedValueProperty, value); }
    }

    public static readonly DependencyProperty SelectedValueProperty =
        DependencyProperty.Register(nameof(SelectedValue), typeof(object), typeof(SegmentedToggle), new PropertyMetadata(null, OnSelectedValueChanged));

    public string SelectedValuePath
    {
        get { return (string)GetValue(SelectedValuePathProperty); }
        set { SetValue(SelectedValuePathProperty, value); }
    }

    public static readonly DependencyProperty SelectedValuePathProperty =
        DependencyProperty.Register(nameof(SelectedValuePath), typeof(string), typeof(SegmentedToggle), new PropertyMetadata(string.Empty, OnSelectedValuePathChanged));

    public ICommand? Command
    {
        get { return (ICommand?)GetValue(CommandProperty); }
        set { SetValue(CommandProperty, value); }
    }

    public static readonly DependencyProperty CommandProperty =
        DependencyProperty.Register(nameof(Command), typeof(ICommand), typeof(SegmentedToggle), new PropertyMetadata(null));

    public object? CommandParameter
    {
        get { return (object?)GetValue(CommandParameterProperty); }
        set { SetValue(CommandParameterProperty, value); }
    }

    public static readonly DependencyProperty CommandParameterProperty =
        DependencyProperty.Register(nameof(CommandParameter), typeof(object), typeof(SegmentedToggle), new PropertyMetadata(null));
}
