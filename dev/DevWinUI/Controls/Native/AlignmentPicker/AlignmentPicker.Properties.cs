using System.Windows.Input;

namespace DevWinUI;

public partial class AlignmentPicker
{
    public int Rows
    {
        get { return (int)GetValue(RowsProperty); }
        set { SetValue(RowsProperty, value); }
    }

    public static readonly DependencyProperty RowsProperty =
        DependencyProperty.Register(nameof(Rows), typeof(int), typeof(AlignmentPicker), new PropertyMetadata(3, OnGridSizeChanged));

    public int Columns
    {
        get { return (int)GetValue(ColumnsProperty); }
        set { SetValue(ColumnsProperty, value); }
    }

    public static readonly DependencyProperty ColumnsProperty =
        DependencyProperty.Register(nameof(Columns), typeof(int), typeof(AlignmentPicker), new PropertyMetadata(3, OnGridSizeChanged));

    public int SelectedRow
    {
        get { return (int)GetValue(SelectedRowProperty); }
        set { SetValue(SelectedRowProperty, value); }
    }

    public static readonly DependencyProperty SelectedRowProperty =
        DependencyProperty.Register(nameof(SelectedRow), typeof(int), typeof(AlignmentPicker), new PropertyMetadata(1, OnSelectedRowChanged));

    public int SelectedColumn
    {
        get { return (int)GetValue(SelectedColumnProperty); }
        set { SetValue(SelectedColumnProperty, value); }
    }

    public static readonly DependencyProperty SelectedColumnProperty =
        DependencyProperty.Register(nameof(SelectedColumn), typeof(int), typeof(AlignmentPicker), new PropertyMetadata(1, OnSelectedColumnChanged));

    public AlignmentPickerAnchorPosition SelectedAnchor
    {
        get { return (AlignmentPickerAnchorPosition)GetValue(SelectedAnchorProperty); }
        set { SetValue(SelectedAnchorProperty, value); }
    }

    public static readonly DependencyProperty SelectedAnchorProperty =
        DependencyProperty.Register(nameof(SelectedAnchor), typeof(AlignmentPickerAnchorPosition), typeof(AlignmentPicker), new PropertyMetadata(AlignmentPickerAnchorPosition.Center, OnSelectedAnchorChanged));

    public AlignmentPickerAnchorAxes AllowedAxes
    {
        get { return (AlignmentPickerAnchorAxes)GetValue(AllowedAxesProperty); }
        set { SetValue(AllowedAxesProperty, value); }
    }

    public static readonly DependencyProperty AllowedAxesProperty =
        DependencyProperty.Register(nameof(AllowedAxes), typeof(AlignmentPickerAnchorAxes), typeof(AlignmentPicker), new PropertyMetadata(AlignmentPickerAnchorAxes.Both, OnAllowedAxesChanged));

    public AlignmentPickerAnchorIndicatorStyle IndicatorStyle
    {
        get { return (AlignmentPickerAnchorIndicatorStyle)GetValue(IndicatorStyleProperty); }
        set { SetValue(IndicatorStyleProperty, value); }
    }

    public static readonly DependencyProperty IndicatorStyleProperty =
        DependencyProperty.Register(nameof(IndicatorStyle), typeof(AlignmentPickerAnchorIndicatorStyle), typeof(AlignmentPicker), new PropertyMetadata(AlignmentPickerAnchorIndicatorStyle.Centered, OnCellAppearanceChanged));

    public AlignmentPickerAnchorShape Shape
    {
        get { return (AlignmentPickerAnchorShape)GetValue(ShapeProperty); }
        set { SetValue(ShapeProperty, value); }
    }

    public static readonly DependencyProperty ShapeProperty =
        DependencyProperty.Register(nameof(Shape), typeof(AlignmentPickerAnchorShape), typeof(AlignmentPicker), new PropertyMetadata(AlignmentPickerAnchorShape.Full, OnShapeChanged));

