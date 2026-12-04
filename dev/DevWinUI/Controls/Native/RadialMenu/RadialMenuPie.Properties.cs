namespace DevWinUI;

public sealed partial class RadialMenuPie
{
    public ObservableCollection<RadialMenuItem> Items
    {
        get { return (ObservableCollection<RadialMenuItem>)GetValue(ItemsProperty); }
        set { SetValue(ItemsProperty, value); }
    }

    public static readonly DependencyProperty ItemsProperty =
        DependencyProperty.Register(nameof(Items), typeof(ObservableCollection<RadialMenuItem>), typeof(RadialMenuPie), new PropertyMetadata(null, OnItemsChanged));

    public ObservableCollection<RadialMenuItem> OuterItems
    {
        get { return (ObservableCollection<RadialMenuItem>)GetValue(OuterItemsProperty); }
        set { SetValue(OuterItemsProperty, value); }
    }

    public static readonly DependencyProperty OuterItemsProperty =
        DependencyProperty.Register(nameof(OuterItems), typeof(ObservableCollection<RadialMenuItem>), typeof(RadialMenuPie), new PropertyMetadata(null, OnOuterItemsChanged));

    public double InnerRadius
    {
        get { return (double)GetValue(InnerRadiusProperty); }
        set { SetValue(InnerRadiusProperty, value); }
    }

    public static readonly DependencyProperty InnerRadiusProperty =
        DependencyProperty.Register(nameof(InnerRadius), typeof(double), typeof(RadialMenuPie), new PropertyMetadata(36.0, OnLayoutPropertyChanged));

    public double OuterRadius
    {
        get { return (double)GetValue(OuterRadiusProperty); }
        set { SetValue(OuterRadiusProperty, value); }
    }

    public static readonly DependencyProperty OuterRadiusProperty =
        DependencyProperty.Register(nameof(OuterRadius), typeof(double), typeof(RadialMenuPie), new PropertyMetadata(120.0, OnLayoutPropertyChanged));

    public double SliceSpacing
    {
        get { return (double)GetValue(SliceSpacingProperty); }
        set { SetValue(SliceSpacingProperty, value); }
    }

    public static readonly DependencyProperty SliceSpacingProperty =
        DependencyProperty.Register(nameof(SliceSpacing), typeof(double), typeof(RadialMenuPie), new PropertyMetadata(2.0, OnLayoutPropertyChanged));

    public double StartAngle
    {
        get { return (double)GetValue(StartAngleProperty); }
        set { SetValue(StartAngleProperty, value); }
    }

    public static readonly DependencyProperty StartAngleProperty =
        DependencyProperty.Register(nameof(StartAngle), typeof(double), typeof(RadialMenuPie), new PropertyMetadata(-90.0, OnLayoutPropertyChanged));

    public double SweepAngle
    {
        get { return (double)GetValue(SweepAngleProperty); }
        set { SetValue(SweepAngleProperty, value); }
    }

    public static readonly DependencyProperty SweepAngleProperty =
        DependencyProperty.Register(nameof(SweepAngle), typeof(double), typeof(RadialMenuPie), new PropertyMetadata(360.0, OnLayoutPropertyChanged));

    public RadialMenuSubmenuMode SubmenuMode
    {
        get { return (RadialMenuSubmenuMode)GetValue(SubmenuModeProperty); }
        set { SetValue(SubmenuModeProperty, value); }
    }

    public static readonly DependencyProperty SubmenuModeProperty =
        DependencyProperty.Register(nameof(SubmenuMode), typeof(RadialMenuSubmenuMode), typeof(RadialMenuPie), new PropertyMetadata(RadialMenuSubmenuMode.Replace, OnLayoutPropertyChanged));

    public double SubmenuSliceAngle
    {
        get { return (double)GetValue(SubmenuSliceAngleProperty); }
        set { SetValue(SubmenuSliceAngleProperty, value); }
    }

    public static readonly DependencyProperty SubmenuSliceAngleProperty =
        DependencyProperty.Register(nameof(SubmenuSliceAngle), typeof(double), typeof(RadialMenuPie), new PropertyMetadata(40.0, OnLayoutPropertyChanged));

    public double RingThickness
    {
        get { return (double)GetValue(RingThicknessProperty); }
        set { SetValue(RingThicknessProperty, value); }
    }

