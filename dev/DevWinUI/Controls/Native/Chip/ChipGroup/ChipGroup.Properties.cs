namespace DevWinUI;

public partial class ChipGroup
{
    public bool RemoveOnRequest
    {
        get { return (bool)GetValue(RemoveOnRequestProperty); }
        set { SetValue(RemoveOnRequestProperty, value); }
    }

    public static readonly DependencyProperty RemoveOnRequestProperty =
        DependencyProperty.Register(nameof(RemoveOnRequest), typeof(bool), typeof(ChipGroup), new PropertyMetadata(false));

    public bool SubmitOnLostFocus
    {
        get { return (bool)GetValue(SubmitOnLostFocusProperty); }
        set { SetValue(SubmitOnLostFocusProperty, value); }
    }

    public static readonly DependencyProperty SubmitOnLostFocusProperty =
        DependencyProperty.Register(nameof(SubmitOnLostFocus), typeof(bool), typeof(ChipGroup), new PropertyMetadata(false));
    public bool IsWrapping
    {
        get { return (bool)GetValue(IsWrappingProperty); }
        set { SetValue(IsWrappingProperty, value); }
    }

    public static readonly DependencyProperty IsWrappingProperty =
        DependencyProperty.Register(nameof(IsWrapping), typeof(bool), typeof(ChipGroup), new PropertyMetadata(true, OnLayoutPropertyChanged));

    #region Animation
    public bool AreAnimationsEnabled
    {
        get { return (bool)GetValue(AreAnimationsEnabledProperty); }
        set { SetValue(AreAnimationsEnabledProperty, value); }
    }

    public static readonly DependencyProperty AreAnimationsEnabledProperty =
        DependencyProperty.Register(nameof(AreAnimationsEnabled), typeof(bool), typeof(ChipGroup), new PropertyMetadata(true, OnLayoutPropertyChanged));

    public ChipAnimation AppearAnimation
    {
        get { return (ChipAnimation)GetValue(AppearAnimationProperty); }
        set { SetValue(AppearAnimationProperty, value); }
    }

    public static readonly DependencyProperty AppearAnimationProperty =
        DependencyProperty.Register(nameof(AppearAnimation), typeof(ChipAnimation), typeof(ChipGroup), new PropertyMetadata(ChipAnimation.Scale, OnLayoutPropertyChanged));

    public bool DefaultIsSelectedIconVisible
    {
        get { return (bool)GetValue(DefaultIsSelectedIconVisibleProperty); }
        set { SetValue(DefaultIsSelectedIconVisibleProperty, value); }
    }

    public static readonly DependencyProperty DefaultIsSelectedIconVisibleProperty =
        DependencyProperty.Register(nameof(DefaultIsSelectedIconVisible), typeof(bool), typeof(ChipGroup), new PropertyMetadata(true, OnLayoutPropertyChanged));

    public IconSource? DefaultSelectedIconSource
    {
        get { return (IconSource?)GetValue(DefaultSelectedIconSourceProperty); }
        set { SetValue(DefaultSelectedIconSourceProperty, value); }
    }

    public static readonly DependencyProperty DefaultSelectedIconSourceProperty =
        DependencyProperty.Register(nameof(DefaultSelectedIconSource), typeof(IconSource), typeof(ChipGroup), new PropertyMetadata(null, OnLayoutPropertyChanged));

    #endregion

    #region Defaults
    public bool DefaultIsRemovable
    {
        get { return (bool)GetValue(DefaultIsRemovableProperty); }
        set { SetValue(DefaultIsRemovableProperty, value); }
    }

    public static readonly DependencyProperty DefaultIsRemovableProperty =
        DependencyProperty.Register(nameof(DefaultIsRemovable), typeof(bool), typeof(ChipGroup), new PropertyMetadata(false, OnLayoutPropertyChanged));

    public bool DefaultIsEditable
    {
        get { return (bool)GetValue(DefaultIsEditableProperty); }
        set { SetValue(DefaultIsEditableProperty, value); }
    }

    public static readonly DependencyProperty DefaultIsEditableProperty =
        DependencyProperty.Register(nameof(DefaultIsEditable), typeof(bool), typeof(ChipGroup), new PropertyMetadata(false, OnLayoutPropertyChanged));

    public ChipKind DefaultKind
    {
        get { return (ChipKind)GetValue(DefaultKindProperty); }
        set { SetValue(DefaultKindProperty, value); }
    }

    public static readonly DependencyProperty DefaultKindProperty =
        DependencyProperty.Register(nameof(DefaultKind), typeof(ChipKind), typeof(ChipGroup), new PropertyMetadata(ChipKind.Standard, OnLayoutPropertyChanged));

