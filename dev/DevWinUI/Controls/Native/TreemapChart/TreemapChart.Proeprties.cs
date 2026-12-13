using Microsoft.UI.Xaml.Controls.Primitives;

namespace DevWinUI;

public partial class TreemapChart
{
    public event EventHandler<TreemapChartItemClickEventArgs>? ItemClick;

    public event EventHandler<TreemapChartNavigatedEventArgs>? Navigated;

    public event EventHandler<TreemapChartSelectionChangedEventArgs>? SelectionChanged;

    public event EventHandler<TreemapChartItemClickEventArgs>? ItemDoubleTapped;

    public event EventHandler<TreemapChartItemContextRequestedEventArgs>? ItemContextRequested;

    public event EventHandler? LegendEntriesChanged;

    public ObservableCollection<TreemapChartItem> Items { get; } = [];

    public ObservableCollection<object> HiddenGroups { get; } = [];

    public IReadOnlyList<TreemapChartLegendEntry> LegendEntries { get; private set; } = [];

    public ObservableCollection<TreemapChartItem> SelectedItems { get; } = [];

    public Predicate<TreemapChartItem>? HighlightPredicate
    {
        get;
        set
        {
            field = value;
            ApplyHighlight();
        }
    }

    public object? ItemsSource
    {
        get { return GetValue(ItemsSourceProperty); }
        set { SetValue(ItemsSourceProperty, value); }
    }

    public static readonly DependencyProperty ItemsSourceProperty =
        DependencyProperty.Register(nameof(ItemsSource), typeof(object), typeof(TreemapChart), new PropertyMetadata(null, OnItemsSourceChanged));

    public double TileSpacing
    {
        get { return (double)GetValue(TileSpacingProperty); }
        set { SetValue(TileSpacingProperty, value); }
    }

    public static readonly DependencyProperty TileSpacingProperty =
        DependencyProperty.Register(nameof(TileSpacing), typeof(double), typeof(TreemapChart), new PropertyMetadata(2d, OnPanelPropertyChanged));

    public CornerRadius ItemCornerRadius
    {
        get { return (CornerRadius)GetValue(ItemCornerRadiusProperty); }
        set { SetValue(ItemCornerRadiusProperty, value); }
    }

    public static readonly DependencyProperty ItemCornerRadiusProperty =
        DependencyProperty.Register(nameof(ItemCornerRadius), typeof(CornerRadius), typeof(TreemapChart), new PropertyMetadata(new CornerRadius(8), OnItemCornerRadiusChanged));

    public double GroupPadding
    {
        get { return (double)GetValue(GroupPaddingProperty); }
        set { SetValue(GroupPaddingProperty, value); }
    }

    public static readonly DependencyProperty GroupPaddingProperty =
        DependencyProperty.Register(nameof(GroupPadding), typeof(double), typeof(TreemapChart), new PropertyMetadata(4d, OnPanelPropertyChanged));

    public double GroupHeaderHeight
    {
        get { return (double)GetValue(GroupHeaderHeightProperty); }
        set { SetValue(GroupHeaderHeightProperty, value); }
    }

    public static readonly DependencyProperty GroupHeaderHeightProperty =
        DependencyProperty.Register(nameof(GroupHeaderHeight), typeof(double), typeof(TreemapChart), new PropertyMetadata(28d, OnPanelPropertyChanged));

    public bool ShowGroupHeaders
    {
        get { return (bool)GetValue(ShowGroupHeadersProperty); }
        set { SetValue(ShowGroupHeadersProperty, value); }
    }

    public static readonly DependencyProperty ShowGroupHeadersProperty =
        DependencyProperty.Register(nameof(ShowGroupHeaders), typeof(bool), typeof(TreemapChart), new PropertyMetadata(true, OnShowGroupHeadersChanged));

