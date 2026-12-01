namespace DevWinUI;

public partial class ChordDiagramGroup
{
    public IEnumerable<ChordGroup> Groups
    {
        get { return (IEnumerable<ChordGroup>)GetValue(GroupsProperty); }
        set { SetValue(GroupsProperty, value); }
    }

    public static readonly DependencyProperty GroupsProperty =
        DependencyProperty.Register(nameof(Groups), typeof(IEnumerable<ChordGroup>), typeof(ChordDiagramGroup), new PropertyMetadata(null, OnSourceChanged));

    public IEnumerable<ChordLink> Links
    {
        get { return (IEnumerable<ChordLink>)GetValue(LinksProperty); }
        set { SetValue(LinksProperty, value); }
    }

    public static readonly DependencyProperty LinksProperty =
        DependencyProperty.Register(nameof(Links), typeof(IEnumerable<ChordLink>), typeof(ChordDiagramGroup), new PropertyMetadata(null, OnSourceChanged));

    public double ArcThickness
    {
        get { return (double)GetValue(ArcThicknessProperty); }
        set { SetValue(ArcThicknessProperty, value); }
    }

    public static readonly DependencyProperty ArcThicknessProperty =
        DependencyProperty.Register(nameof(ArcThickness), typeof(double), typeof(ChordDiagramGroup), new PropertyMetadata(16.0, OnLayoutPropertyChanged));

    public double GroupPadding
    {
        get { return (double)GetValue(GroupPaddingProperty); }
        set { SetValue(GroupPaddingProperty, value); }
    }

    public static readonly DependencyProperty GroupPaddingProperty =
        DependencyProperty.Register(nameof(GroupPadding), typeof(double), typeof(ChordDiagramGroup), new PropertyMetadata(3.0, OnLayoutPropertyChanged));

    public double CategoryGap
    {
        get { return (double)GetValue(CategoryGapProperty); }
        set { SetValue(CategoryGapProperty, value); }
    }

    public static readonly DependencyProperty CategoryGapProperty =
        DependencyProperty.Register(nameof(CategoryGap), typeof(double), typeof(ChordDiagramGroup), new PropertyMetadata(8.0, OnLayoutPropertyChanged));

    public double StartAngle
    {
        get { return (double)GetValue(StartAngleProperty); }
        set { SetValue(StartAngleProperty, value); }
    }

    public static readonly DependencyProperty StartAngleProperty =
        DependencyProperty.Register(nameof(StartAngle), typeof(double), typeof(ChordDiagramGroup), new PropertyMetadata(DefaultStartAngle, OnLayoutPropertyChanged));

    public double RibbonOpacity
    {
        get { return (double)GetValue(RibbonOpacityProperty); }
        set { SetValue(RibbonOpacityProperty, value); }
    }

    public static readonly DependencyProperty RibbonOpacityProperty =
        DependencyProperty.Register(nameof(RibbonOpacity), typeof(double), typeof(ChordDiagramGroup), new PropertyMetadata(0.6, OnRibbonOpacityChanged));

    public double RibbonGap
    {
        get { return (double)GetValue(RibbonGapProperty); }
        set { SetValue(RibbonGapProperty, value); }
    }

    public static readonly DependencyProperty RibbonGapProperty =
        DependencyProperty.Register(nameof(RibbonGap), typeof(double), typeof(ChordDiagramGroup), new PropertyMetadata(2.0, OnLayoutPropertyChanged));

    public double LinkCurvature
    {
        get { return (double)GetValue(LinkCurvatureProperty); }
        set { SetValue(LinkCurvatureProperty, value); }
    }

    public static readonly DependencyProperty LinkCurvatureProperty =
        DependencyProperty.Register(nameof(LinkCurvature), typeof(double), typeof(ChordDiagramGroup), new PropertyMetadata(1.0, OnLayoutPropertyChanged));

    public double LinkLineThickness
    {
        get { return (double)GetValue(LinkLineThicknessProperty); }
        set { SetValue(LinkLineThicknessProperty, value); }
    }

