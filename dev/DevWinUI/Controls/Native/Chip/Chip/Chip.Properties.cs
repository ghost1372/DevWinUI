using System.Windows.Input;

namespace DevWinUI;

public partial class Chip
{
    public bool IsEditable
    {
        get { return (bool)GetValue(IsEditableProperty); }
        set { SetValue(IsEditableProperty, value); }
    }

    public static readonly DependencyProperty IsEditableProperty =
        DependencyProperty.Register(nameof(IsEditable), typeof(bool), typeof(Chip), new PropertyMetadata(false, OnInteractionPropertyChanged));

    public bool IsClickEnabled
    {
        get { return (bool)GetValue(IsClickEnabledProperty); }
        set { SetValue(IsClickEnabledProperty, value); }
    }

    public static readonly DependencyProperty IsClickEnabledProperty =
        DependencyProperty.Register(nameof(IsClickEnabled), typeof(bool), typeof(Chip), new PropertyMetadata(false, OnInteractionPropertyChanged));

    public ICommand? Command
    {
        get { return (ICommand?)GetValue(CommandProperty); }
        set { SetValue(CommandProperty, value); }
    }

    public static readonly DependencyProperty CommandProperty =
        DependencyProperty.Register(nameof(Command), typeof(ICommand), typeof(Chip), new PropertyMetadata(null, OnInteractionPropertyChanged));

    public object? CommandParameter
    {
        get { return GetValue(CommandParameterProperty); }
        set { SetValue(CommandParameterProperty, value); }
    }

    public static readonly DependencyProperty CommandParameterProperty =
        DependencyProperty.Register(nameof(CommandParameter), typeof(object), typeof(Chip), new PropertyMetadata(null));

    public bool IsSelected
    {
        get { return (bool)GetValue(IsSelectedProperty); }
        set { SetValue(IsSelectedProperty, value); }
    }

    public static readonly DependencyProperty IsSelectedProperty =
        DependencyProperty.Register(nameof(IsSelected), typeof(bool), typeof(Chip), new PropertyMetadata(false, OnIsSelectedChanged));

    public string Text
    {
        get { return (string)GetValue(TextProperty); }
        set { SetValue(TextProperty, value); }
    }

    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(nameof(Text), typeof(string), typeof(Chip), new PropertyMetadata(string.Empty, OnTextChanged));

    public IconElement? Icon
    {
        get { return (IconElement?)GetValue(IconProperty); }
        set { SetValue(IconProperty, value); }
    }

    public static readonly DependencyProperty IconProperty =
        DependencyProperty.Register(nameof(Icon), typeof(IconElement), typeof(Chip), new PropertyMetadata(null, OnVisualPropertyChanged));

    public string Badge
    {
        get { return (string)GetValue(BadgeProperty); }
        set { SetValue(BadgeProperty, value); }
    }

    public static readonly DependencyProperty BadgeProperty =
        DependencyProperty.Register(nameof(Badge), typeof(string), typeof(Chip), new PropertyMetadata(string.Empty, OnVisualPropertyChanged));

    public ChipKind Kind
    {
        get { return (ChipKind)GetValue(KindProperty); }
        set { SetValue(KindProperty, value); }
    }

    public static readonly DependencyProperty KindProperty =
        DependencyProperty.Register(nameof(Kind), typeof(ChipKind), typeof(Chip), new PropertyMetadata(ChipKind.Standard, OnVisualPropertyChanged));

    public bool IsRemovable
    {
        get { return (bool)GetValue(IsRemovableProperty); }
        set { SetValue(IsRemovableProperty, value); }
    }

    public static readonly DependencyProperty IsRemovableProperty =
        DependencyProperty.Register(nameof(IsRemovable), typeof(bool), typeof(Chip), new PropertyMetadata(false, OnVisualPropertyChanged));

    public string RemoveButtonAutomationNameFormat
    {
        get { return (string)GetValue(RemoveButtonAutomationNameFormatProperty); }
        set { SetValue(RemoveButtonAutomationNameFormatProperty, value); }
    }

    public static readonly DependencyProperty RemoveButtonAutomationNameFormatProperty =
        DependencyProperty.Register(nameof(RemoveButtonAutomationNameFormat), typeof(string), typeof(Chip), new PropertyMetadata(Strings.Chip_RemoveButtonAutomationNameFormat.GetLocalized(), OnRemoveButtonAutomationNameFormatChanged));

    public ICommand? RemoveCommand
    {
        get { return (ICommand?)GetValue(RemoveCommandProperty); }
        set { SetValue(RemoveCommandProperty, value); }
    }