    public TreemapChartLayoutMode LayoutMode
    {
        get { return (TreemapChartLayoutMode)GetValue(LayoutModeProperty); }
        set { SetValue(LayoutModeProperty, value); }
    }

    public static readonly DependencyProperty LayoutModeProperty =
        DependencyProperty.Register(nameof(LayoutMode), typeof(TreemapChartLayoutMode), typeof(TreemapChart), new PropertyMetadata(TreemapChartLayoutMode.Squarified, OnPanelPropertyChanged));

    public TreemapChartSortMode SortMode
    {
        get { return (TreemapChartSortMode)GetValue(SortModeProperty); }
        set { SetValue(SortModeProperty, value); }
    }

    public static readonly DependencyProperty SortModeProperty =
        DependencyProperty.Register(nameof(SortMode), typeof(TreemapChartSortMode), typeof(TreemapChart), new PropertyMetadata(TreemapChartSortMode.ByValue, OnRebuildPropertyChanged));

    public int MaxVisibleDepth
    {
        get { return (int)GetValue(MaxVisibleDepthProperty); }
        set { SetValue(MaxVisibleDepthProperty, value); }
    }

    public static readonly DependencyProperty MaxVisibleDepthProperty =
        DependencyProperty.Register(nameof(MaxVisibleDepth), typeof(int), typeof(TreemapChart), new PropertyMetadata(2, OnRebuildPropertyChanged));

    public bool IsDrillDownEnabled
    {
        get { return (bool)GetValue(IsDrillDownEnabledProperty); }
        set { SetValue(IsDrillDownEnabledProperty, value); }
    }

    public static readonly DependencyProperty IsDrillDownEnabledProperty =
        DependencyProperty.Register(nameof(IsDrillDownEnabled), typeof(bool), typeof(TreemapChart), new PropertyMetadata(true, OnDrillDownEnabledChanged));

    public bool ShowBreadcrumb
    {
        get { return (bool)GetValue(ShowBreadcrumbProperty); }
        set { SetValue(ShowBreadcrumbProperty, value); }
    }

    public static readonly DependencyProperty ShowBreadcrumbProperty =
        DependencyProperty.Register(nameof(ShowBreadcrumb), typeof(bool), typeof(TreemapChart), new PropertyMetadata(true, OnBreadcrumbPropertyChanged));

    public string RootLabel
    {
        get { return (string)GetValue(RootLabelProperty); }
        set { SetValue(RootLabelProperty, value); }
    }

    public static readonly DependencyProperty RootLabelProperty =
        DependencyProperty.Register(nameof(RootLabel), typeof(string), typeof(TreemapChart), new PropertyMetadata(Strings.TreemapChart_RootLabel.GetLocalized(), OnBreadcrumbPropertyChanged));

    public TreemapChartItem? CurrentRoot
    {
        get { return (TreemapChartItem?)GetValue(CurrentRootProperty); }
        private set { SetValue(CurrentRootProperty, value); }
    }

    public static readonly DependencyProperty CurrentRootProperty =
        DependencyProperty.Register(nameof(CurrentRoot), typeof(TreemapChartItem), typeof(TreemapChart), new PropertyMetadata(null, OnCurrentRootChanged));

    public bool ShowValues
    {
        get { return (bool)GetValue(ShowValuesProperty); }
        set { SetValue(ShowValuesProperty, value); }
    }

    public static readonly DependencyProperty ShowValuesProperty =
        DependencyProperty.Register(nameof(ShowValues), typeof(bool), typeof(TreemapChart), new PropertyMetadata(true, OnRebuildPropertyChanged));

    public string ValueFormat
    {
        get { return (string)GetValue(ValueFormatProperty); }
        set { SetValue(ValueFormatProperty, value); }
    }

    public static readonly DependencyProperty ValueFormatProperty =
        DependencyProperty.Register(nameof(ValueFormat), typeof(string), typeof(TreemapChart), new PropertyMetadata("N0", OnRebuildPropertyChanged));