    public static readonly DependencyProperty RingThicknessProperty =
        DependencyProperty.Register(nameof(RingThickness), typeof(double), typeof(RadialMenuPie), new PropertyMetadata(72.0, OnLayoutPropertyChanged));

    public double RingSpacing
    {
        get { return (double)GetValue(RingSpacingProperty); }
        set { SetValue(RingSpacingProperty, value); }
    }

    public static readonly DependencyProperty RingSpacingProperty =
        DependencyProperty.Register(nameof(RingSpacing), typeof(double), typeof(RadialMenuPie), new PropertyMetadata(4.0, OnLayoutPropertyChanged));

    public double OuterThickness
    {
        get { return (double)GetValue(OuterThicknessProperty); }
        set { SetValue(OuterThicknessProperty, value); }
    }

    public static readonly DependencyProperty OuterThicknessProperty =
        DependencyProperty.Register(nameof(OuterThickness), typeof(double), typeof(RadialMenuPie), new PropertyMetadata(28.0, OnLayoutPropertyChanged));

    public double OuterSpacing
    {
        get { return (double)GetValue(OuterSpacingProperty); }
        set { SetValue(OuterSpacingProperty, value); }
    }

    public static readonly DependencyProperty OuterSpacingProperty =
        DependencyProperty.Register(nameof(OuterSpacing), typeof(double), typeof(RadialMenuPie), new PropertyMetadata(2.0, OnLayoutPropertyChanged));

    public double OuterStartAngle
    {
        get { return (double)GetValue(OuterStartAngleProperty); }
        set { SetValue(OuterStartAngleProperty, value); }
    }

    public static readonly DependencyProperty OuterStartAngleProperty =
        DependencyProperty.Register(nameof(OuterStartAngle), typeof(double), typeof(RadialMenuPie), new PropertyMetadata(-90.0, OnLayoutPropertyChanged));

    public double RimThickness
    {
        get { return (double)GetValue(RimThicknessProperty); }
        set { SetValue(RimThicknessProperty, value); }
    }

    public static readonly DependencyProperty RimThicknessProperty =
        DependencyProperty.Register(nameof(RimThickness), typeof(double), typeof(RadialMenuPie), new PropertyMetadata(0.0, OnLayoutPropertyChanged));

    public bool ShowRimArrows
    {
        get { return (bool)GetValue(ShowRimArrowsProperty); }
        set { SetValue(ShowRimArrowsProperty, value); }
    }

    public static readonly DependencyProperty ShowRimArrowsProperty =
        DependencyProperty.Register(nameof(ShowRimArrows), typeof(bool), typeof(RadialMenuPie), new PropertyMetadata(false, OnLayoutPropertyChanged));

    public bool ShowLabels
    {
        get { return (bool)GetValue(ShowLabelsProperty); }
        set { SetValue(ShowLabelsProperty, value); }
    }

    public static readonly DependencyProperty ShowLabelsProperty =
        DependencyProperty.Register(nameof(ShowLabels), typeof(bool), typeof(RadialMenuPie), new PropertyMetadata(false, OnLayoutPropertyChanged));

    public bool LabelAboveIcon
    {
        get { return (bool)GetValue(LabelAboveIconProperty); }
        set { SetValue(LabelAboveIconProperty, value); }
    }

    public static readonly DependencyProperty LabelAboveIconProperty =
        DependencyProperty.Register(nameof(LabelAboveIcon), typeof(bool), typeof(RadialMenuPie), new PropertyMetadata(false, OnLayoutPropertyChanged));

    public string CenterText
    {
        get { return (string)GetValue(CenterTextProperty); }
        set { SetValue(CenterTextProperty, value); }
    }

    public static readonly DependencyProperty CenterTextProperty =
        DependencyProperty.Register(nameof(CenterText), typeof(string), typeof(RadialMenuPie), new PropertyMetadata(string.Empty, OnLayoutPropertyChanged));

    public string CenterGlyph
    {
        get { return (string)GetValue(CenterGlyphProperty); }
        set { SetValue(CenterGlyphProperty, value); }
    }

    public static readonly DependencyProperty CenterGlyphProperty =
        DependencyProperty.Register(nameof(CenterGlyph), typeof(string), typeof(RadialMenuPie), new PropertyMetadata(string.Empty, OnLayoutPropertyChanged));

