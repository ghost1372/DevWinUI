using Microsoft.UI.Xaml.Input;
using System.Globalization;

namespace DevWinUI;

[TemplatePart(Name = ItemsPanelPartName, Type = typeof(Panel))]
public partial class TreemapChartLegend : Control
{
    private const string ItemsPanelPartName = "PART_ItemsPanel";

    private readonly Dictionary<object, TreemapChartLegendItem> _items = [];
    private readonly long[] _callbackTokens = new long[3];
    private readonly PointerEventHandler _pointerEnteredHandler;
    private readonly PointerEventHandler _pointerExitedHandler;
    private Panel? _itemsPanel;
    private TreemapChart? _chart;
    private bool _isAttached;
    private bool _isHighlighting;

    public TreemapChartLegend()
    {
        DefaultStyleKey = typeof(TreemapChartLegend);
        _pointerEnteredHandler = OnItemPointerEntered;
        _pointerExitedHandler = OnItemPointerExited;
        Loaded += OnLegendLoaded;
        Unloaded += OnLegendUnloaded;
    }

    public TreemapChart? Chart
    {
        get { return (TreemapChart?)GetValue(ChartProperty); }
        set { SetValue(ChartProperty, value); }
    }

    public static readonly DependencyProperty ChartProperty =
        DependencyProperty.Register(nameof(Chart), typeof(TreemapChart), typeof(TreemapChartLegend), new PropertyMetadata(null, OnChartChanged));

    public string? Header
    {
        get { return (string?)GetValue(HeaderProperty); }
        set { SetValue(HeaderProperty, value); }
    }

    public static readonly DependencyProperty HeaderProperty =
        DependencyProperty.Register(nameof(Header), typeof(string), typeof(TreemapChartLegend), new PropertyMetadata(null, OnVisualStateChanged));

    public Orientation Orientation
    {
        get { return (Orientation)GetValue(OrientationProperty); }
        set { SetValue(OrientationProperty, value); }
    }

    public static readonly DependencyProperty OrientationProperty =
        DependencyProperty.Register(nameof(Orientation), typeof(Orientation), typeof(TreemapChartLegend), new PropertyMetadata(Orientation.Vertical, OnVisualStateChanged));

    public bool IsHighlightEnabled
    {
        get { return (bool)GetValue(IsHighlightEnabledProperty); }
        set { SetValue(IsHighlightEnabledProperty, value); }
    }

    public static readonly DependencyProperty IsHighlightEnabledProperty =
        DependencyProperty.Register(nameof(IsHighlightEnabled), typeof(bool), typeof(TreemapChartLegend), new PropertyMetadata(true, OnIsHighlightEnabledChanged));

    public bool IsToggleEnabled
    {
        get { return (bool)GetValue(IsToggleEnabledProperty); }
        set { SetValue(IsToggleEnabledProperty, value); }
    }

    public static readonly DependencyProperty IsToggleEnabledProperty =
        DependencyProperty.Register(nameof(IsToggleEnabled), typeof(bool), typeof(TreemapChartLegend), new PropertyMetadata(true, OnEntriesPropertyChanged));

    public bool ShowValues
    {
        get { return (bool)GetValue(ShowValuesProperty); }
        set { SetValue(ShowValuesProperty, value); }
    }