    public object? SelectedItem
    {
        get { return GetValue(SelectedItemProperty); }
        set { SetValue(SelectedItemProperty, value); }
    }

    public static readonly DependencyProperty SelectedItemProperty =
        DependencyProperty.Register(nameof(SelectedItem), typeof(object), typeof(TreemapChart), new PropertyMetadata(null, OnSelectedItemChanged));

    public TreemapChartSelectionMode SelectionMode
    {
        get { return (TreemapChartSelectionMode)GetValue(SelectionModeProperty); }
        set { SetValue(SelectionModeProperty, value); }
    }

    public static readonly DependencyProperty SelectionModeProperty =
        DependencyProperty.Register(nameof(SelectionMode), typeof(TreemapChartSelectionMode), typeof(TreemapChart), new PropertyMetadata(TreemapChartSelectionMode.Single, OnSelectionModeChanged));

    public FlyoutBase? ItemContextFlyout
    {
        get { return (FlyoutBase?)GetValue(ItemContextFlyoutProperty); }
        set { SetValue(ItemContextFlyoutProperty, value); }
    }

    public static readonly DependencyProperty ItemContextFlyoutProperty =
        DependencyProperty.Register(nameof(ItemContextFlyout), typeof(FlyoutBase), typeof(TreemapChart), new PropertyMetadata(null));

    public object? HighlightedGroup
    {
        get { return GetValue(HighlightedGroupProperty); }
        set { SetValue(HighlightedGroupProperty, value); }
    }

    public static readonly DependencyProperty HighlightedGroupProperty =
        DependencyProperty.Register(nameof(HighlightedGroup), typeof(object), typeof(TreemapChart), new PropertyMetadata(null, OnHighlightChanged));

    public int HighlightedMetricStep
    {
        get { return (int)GetValue(HighlightedMetricStepProperty); }
        set { SetValue(HighlightedMetricStepProperty, value); }
    }

    public static readonly DependencyProperty HighlightedMetricStepProperty =
        DependencyProperty.Register(nameof(HighlightedMetricStep), typeof(int), typeof(TreemapChart), new PropertyMetadata(0, OnHighlightChanged));

    public TreemapChartColorMode ColorMode
    {
        get { return (TreemapChartColorMode)GetValue(ColorModeProperty); }
        set { SetValue(ColorModeProperty, value); }
    }

    public static readonly DependencyProperty ColorModeProperty =
        DependencyProperty.Register(nameof(ColorMode), typeof(TreemapChartColorMode), typeof(TreemapChart), new PropertyMetadata(TreemapChartColorMode.Palette, OnRebuildPropertyChanged));

    public TreemapChartColorScale ColorScale
    {
        get { return (TreemapChartColorScale)GetValue(ColorScaleProperty); }
        set { SetValue(ColorScaleProperty, value); }
    }

    public static readonly DependencyProperty ColorScaleProperty =
        DependencyProperty.Register(nameof(ColorScale), typeof(TreemapChartColorScale), typeof(TreemapChart), new PropertyMetadata(TreemapChartColorScale.Diverging, OnRebuildPropertyChanged));

    public double ColorMinimum
    {
        get { return (double)GetValue(ColorMinimumProperty); }
        set { SetValue(ColorMinimumProperty, value); }
    }

    public static readonly DependencyProperty ColorMinimumProperty =
        DependencyProperty.Register(nameof(ColorMinimum), typeof(double), typeof(TreemapChart), new PropertyMetadata(double.NaN, OnRebuildPropertyChanged));

    public double ColorMaximum
    {
        get { return (double)GetValue(ColorMaximumProperty); }
        set { SetValue(ColorMaximumProperty, value); }
    }

    public static readonly DependencyProperty ColorMaximumProperty =
        DependencyProperty.Register(nameof(ColorMaximum), typeof(double), typeof(TreemapChart), new PropertyMetadata(double.NaN, OnRebuildPropertyChanged));