    public static readonly DependencyProperty LinkLineThicknessProperty =
        DependencyProperty.Register(nameof(LinkLineThickness), typeof(double), typeof(ChordDiagramGroup), new PropertyMetadata(1.5, OnLayoutPropertyChanged));

    public ChordLinkStyle LinkStyle
    {
        get { return (ChordLinkStyle)GetValue(LinkStyleProperty); }
        set { SetValue(LinkStyleProperty, value); }
    }

    public static readonly DependencyProperty LinkStyleProperty =
        DependencyProperty.Register(nameof(LinkStyle), typeof(ChordLinkStyle), typeof(ChordDiagramGroup), new PropertyMetadata(ChordLinkStyle.Ribbon, OnLayoutPropertyChanged));

    public ChordRibbonColorMode RibbonColorMode
    {
        get { return (ChordRibbonColorMode)GetValue(RibbonColorModeProperty); }
        set { SetValue(RibbonColorModeProperty, value); }
    }

    public static readonly DependencyProperty RibbonColorModeProperty =
        DependencyProperty.Register(nameof(RibbonColorMode), typeof(ChordRibbonColorMode), typeof(ChordDiagramGroup), new PropertyMetadata(ChordRibbonColorMode.Gradient, OnLayoutPropertyChanged));

    public ChordSortMode SortMode
    {
        get { return (ChordSortMode)GetValue(SortModeProperty); }
        set { SetValue(SortModeProperty, value); }
    }

    public static readonly DependencyProperty SortModeProperty =
        DependencyProperty.Register(nameof(SortMode), typeof(ChordSortMode), typeof(ChordDiagramGroup), new PropertyMetadata(ChordSortMode.None, OnLayoutPropertyChanged));

    public bool ColorByCategory
    {
        get { return (bool)GetValue(ColorByCategoryProperty); }
        set { SetValue(ColorByCategoryProperty, value); }
    }

    public static readonly DependencyProperty ColorByCategoryProperty =
        DependencyProperty.Register(nameof(ColorByCategory), typeof(bool), typeof(ChordDiagramGroup), new PropertyMetadata(false, OnLayoutPropertyChanged));

    public string HighlightedCategory
    {
        get { return (string)GetValue(HighlightedCategoryProperty); }
        set { SetValue(HighlightedCategoryProperty, value); }
    }

    public static readonly DependencyProperty HighlightedCategoryProperty =
        DependencyProperty.Register(nameof(HighlightedCategory), typeof(string), typeof(ChordDiagramGroup), new PropertyMetadata(null, OnHighlightedCategoryChanged));

    public bool ShowLabels
    {
        get { return (bool)GetValue(ShowLabelsProperty); }
        set { SetValue(ShowLabelsProperty, value); }
    }

    public static readonly DependencyProperty ShowLabelsProperty =
        DependencyProperty.Register(nameof(ShowLabels), typeof(bool), typeof(ChordDiagramGroup), new PropertyMetadata(true, OnLayoutPropertyChanged));

    public ChordLabelOrientation LabelOrientation
    {
        get { return (ChordLabelOrientation)GetValue(LabelOrientationProperty); }
        set { SetValue(LabelOrientationProperty, value); }
    }

    public static readonly DependencyProperty LabelOrientationProperty =
        DependencyProperty.Register(nameof(LabelOrientation), typeof(ChordLabelOrientation), typeof(ChordDiagramGroup), new PropertyMetadata(ChordLabelOrientation.Horizontal, OnLayoutPropertyChanged));

    public bool ShowTicks
    {
        get { return (bool)GetValue(ShowTicksProperty); }
        set { SetValue(ShowTicksProperty, value); }
    }

    public static readonly DependencyProperty ShowTicksProperty =
        DependencyProperty.Register(nameof(ShowTicks), typeof(bool), typeof(ChordDiagramGroup), new PropertyMetadata(false, OnLayoutPropertyChanged));

    public double TickInterval
    {
        get { return (double)GetValue(TickIntervalProperty); }
        set { SetValue(TickIntervalProperty, value); }
    }