    public double ChipSpacing
    {
        get { return (double)GetValue(ChipSpacingProperty); }
        set { SetValue(ChipSpacingProperty, value); }
    }

    public static readonly DependencyProperty ChipSpacingProperty =
        DependencyProperty.Register(nameof(ChipSpacing), typeof(double), typeof(ChipGroup), new PropertyMetadata(6d, OnLayoutPropertyChanged));

    public ChipSize DefaultSize
    {
        get { return (ChipSize)GetValue(DefaultSizeProperty); }
        set { SetValue(DefaultSizeProperty, value); }
    }

    public static readonly DependencyProperty DefaultSizeProperty =
        DependencyProperty.Register(nameof(DefaultSize), typeof(ChipSize), typeof(ChipGroup), new PropertyMetadata(ChipSize.Medium, OnLayoutPropertyChanged));

    public ChipSelectionStyle DefaultSelectionStyle
    {
        get { return (ChipSelectionStyle)GetValue(DefaultSelectionStyleProperty); }
        set { SetValue(DefaultSelectionStyleProperty, value); }
    }

    public static readonly DependencyProperty DefaultSelectionStyleProperty =
        DependencyProperty.Register(nameof(DefaultSelectionStyle), typeof(ChipSelectionStyle), typeof(ChipGroup), new PropertyMetadata(ChipSelectionStyle.Accent, OnLayoutPropertyChanged));

    public ChipShape DefaultShape
    {
        get { return (ChipShape)GetValue(DefaultShapeProperty); }
        set { SetValue(DefaultShapeProperty, value); }
    }

    public static readonly DependencyProperty DefaultShapeProperty =
        DependencyProperty.Register(nameof(DefaultShape), typeof(ChipShape), typeof(ChipGroup), new PropertyMetadata(ChipShape.Auto, OnLayoutPropertyChanged));

    #endregion

    #region Input
    public bool IsInputEnabled
    {
        get { return (bool)GetValue(IsInputEnabledProperty); }
        set { SetValue(IsInputEnabledProperty, value); }
    }

    public static readonly DependencyProperty IsInputEnabledProperty =
        DependencyProperty.Register(nameof(IsInputEnabled), typeof(bool), typeof(ChipGroup), new PropertyMetadata(false, OnInputPropertyChanged));

    public string InputPlaceholderText
    {
        get { return (string)GetValue(InputPlaceholderTextProperty); }
        set { SetValue(InputPlaceholderTextProperty, value); }
    }

    public static readonly DependencyProperty InputPlaceholderTextProperty =
        DependencyProperty.Register(nameof(InputPlaceholderText), typeof(string), typeof(ChipGroup), new PropertyMetadata(string.Empty, OnInputPropertyChanged));

    public bool AllowDuplicates
    {
        get { return (bool)GetValue(AllowDuplicatesProperty); }
        set { SetValue(AllowDuplicatesProperty, value); }
    }

    public static readonly DependencyProperty AllowDuplicatesProperty =
        DependencyProperty.Register(nameof(AllowDuplicates), typeof(bool), typeof(ChipGroup), new PropertyMetadata(false));

    public IEnumerable<string>? Suggestions
    {
        get { return (IEnumerable<string>?)GetValue(SuggestionsProperty); }
        set { SetValue(SuggestionsProperty, value); }
    }

    public static readonly DependencyProperty SuggestionsProperty =
        DependencyProperty.Register(nameof(Suggestions), typeof(object), typeof(ChipGroup), new PropertyMetadata(null));

    #endregion

    #region Orientation
    public Orientation Orientation
    {
        get { return (Orientation)GetValue(OrientationProperty); }
        set { SetValue(OrientationProperty, value); }
    }

    public static readonly DependencyProperty OrientationProperty =
        DependencyProperty.Register(nameof(Orientation), typeof(Orientation), typeof(ChipGroup), new PropertyMetadata(Orientation.Horizontal, OnLayoutPropertyChanged));

    public bool AreChipsStretched
    {
        get { return (bool)GetValue(AreChipsStretchedProperty); }
        set { SetValue(AreChipsStretchedProperty, value); }
    }

    public static readonly DependencyProperty AreChipsStretchedProperty =
        DependencyProperty.Register(nameof(AreChipsStretched), typeof(bool), typeof(ChipGroup), new PropertyMetadata(false, OnLayoutPropertyChanged));

    #endregion