    public bool ShowCenter
    {
        get { return (bool)GetValue(ShowCenterProperty); }
        set { SetValue(ShowCenterProperty, value); }
    }

    public static readonly DependencyProperty ShowCenterProperty =
        DependencyProperty.Register(nameof(ShowCenter), typeof(bool), typeof(AlignmentPicker), new PropertyMetadata(true, OnShapeChanged));

    public string Glyph
    {
        get { return (string)GetValue(GlyphProperty); }
        set { SetValue(GlyphProperty, value); }
    }

    public static readonly DependencyProperty GlyphProperty =
        DependencyProperty.Register(nameof(Glyph), typeof(string), typeof(AlignmentPicker), new PropertyMetadata("●", OnCellAppearanceChanged));

    public CornerRadius CellCornerRadius
    {
        get { return (CornerRadius)GetValue(CellCornerRadiusProperty); }
        set { SetValue(CellCornerRadiusProperty, value); }
    }

    public static readonly DependencyProperty CellCornerRadiusProperty =
        DependencyProperty.Register(nameof(CellCornerRadius), typeof(CornerRadius), typeof(AlignmentPicker), new PropertyMetadata(new CornerRadius(6), OnCellAppearanceChanged));

    public double CellSize
    {
        get { return (double)GetValue(CellSizeProperty); }
        set { SetValue(CellSizeProperty, value); }
    }

    public static readonly DependencyProperty CellSizeProperty =
        DependencyProperty.Register(nameof(CellSize), typeof(double), typeof(AlignmentPicker), new PropertyMetadata(32d, OnCellSizeChanged));

    public double CellSpacing
    {
        get { return (double)GetValue(CellSpacingProperty); }
        set { SetValue(CellSpacingProperty, value); }
    }

    public static readonly DependencyProperty CellSpacingProperty =
        DependencyProperty.Register(nameof(CellSpacing), typeof(double), typeof(AlignmentPicker), new PropertyMetadata(4d, OnCellSpacingChanged));

    public Style? CellStyle
    {
        get { return (Style?)GetValue(CellStyleProperty); }
        set { SetValue(CellStyleProperty, value); }
    }

    public static readonly DependencyProperty CellStyleProperty =
        DependencyProperty.Register(nameof(CellStyle), typeof(Style), typeof(AlignmentPicker), new PropertyMetadata(null, OnCellStyleChanged));

    public bool AllowDragSelection
    {
        get { return (bool)GetValue(AllowDragSelectionProperty); }
        set { SetValue(AllowDragSelectionProperty, value); }
    }

    public static readonly DependencyProperty AllowDragSelectionProperty =
        DependencyProperty.Register(nameof(AllowDragSelection), typeof(bool), typeof(AlignmentPicker), new PropertyMetadata(true));

    public ICommand? Command
    {
        get { return (ICommand?)GetValue(CommandProperty); }
        set { SetValue(CommandProperty, value); }
    }

    public static readonly DependencyProperty CommandProperty =
        DependencyProperty.Register(nameof(Command), typeof(ICommand), typeof(AlignmentPicker), new PropertyMetadata(null));

    public HorizontalAlignment HorizontalAnchor
    {
        get { return (HorizontalAlignment)GetValue(HorizontalAnchorProperty); }
        private set { SetValue(HorizontalAnchorProperty, value); }
    }

    public static readonly DependencyProperty HorizontalAnchorProperty =
        DependencyProperty.Register(nameof(HorizontalAnchor), typeof(HorizontalAlignment), typeof(AlignmentPicker), new PropertyMetadata(HorizontalAlignment.Center));

    public VerticalAlignment VerticalAnchor
    {
        get { return (VerticalAlignment)GetValue(VerticalAnchorProperty); }
        private set { SetValue(VerticalAnchorProperty, value); }
    }

    public static readonly DependencyProperty VerticalAnchorProperty =
        DependencyProperty.Register(nameof(VerticalAnchor), typeof(VerticalAlignment), typeof(AlignmentPicker), new PropertyMetadata(VerticalAlignment.Center));

