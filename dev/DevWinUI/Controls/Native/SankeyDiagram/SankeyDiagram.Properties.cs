namespace DevWinUI;

public partial class SankeyDiagram
{
    public IEnumerable<SankeyNode>? NodesSource
    {
        get { return (IEnumerable<SankeyNode>?)GetValue(NodesSourceProperty); }
        set { SetValue(NodesSourceProperty, value); }
    }

    public static readonly DependencyProperty NodesSourceProperty =
        DependencyProperty.Register(nameof(NodesSource), typeof(IEnumerable<SankeyNode>), typeof(SankeyDiagram), new PropertyMetadata(null, OnSourceChanged));

    public IEnumerable<SankeyLink>? LinksSource
    {
        get { return (IEnumerable<SankeyLink>?)GetValue(LinksSourceProperty); }
        set { SetValue(LinksSourceProperty, value); }
    }

    public static readonly DependencyProperty LinksSourceProperty =
        DependencyProperty.Register(nameof(LinksSource), typeof(IEnumerable<SankeyLink>), typeof(SankeyDiagram), new PropertyMetadata(null, OnSourceChanged));

    public double NodeWidth
    {
        get { return (double)GetValue(NodeWidthProperty); }
        set { SetValue(NodeWidthProperty, value); }
    }

    public static readonly DependencyProperty NodeWidthProperty =
        DependencyProperty.Register(nameof(NodeWidth), typeof(double), typeof(SankeyDiagram), new PropertyMetadata(16.0, OnLayoutPropertyChanged));

    public double NodePadding
    {
        get { return (double)GetValue(NodePaddingProperty); }
        set { SetValue(NodePaddingProperty, value); }
    }

    public static readonly DependencyProperty NodePaddingProperty =
        DependencyProperty.Register(nameof(NodePadding), typeof(double), typeof(SankeyDiagram), new PropertyMetadata(14.0, OnLayoutPropertyChanged));

    public double LinkOpacity
    {
        get { return (double)GetValue(LinkOpacityProperty); }
        set { SetValue(LinkOpacityProperty, value); }
    }

    public static readonly DependencyProperty LinkOpacityProperty =
        DependencyProperty.Register(nameof(LinkOpacity), typeof(double), typeof(SankeyDiagram), new PropertyMetadata(0.45, OnLayoutPropertyChanged));

    public bool ShowValues
    {
        get { return (bool)GetValue(ShowValuesProperty); }
        set { SetValue(ShowValuesProperty, value); }
    }

    public static readonly DependencyProperty ShowValuesProperty =
        DependencyProperty.Register(nameof(ShowValues), typeof(bool), typeof(SankeyDiagram), new PropertyMetadata(true, OnLayoutPropertyChanged));

    public bool OptimizeNodeOrder
    {
        get { return (bool)GetValue(OptimizeNodeOrderProperty); }
        set { SetValue(OptimizeNodeOrderProperty, value); }
    }

    public static readonly DependencyProperty OptimizeNodeOrderProperty =
        DependencyProperty.Register(nameof(OptimizeNodeOrder), typeof(bool), typeof(SankeyDiagram), new PropertyMetadata(false, OnLayoutPropertyChanged));

    public bool HideOverlappingLabels
    {
        get { return (bool)GetValue(HideOverlappingLabelsProperty); }
        set { SetValue(HideOverlappingLabelsProperty, value); }
    }

    public static readonly DependencyProperty HideOverlappingLabelsProperty =
        DependencyProperty.Register(nameof(HideOverlappingLabels), typeof(bool), typeof(SankeyDiagram), new PropertyMetadata(true, OnLayoutPropertyChanged));

    public string ValueFormat
    {
        get { return (string)GetValue(ValueFormatProperty); }
        set { SetValue(ValueFormatProperty, value); }
    }

    public static readonly DependencyProperty ValueFormatProperty =
        DependencyProperty.Register(nameof(ValueFormat), typeof(string), typeof(SankeyDiagram), new PropertyMetadata(DefaultValueFormat, OnLayoutPropertyChanged));

    public IList<Color>? Palette
    {
        get { return (IList<Color>?)GetValue(PaletteProperty); }
        set { SetValue(PaletteProperty, value); }
    }