    public UIElement? CenterContent
    {
        get { return (UIElement?)GetValue(CenterContentProperty); }
        set { SetValue(CenterContentProperty, value); }
    }

    public static readonly DependencyProperty CenterContentProperty =
        DependencyProperty.Register(nameof(CenterContent), typeof(UIElement), typeof(RadialMenuPie), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public double CenterStrokeThickness
    {
        get { return (double)GetValue(CenterStrokeThicknessProperty); }
        set { SetValue(CenterStrokeThicknessProperty, value); }
    }

    public static readonly DependencyProperty CenterStrokeThicknessProperty =
        DependencyProperty.Register(nameof(CenterStrokeThickness), typeof(double), typeof(RadialMenuPie), new PropertyMetadata(2.0, OnLayoutPropertyChanged));

    public double HoverOpacity
    {
        get { return (double)GetValue(HoverOpacityProperty); }
        set { SetValue(HoverOpacityProperty, value); }
    }

    public static readonly DependencyProperty HoverOpacityProperty =
        DependencyProperty.Register(nameof(HoverOpacity), typeof(double), typeof(RadialMenuPie), new PropertyMetadata(0.45, OnLayoutPropertyChanged));

    public bool IsOpen
    {
        get { return (bool)GetValue(IsOpenProperty); }
        set { SetValue(IsOpenProperty, value); }
    }

    public static readonly DependencyProperty IsOpenProperty =
        DependencyProperty.Register(nameof(IsOpen), typeof(bool), typeof(RadialMenuPie), new PropertyMetadata(false, OnIsOpenChanged));

    public bool IsPersistent
    {
        get { return (bool)GetValue(IsPersistentProperty); }
        set { SetValue(IsPersistentProperty, value); }
    }

    public static readonly DependencyProperty IsPersistentProperty =
        DependencyProperty.Register(nameof(IsPersistent), typeof(bool), typeof(RadialMenuPie), new PropertyMetadata(false, OnIsPersistentChanged));

    public bool CollapseOnInvoke
    {
        get { return (bool)GetValue(CollapseOnInvokeProperty); }
        set { SetValue(CollapseOnInvokeProperty, value); }
    }

    public static readonly DependencyProperty CollapseOnInvokeProperty =
        DependencyProperty.Register(nameof(CollapseOnInvoke), typeof(bool), typeof(RadialMenuPie), new PropertyMetadata(false));

    public bool IsAnimationEnabled
    {
        get { return (bool)GetValue(IsAnimationEnabledProperty); }
        set { SetValue(IsAnimationEnabledProperty, value); }
    }

    public static readonly DependencyProperty IsAnimationEnabledProperty =
        DependencyProperty.Register(nameof(IsAnimationEnabled), typeof(bool), typeof(RadialMenuPie), new PropertyMetadata(true));

    public Brush? SliceBrush
    {
        get { return (Brush?)GetValue(SliceBrushProperty); }
        set { SetValue(SliceBrushProperty, value); }
    }

    public static readonly DependencyProperty SliceBrushProperty =
        DependencyProperty.Register(nameof(SliceBrush), typeof(Brush), typeof(RadialMenuPie), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public Brush? SubmenuBrush
    {
        get { return (Brush?)GetValue(SubmenuBrushProperty); }
        set { SetValue(SubmenuBrushProperty, value); }
    }

    public static readonly DependencyProperty SubmenuBrushProperty =
        DependencyProperty.Register(nameof(SubmenuBrush), typeof(Brush), typeof(RadialMenuPie), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public Brush? RimBrush
    {
        get { return (Brush?)GetValue(RimBrushProperty); }
        set { SetValue(RimBrushProperty, value); }
    }

    public static readonly DependencyProperty RimBrushProperty =
        DependencyProperty.Register(nameof(RimBrush), typeof(Brush), typeof(RadialMenuPie), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public Brush? HoverBrush
    {
        get { return (Brush?)GetValue(HoverBrushProperty); }
        set { SetValue(HoverBrushProperty, value); }
    }

    public static readonly DependencyProperty HoverBrushProperty =
        DependencyProperty.Register(nameof(HoverBrush), typeof(Brush), typeof(RadialMenuPie), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public Brush? SelectionBrush
    {
        get { return (Brush?)GetValue(SelectionBrushProperty); }
        set { SetValue(SelectionBrushProperty, value); }
    }

    public static readonly DependencyProperty SelectionBrushProperty =
        DependencyProperty.Register(nameof(SelectionBrush), typeof(Brush), typeof(RadialMenuPie), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public Brush? SliceStroke
    {
        get { return (Brush?)GetValue(SliceStrokeProperty); }
        set { SetValue(SliceStrokeProperty, value); }
    }

    public static readonly DependencyProperty SliceStrokeProperty =
        DependencyProperty.Register(nameof(SliceStroke), typeof(Brush), typeof(RadialMenuPie), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public double SliceStrokeThickness
    {
        get { return (double)GetValue(SliceStrokeThicknessProperty); }
        set { SetValue(SliceStrokeThicknessProperty, value); }
    }

    public static readonly DependencyProperty SliceStrokeThicknessProperty =
        DependencyProperty.Register(nameof(SliceStrokeThickness), typeof(double), typeof(RadialMenuPie), new PropertyMetadata(1.0, OnLayoutPropertyChanged));

    public Brush? CenterBrush
    {
        get { return (Brush?)GetValue(CenterBrushProperty); }
        set { SetValue(CenterBrushProperty, value); }
    }

    public static readonly DependencyProperty CenterBrushProperty =
        DependencyProperty.Register(nameof(CenterBrush), typeof(Brush), typeof(RadialMenuPie), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public Brush? CenterStroke
    {
        get { return (Brush?)GetValue(CenterStrokeProperty); }
        set { SetValue(CenterStrokeProperty, value); }
    }

    public static readonly DependencyProperty CenterStrokeProperty =
        DependencyProperty.Register(nameof(CenterStroke), typeof(Brush), typeof(RadialMenuPie), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public Brush? CenterForeground
    {
        get { return (Brush?)GetValue(CenterForegroundProperty); }
        set { SetValue(CenterForegroundProperty, value); }
    }

    public static readonly DependencyProperty CenterForegroundProperty =
        DependencyProperty.Register(nameof(CenterForeground), typeof(Brush), typeof(RadialMenuPie), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public Brush? BackdropBrush
    {
        get { return (Brush?)GetValue(BackdropBrushProperty); }
        set { SetValue(BackdropBrushProperty, value); }
    }

    public static readonly DependencyProperty BackdropBrushProperty =
        DependencyProperty.Register(nameof(BackdropBrush), typeof(Brush), typeof(RadialMenuPie), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public RadialMenuLayout Layout
    {
        get { return (RadialMenuLayout)GetValue(LayoutProperty); }
        set { SetValue(LayoutProperty, value); }
    }

    public static readonly DependencyProperty LayoutProperty =
        DependencyProperty.Register(nameof(Layout), typeof(RadialMenuLayout), typeof(RadialMenuPie), new PropertyMetadata(RadialMenuLayout.Pie, OnLayoutPropertyChanged));

    public RadialMenuNodeShape NodeShape
    {
        get { return (RadialMenuNodeShape)GetValue(NodeShapeProperty); }
        set { SetValue(NodeShapeProperty, value); }
    }

    public static readonly DependencyProperty NodeShapeProperty =
        DependencyProperty.Register(nameof(NodeShape), typeof(RadialMenuNodeShape), typeof(RadialMenuPie), new PropertyMetadata(RadialMenuNodeShape.Circle, OnLayoutPropertyChanged));

    public double NodeSize
    {
        get { return (double)GetValue(NodeSizeProperty); }
        set { SetValue(NodeSizeProperty, value); }
    }

    public static readonly DependencyProperty NodeSizeProperty =
        DependencyProperty.Register(nameof(NodeSize), typeof(double), typeof(RadialMenuPie), new PropertyMetadata(44.0, OnLayoutPropertyChanged));

    public double NodeCornerRadius
    {
        get { return (double)GetValue(NodeCornerRadiusProperty); }
        set { SetValue(NodeCornerRadiusProperty, value); }
    }

    public static readonly DependencyProperty NodeCornerRadiusProperty =
        DependencyProperty.Register(nameof(NodeCornerRadius), typeof(double), typeof(RadialMenuPie), new PropertyMetadata(12.0, OnLayoutPropertyChanged));

    public Brush? NodeBrush
    {
        get { return (Brush?)GetValue(NodeBrushProperty); }
        set { SetValue(NodeBrushProperty, value); }
    }

    public static readonly DependencyProperty NodeBrushProperty =
        DependencyProperty.Register(nameof(NodeBrush), typeof(Brush), typeof(RadialMenuPie), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public Brush? NodeSelectedBrush
    {
        get { return (Brush?)GetValue(NodeSelectedBrushProperty); }
        set { SetValue(NodeSelectedBrushProperty, value); }
    }

    public static readonly DependencyProperty NodeSelectedBrushProperty =
        DependencyProperty.Register(nameof(NodeSelectedBrush), typeof(Brush), typeof(RadialMenuPie), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public Brush? NodeSelectedForeground
    {
        get { return (Brush?)GetValue(NodeSelectedForegroundProperty); }
        set { SetValue(NodeSelectedForegroundProperty, value); }
    }

    public static readonly DependencyProperty NodeSelectedForegroundProperty =
        DependencyProperty.Register(nameof(NodeSelectedForeground), typeof(Brush), typeof(RadialMenuPie), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public Brush? NodeStroke
    {
        get { return (Brush?)GetValue(NodeStrokeProperty); }
        set { SetValue(NodeStrokeProperty, value); }
    }

    public static readonly DependencyProperty NodeStrokeProperty =
        DependencyProperty.Register(nameof(NodeStroke), typeof(Brush), typeof(RadialMenuPie), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public double NodeStrokeThickness
    {
        get { return (double)GetValue(NodeStrokeThicknessProperty); }
        set { SetValue(NodeStrokeThicknessProperty, value); }
    }

    public static readonly DependencyProperty NodeStrokeThicknessProperty =
        DependencyProperty.Register(nameof(NodeStrokeThickness), typeof(double), typeof(RadialMenuPie), new PropertyMetadata(1.0, OnLayoutPropertyChanged));

    public bool ShowNodeNotch
    {
        get { return (bool)GetValue(ShowNodeNotchProperty); }
        set { SetValue(ShowNodeNotchProperty, value); }
    }

    public static readonly DependencyProperty ShowNodeNotchProperty =
        DependencyProperty.Register(nameof(ShowNodeNotch), typeof(bool), typeof(RadialMenuPie), new PropertyMetadata(false, OnLayoutPropertyChanged));

    public Brush? GlowBrush
    {
        get { return (Brush?)GetValue(GlowBrushProperty); }
        set { SetValue(GlowBrushProperty, value); }
    }

    public static readonly DependencyProperty GlowBrushProperty =
        DependencyProperty.Register(nameof(GlowBrush), typeof(Brush), typeof(RadialMenuPie), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public double GlowRadius
    {
        get { return (double)GetValue(GlowRadiusProperty); }
        set { SetValue(GlowRadiusProperty, value); }
    }

    public static readonly DependencyProperty GlowRadiusProperty =
        DependencyProperty.Register(nameof(GlowRadius), typeof(double), typeof(RadialMenuPie), new PropertyMetadata(14.0, OnLayoutPropertyChanged));

    public Brush? TrackBrush
    {
        get { return (Brush?)GetValue(TrackBrushProperty); }
        set { SetValue(TrackBrushProperty, value); }
    }

    public static readonly DependencyProperty TrackBrushProperty =
        DependencyProperty.Register(nameof(TrackBrush), typeof(Brush), typeof(RadialMenuPie), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public double TrackThickness
    {
        get { return (double)GetValue(TrackThicknessProperty); }
        set { SetValue(TrackThicknessProperty, value); }
    }

    public static readonly DependencyProperty TrackThicknessProperty =
        DependencyProperty.Register(nameof(TrackThickness), typeof(double), typeof(RadialMenuPie), new PropertyMetadata(1.0, OnLayoutPropertyChanged));

    public DoubleCollection? TrackDashArray
    {
        get { return (DoubleCollection?)GetValue(TrackDashArrayProperty); }
        set { SetValue(TrackDashArrayProperty, value); }
    }

    public static readonly DependencyProperty TrackDashArrayProperty =
        DependencyProperty.Register(nameof(TrackDashArray), typeof(DoubleCollection), typeof(RadialMenuPie), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public double SecondaryTrackRadius
    {
        get { return (double)GetValue(SecondaryTrackRadiusProperty); }
        set { SetValue(SecondaryTrackRadiusProperty, value); }
    }

    public static readonly DependencyProperty SecondaryTrackRadiusProperty =
        DependencyProperty.Register(nameof(SecondaryTrackRadius), typeof(double), typeof(RadialMenuPie), new PropertyMetadata(0.0, OnLayoutPropertyChanged));

    public RadialMenuLabelPlacement LabelPlacement
    {
        get { return (RadialMenuLabelPlacement)GetValue(LabelPlacementProperty); }
        set { SetValue(LabelPlacementProperty, value); }
    }

    public static readonly DependencyProperty LabelPlacementProperty =
        DependencyProperty.Register(nameof(LabelPlacement), typeof(RadialMenuLabelPlacement), typeof(RadialMenuPie), new PropertyMetadata(RadialMenuLabelPlacement.Inside, OnLayoutPropertyChanged));

    public Brush? LabelPillBrush
    {
        get { return (Brush?)GetValue(LabelPillBrushProperty); }
        set { SetValue(LabelPillBrushProperty, value); }
    }

    public static readonly DependencyProperty LabelPillBrushProperty =
        DependencyProperty.Register(nameof(LabelPillBrush), typeof(Brush), typeof(RadialMenuPie), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public Brush? LabelPillForeground
    {
        get { return (Brush?)GetValue(LabelPillForegroundProperty); }
        set { SetValue(LabelPillForegroundProperty, value); }
    }

    public static readonly DependencyProperty LabelPillForegroundProperty =
        DependencyProperty.Register(nameof(LabelPillForeground), typeof(Brush), typeof(RadialMenuPie), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public Brush? BadgeBrush
    {
        get { return (Brush?)GetValue(BadgeBrushProperty); }
        set { SetValue(BadgeBrushProperty, value); }
    }

    public static readonly DependencyProperty BadgeBrushProperty =
        DependencyProperty.Register(nameof(BadgeBrush), typeof(Brush), typeof(RadialMenuPie), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public Brush? ContrastLightBrush
    {
        get { return (Brush?)GetValue(ContrastLightBrushProperty); }
        set { SetValue(ContrastLightBrushProperty, value); }
    }

    public static readonly DependencyProperty ContrastLightBrushProperty =
        DependencyProperty.Register(nameof(ContrastLightBrush), typeof(Brush), typeof(RadialMenuPie), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public Brush? ContrastDarkBrush
    {
        get { return (Brush?)GetValue(ContrastDarkBrushProperty); }
        set { SetValue(ContrastDarkBrushProperty, value); }
    }

    public static readonly DependencyProperty ContrastDarkBrushProperty =
        DependencyProperty.Register(nameof(ContrastDarkBrush), typeof(Brush), typeof(RadialMenuPie), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public RadialMenuIndicator IndicatorStyle
    {
        get { return (RadialMenuIndicator)GetValue(IndicatorStyleProperty); }
        set { SetValue(IndicatorStyleProperty, value); }
    }

    public static readonly DependencyProperty IndicatorStyleProperty =
        DependencyProperty.Register(nameof(IndicatorStyle), typeof(RadialMenuIndicator), typeof(RadialMenuPie), new PropertyMetadata(RadialMenuIndicator.None, OnLayoutPropertyChanged));

    public Brush? IndicatorBrush
    {
        get { return (Brush?)GetValue(IndicatorBrushProperty); }
        set { SetValue(IndicatorBrushProperty, value); }
    }

    public static readonly DependencyProperty IndicatorBrushProperty =
        DependencyProperty.Register(nameof(IndicatorBrush), typeof(Brush), typeof(RadialMenuPie), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public double IndicatorAngle
    {
        get { return (double)GetValue(IndicatorAngleProperty); }
        set { SetValue(IndicatorAngleProperty, value); }
    }

    public static readonly DependencyProperty IndicatorAngleProperty =
        DependencyProperty.Register(nameof(IndicatorAngle), typeof(double), typeof(RadialMenuPie), new PropertyMetadata(36.0, OnLayoutPropertyChanged));

    public double IndicatorThickness
    {
        get { return (double)GetValue(IndicatorThicknessProperty); }
        set { SetValue(IndicatorThicknessProperty, value); }
    }

    public static readonly DependencyProperty IndicatorThicknessProperty =
        DependencyProperty.Register(nameof(IndicatorThickness), typeof(double), typeof(RadialMenuPie), new PropertyMetadata(28.0, OnLayoutPropertyChanged));

    public string CenterCaption
    {
        get { return (string)GetValue(CenterCaptionProperty); }
        set { SetValue(CenterCaptionProperty, value); }
    }

    public static readonly DependencyProperty CenterCaptionProperty =
        DependencyProperty.Register(nameof(CenterCaption), typeof(string), typeof(RadialMenuPie), new PropertyMetadata(string.Empty, OnLayoutPropertyChanged));

    public double CenterTitleSize
    {
        get { return (double)GetValue(CenterTitleSizeProperty); }
        set { SetValue(CenterTitleSizeProperty, value); }
    }

    public static readonly DependencyProperty CenterTitleSizeProperty =
        DependencyProperty.Register(nameof(CenterTitleSize), typeof(double), typeof(RadialMenuPie), new PropertyMetadata(0.0, OnLayoutPropertyChanged));

    public bool CenterShowsLabels
    {
        get { return (bool)GetValue(CenterShowsLabelsProperty); }
        set { SetValue(CenterShowsLabelsProperty, value); }
    }

    public static readonly DependencyProperty CenterShowsLabelsProperty =
        DependencyProperty.Register(nameof(CenterShowsLabels), typeof(bool), typeof(RadialMenuPie), new PropertyMetadata(true, OnLayoutPropertyChanged));

    public bool ShowCenterNav
    {
        get { return (bool)GetValue(ShowCenterNavProperty); }
        set { SetValue(ShowCenterNavProperty, value); }
    }

    public static readonly DependencyProperty ShowCenterNavProperty =
        DependencyProperty.Register(nameof(ShowCenterNav), typeof(bool), typeof(RadialMenuPie), new PropertyMetadata(false, OnLayoutPropertyChanged));

    public int SelectedIndex
    {
        get { return (int)GetValue(SelectedIndexProperty); }
        set { SetValue(SelectedIndexProperty, value); }
    }

    public static readonly DependencyProperty SelectedIndexProperty =
        DependencyProperty.Register(nameof(SelectedIndex), typeof(int), typeof(RadialMenuPie), new PropertyMetadata(-1, OnLayoutPropertyChanged));

    public bool SelectOnInvoke
    {
        get { return (bool)GetValue(SelectOnInvokeProperty); }
        set { SetValue(SelectOnInvokeProperty, value); }
    }

    public static readonly DependencyProperty SelectOnInvokeProperty =
        DependencyProperty.Register(nameof(SelectOnInvoke), typeof(bool), typeof(RadialMenuPie), new PropertyMetadata(false));

    private static void OnItemsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (RadialMenuPie)d;

        if (e.OldValue is ObservableCollection<RadialMenuItem> oldItems)
        {
            oldItems.CollectionChanged -= control.OnItemsCollectionChanged;
        }

        if (e.NewValue is not ObservableCollection<RadialMenuItem> newItems)
        {
            control.Items = [];
            return;
        }

        if (control.IsLoaded)
        {
            newItems.CollectionChanged += control.OnItemsCollectionChanged;
        }

        control.Dismiss(false);
        control.RestorePersistent();
    }

    private static void OnOuterItemsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (RadialMenuPie)d;

        if (e.OldValue is ObservableCollection<RadialMenuItem> oldItems)
        {
            oldItems.CollectionChanged -= control.OnOuterItemsCollectionChanged;
        }

        if (e.NewValue is not ObservableCollection<RadialMenuItem> newItems)
        {
            control.OuterItems = [];
            return;
        }

        if (control.IsLoaded)
        {
            newItems.CollectionChanged += control.OnOuterItemsCollectionChanged;
        }

        control.RefreshLayout();
    }

    private static void OnIsOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (RadialMenuPie)d;
        if (control._silent)
        {
            return;
        }

        if ((bool)e.NewValue)
        {
            control.Open(control.CanvasCenter());
        }
        else
        {
            control.Dismiss(control.IsAnimationEnabled);
        }
    }

    private static void OnIsPersistentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((RadialMenuPie)d).RestorePersistent();
    }

    private static void OnLayoutPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((RadialMenuPie)d).RefreshLayout();
    }
}