    public static readonly DependencyProperty ShowValuesProperty =
        DependencyProperty.Register(nameof(ShowValues), typeof(bool), typeof(TreemapChartLegend), new PropertyMetadata(false, OnEntriesPropertyChanged));

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        ClearItems();
        _itemsPanel = GetTemplateChild(ItemsPanelPartName) as Panel;
        SyncEntries();
        UpdateVisualStates(false);
    }

    private static void OnChartChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var legend = (TreemapChartLegend)d;
        legend.DetachChart();
        legend.ClearItems();
        legend._chart = e.NewValue as TreemapChart;
        legend.AttachChart();
        legend.SyncEntries();
    }

    private static void OnVisualStateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((TreemapChartLegend)d).UpdateVisualStates(true);
    }

    private static void OnIsHighlightEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var legend = (TreemapChartLegend)d;

        if (!legend.IsHighlightEnabled)
        {
            legend.ClearHighlight();
        }
    }

    private static void OnEntriesPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((TreemapChartLegend)d).SyncEntries();
    }

    private void OnLegendLoaded(object sender, RoutedEventArgs e)
    {
        AttachChart();
        SyncEntries();
    }

    private void OnLegendUnloaded(object sender, RoutedEventArgs e)
    {
        DetachChart();
    }

    private void OnLegendEntriesChanged(object? sender, EventArgs e)
    {
        SyncEntries();
    }

    private void OnChartPropertyChanged(DependencyObject sender, DependencyProperty dp)
    {
        SyncEntries();
    }

    private void OnItemClick(object sender, RoutedEventArgs e)
    {
        if (_chart is null || sender is not TreemapChartLegendItem item || item.Key is null)
        {
            return;
        }

        var isVisible = item.IsChecked == true;

        if (!isVisible)
        {
            ClearHighlight();
        }

        _chart.SetGroupVisibility(item.Key, isVisible);

        if (isVisible && item.IsPointerOver)
        {
            Highlight(item);
        }
    }

    private void OnItemPointerEntered(object sender, PointerRoutedEventArgs e)
    {
        if (sender is TreemapChartLegendItem item)
        {
            Highlight(item);
        }
    }

    private void OnItemPointerExited(object sender, PointerRoutedEventArgs e)
    {
        ClearHighlight();
    }

    private void OnItemGotFocus(object sender, RoutedEventArgs e)
    {
        if (sender is TreemapChartLegendItem item && item.FocusState == FocusState.Keyboard)
        {
            Highlight(item);
        }
    }

    private void OnItemLostFocus(object sender, RoutedEventArgs e)
    {
        ClearHighlight();
    }

    private void Highlight(TreemapChartLegendItem item)
    {
        if (!IsHighlightEnabled || _chart is null || item.Key is null || item.IsChecked != true)
        {
            return;
        }

        _chart.HighlightedGroup = item.Key;
        _isHighlighting = true;
    }

    private void ClearHighlight()
    {
        if (_isHighlighting && _chart is not null)
        {
            _chart.HighlightedGroup = null;
        }

        _isHighlighting = false;
    }

    private static DependencyProperty[] GetChartProperties()
    {
        return
        [
            TreemapChart.ColorModeProperty,
            TreemapChart.PaletteModeProperty,
            TreemapChart.ValueFormatProperty
        ];
    }

    private void AttachChart()
    {
        if (_chart is null || _isAttached)
        {
            return;
        }

        _chart.LegendEntriesChanged += OnLegendEntriesChanged;

        var properties = GetChartProperties();

        for (var i = 0; i < properties.Length; i++)
        {
            _callbackTokens[i] = _chart.RegisterPropertyChangedCallback(properties[i], OnChartPropertyChanged);
        }

        _isAttached = true;
    }

    private void DetachChart()
    {
        ClearHighlight();

        if (_chart is null || !_isAttached)
        {
            return;
        }

        _chart.LegendEntriesChanged -= OnLegendEntriesChanged;

        var properties = GetChartProperties();

        for (var i = 0; i < properties.Length; i++)
        {
            _chart.UnregisterPropertyChangedCallback(properties[i], _callbackTokens[i]);
        }

        _isAttached = false;
    }

    private void SyncEntries()
    {
        if (_itemsPanel is null)
        {
            return;
        }

        var entries = _chart?.LegendEntries ?? [];
        HashSet<object> keys = [];

        foreach (var entry in entries)
        {
            keys.Add(entry.Key);
        }

        List<object> stale = [.. _items.Keys.Where(key => !keys.Contains(key))];

        foreach (var key in stale)
        {
            RemoveItem(key);
        }

        var paletteMode = _chart?.PaletteMode ?? TreemapChartPaletteMode.Default;
        var showSwatch = _chart is null || _chart.ColorMode != TreemapChartColorMode.Metric;

        for (var i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];

            if (!_items.TryGetValue(entry.Key, out var item))
            {
                item = CreateItem();
                _items[entry.Key] = item;
            }

            item.Key = entry.Key;
            item.Label = entry.Label;
            item.ValueText = FormatValue(entry.Value);
            item.PaletteIndex = entry.PaletteIndex;
            item.Fill = entry.Fill;
            item.CanToggle = IsToggleEnabled;
            item.ShowValue = ShowValues;
            item.ShowSwatch = showSwatch;

            if (item.PaletteMode != paletteMode)
            {
                item.PaletteMode = paletteMode;
            }

            if (item.IsChecked != entry.IsVisible)
            {
                item.IsChecked = entry.IsVisible;
            }

            var index = _itemsPanel.Children.IndexOf(item);

            if (index != i)
            {
                if (index >= 0)
                {
                    _itemsPanel.Children.RemoveAt(index);
                }

                _itemsPanel.Children.Insert(i, item);
            }
        }

        UpdateVisualStates(true);
    }

    private TreemapChartLegendItem CreateItem()
    {
        var item = new TreemapChartLegendItem();
        item.Click += OnItemClick;
        item.GotFocus += OnItemGotFocus;
        item.LostFocus += OnItemLostFocus;
        item.AddHandler(PointerEnteredEvent, _pointerEnteredHandler, true);
        item.AddHandler(PointerExitedEvent, _pointerExitedHandler, true);
        return item;
    }

    private void RemoveItem(object key)
    {
        if (!_items.TryGetValue(key, out var item))
        {
            return;
        }

        item.Click -= OnItemClick;
        item.GotFocus -= OnItemGotFocus;
        item.LostFocus -= OnItemLostFocus;
        item.RemoveHandler(PointerEnteredEvent, _pointerEnteredHandler);
        item.RemoveHandler(PointerExitedEvent, _pointerExitedHandler);
        _itemsPanel?.Children.Remove(item);
        _items.Remove(key);
    }

    private void ClearItems()
    {
        ClearHighlight();

        foreach (var key in _items.Keys.ToList())
        {
            RemoveItem(key);
        }
    }

    private string FormatValue(double value)
    {
        var format = _chart?.ValueFormat ?? "N0";

        try
        {
            return value.ToString(format, CultureInfo.CurrentCulture);
        }
        catch (FormatException)
        {
            return value.ToString(CultureInfo.CurrentCulture);
        }
    }

    private void UpdateVisualStates(bool useTransitions)
    {
        VisualStateManager.GoToState(this, Orientation == Orientation.Horizontal ? "Horizontal" : "Vertical", useTransitions);
        VisualStateManager.GoToState(this, string.IsNullOrEmpty(Header) ? "HeaderHidden" : "HeaderVisible", useTransitions);
        VisualStateManager.GoToState(this, _items.Count > 0 ? "HasEntries" : "NoEntries", useTransitions);
    }
}