    public double ColorMidpoint
    {
        get { return (double)GetValue(ColorMidpointProperty); }
        set { SetValue(ColorMidpointProperty, value); }
    }

    public static readonly DependencyProperty ColorMidpointProperty =
        DependencyProperty.Register(nameof(ColorMidpoint), typeof(double), typeof(TreemapChart), new PropertyMetadata(0d, OnRebuildPropertyChanged));

    public string ColorValueFormat
    {
        get { return (string)GetValue(ColorValueFormatProperty); }
        set { SetValue(ColorValueFormatProperty, value); }
    }

    public static readonly DependencyProperty ColorValueFormatProperty =
        DependencyProperty.Register(nameof(ColorValueFormat), typeof(string), typeof(TreemapChart), new PropertyMetadata("+0.##;-0.##;0", OnRebuildPropertyChanged));

    public bool ShowColorValues
    {
        get { return (bool)GetValue(ShowColorValuesProperty); }
        set { SetValue(ShowColorValuesProperty, value); }
    }

    public static readonly DependencyProperty ShowColorValuesProperty =
        DependencyProperty.Register(nameof(ShowColorValues), typeof(bool), typeof(TreemapChart), new PropertyMetadata(true, OnRebuildPropertyChanged));

    public TimeSpan LayoutAnimationDuration
    {
        get { return (TimeSpan)GetValue(LayoutAnimationDurationProperty); }
        set { SetValue(LayoutAnimationDurationProperty, value); }
    }

    public static readonly DependencyProperty LayoutAnimationDurationProperty =
        DependencyProperty.Register(nameof(LayoutAnimationDuration), typeof(TimeSpan), typeof(TreemapChart), new PropertyMetadata(TimeSpan.FromMilliseconds(350), OnPanelPropertyChanged));

    public bool IsEntranceAnimationEnabled
    {
        get { return (bool)GetValue(IsEntranceAnimationEnabledProperty); }
        set { SetValue(IsEntranceAnimationEnabledProperty, value); }
    }

    public static readonly DependencyProperty IsEntranceAnimationEnabledProperty =
        DependencyProperty.Register(nameof(IsEntranceAnimationEnabled), typeof(bool), typeof(TreemapChart), new PropertyMetadata(true));

    public TimeSpan EntranceStagger
    {
        get { return (TimeSpan)GetValue(EntranceStaggerProperty); }
        set { SetValue(EntranceStaggerProperty, value); }
    }

    public static readonly DependencyProperty EntranceStaggerProperty =
        DependencyProperty.Register(nameof(EntranceStagger), typeof(TimeSpan), typeof(TreemapChart), new PropertyMetadata(TimeSpan.FromMilliseconds(20)));

    public bool ShowPercent
    {
        get { return (bool)GetValue(ShowPercentProperty); }
        set { SetValue(ShowPercentProperty, value); }
    }

    public static readonly DependencyProperty ShowPercentProperty =
        DependencyProperty.Register(nameof(ShowPercent), typeof(bool), typeof(TreemapChart), new PropertyMetadata(false, OnRebuildPropertyChanged));

    public string PercentFormat
    {
        get { return (string)GetValue(PercentFormatProperty); }
        set { SetValue(PercentFormatProperty, value); }
    }

    public static readonly DependencyProperty PercentFormatProperty =
        DependencyProperty.Register(nameof(PercentFormat), typeof(string), typeof(TreemapChart), new PropertyMetadata("P1", OnRebuildPropertyChanged));

    public DataTemplate? ToolTipTemplate
    {
        get { return (DataTemplate?)GetValue(ToolTipTemplateProperty); }
        set { SetValue(ToolTipTemplateProperty, value); }
    }

    public static readonly DependencyProperty ToolTipTemplateProperty =
        DependencyProperty.Register(nameof(ToolTipTemplate), typeof(DataTemplate), typeof(TreemapChart), new PropertyMetadata(null, OnRebuildPropertyChanged));

