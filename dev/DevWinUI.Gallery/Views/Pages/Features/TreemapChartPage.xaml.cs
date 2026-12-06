namespace DevWinUIGallery.Views;

public sealed partial class TreemapChartPage : Page
{
    // Placeholder Segoe Fluent Icons glyphs for the icon tile sample. Swap in your own.
    private static readonly Dictionary<string, string> SectorGlyphs = new()
    {
        ["Technology"] = "",
        ["Finance"] = "",
        ["Health"] = "",
        ["Energy"] = "",
        ["Consumer"] = "",
        ["Airlines"] = "",
        ["Shipping"] = "",
        ["Rail"] = "",
    };

    private readonly Random _random = new();

    public TreemapChartPage()
    {
        InitializeComponent();

        foreach (var item in IconItems)
        {
            if (item.Label is string label && SectorGlyphs.TryGetValue(label, out var glyph))
            {
                ApplyIcon(item, glyph);
            }
        }
    }

    // Every sample gets its own collection so charts never share item instances.
    public ObservableCollection<TreemapChartItem> Items { get; } = CreateItems();

    public ObservableCollection<TreemapChartItem> DivergingItems { get; } = CreateItems();

    public ObservableCollection<TreemapChartItem> SequentialItems { get; } = CreateItems();

    public ObservableCollection<TreemapChartItem> AccentItems { get; } = CreateItems();

    public ObservableCollection<TreemapChartItem> CustomItems { get; } = CreateItems();

    public ObservableCollection<TreemapChartItem> IconItems { get; } = CreateItems();

    public ObservableCollection<TreemapChartItem> InteractiveItems { get; } = CreateItems();

    private static ObservableCollection<TreemapChartItem> CreateItems()
    {
        return
        [
            new TreemapChartItem("Technology",
            (TreemapChartItem[])[
                new TreemapChartItem("Software",
                (TreemapChartItem[])[
                    new TreemapChartItem("Cloud", 210, colorValue: 3.1),
                    new TreemapChartItem("Enterprise", 140, colorValue: 1.2),
                    new TreemapChartItem("Gaming", 70, colorValue: -0.8),
                ]),
                new TreemapChartItem("Hardware", 260, colorValue: 0.9),
                new TreemapChartItem("Semiconductors", 180, colorValue: 4.2),
            ]),
            new TreemapChartItem("Finance",
            (TreemapChartItem[])[
                new TreemapChartItem("Banking",
                (TreemapChartItem[])[
                    new TreemapChartItem("Retail Banking", 180, colorValue: -1.4),
                    new TreemapChartItem("Investment Banking", 130, colorValue: -2.2),
                ]),
                new TreemapChartItem("Insurance", 150, colorValue: -0.6),
                new TreemapChartItem("Asset Management", 90, colorValue: 1.1),
            ]),
            new TreemapChartItem("Health",
            (TreemapChartItem[])[
                new TreemapChartItem("Pharma", 240, colorValue: 1.8),
                new TreemapChartItem("Devices", 110, colorValue: -0.3),
            ]),
            new TreemapChartItem("Energy",
            (TreemapChartItem[])[
                new TreemapChartItem("Oil & Gas", 200, colorValue: -3.4),
                new TreemapChartItem("Renewables", 120, colorValue: 2.7),
            ]),
            new TreemapChartItem("Consumer",
            (TreemapChartItem[])[
                new TreemapChartItem("Retail", 170, colorValue: 0.4),
                new TreemapChartItem("Food & Beverage", 95, colorValue: -1.1),
            ]),
            new TreemapChartItem("Airlines", 40, "Transport", -1.8),
            new TreemapChartItem("Shipping", 55, "Transport", 0.6),
            new TreemapChartItem("Rail", 35, "Transport", 0.2),
        ];
    }

    private static void ApplyIcon(TreemapChartItem item, string glyph)
    {
        item.Icon = new FontIconSource { Glyph = glyph };

        foreach (var child in item.Children)
        {
            ApplyIcon(child, glyph);
        }
    }

    private int ToDepth(double value)
    {
        return double.IsNaN(value) ? 1 : Math.Max(1, (int)value);
    }

    private void Randomize(TreemapChartItem item)
    {
        if (item.HasChildren)
        {
            foreach (var child in item.Children)
            {
                Randomize(child);
            }

            return;
        }

        item.Value = Math.Max(10, item.Value * (0.7 + _random.NextDouble() * 0.6));
        item.ColorValue = Math.Round((_random.NextDouble() - 0.5) * 8, 1);
    }