    public static readonly DependencyProperty RemoveCommandProperty =
        DependencyProperty.Register(nameof(RemoveCommand), typeof(ICommand), typeof(Chip), new PropertyMetadata(null));

    public object? RemoveCommandParameter
    {
        get { return GetValue(RemoveCommandParameterProperty); }
        set { SetValue(RemoveCommandParameterProperty, value); }
    }

    public static readonly DependencyProperty RemoveCommandParameterProperty =
        DependencyProperty.Register(nameof(RemoveCommandParameter), typeof(object), typeof(Chip), new PropertyMetadata(null));

    public double MaxTextWidth
    {
        get { return (double)GetValue(MaxTextWidthProperty); }
        set { SetValue(MaxTextWidthProperty, value); }
    }

    public static readonly DependencyProperty MaxTextWidthProperty =
        DependencyProperty.Register(nameof(MaxTextWidth), typeof(double), typeof(Chip), new PropertyMetadata(double.PositiveInfinity));

    #region Brushes
    public Brush? FadeBrush
    {
        get { return (Brush?)GetValue(FadeBrushProperty); }
        set { SetValue(FadeBrushProperty, value); }
    }

    public static readonly DependencyProperty FadeBrushProperty =
        DependencyProperty.Register(nameof(FadeBrush), typeof(Brush), typeof(Chip), new PropertyMetadata(null, OnPaintPropertyChanged));

    public Brush? StackedBrush
    {
        get { return (Brush?)GetValue(StackedBrushProperty); }
        set { SetValue(StackedBrushProperty, value); }
    }

    public static readonly DependencyProperty StackedBrushProperty =
        DependencyProperty.Register(nameof(StackedBrush), typeof(Brush), typeof(Chip), new PropertyMetadata(null));

    public Brush? StackedLayerBrush
    {
        get { return (Brush?)GetValue(StackedLayerBrushProperty); }
        set { SetValue(StackedLayerBrushProperty, value); }
    }

    public static readonly DependencyProperty StackedLayerBrushProperty =
        DependencyProperty.Register(nameof(StackedLayerBrush), typeof(Brush), typeof(Chip), new PropertyMetadata(null));

    public Brush? StackedBackLayerBrush
    {
        get { return (Brush?)GetValue(StackedBackLayerBrushProperty); }
        set { SetValue(StackedBackLayerBrushProperty, value); }
    }

    public static readonly DependencyProperty StackedBackLayerBrushProperty =
        DependencyProperty.Register(nameof(StackedBackLayerBrush), typeof(Brush), typeof(Chip), new PropertyMetadata(null));
    #endregion

    #region Icons
    public IconSource? IconSource
    {
        get { return (IconSource?)GetValue(IconSourceProperty); }
        set { SetValue(IconSourceProperty, value); }
    }

    public static readonly DependencyProperty IconSourceProperty =
        DependencyProperty.Register(nameof(IconSource), typeof(IconSource), typeof(Chip), new PropertyMetadata(null, OnVisualPropertyChanged));

    #endregion

    #region Paint
    public Color TintColor
    {
        get { return (Color)GetValue(TintColorProperty); }
        set { SetValue(TintColorProperty, value); }
    }

    public static readonly DependencyProperty TintColorProperty =
        DependencyProperty.Register(nameof(TintColor), typeof(Color), typeof(Chip), new PropertyMetadata(Colors.Transparent, OnPaintPropertyChanged));

    public double Progress
    {
        get { return (double)GetValue(ProgressProperty); }
        set { SetValue(ProgressProperty, value); }
    }

    public static readonly DependencyProperty ProgressProperty =
        DependencyProperty.Register(nameof(Progress), typeof(double), typeof(Chip), new PropertyMetadata(double.NaN, OnPaintPropertyChanged));

    #endregion

    #region Selection
    public IconSource? SelectedIconSource
    {
        get { return (IconSource?)GetValue(SelectedIconSourceProperty); }
        set { SetValue(SelectedIconSourceProperty, value); }
    }

    public static readonly DependencyProperty SelectedIconSourceProperty =
        DependencyProperty.Register(nameof(SelectedIconSource), typeof(IconSource), typeof(Chip), new PropertyMetadata(null, OnPaintPropertyChanged));

    public bool IsSelectedIconVisible
    {
        get { return (bool)GetValue(IsSelectedIconVisibleProperty); }
        set { SetValue(IsSelectedIconVisibleProperty, value); }
    }

    public static readonly DependencyProperty IsSelectedIconVisibleProperty =
        DependencyProperty.Register(nameof(IsSelectedIconVisible), typeof(bool), typeof(Chip), new PropertyMetadata(true, OnVisualPropertyChanged));
    #endregion