    public static readonly DependencyProperty TickIntervalProperty =
        DependencyProperty.Register(nameof(TickInterval), typeof(double), typeof(ChordDiagramGroup), new PropertyMetadata(0.0, OnLayoutPropertyChanged));

    public int MinorTickCount
    {
        get { return (int)GetValue(MinorTickCountProperty); }
        set { SetValue(MinorTickCountProperty, value); }
    }

    public static readonly DependencyProperty MinorTickCountProperty =
        DependencyProperty.Register(nameof(MinorTickCount), typeof(int), typeof(ChordDiagramGroup), new PropertyMetadata(4, OnLayoutPropertyChanged));

    public bool ShowBars
    {
        get { return (bool)GetValue(ShowBarsProperty); }
        set { SetValue(ShowBarsProperty, value); }
    }

    public static readonly DependencyProperty ShowBarsProperty =
        DependencyProperty.Register(nameof(ShowBars), typeof(bool), typeof(ChordDiagramGroup), new PropertyMetadata(true, OnLayoutPropertyChanged));

    public double BarMaxHeight
    {
        get { return (double)GetValue(BarMaxHeightProperty); }
        set { SetValue(BarMaxHeightProperty, value); }
    }

    public static readonly DependencyProperty BarMaxHeightProperty =
        DependencyProperty.Register(nameof(BarMaxHeight), typeof(double), typeof(ChordDiagramGroup), new PropertyMetadata(40.0, OnLayoutPropertyChanged));

    public double BarMaximum
    {
        get { return (double)GetValue(BarMaximumProperty); }
        set { SetValue(BarMaximumProperty, value); }
    }

    public static readonly DependencyProperty BarMaximumProperty =
        DependencyProperty.Register(nameof(BarMaximum), typeof(double), typeof(ChordDiagramGroup), new PropertyMetadata(0.0, OnLayoutPropertyChanged));

    public bool ShowRings
    {
        get { return (bool)GetValue(ShowRingsProperty); }
        set { SetValue(ShowRingsProperty, value); }
    }

    public static readonly DependencyProperty ShowRingsProperty =
        DependencyProperty.Register(nameof(ShowRings), typeof(bool), typeof(ChordDiagramGroup), new PropertyMetadata(true, OnLayoutPropertyChanged));

    public double RingThickness
    {
        get { return (double)GetValue(RingThicknessProperty); }
        set { SetValue(RingThicknessProperty, value); }
    }

    public static readonly DependencyProperty RingThicknessProperty =
        DependencyProperty.Register(nameof(RingThickness), typeof(double), typeof(ChordDiagramGroup), new PropertyMetadata(10.0, OnLayoutPropertyChanged));

    public double RingGap
    {
        get { return (double)GetValue(RingGapProperty); }
        set { SetValue(RingGapProperty, value); }
    }

    public static readonly DependencyProperty RingGapProperty =
        DependencyProperty.Register(nameof(RingGap), typeof(double), typeof(ChordDiagramGroup), new PropertyMetadata(2.0, OnLayoutPropertyChanged));

    public double RingMinimum
    {
        get { return (double)GetValue(RingMinimumProperty); }
        set { SetValue(RingMinimumProperty, value); }
    }

    public static readonly DependencyProperty RingMinimumProperty =
        DependencyProperty.Register(nameof(RingMinimum), typeof(double), typeof(ChordDiagramGroup), new PropertyMetadata(0.0, OnLayoutPropertyChanged));

    public double RingMaximum
    {
        get { return (double)GetValue(RingMaximumProperty); }
        set { SetValue(RingMaximumProperty, value); }
    }

    public static readonly DependencyProperty RingMaximumProperty =
        DependencyProperty.Register(nameof(RingMaximum), typeof(double), typeof(ChordDiagramGroup), new PropertyMetadata(0.0, OnLayoutPropertyChanged));

    public Brush RingLowBrush
    {
        get { return (Brush)GetValue(RingLowBrushProperty); }
        set { SetValue(RingLowBrushProperty, value); }
    }