    #region TreemapChart

    private void CornerRadiusSlider_ValueChanged(object sender, Microsoft.UI.Xaml.Controls.Primitives.RangeBaseValueChangedEventArgs e)
    {
        if (Chart is null)
        {
            return;
        }

        Chart.ItemCornerRadius = new CornerRadius(e.NewValue);
    }

    private void ShowData_Toggled(object sender, RoutedEventArgs e)
    {
        if (Chart is null)
        {
            return;
        }

        Chart.ItemsSource = ((ToggleSwitch)sender).IsOn ? Items : null;
    }

    private void Randomize_Click(object sender, RoutedEventArgs e)
    {
        foreach (var item in Items)
        {
            Randomize(item);
        }
    }

    private void Chart_ResetRequested(object? sender, EventArgs e)
    {
        Chart.ShowValues = true;
        Chart.ShowPercent = false;
        Chart.ShowGroupHeaders = true;
        Chart.IsEntranceAnimationEnabled = true;
        Chart.TileSpacing = 2;
        Chart.IsLoading = false;
        CornerRadiusSlider.Value = 8;
        DepthBox.Value = 2;
        ShowDataSwitch.IsOn = true;
        Chart.LayoutMode = TreemapChartLayoutMode.Squarified;
        Chart.SortMode = TreemapChartSortMode.ByValue;
        Chart.ColorMode = TreemapChartColorMode.Palette;
        Chart.ColorScale = TreemapChartColorScale.Diverging;
        Chart.PaletteMode = TreemapChartPaletteMode.Default;
    }

    #endregion

    #region Selection, highlight and context menu

    private void Interactive_ItemClick(object? sender, TreemapChartItemClickEventArgs e)
    {
        if (e.Item is TreemapChartItem clicked && InteractiveChart.IsDrillDownEnabled && clicked.HasChildren)
        {
            SelectionText.Text = $"Opened: {clicked.Label} ({clicked.TotalValue:N0})";
        }
    }

    private void Interactive_ItemDoubleTapped(object? sender, TreemapChartItemClickEventArgs e)
    {
        SelectionText.Text = $"Double-tapped: {e.Item?.Label}";
    }

    private void Interactive_SelectionChanged(object? sender, TreemapChartSelectionChangedEventArgs e)
    {
        SelectionText.Text = InteractiveChart.SelectedItems.Count switch
        {
            0 => "Nothing selected",
            1 => $"Selected: {InteractiveChart.SelectedItems[0].Label} ({InteractiveChart.SelectedItems[0].TotalValue:N0})",
            _ => $"Selected {InteractiveChart.SelectedItems.Count} items"
        };
    }

    private void Highlight_TextChanged(object sender, TextChangedEventArgs e)
    {
        var text = ((Microsoft.UI.Xaml.Controls.TextBox)sender).Text;

        InteractiveChart.HighlightPredicate = string.IsNullOrWhiteSpace(text)
            ? null
            : item => item.Label?.Contains(text, StringComparison.CurrentCultureIgnoreCase) == true;
    }

    private void ShowAllGroups_Click(object sender, RoutedEventArgs e)
    {
        InteractiveChart.ShowAllGroups();
    }

    private void OpenMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (InteractiveChart.SelectedItem is TreemapChartItem item)
        {
            InteractiveChart.DrillInto(item);
        }
    }

    private void HighlightMenuItem_Click(object sender, RoutedEventArgs e)
    {
        InteractiveChart.HighlightedGroup = InteractiveChart.SelectedItem;
    }

    private void ClearHighlightMenuItem_Click(object sender, RoutedEventArgs e)
    {
        InteractiveChart.HighlightedGroup = null;
    }

    private void Interactive_ResetRequested(object? sender, EventArgs e)
    {
        InteractiveChart.SelectionMode = TreemapChartSelectionMode.Single;
        InteractiveChart.IsDrillDownEnabled = true;
        InteractiveChart.ShowBreadcrumb = true;
        InteractiveChart.HighlightedGroup = null;
        InteractiveChart.SelectedItems.Clear();
        InteractiveChart.ShowAllGroups();
        InteractiveChart.DrillToRoot();
        HighlightBox.Text = string.Empty;
        SelectionText.Text = "Nothing selected";
    }

    #endregion
}