    public TreemapChartPaletteMode PaletteMode
    {
        get { return (TreemapChartPaletteMode)GetValue(PaletteModeProperty); }
        set { SetValue(PaletteModeProperty, value); }
    }

    public static readonly DependencyProperty PaletteModeProperty =
        DependencyProperty.Register(nameof(PaletteMode), typeof(TreemapChartPaletteMode), typeof(TreemapChart), new PropertyMetadata(TreemapChartPaletteMode.Default, OnRebuildPropertyChanged));

    public IList<Brush>? Palette
    {
        get { return (IList<Brush>?)GetValue(PaletteProperty); }
        set { SetValue(PaletteProperty, value); }
    }

    public static readonly DependencyProperty PaletteProperty =
        DependencyProperty.Register(nameof(Palette), typeof(object), typeof(TreemapChart), new PropertyMetadata(null, OnPaletteChanged));

    public DataTemplate? ItemTemplate
    {
        get { return (DataTemplate?)GetValue(ItemTemplateProperty); }
        set { SetValue(ItemTemplateProperty, value); }
    }

    public static readonly DependencyProperty ItemTemplateProperty =
        DependencyProperty.Register(nameof(ItemTemplate), typeof(DataTemplate), typeof(TreemapChart), new PropertyMetadata(null, OnRebuildPropertyChanged));

    public bool IsLoading
    {
        get { return (bool)GetValue(IsLoadingProperty); }
        set { SetValue(IsLoadingProperty, value); }
    }

    public static readonly DependencyProperty IsLoadingProperty =
        DependencyProperty.Register(nameof(IsLoading), typeof(bool), typeof(TreemapChart), new PropertyMetadata(false, OnDataStatePropertyChanged));

    public object? EmptyContent
    {
        get { return GetValue(EmptyContentProperty); }
        set { SetValue(EmptyContentProperty, value); }
    }

    public static readonly DependencyProperty EmptyContentProperty =
        DependencyProperty.Register(nameof(EmptyContent), typeof(object), typeof(TreemapChart), new PropertyMetadata(Strings.TreemapChart_EmptyContent.GetLocalized()));

    public DataTemplate? EmptyContentTemplate
    {
        get { return (DataTemplate?)GetValue(EmptyContentTemplateProperty); }
        set { SetValue(EmptyContentTemplateProperty, value); }
    }

    public static readonly DependencyProperty EmptyContentTemplateProperty =
        DependencyProperty.Register(nameof(EmptyContentTemplate), typeof(DataTemplate), typeof(TreemapChart), new PropertyMetadata(null));

    public bool IsEmpty
    {
        get { return (bool)GetValue(IsEmptyProperty); }
        private set { SetValue(IsEmptyProperty, value); }
    }

    public static readonly DependencyProperty IsEmptyProperty =
        DependencyProperty.Register(nameof(IsEmpty), typeof(bool), typeof(TreemapChart), new PropertyMetadata(false));

    public double EffectiveColorMinimum
    {
        get { return (double)GetValue(EffectiveColorMinimumProperty); }
        private set { SetValue(EffectiveColorMinimumProperty, value); }
    }

    public static readonly DependencyProperty EffectiveColorMinimumProperty =
        DependencyProperty.Register(nameof(EffectiveColorMinimum), typeof(double), typeof(TreemapChart), new PropertyMetadata(0d));

    public double EffectiveColorMaximum
    {
        get { return (double)GetValue(EffectiveColorMaximumProperty); }
        private set { SetValue(EffectiveColorMaximumProperty, value); }
    }

    public static readonly DependencyProperty EffectiveColorMaximumProperty =
        DependencyProperty.Register(nameof(EffectiveColorMaximum), typeof(double), typeof(TreemapChart), new PropertyMetadata(0d));
}