    public static readonly DependencyProperty RingLowBrushProperty =
        DependencyProperty.Register(nameof(RingLowBrush), typeof(Brush), typeof(ChordDiagramGroup), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public Brush RingMidBrush
    {
        get { return (Brush)GetValue(RingMidBrushProperty); }
        set { SetValue(RingMidBrushProperty, value); }
    }

    public static readonly DependencyProperty RingMidBrushProperty =
        DependencyProperty.Register(nameof(RingMidBrush), typeof(Brush), typeof(ChordDiagramGroup), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public Brush RingHighBrush
    {
        get { return (Brush)GetValue(RingHighBrushProperty); }
        set { SetValue(RingHighBrushProperty, value); }
    }

    public static readonly DependencyProperty RingHighBrushProperty =
        DependencyProperty.Register(nameof(RingHighBrush), typeof(Brush), typeof(ChordDiagramGroup), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public Brush RingEmptyBrush
    {
        get { return (Brush)GetValue(RingEmptyBrushProperty); }
        set { SetValue(RingEmptyBrushProperty, value); }
    }

    public static readonly DependencyProperty RingEmptyBrushProperty =
        DependencyProperty.Register(nameof(RingEmptyBrush), typeof(Brush), typeof(ChordDiagramGroup), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public Brush PaletteBrush1
    {
        get { return (Brush)GetValue(PaletteBrush1Property); }
        set { SetValue(PaletteBrush1Property, value); }
    }

    public static readonly DependencyProperty PaletteBrush1Property =
        DependencyProperty.Register(nameof(PaletteBrush1), typeof(Brush), typeof(ChordDiagramGroup), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public Brush PaletteBrush2
    {
        get { return (Brush)GetValue(PaletteBrush2Property); }
        set { SetValue(PaletteBrush2Property, value); }
    }

    public static readonly DependencyProperty PaletteBrush2Property =
        DependencyProperty.Register(nameof(PaletteBrush2), typeof(Brush), typeof(ChordDiagramGroup), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public Brush PaletteBrush3
    {
        get { return (Brush)GetValue(PaletteBrush3Property); }
        set { SetValue(PaletteBrush3Property, value); }
    }

    public static readonly DependencyProperty PaletteBrush3Property =
        DependencyProperty.Register(nameof(PaletteBrush3), typeof(Brush), typeof(ChordDiagramGroup), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public Brush PaletteBrush4
    {
        get { return (Brush)GetValue(PaletteBrush4Property); }
        set { SetValue(PaletteBrush4Property, value); }
    }

    public static readonly DependencyProperty PaletteBrush4Property =
        DependencyProperty.Register(nameof(PaletteBrush4), typeof(Brush), typeof(ChordDiagramGroup), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public Brush PaletteBrush5
    {
        get { return (Brush)GetValue(PaletteBrush5Property); }
        set { SetValue(PaletteBrush5Property, value); }
    }

    public static readonly DependencyProperty PaletteBrush5Property =
        DependencyProperty.Register(nameof(PaletteBrush5), typeof(Brush), typeof(ChordDiagramGroup), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public Brush PaletteBrush6
    {
        get { return (Brush)GetValue(PaletteBrush6Property); }
        set { SetValue(PaletteBrush6Property, value); }
    }

    public static readonly DependencyProperty PaletteBrush6Property =
        DependencyProperty.Register(nameof(PaletteBrush6), typeof(Brush), typeof(ChordDiagramGroup), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public Brush PaletteBrush7
    {
        get { return (Brush)GetValue(PaletteBrush7Property); }
        set { SetValue(PaletteBrush7Property, value); }
    }

    public static readonly DependencyProperty PaletteBrush7Property =
        DependencyProperty.Register(nameof(PaletteBrush7), typeof(Brush), typeof(ChordDiagramGroup), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public Brush PaletteBrush8
    {
        get { return (Brush)GetValue(PaletteBrush8Property); }
        set { SetValue(PaletteBrush8Property, value); }
    }

    public static readonly DependencyProperty PaletteBrush8Property =
        DependencyProperty.Register(nameof(PaletteBrush8), typeof(Brush), typeof(ChordDiagramGroup), new PropertyMetadata(null, OnLayoutPropertyChanged));

    private static readonly DependencyProperty[] PaletteProperties =
    [
        PaletteBrush1Property,
        PaletteBrush2Property,
        PaletteBrush3Property,
        PaletteBrush4Property,
        PaletteBrush5Property,
        PaletteBrush6Property,
        PaletteBrush7Property,
        PaletteBrush8Property,
    ];

    public bool ShowToolTips
    {
        get { return (bool)GetValue(ShowToolTipsProperty); }
        set { SetValue(ShowToolTipsProperty, value); }
    }

    public static readonly DependencyProperty ShowToolTipsProperty =
        DependencyProperty.Register(nameof(ShowToolTips), typeof(bool), typeof(ChordDiagramGroup), new PropertyMetadata(true, OnLayoutPropertyChanged));

    public string ValueFormat
    {
        get { return (string)GetValue(ValueFormatProperty); }
        set { SetValue(ValueFormatProperty, value); }
    }

    public static readonly DependencyProperty ValueFormatProperty =
        DependencyProperty.Register(nameof(ValueFormat), typeof(string), typeof(ChordDiagramGroup), new PropertyMetadata("0.##", OnLayoutPropertyChanged));

    public ChordGroup SelectedGroup
    {
        get { return (ChordGroup)GetValue(SelectedGroupProperty); }
        set { SetValue(SelectedGroupProperty, value); }
    }

    public static readonly DependencyProperty SelectedGroupProperty =
        DependencyProperty.Register(nameof(SelectedGroup), typeof(ChordGroup), typeof(ChordDiagramGroup), new PropertyMetadata(null, OnSelectedGroupChanged));

    public ChordLink SelectedLink
    {
        get { return (ChordLink)GetValue(SelectedLinkProperty); }
        set { SetValue(SelectedLinkProperty, value); }
    }

    public static readonly DependencyProperty SelectedLinkProperty =
        DependencyProperty.Register(nameof(SelectedLink), typeof(ChordLink), typeof(ChordDiagramGroup), new PropertyMetadata(null, OnSelectedLinkChanged));

    public ChordSelectionMode SelectionMode
    {
        get { return (ChordSelectionMode)GetValue(SelectionModeProperty); }
        set { SetValue(SelectionModeProperty, value); }
    }

    public static readonly DependencyProperty SelectionModeProperty =
        DependencyProperty.Register(nameof(SelectionMode), typeof(ChordSelectionMode), typeof(ChordDiagramGroup), new PropertyMetadata(ChordSelectionMode.Single, OnSelectionModeChanged));

    private static void OnSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (ChordDiagramGroup)d;

        if (control.IsLoaded)
        {
            control.HookSources();
        }

        control.RequestBuild();
    }

    private static void OnLayoutPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((ChordDiagramGroup)d).RequestBuild();
    }

    private static void OnRibbonOpacityChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((ChordDiagramGroup)d).ApplyHighlight();
    }

    private static void OnHighlightedCategoryChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((ChordDiagramGroup)d).ApplyHighlight();
    }

    private static void OnSelectedGroupChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (ChordDiagramGroup)d;
        if (control._updatingSelection)
        {
            return;
        }

        control.ApplySelection(() =>
        {
            control._selectedIds.Clear();
            if (e.NewValue is ChordGroup group && control.SelectionMode != ChordSelectionMode.None)
            {
                control._selectedLinks.Clear();
                control._selectedIds.Add(group.Id);
            }
        });
    }

    private static void OnSelectedLinkChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (ChordDiagramGroup)d;
        if (control._updatingSelection)
        {
            return;
        }

        control.ApplySelection(() =>
        {
            control._selectedLinks.Clear();
            if (e.NewValue is ChordLink link && control.SelectionMode != ChordSelectionMode.None)
            {
                control._selectedIds.Clear();
                control._selectedLinks.Add(link);
            }
        });
    }

    private static void OnSelectionModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((ChordDiagramGroup)d).ApplySelection(() => { });
    }
}