    public string TopLeftName
    {
        get { return (string)GetValue(TopLeftNameProperty); }
        set { SetValue(TopLeftNameProperty, value); }
    }

    public static readonly DependencyProperty TopLeftNameProperty =
        DependencyProperty.Register(nameof(TopLeftName), typeof(string), typeof(AlignmentPicker), new PropertyMetadata(Strings.AlignmentPicker_TopLeftName.GetLocalized(), OnCellNameChanged));

    public string TopCenterName
    {
        get { return (string)GetValue(TopCenterNameProperty); }
        set { SetValue(TopCenterNameProperty, value); }
    }

    public static readonly DependencyProperty TopCenterNameProperty =
        DependencyProperty.Register(nameof(TopCenterName), typeof(string), typeof(AlignmentPicker), new PropertyMetadata(Strings.AlignmentPicker_TopCenterName.GetLocalized(), OnCellNameChanged));

    public string TopRightName
    {
        get { return (string)GetValue(TopRightNameProperty); }
        set { SetValue(TopRightNameProperty, value); }
    }

    public static readonly DependencyProperty TopRightNameProperty =
        DependencyProperty.Register(nameof(TopRightName), typeof(string), typeof(AlignmentPicker), new PropertyMetadata(Strings.AlignmentPicker_TopRightName.GetLocalized(), OnCellNameChanged));

    public string MiddleLeftName
    {
        get { return (string)GetValue(MiddleLeftNameProperty); }
        set { SetValue(MiddleLeftNameProperty, value); }
    }

    public static readonly DependencyProperty MiddleLeftNameProperty =
        DependencyProperty.Register(nameof(MiddleLeftName), typeof(string), typeof(AlignmentPicker), new PropertyMetadata(Strings.AlignmentPicker_MiddleLeftName.GetLocalized(), OnCellNameChanged));

    public string CenterName
    {
        get { return (string)GetValue(CenterNameProperty); }
        set { SetValue(CenterNameProperty, value); }
    }

    public static readonly DependencyProperty CenterNameProperty =
        DependencyProperty.Register(nameof(CenterName), typeof(string), typeof(AlignmentPicker), new PropertyMetadata(Strings.AlignmentPicker_CenterName.GetLocalized(), OnCellNameChanged));

    public string MiddleRightName
    {
        get { return (string)GetValue(MiddleRightNameProperty); }
        set { SetValue(MiddleRightNameProperty, value); }
    }

    public static readonly DependencyProperty MiddleRightNameProperty =
        DependencyProperty.Register(nameof(MiddleRightName), typeof(string), typeof(AlignmentPicker), new PropertyMetadata(Strings.AlignmentPicker_MiddleRightName.GetLocalized(), OnCellNameChanged));

    public string BottomLeftName
    {
        get { return (string)GetValue(BottomLeftNameProperty); }
        set { SetValue(BottomLeftNameProperty, value); }
    }

    public static readonly DependencyProperty BottomLeftNameProperty =
        DependencyProperty.Register(nameof(BottomLeftName), typeof(string), typeof(AlignmentPicker), new PropertyMetadata(Strings.AlignmentPicker_BottomLeftName.GetLocalized(), OnCellNameChanged));

    public string BottomCenterName
    {
        get { return (string)GetValue(BottomCenterNameProperty); }
        set { SetValue(BottomCenterNameProperty, value); }
    }

    public static readonly DependencyProperty BottomCenterNameProperty =
        DependencyProperty.Register(nameof(BottomCenterName), typeof(string), typeof(AlignmentPicker), new PropertyMetadata(Strings.AlignmentPicker_BottomCenterName.GetLocalized(), OnCellNameChanged));

    public string BottomRightName
    {
        get { return (string)GetValue(BottomRightNameProperty); }
        set { SetValue(BottomRightNameProperty, value); }
    }