    #region SelectionStyle
    public ChipSelectionStyle SelectionStyle
    {
        get { return (ChipSelectionStyle)GetValue(SelectionStyleProperty); }
        set { SetValue(SelectionStyleProperty, value); }
    }

    public static readonly DependencyProperty SelectionStyleProperty =
        DependencyProperty.Register(nameof(SelectionStyle), typeof(ChipSelectionStyle), typeof(Chip), new PropertyMetadata(ChipSelectionStyle.Accent, OnVisualPropertyChanged));

    public Brush? SelectedBackground
    {
        get { return (Brush?)GetValue(SelectedBackgroundProperty); }
        set { SetValue(SelectedBackgroundProperty, value); }
    }

    public static readonly DependencyProperty SelectedBackgroundProperty =
        DependencyProperty.Register(nameof(SelectedBackground), typeof(Brush), typeof(Chip), new PropertyMetadata(null, OnPaintPropertyChanged));

    public Brush? SelectedBorderBrush
    {
        get { return (Brush?)GetValue(SelectedBorderBrushProperty); }
        set { SetValue(SelectedBorderBrushProperty, value); }
    }

    public static readonly DependencyProperty SelectedBorderBrushProperty =
        DependencyProperty.Register(nameof(SelectedBorderBrush), typeof(Brush), typeof(Chip), new PropertyMetadata(null, OnPaintPropertyChanged));

    public Brush? SelectedForeground
    {
        get { return (Brush?)GetValue(SelectedForegroundProperty); }
        set { SetValue(SelectedForegroundProperty, value); }
    }
    public static readonly DependencyProperty SelectedForegroundProperty =
            DependencyProperty.Register(nameof(SelectedForeground), typeof(Brush), typeof(Chip), new PropertyMetadata(null, OnPaintPropertyChanged));

    #endregion

    #region Visuals
    public ChipStatus Status
    {
        get { return (ChipStatus)GetValue(StatusProperty); }
        set { SetValue(StatusProperty, value); }
    }

    public static readonly DependencyProperty StatusProperty =
        DependencyProperty.Register(nameof(Status), typeof(ChipStatus), typeof(Chip), new PropertyMetadata(ChipStatus.None, OnVisualPropertyChanged));

    public bool IsStatusPulsing
    {
        get { return (bool)GetValue(IsStatusPulsingProperty); }
        set { SetValue(IsStatusPulsingProperty, value); }
    }

    public static readonly DependencyProperty IsStatusPulsingProperty =
        DependencyProperty.Register(nameof(IsStatusPulsing), typeof(bool), typeof(Chip), new PropertyMetadata(false, OnVisualPropertyChanged));

    public string StatusDescription
    {
        get { return (string)GetValue(StatusDescriptionProperty); }
        set { SetValue(StatusDescriptionProperty, value); }
    }

    public static readonly DependencyProperty StatusDescriptionProperty =
        DependencyProperty.Register(nameof(StatusDescription), typeof(string), typeof(Chip), new PropertyMetadata(string.Empty));

    public ImageSource? AvatarSource
    {
        get { return (ImageSource?)GetValue(AvatarSourceProperty); }
        set { SetValue(AvatarSourceProperty, value); }
    }

    public static readonly DependencyProperty AvatarSourceProperty =
        DependencyProperty.Register(nameof(AvatarSource), typeof(ImageSource), typeof(Chip), new PropertyMetadata(null, OnVisualPropertyChanged));

    public string AvatarDisplayName
    {
        get { return (string)GetValue(AvatarDisplayNameProperty); }
        set { SetValue(AvatarDisplayNameProperty, value); }
    }

    public static readonly DependencyProperty AvatarDisplayNameProperty =
        DependencyProperty.Register(nameof(AvatarDisplayName), typeof(string), typeof(Chip), new PropertyMetadata(string.Empty, OnVisualPropertyChanged));

    public ChipSize Size
    {
        get { return (ChipSize)GetValue(SizeProperty); }
        set { SetValue(SizeProperty, value); }
    }

    public static readonly DependencyProperty SizeProperty =
        DependencyProperty.Register(nameof(Size), typeof(ChipSize), typeof(Chip), new PropertyMetadata(ChipSize.Medium, OnVisualPropertyChanged));

    public ChipShape Shape
    {
        get { return (ChipShape)GetValue(ShapeProperty); }
        set { SetValue(ShapeProperty, value); }
    }

    public static readonly DependencyProperty ShapeProperty =
        DependencyProperty.Register(nameof(Shape), typeof(ChipShape), typeof(Chip), new PropertyMetadata(ChipShape.Auto, OnVisualPropertyChanged));
    #endregion
}