    #region Overflow
    public int MaxRows
    {
        get { return (int)GetValue(MaxRowsProperty); }
        set { SetValue(MaxRowsProperty, value); }
    }

    public static readonly DependencyProperty MaxRowsProperty =
        DependencyProperty.Register(nameof(MaxRows), typeof(int), typeof(ChipGroup), new PropertyMetadata(0, OnLayoutPropertyChanged));

    public string OverflowAutomationNameFormat
    {
        get { return (string)GetValue(OverflowAutomationNameFormatProperty); }
        set { SetValue(OverflowAutomationNameFormatProperty, value); }
    }

    public static readonly DependencyProperty OverflowAutomationNameFormatProperty =
        DependencyProperty.Register(nameof(OverflowAutomationNameFormat), typeof(string), typeof(ChipGroup), new PropertyMetadata(Strings.ChipGroup_OverflowAutomationNameFormat.GetLocalized(), OnLayoutPropertyChanged));

    #endregion

    #region OverflowBrushes
    public Brush? OverflowBrush
    {
        get { return (Brush?)GetValue(OverflowBrushProperty); }
        set { SetValue(OverflowBrushProperty, value); }
    }

    public static readonly DependencyProperty OverflowBrushProperty =
        DependencyProperty.Register(nameof(OverflowBrush), typeof(Brush), typeof(ChipGroup), new PropertyMetadata(null, OnOverflowBrushChanged));

    public Brush? OverflowForeground
    {
        get { return (Brush?)GetValue(OverflowForegroundProperty); }
        set { SetValue(OverflowForegroundProperty, value); }
    }

    public static readonly DependencyProperty OverflowForegroundProperty =
        DependencyProperty.Register(nameof(OverflowForeground), typeof(Brush), typeof(ChipGroup), new PropertyMetadata(null, OnOverflowBrushChanged));

    public Brush? OverflowLayerBrush
    {
        get { return (Brush?)GetValue(OverflowLayerBrushProperty); }
        set { SetValue(OverflowLayerBrushProperty, value); }
    }

    public static readonly DependencyProperty OverflowLayerBrushProperty =
        DependencyProperty.Register(nameof(OverflowLayerBrush), typeof(Brush), typeof(ChipGroup), new PropertyMetadata(null, OnOverflowBrushChanged));

    public Brush? OverflowBackLayerBrush
    {
        get { return (Brush?)GetValue(OverflowBackLayerBrushProperty); }
        set { SetValue(OverflowBackLayerBrushProperty, value); }
    }

    public static readonly DependencyProperty OverflowBackLayerBrushProperty =
        DependencyProperty.Register(nameof(OverflowBackLayerBrush), typeof(Brush), typeof(ChipGroup), new PropertyMetadata(null, OnOverflowBrushChanged));
    private static void OnOverflowBrushChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((ChipGroup)d).ApplyOverflowBrushes();
    }
    #endregion

    #region Reorder
    public bool CanReorderChips
    {
        get { return (bool)GetValue(CanReorderChipsProperty); }
        set { SetValue(CanReorderChipsProperty, value); }
    }

    public static readonly DependencyProperty CanReorderChipsProperty =
        DependencyProperty.Register(nameof(CanReorderChips), typeof(bool), typeof(ChipGroup), new PropertyMetadata(false, OnLayoutPropertyChanged));

    public bool AllowChipTransfer
    {
        get { return (bool)GetValue(AllowChipTransferProperty); }
        set { SetValue(AllowChipTransferProperty, value); }
    }

    public static readonly DependencyProperty AllowChipTransferProperty =
        DependencyProperty.Register(nameof(AllowChipTransfer), typeof(bool), typeof(ChipGroup), new PropertyMetadata(false, OnLayoutPropertyChanged));

    #endregion

    #region Selection
    public ChipSelectionMode SelectionMode
    {
        get { return (ChipSelectionMode)GetValue(SelectionModeProperty); }
        set { SetValue(SelectionModeProperty, value); }
    }

    public static readonly DependencyProperty SelectionModeProperty =
        DependencyProperty.Register(nameof(SelectionMode), typeof(ChipSelectionMode), typeof(ChipGroup), new PropertyMetadata(ChipSelectionMode.None, OnSelectionModeChanged));

    public object? SelectedItem
    {
        get { return GetValue(SelectedItemProperty); }
        set { SetValue(SelectedItemProperty, value); }
    }

    public static readonly DependencyProperty SelectedItemProperty =
        DependencyProperty.Register(nameof(SelectedItem), typeof(object), typeof(ChipGroup), new PropertyMetadata(null, OnSelectedItemChanged));

    #endregion
}