    public static readonly DependencyProperty PaletteProperty =
        DependencyProperty.Register(nameof(Palette), typeof(IList<Color>), typeof(SankeyDiagram), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public SankeyPalettePreset PalettePreset
    {
        get { return (SankeyPalettePreset)GetValue(PalettePresetProperty); }
        set { SetValue(PalettePresetProperty, value); }
    }

    public static readonly DependencyProperty PalettePresetProperty =
        DependencyProperty.Register(nameof(PalettePreset), typeof(SankeyPalettePreset), typeof(SankeyDiagram), new PropertyMetadata(SankeyPalettePreset.Default, OnLayoutPropertyChanged));

    public double LabelFontSize
    {
        get { return (double)GetValue(LabelFontSizeProperty); }
        set { SetValue(LabelFontSizeProperty, value); }
    }

    public static readonly DependencyProperty LabelFontSizeProperty =
        DependencyProperty.Register(nameof(LabelFontSize), typeof(double), typeof(SankeyDiagram), new PropertyMetadata(12.0, OnLayoutPropertyChanged));

    public Brush? SelectionBrush
    {
        get { return (Brush?)GetValue(SelectionBrushProperty); }
        set { SetValue(SelectionBrushProperty, value); }
    }

    public static readonly DependencyProperty SelectionBrushProperty =
        DependencyProperty.Register(nameof(SelectionBrush), typeof(Brush), typeof(SankeyDiagram), new PropertyMetadata(null, OnSelectionBrushChanged));

    public Brush? FocusBrush
    {
        get { return (Brush?)GetValue(FocusBrushProperty); }
        set { SetValue(FocusBrushProperty, value); }
    }

    public static readonly DependencyProperty FocusBrushProperty =
        DependencyProperty.Register(nameof(FocusBrush), typeof(Brush), typeof(SankeyDiagram), new PropertyMetadata(null));

    public Brush? FlowShimmerBrush
    {
        get { return (Brush?)GetValue(FlowShimmerBrushProperty); }
        set { SetValue(FlowShimmerBrushProperty, value); }
    }

    public static readonly DependencyProperty FlowShimmerBrushProperty =
        DependencyProperty.Register(nameof(FlowShimmerBrush), typeof(Brush), typeof(SankeyDiagram), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public Brush? LightForegroundBrush
    {
        get { return (Brush?)GetValue(LightForegroundBrushProperty); }
        set { SetValue(LightForegroundBrushProperty, value); }
    }

    public static readonly DependencyProperty LightForegroundBrushProperty =
        DependencyProperty.Register(nameof(LightForegroundBrush), typeof(Brush), typeof(SankeyDiagram), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public Brush? DarkForegroundBrush
    {
        get { return (Brush?)GetValue(DarkForegroundBrushProperty); }
        set { SetValue(DarkForegroundBrushProperty, value); }
    }

    public static readonly DependencyProperty DarkForegroundBrushProperty =
        DependencyProperty.Register(nameof(DarkForegroundBrush), typeof(Brush), typeof(SankeyDiagram), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public SankeyNode? SelectedNode
    {
        get { return (SankeyNode?)GetValue(SelectedNodeProperty); }
        set { SetValue(SelectedNodeProperty, value); }
    }

    public static readonly DependencyProperty SelectedNodeProperty =
        DependencyProperty.Register(nameof(SelectedNode), typeof(SankeyNode), typeof(SankeyDiagram), new PropertyMetadata(null, OnSelectedNodeChanged));

    public SankeyLink? SelectedLink
    {
        get { return (SankeyLink?)GetValue(SelectedLinkProperty); }
        set { SetValue(SelectedLinkProperty, value); }
    }

    public static readonly DependencyProperty SelectedLinkProperty =
        DependencyProperty.Register(nameof(SelectedLink), typeof(SankeyLink), typeof(SankeyDiagram), new PropertyMetadata(null, OnSelectedLinkChanged));

    public SankeyLinkColorMode LinkColorMode
    {
        get { return (SankeyLinkColorMode)GetValue(LinkColorModeProperty); }
        set { SetValue(LinkColorModeProperty, value); }
    }

    public static readonly DependencyProperty LinkColorModeProperty =
        DependencyProperty.Register(nameof(LinkColorMode), typeof(SankeyLinkColorMode), typeof(SankeyDiagram), new PropertyMetadata(SankeyLinkColorMode.Gradient, OnLayoutPropertyChanged));

    public double LinkCurvature
    {
        get { return (double)GetValue(LinkCurvatureProperty); }
        set { SetValue(LinkCurvatureProperty, value); }
    }

    public static readonly DependencyProperty LinkCurvatureProperty =
        DependencyProperty.Register(nameof(LinkCurvature), typeof(double), typeof(SankeyDiagram), new PropertyMetadata(0.5, OnLayoutPropertyChanged));

    public double LinkGap
    {
        get { return (double)GetValue(LinkGapProperty); }
        set { SetValue(LinkGapProperty, value); }
    }

    public static readonly DependencyProperty LinkGapProperty =
        DependencyProperty.Register(nameof(LinkGap), typeof(double), typeof(SankeyDiagram), new PropertyMetadata(0.0, OnLayoutPropertyChanged));

    public bool ShowLinkLabels
    {
        get { return (bool)GetValue(ShowLinkLabelsProperty); }
        set { SetValue(ShowLinkLabelsProperty, value); }
    }

    public static readonly DependencyProperty ShowLinkLabelsProperty =
        DependencyProperty.Register(nameof(ShowLinkLabels), typeof(bool), typeof(SankeyDiagram), new PropertyMetadata(false, OnLayoutPropertyChanged));

    public string? LinkLabelFormat
    {
        get { return (string?)GetValue(LinkLabelFormatProperty); }
        set { SetValue(LinkLabelFormatProperty, value); }
    }

    public static readonly DependencyProperty LinkLabelFormatProperty =
        DependencyProperty.Register(nameof(LinkLabelFormat), typeof(string), typeof(SankeyDiagram), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public double LinkLabelPosition
    {
        get { return (double)GetValue(LinkLabelPositionProperty); }
        set { SetValue(LinkLabelPositionProperty, value); }
    }

    public static readonly DependencyProperty LinkLabelPositionProperty =
        DependencyProperty.Register(nameof(LinkLabelPosition), typeof(double), typeof(SankeyDiagram), new PropertyMetadata(0.5, OnLayoutPropertyChanged));

    public SankeyColumnAlignment ColumnAlignment
    {
        get { return (SankeyColumnAlignment)GetValue(ColumnAlignmentProperty); }
        set { SetValue(ColumnAlignmentProperty, value); }
    }

    public static readonly DependencyProperty ColumnAlignmentProperty =
        DependencyProperty.Register(nameof(ColumnAlignment), typeof(SankeyColumnAlignment), typeof(SankeyDiagram), new PropertyMetadata(SankeyColumnAlignment.Justify, OnLayoutPropertyChanged));

    public SankeyNodeArrangement NodeArrangement
    {
        get { return (SankeyNodeArrangement)GetValue(NodeArrangementProperty); }
        set { SetValue(NodeArrangementProperty, value); }
    }

    public static readonly DependencyProperty NodeArrangementProperty =
        DependencyProperty.Register(nameof(NodeArrangement), typeof(SankeyNodeArrangement), typeof(SankeyDiagram), new PropertyMetadata(SankeyNodeArrangement.Center, OnLayoutPropertyChanged));

    public SankeyNodeShape NodeShape
    {
        get { return (SankeyNodeShape)GetValue(NodeShapeProperty); }
        set { SetValue(NodeShapeProperty, value); }
    }

    public static readonly DependencyProperty NodeShapeProperty =
        DependencyProperty.Register(nameof(NodeShape), typeof(SankeyNodeShape), typeof(SankeyDiagram), new PropertyMetadata(SankeyNodeShape.Rectangle, OnLayoutPropertyChanged));

    public double NodeCornerRadius
    {
        get { return (double)GetValue(NodeCornerRadiusProperty); }
        set { SetValue(NodeCornerRadiusProperty, value); }
    }

    public static readonly DependencyProperty NodeCornerRadiusProperty =
        DependencyProperty.Register(nameof(NodeCornerRadius), typeof(double), typeof(SankeyDiagram), new PropertyMetadata(2.0, OnLayoutPropertyChanged));

    public Brush? NodeStroke
    {
        get { return (Brush?)GetValue(NodeStrokeProperty); }
        set { SetValue(NodeStrokeProperty, value); }
    }

    public static readonly DependencyProperty NodeStrokeProperty =
        DependencyProperty.Register(nameof(NodeStroke), typeof(Brush), typeof(SankeyDiagram), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public double NodeStrokeThickness
    {
        get { return (double)GetValue(NodeStrokeThicknessProperty); }
        set { SetValue(NodeStrokeThicknessProperty, value); }
    }

    public static readonly DependencyProperty NodeStrokeThicknessProperty =
        DependencyProperty.Register(nameof(NodeStrokeThickness), typeof(double), typeof(SankeyDiagram), new PropertyMetadata(1.0, OnLayoutPropertyChanged));

    public bool ShowEmptyNodes
    {
        get { return (bool)GetValue(ShowEmptyNodesProperty); }
        set { SetValue(ShowEmptyNodesProperty, value); }
    }

    public static readonly DependencyProperty ShowEmptyNodesProperty =
        DependencyProperty.Register(nameof(ShowEmptyNodes), typeof(bool), typeof(SankeyDiagram), new PropertyMetadata(false, OnLayoutPropertyChanged));

    public bool ShowValuesInNodes
    {
        get { return (bool)GetValue(ShowValuesInNodesProperty); }
        set { SetValue(ShowValuesInNodesProperty, value); }
    }

    public static readonly DependencyProperty ShowValuesInNodesProperty =
        DependencyProperty.Register(nameof(ShowValuesInNodes), typeof(bool), typeof(SankeyDiagram), new PropertyMetadata(false, OnLayoutPropertyChanged));

    public bool ShowLabels
    {
        get { return (bool)GetValue(ShowLabelsProperty); }
        set { SetValue(ShowLabelsProperty, value); }
    }

    public static readonly DependencyProperty ShowLabelsProperty =
        DependencyProperty.Register(nameof(ShowLabels), typeof(bool), typeof(SankeyDiagram), new PropertyMetadata(true, OnLayoutPropertyChanged));

    public SankeyLabelPlacement LabelPlacement
    {
        get { return (SankeyLabelPlacement)GetValue(LabelPlacementProperty); }
        set { SetValue(LabelPlacementProperty, value); }
    }

    public static readonly DependencyProperty LabelPlacementProperty =
        DependencyProperty.Register(nameof(LabelPlacement), typeof(SankeyLabelPlacement), typeof(SankeyDiagram), new PropertyMetadata(SankeyLabelPlacement.Auto, OnLayoutPropertyChanged));

    public string? LabelFormat
    {
        get { return (string?)GetValue(LabelFormatProperty); }
        set { SetValue(LabelFormatProperty, value); }
    }

    public static readonly DependencyProperty LabelFormatProperty =
        DependencyProperty.Register(nameof(LabelFormat), typeof(string), typeof(SankeyDiagram), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public Brush? LabelForeground
    {
        get { return (Brush?)GetValue(LabelForegroundProperty); }
        set { SetValue(LabelForegroundProperty, value); }
    }

    public static readonly DependencyProperty LabelForegroundProperty =
        DependencyProperty.Register(nameof(LabelForeground), typeof(Brush), typeof(SankeyDiagram), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public Brush? LabelBackground
    {
        get { return (Brush?)GetValue(LabelBackgroundProperty); }
        set { SetValue(LabelBackgroundProperty, value); }
    }

    public static readonly DependencyProperty LabelBackgroundProperty =
        DependencyProperty.Register(nameof(LabelBackground), typeof(Brush), typeof(SankeyDiagram), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public Windows.UI.Text.FontWeight LabelFontWeight
    {
        get { return (Windows.UI.Text.FontWeight)GetValue(LabelFontWeightProperty); }
        set { SetValue(LabelFontWeightProperty, value); }
    }

    public static readonly DependencyProperty LabelFontWeightProperty =
        DependencyProperty.Register(nameof(LabelFontWeight), typeof(Windows.UI.Text.FontWeight), typeof(SankeyDiagram), new PropertyMetadata(Microsoft.UI.Text.FontWeights.Normal, OnLayoutPropertyChanged));

    public string? Title
    {
        get { return (string?)GetValue(TitleProperty); }
        set { SetValue(TitleProperty, value); }
    }

    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(nameof(Title), typeof(string), typeof(SankeyDiagram), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public bool ShowLegend
    {
        get { return (bool)GetValue(ShowLegendProperty); }
        set { SetValue(ShowLegendProperty, value); }
    }

    public static readonly DependencyProperty ShowLegendProperty =
        DependencyProperty.Register(nameof(ShowLegend), typeof(bool), typeof(SankeyDiagram), new PropertyMetadata(false, OnLayoutPropertyChanged));

    public bool LockHighlightOnSelection
    {
        get { return (bool)GetValue(LockHighlightOnSelectionProperty); }
        set { SetValue(LockHighlightOnSelectionProperty, value); }
    }

    public static readonly DependencyProperty LockHighlightOnSelectionProperty =
        DependencyProperty.Register(nameof(LockHighlightOnSelection), typeof(bool), typeof(SankeyDiagram), new PropertyMetadata(true, OnSelectionBrushChanged));

    public bool AllowNodeDragging
    {
        get { return (bool)GetValue(AllowNodeDraggingProperty); }
        set { SetValue(AllowNodeDraggingProperty, value); }
    }

    public static readonly DependencyProperty AllowNodeDraggingProperty =
        DependencyProperty.Register(nameof(AllowNodeDragging), typeof(bool), typeof(SankeyDiagram), new PropertyMetadata(false));

    public bool RichTooltips
    {
        get { return (bool)GetValue(RichTooltipsProperty); }
        set { SetValue(RichTooltipsProperty, value); }
    }

    public static readonly DependencyProperty RichTooltipsProperty =
        DependencyProperty.Register(nameof(RichTooltips), typeof(bool), typeof(SankeyDiagram), new PropertyMetadata(true, OnLayoutPropertyChanged));

    public bool ShowFlowShimmer
    {
        get { return (bool)GetValue(ShowFlowShimmerProperty); }
        set { SetValue(ShowFlowShimmerProperty, value); }
    }

    public static readonly DependencyProperty ShowFlowShimmerProperty =
        DependencyProperty.Register(nameof(ShowFlowShimmer), typeof(bool), typeof(SankeyDiagram), new PropertyMetadata(true, OnLayoutPropertyChanged));

    public bool AnimationsEnabled
    {
        get { return (bool)GetValue(AnimationsEnabledProperty); }
        set { SetValue(AnimationsEnabledProperty, value); }
    }

    public static readonly DependencyProperty AnimationsEnabledProperty =
        DependencyProperty.Register(nameof(AnimationsEnabled), typeof(bool), typeof(SankeyDiagram), new PropertyMetadata(true));

    public double AnimationDuration
    {
        get { return (double)GetValue(AnimationDurationProperty); }
        set { SetValue(AnimationDurationProperty, value); }
    }

    public static readonly DependencyProperty AnimationDurationProperty =
        DependencyProperty.Register(nameof(AnimationDuration), typeof(double), typeof(SankeyDiagram), new PropertyMetadata(400.0));

    public double EntranceDuration
    {
        get { return (double)GetValue(EntranceDurationProperty); }
        set { SetValue(EntranceDurationProperty, value); }
    }

    public static readonly DependencyProperty EntranceDurationProperty =
        DependencyProperty.Register(nameof(EntranceDuration), typeof(double), typeof(SankeyDiagram), new PropertyMetadata(900.0));

    public SankeySelectionMode SelectionMode
    {
        get { return (SankeySelectionMode)GetValue(SelectionModeProperty); }
        set { SetValue(SelectionModeProperty, value); }
    }

    public static readonly DependencyProperty SelectionModeProperty =
        DependencyProperty.Register(nameof(SelectionMode), typeof(SankeySelectionMode), typeof(SankeyDiagram), new PropertyMetadata(SankeySelectionMode.Single, OnSelectionModeChanged));

    public SankeySelectionHighlight SelectionHighlight
    {
        get { return (SankeySelectionHighlight)GetValue(SelectionHighlightProperty); }
        set { SetValue(SelectionHighlightProperty, value); }
    }

    public static readonly DependencyProperty SelectionHighlightProperty =
        DependencyProperty.Register(nameof(SelectionHighlight), typeof(SankeySelectionHighlight), typeof(SankeyDiagram), new PropertyMetadata(SankeySelectionHighlight.Union, OnSelectionBrushChanged));
}