    public static readonly DependencyProperty BottomRightNameProperty =
        DependencyProperty.Register(nameof(BottomRightName), typeof(string), typeof(AlignmentPicker), new PropertyMetadata(Strings.AlignmentPicker_BottomRightName.GetLocalized(), OnCellNameChanged));

    public string RowNameFormat
    {
        get { return (string)GetValue(RowNameFormatProperty); }
        set { SetValue(RowNameFormatProperty, value); }
    }

    public static readonly DependencyProperty RowNameFormatProperty =
        DependencyProperty.Register(nameof(RowNameFormat), typeof(string), typeof(AlignmentPicker), new PropertyMetadata(Strings.AlignmentPicker_RowNameFormat.GetLocalized(), OnCellNameChanged));

    public string ColumnNameFormat
    {
        get { return (string)GetValue(ColumnNameFormatProperty); }
        set { SetValue(ColumnNameFormatProperty, value); }
    }

    public static readonly DependencyProperty ColumnNameFormatProperty =
        DependencyProperty.Register(nameof(ColumnNameFormat), typeof(string), typeof(AlignmentPicker), new PropertyMetadata(Strings.AlignmentPicker_ColumnNameFormat.GetLocalized(), OnCellNameChanged));

    public string CellNameFormat
    {
        get { return (string)GetValue(CellNameFormatProperty); }
        set { SetValue(CellNameFormatProperty, value); }
    }

    public static readonly DependencyProperty CellNameFormatProperty =
        DependencyProperty.Register(nameof(CellNameFormat), typeof(string), typeof(AlignmentPicker), new PropertyMetadata(Strings.AlignmentPicker_CellNameFormat.GetLocalized(), OnCellNameChanged));

    private static void OnCellNameChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((AlignmentPicker)d).ApplyAllCellNames();
    }

    private static void OnGridSizeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (AlignmentPicker)d;
        var value = (int)e.NewValue;
        var clamped = Math.Clamp(value, MinGridSize, MaxGridSize);

        if (clamped != value)
        {
            picker.SetValue(e.Property, clamped);
            return;
        }

        picker.RebuildCells();
        picker.ApplySelection();
    }

    private static void OnSelectedRowChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (AlignmentPicker)d;

        if (picker._syncing)
        {
            return;
        }

        picker._requestedAnchor = null;
        picker._requestedRow = (int)e.NewValue;
        picker.ApplySelection();
    }

    private static void OnSelectedColumnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (AlignmentPicker)d;

        if (picker._syncing)
        {
            return;
        }

        picker._requestedAnchor = null;
        picker._requestedColumn = (int)e.NewValue;
        picker.ApplySelection();
    }

    private static void OnSelectedAnchorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (AlignmentPicker)d;

        if (picker._syncing)
        {
            return;
        }

        var anchor = (AlignmentPickerAnchorPosition)e.NewValue;

        if (!Enum.IsDefined(anchor))
        {
            picker._syncing = true;
            picker.SetValue(SelectedAnchorProperty, e.OldValue);
            picker._syncing = false;
            return;
        }

        picker._requestedAnchor = anchor;
        picker.ApplySelection();
    }

    private static void OnAllowedAxesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((AlignmentPicker)d).RefreshVisuals();
    }

    private static void OnShapeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((AlignmentPicker)d).ApplySelection();
    }

    private static void OnCellAppearanceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((AlignmentPicker)d).ApplyAllCells();
    }

    private static void OnCellStyleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((AlignmentPicker)d).ApplyAllCellStyles();
    }

    private static void OnCellSizeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (AlignmentPicker)d;
        var size = (double)e.NewValue;

        if (!(size > 0) || double.IsInfinity(size))
        {
            picker.SetValue(CellSizeProperty, e.OldValue);
            return;
        }

        picker.ApplyAllCells();
    }

    private static void OnCellSpacingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var spacing = (double)e.NewValue;

        if (!(spacing >= 0) || double.IsInfinity(spacing))
        {
            d.SetValue(CellSpacingProperty, e.OldValue);
        }
    }
}
