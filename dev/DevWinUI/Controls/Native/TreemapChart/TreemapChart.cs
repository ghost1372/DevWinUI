using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Markup;
using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using Windows.System;
using Windows.UI.Core;

namespace DevWinUI;

[ContentProperty(Name = nameof(Items))]
[TemplatePart(Name = "PART_Panel", Type = typeof(TreemapChartPanel))]
[TemplatePart(Name = "PART_BreadcrumbBar", Type = typeof(Microsoft.UI.Xaml.Controls.BreadcrumbBar))]
public partial class TreemapChart : Control
{
    private const string PanelPartName = "PART_Panel";
    private const string BreadcrumbBarPartName = "PART_BreadcrumbBar";
    private const double MaxEntranceDelay = 600;

    private readonly Dictionary<TreemapChartItem, TreemapChartTile> _tiles = [];
    private readonly HashSet<TreemapChartItem> _observed = [];
    private readonly HashSet<TreemapChartItem> _selectionSet = [];
    private INotifyCollectionChanged? _paletteNotifier;
    private HashSet<TreemapChartItem> _allItems = [];
    private bool _isSyncingSelection;
    private List<TreemapChartItem> _path = [];
    private List<string>? _breadcrumbLabels;
    private TreemapChartPanel? _panel;
    private Microsoft.UI.Xaml.Controls.BreadcrumbBar? _breadcrumbBar;
    private INotifyCollectionChanged? _sourceNotifier;
    private double _colorMinimum;
    private double _colorMaximum;
    private bool _rebuildQueued;
    private bool _resetTiles;
    private bool _hasHierarchy;

    public TreemapChart()
    {
        DefaultStyleKey = typeof(TreemapChart);
        Items.CollectionChanged += OnItemsCollectionChanged;
        SelectedItems.CollectionChanged += OnSelectedItemsCollectionChanged;
        HiddenGroups.CollectionChanged += OnHiddenGroupsCollectionChanged;
        Loaded += OnChartLoaded;
        Unloaded += OnChartUnloaded;
    }

    public bool IsGroupVisible(object key)
    {
        ArgumentNullException.ThrowIfNull(key);
        return !HiddenGroups.Contains(key);
    }

    public void SetGroupVisibility(object key, bool isVisible)
    {
        ArgumentNullException.ThrowIfNull(key);

        var isHidden = HiddenGroups.Contains(key);

        if (isVisible && isHidden)
        {
            HiddenGroups.Remove(key);
        }
        else if (!isVisible && !isHidden)
        {
            HiddenGroups.Add(key);
        }
    }

    public void ShowAllGroups()
    {
        HiddenGroups.Clear();
    }

    public bool DrillInto(TreemapChartItem item)
    {
        if (!item.HasChildren)
        {
            return false;
        }

        var path = FindPath(GetTopLevelItems(), item);

        if (path is null)
        {
            return false;
        }

        SetPath(path);
        return true;
    }

    public bool DrillUp()
    {
        if (_path.Count == 0)
        {
            return false;
        }

        SetPath(_path.GetRange(0, _path.Count - 1));
        return true;
    }

    public void DrillToRoot()
    {
        if (_path.Count > 0)
        {
            SetPath([]);
        }
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _breadcrumbBar?.ItemClicked -= OnBreadcrumbItemClicked;

        ResetTiles();

        _panel = GetTemplateChild(PanelPartName) as TreemapChartPanel;
        _breadcrumbBar = GetTemplateChild(BreadcrumbBarPartName) as Microsoft.UI.Xaml.Controls.BreadcrumbBar;
        _breadcrumbLabels = null;

        _breadcrumbBar?.ItemClicked += OnBreadcrumbItemClicked;

        ApplyPanelSettings();
        Rebuild();
    }

    protected override void OnKeyDown(KeyRoutedEventArgs e)
    {
        base.OnKeyDown(e);

        switch (e.Key)
        {
            case VirtualKey.Back:
                if (DrillUp())
                {
                    e.Handled = true;
                }

                break;
            case VirtualKey.Left:
            case VirtualKey.Right:
            case VirtualKey.Up:
            case VirtualKey.Down:
                if (MoveFocus(e.Key))
                {
                    e.Handled = true;
                }

                break;
        }
    }

    private static void OnItemsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var chart = (TreemapChart)d;
        chart.DetachSource();
        chart.AttachSource();
        chart.ScheduleRebuild();
    }

    private static void OnPanelPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((TreemapChart)d).ApplyPanelSettings();
    }

    private static void OnItemCornerRadiusChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var chart = (TreemapChart)d;

        foreach (var tile in chart._tiles.Values)
        {
            tile.CornerRadius = chart.ItemCornerRadius;
        }
    }

    private static void OnShowGroupHeadersChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var chart = (TreemapChart)d;
        chart.ApplyPanelSettings();
        chart.ScheduleRebuild();
    }

    private static void OnRebuildPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((TreemapChart)d).ScheduleRebuild();
    }

    private static void OnDrillDownEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var chart = (TreemapChart)d;
        chart.UpdateBreadcrumbState();
        chart.ScheduleRebuild();
    }

    private static void OnBreadcrumbPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var chart = (TreemapChart)d;
        chart.UpdateBreadcrumb();
        chart.UpdateBreadcrumbState();
    }

    private static void OnCurrentRootChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var chart = (TreemapChart)d;
        chart._resetTiles = true;
        chart.UpdateBreadcrumb();
        chart.UpdateBreadcrumbState();
        chart.ScheduleRebuild();
        chart.Navigated?.Invoke(chart, new TreemapChartNavigatedEventArgs(e.NewValue as TreemapChartItem));
    }

    private static void OnSelectedItemChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var chart = (TreemapChart)d;

        if (chart._isSyncingSelection)
        {
            return;
        }

        chart.ApplySelection(e.NewValue is TreemapChartItem item ? [item] : []);
    }

    private static void OnSelectionModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var chart = (TreemapChart)d;
        chart.ApplySelection([.. chart.SelectedItems]);
    }

    private static void OnHighlightChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((TreemapChart)d).ApplyHighlight();
    }

    private static void OnPaletteChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var chart = (TreemapChart)d;
        chart.DetachPalette();
        chart.AttachPalette();
        chart.ScheduleRebuild();
    }

    private static void OnDataStatePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((TreemapChart)d).UpdateDataState(true);
    }

    private void OnHiddenGroupsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        ScheduleRebuild();
    }

    private void OnPaletteCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        ScheduleRebuild();
    }

    private void OnSelectedItemsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (!_isSyncingSelection)
        {
            ApplySelection([.. SelectedItems]);
        }
    }

    private void OnChartLoaded(object sender, RoutedEventArgs e)
    {
        AttachSource();
        AttachPalette();
        ScheduleRebuild();
    }

    private void OnChartUnloaded(object sender, RoutedEventArgs e)
    {
        DetachSource();
        DetachPalette();

        foreach (var item in _observed)
        {
            DetachItem(item);
        }

        _observed.Clear();
    }

    private void OnItemsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        ScheduleRebuild();
    }

    private void OnSourceCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        ScheduleRebuild();
    }

    private void OnItemPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        ScheduleRebuild();
    }

    private void OnChildrenCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        ScheduleRebuild();
    }

    private void OnBreadcrumbItemClicked(Microsoft.UI.Xaml.Controls.BreadcrumbBar sender, Microsoft.UI.Xaml.Controls.BreadcrumbBarItemClickedEventArgs args)
    {
        if (args.Index >= _path.Count)
        {
            return;
        }

        SetPath(_path.GetRange(0, args.Index));
    }

    private void OnTileClick(object sender, RoutedEventArgs e)
    {
        if (sender is not TreemapChartTile tile || tile.Item is not TreemapChartItem item)
        {
            return;
        }

        var drillDown = IsDrillDownEnabled && item.HasChildren && !IsControlPressed();

        if (!drillDown)
        {
            ToggleSelection(item);
        }

        ItemClick?.Invoke(this, new TreemapChartItemClickEventArgs(item));

        if (drillDown)
        {
            DrillInto(item);
        }
    }

    private void OnTileDoubleClick(object sender, RoutedEventArgs e)
    {
        if (sender is TreemapChartTile tile && tile.Item is TreemapChartItem item)
        {
            ItemDoubleTapped?.Invoke(this, new TreemapChartItemClickEventArgs(item));
        }
    }

    private void OnTileContextRequested(UIElement sender, ContextRequestedEventArgs e)
    {
        if (sender is not TreemapChartTile tile || tile.Item is not TreemapChartItem item)
        {
            return;
        }

        if (!e.TryGetPosition(tile, out var position))
        {
            position = new Point(tile.ActualWidth / 2, tile.ActualHeight / 2);
        }

        if (SelectionMode != TreemapChartSelectionMode.None && !_selectionSet.Contains(item))
        {
            ApplySelection([item]);
        }

        var args = new TreemapChartItemContextRequestedEventArgs(item, position, ItemContextFlyout);
        ItemContextRequested?.Invoke(this, args);

        if (args.Flyout is not null && !args.Handled)
        {
            args.Flyout.ShowAt(tile, new FlyoutShowOptions { Position = position });
        }

        e.Handled = args.Handled || args.Flyout is not null;
    }

    private static bool IsControlPressed()
    {
        return Microsoft.UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Control).HasFlag(CoreVirtualKeyStates.Down);
    }

    private void ToggleSelection(TreemapChartItem item)
    {
        switch (SelectionMode)
        {
            case TreemapChartSelectionMode.Single:
                ApplySelection(_selectionSet.Contains(item) ? [] : [item]);
                break;
            case TreemapChartSelectionMode.Multiple:
                List<TreemapChartItem> selection = [.. SelectedItems];

                if (!selection.Remove(item))
                {
                    selection.Add(item);
                }

                ApplySelection(selection);
                break;
        }
    }

    private void ApplySelection(List<TreemapChartItem> candidates)
    {
        List<TreemapChartItem> final = [];
        HashSet<TreemapChartItem> finalSet = [];

        foreach (var candidate in candidates)
        {
            if (finalSet.Add(candidate))
            {
                final.Add(candidate);
            }
        }

        if (SelectionMode == TreemapChartSelectionMode.None)
        {
            final.Clear();
            finalSet.Clear();
        }
        else if (SelectionMode == TreemapChartSelectionMode.Single && final.Count > 1)
        {
            var last = final[^1];
            final = [last];
            finalSet = [last];
        }

        List<TreemapChartItem> removed = [.. _selectionSet.Where(item => !finalSet.Contains(item))];
        List<TreemapChartItem> added = [.. final.Where(item => !_selectionSet.Contains(item))];
        object? primary = final.Count > 0 ? final[^1] : null;

        _isSyncingSelection = true;

        try
        {
            if (!SelectedItems.SequenceEqual(final))
            {
                SelectedItems.Clear();

                foreach (var item in final)
                {
                    SelectedItems.Add(item);
                }
            }

            _selectionSet.Clear();
            _selectionSet.UnionWith(final);

            if (!ReferenceEquals(SelectedItem, primary))
            {
                SelectedItem = primary;
            }
        }
        finally
        {
            _isSyncingSelection = false;
        }

        foreach (var tile in _tiles.Values)
        {
            tile.IsSelected = tile.Item is not null && _selectionSet.Contains(tile.Item);
        }

        if (added.Count > 0 || removed.Count > 0)
        {
            SelectionChanged?.Invoke(this, new TreemapChartSelectionChangedEventArgs(added, removed));
        }
    }

    private bool MoveFocus(VirtualKey key)
    {
        if (_panel is null || FocusManager.GetFocusedElement(XamlRoot) is not TreemapChartTile current || !ReferenceEquals(current.Parent, _panel))
        {
            return false;
        }

        if (!_panel.TryGetBounds(current, out var from))
        {
            return true;
        }

        var originX = from.X + from.Width / 2;
        var originY = from.Y + from.Height / 2;
        TreemapChartTile? best = null;
        var bestScore = double.PositiveInfinity;

        foreach (var candidate in _tiles.Values)
        {
            if (ReferenceEquals(candidate, current) || !candidate.IsEnabled || candidate.Visibility != Visibility.Visible)
            {
                continue;
            }

            if (!_panel.TryGetBounds(candidate, out var to) || to.Width <= 1 || to.Height <= 1)
            {
                continue;
            }

            if (to.X <= from.X + 0.5 && to.Y <= from.Y + 0.5 && to.X + to.Width >= from.X + from.Width - 0.5 && to.Y + to.Height >= from.Y + from.Height - 0.5)
            {
                continue;
            }

            var deltaX = to.X + to.Width / 2 - originX;
            var deltaY = to.Y + to.Height / 2 - originY;
            double primary;
            double gap;
            double offset;

            switch (key)
            {
                case VirtualKey.Right:
                    primary = deltaX;
                    gap = GetGap(from.Y, from.Y + from.Height, to.Y, to.Y + to.Height);
                    offset = Math.Abs(deltaY);
                    break;
                case VirtualKey.Left:
                    primary = -deltaX;
                    gap = GetGap(from.Y, from.Y + from.Height, to.Y, to.Y + to.Height);
                    offset = Math.Abs(deltaY);
                    break;
                case VirtualKey.Down:
                    primary = deltaY;
                    gap = GetGap(from.X, from.X + from.Width, to.X, to.X + to.Width);
                    offset = Math.Abs(deltaX);
                    break;
                default:
                    primary = -deltaY;
                    gap = GetGap(from.X, from.X + from.Width, to.X, to.X + to.Width);
                    offset = Math.Abs(deltaX);
                    break;
            }

            if (primary <= 1)
            {
                continue;
            }

            var score = primary + gap * 3 + offset * 0.5;

            if (score < bestScore)
            {
                bestScore = score;
                best = candidate;
            }
        }

        best?.Focus(FocusState.Keyboard);
        return true;
    }

    private static double GetGap(double startA, double endA, double startB, double endB)
    {
        if (endA < startB)
        {
            return startB - endA;
        }

        if (endB < startA)
        {
            return startA - endB;
        }

        return 0;
    }

    private void ApplyHighlight()
    {
        var active = HighlightPredicate is not null
            || HighlightedGroup is not null
            || (HighlightedMetricStep > 0 && ColorMode == TreemapChartColorMode.Metric);

        var groupSet = active && HighlightedGroup is not null ? BuildHighlightGroupSet(HighlightedGroup) : null;

        foreach (var pair in _tiles)
        {
            pair.Value.IsDimmed = active && !AnyMatch(pair.Key, groupSet);
        }
    }

    private HashSet<TreemapChartItem> BuildHighlightGroupSet(object key)
    {
        HashSet<TreemapChartItem> result = [];

        if (key is TreemapChartItem target)
        {
            AddWithDescendants(target, result);
            return result;
        }

        foreach (var item in _allItems)
        {
            var matches = Equals(item.Group, key) || (key is string text && string.Equals(item.Label, text, StringComparison.OrdinalIgnoreCase));

            if (matches)
            {
                AddWithDescendants(item, result);
            }
        }

        return result;
    }

    private static void AddWithDescendants(TreemapChartItem item, HashSet<TreemapChartItem> result)
    {
        if (!result.Add(item))
        {
            return;
        }

        foreach (var child in item.Children)
        {
            AddWithDescendants(child, result);
        }
    }

    private bool AnyMatch(TreemapChartItem item, HashSet<TreemapChartItem>? groupSet)
    {
        if (MatchesHighlight(item, groupSet))
        {
            return true;
        }

        foreach (var child in item.Children)
        {
            if (AnyMatch(child, groupSet))
            {
                return true;
            }
        }

        return false;
    }

    private bool MatchesHighlight(TreemapChartItem item, HashSet<TreemapChartItem>? groupSet)
    {
        if (HighlightPredicate is not null && !HighlightPredicate(item))
        {
            return false;
        }

        if (groupSet is not null && !groupSet.Contains(item))
        {
            return false;
        }

        if (HighlightedMetricStep > 0 && ColorMode == TreemapChartColorMode.Metric)
        {
            var value = ResolveColorValue(item);

            if (value is null || GetMetricStep(value.Value) != HighlightedMetricStep)
            {
                return false;
            }
        }

        return true;
    }

    private void AttachSource()
    {
        if (_sourceNotifier is not null || ItemsSource is not INotifyCollectionChanged notifier)
        {
            return;
        }

        _sourceNotifier = notifier;
        notifier.CollectionChanged += OnSourceCollectionChanged;
    }

    private void DetachSource()
    {
        if (_sourceNotifier is null)
        {
            return;
        }

        _sourceNotifier.CollectionChanged -= OnSourceCollectionChanged;
        _sourceNotifier = null;
    }

    private void AttachPalette()
    {
        if (_paletteNotifier is not null || Palette is not INotifyCollectionChanged notifier)
        {
            return;
        }

        _paletteNotifier = notifier;
        notifier.CollectionChanged += OnPaletteCollectionChanged;
    }

    private void DetachPalette()
    {
        if (_paletteNotifier is null)
        {
            return;
        }

        _paletteNotifier.CollectionChanged -= OnPaletteCollectionChanged;
        _paletteNotifier = null;
    }

    private void AttachItem(TreemapChartItem item)
    {
        item.PropertyChanged += OnItemPropertyChanged;
        item.Children.CollectionChanged += OnChildrenCollectionChanged;
    }

    private void DetachItem(TreemapChartItem item)
    {
        item.PropertyChanged -= OnItemPropertyChanged;
        item.Children.CollectionChanged -= OnChildrenCollectionChanged;
    }

    private void SyncObservers(HashSet<TreemapChartItem> current)
    {
        List<TreemapChartItem>? removed = null;

        foreach (var item in _observed)
        {
            if (!current.Contains(item))
            {
                removed ??= [];
                removed.Add(item);
            }
        }

        if (removed is not null)
        {
            foreach (var item in removed)
            {
                DetachItem(item);
                _observed.Remove(item);
            }
        }

        foreach (var item in current)
        {
            if (_observed.Add(item))
            {
                AttachItem(item);
            }
        }
    }

    private void ScheduleRebuild()
    {
        if (_rebuildQueued)
        {
            return;
        }

        _rebuildQueued = true;

        if (!DispatcherQueue.TryEnqueue(() =>
        {
            _rebuildQueued = false;
            Rebuild();
        }))
        {
            _rebuildQueued = false;
        }
    }

    private void ApplyPanelSettings()
    {
        if (_panel is null)
        {
            return;
        }

        _panel.LayoutMode = LayoutMode;
        _panel.Spacing = TileSpacing;
        _panel.GroupPadding = GroupPadding;
        _panel.HeaderHeight = ShowGroupHeaders ? GroupHeaderHeight : 0;
        _panel.AnimationDuration = LayoutAnimationDuration;
    }

    private void SetPath(List<TreemapChartItem> path)
    {
        _path = path;
        CurrentRoot = path.Count > 0 ? path[^1] : null;
    }

    private void Rebuild()
    {
        if (_panel is null)
        {
            return;
        }

        var top = GetTopLevelItems();
        HashSet<TreemapChartItem> all = [];
        CollectItems(top, all);
        SyncObservers(all);
        _allItems = all;

        if (_selectionSet.Any(item => !all.Contains(item)))
        {
            ApplySelection([.. SelectedItems.Where(all.Contains)]);
        }

        if (CurrentRoot is TreemapChartItem currentRoot)
        {
            var path = FindPath(top, currentRoot);

            if (path is null || !currentRoot.HasChildren || !IsGroupVisible(GetGroupKey(path[0])))
            {
                _path = [];
                CurrentRoot = null;
            }
            else
            {
                _path = path;
            }
        }

        _hasHierarchy = false;

        foreach (var item in all)
        {
            if (item.HasChildren)
            {
                _hasHierarchy = true;
                break;
            }
        }

        UpdateColorRange(all);

        if (_resetTiles)
        {
            ResetTiles();
            _resetTiles = false;
        }

        var palette = BuildPalette(top);
        var root = BuildTree(top, palette);
        List<TreemapChartNode> tileNodes = [];
        CollectTileNodes(root, tileNodes);

        HashSet<TreemapChartItem> used = [];
        var entrance = IsEntranceAnimationEnabled;
        var created = 0;

        foreach (var node in tileNodes)
        {
            var item = node.Item!;
            used.Add(item);

            var tile = GetOrCreateTile(item, out var isNew);
            node.Tile = tile;
            ConfigureTile(tile, node);
            Canvas.SetZIndex(tile, node.Depth);

            if (isNew && entrance)
            {
                var delay = Math.Min(created * Math.Max(0, EntranceStagger.TotalMilliseconds), MaxEntranceDelay);
                tile.BeginEntrance(TimeSpan.FromMilliseconds(delay));
                created++;
            }
        }

        List<TreemapChartItem> stale = [];

        foreach (var item in _tiles.Keys)
        {
            if (!used.Contains(item))
            {
                stale.Add(item);
            }
        }

        foreach (var item in stale)
        {
            RemoveTile(item);
        }

        _panel.Root = root;
        IsEmpty = root.Children!.Sum(node => node.Value) <= 0;

        ApplyHighlight();
        UpdateBreadcrumb();
        UpdateBreadcrumbState();
        UpdateDataState(true);
    }

    private static object GetGroupKey(TreemapChartItem item)
    {
        return item.Group ?? item;
    }

    private Dictionary<TreemapChartItem, int> BuildPalette(List<TreemapChartItem> top)
    {
        Dictionary<TreemapChartItem, int> palette = [];
        Dictionary<object, TreemapChartLegendEntry> lookup = [];
        List<TreemapChartLegendEntry> entries = [];

        foreach (var item in top)
        {
            var key = GetGroupKey(item);

            if (!lookup.TryGetValue(key, out var entry))
            {
                var index = entries.Count;
                var label = item.Group is not null ? item.Group.ToString() : item.Label;
                var fill = item.Group is null && item.Fill is not null ? item.Fill : ResolvePaletteBrush(index);

                entry = new TreemapChartLegendEntry(key, label, index, fill, IsGroupVisible(key));
                lookup[key] = entry;
                entries.Add(entry);
            }

            entry.Value += item.TotalValue;
            palette[item] = entry.PaletteIndex;
        }

        UpdateLegendEntries(entries);
        return palette;
    }

    private void UpdateLegendEntries(List<TreemapChartLegendEntry> entries)
    {
        var changed = entries.Count != LegendEntries.Count;

        for (var i = 0; !changed && i < entries.Count; i++)
        {
            changed = !entries[i].IsEquivalentTo(LegendEntries[i]);
        }

        if (!changed)
        {
            return;
        }

        LegendEntries = entries;
        LegendEntriesChanged?.Invoke(this, EventArgs.Empty);
    }

    private Brush? ResolvePaletteBrush(int paletteIndex)
    {
        if (PaletteMode != TreemapChartPaletteMode.Custom || Palette is not IList<Brush> palette || palette.Count == 0)
        {
            return null;
        }

        var index = ((paletteIndex % palette.Count) + palette.Count) % palette.Count;
        return palette[index];
    }

    private Brush? ResolveTileFill(TreemapChartItem item, int paletteIndex, bool metric)
    {
        if (item.Fill is not null)
        {
            return item.Fill;
        }

        return metric ? null : ResolvePaletteBrush(paletteIndex);
    }

    private void UpdateDataState(bool useTransitions)
    {
        var state = IsLoading ? "Loading" : IsEmpty ? "Empty" : "Ready";
        VisualStateManager.GoToState(this, state, useTransitions);
    }

    private List<TreemapChartItem> GetTopLevelItems()
    {
        List<TreemapChartItem> result = [];
        var source = ItemsSource as IEnumerable ?? Items;

        foreach (var element in source)
        {
            if (element is TreemapChartItem item)
            {
                result.Add(item);
            }
        }

        return result;
    }

    private static void CollectItems(IEnumerable<TreemapChartItem> items, HashSet<TreemapChartItem> result)
    {
        foreach (var item in items)
        {
            if (result.Add(item) && item.HasChildren)
            {
                CollectItems(item.Children, result);
            }
        }
    }

    private static List<TreemapChartItem>? FindPath(IEnumerable<TreemapChartItem> items, TreemapChartItem target)
    {
        foreach (var item in items)
        {
            if (ReferenceEquals(item, target))
            {
                return [item];
            }

            if (item.HasChildren)
            {
                var path = FindPath(item.Children, target);

                if (path is not null)
                {
                    path.Insert(0, item);
                    return path;
                }
            }
        }

        return null;
    }

    private void UpdateColorRange(HashSet<TreemapChartItem> all)
    {
        var min = double.PositiveInfinity;
        var max = double.NegativeInfinity;

        foreach (var item in all)
        {
            if (item.ColorValue is double value && double.IsFinite(value))
            {
                min = Math.Min(min, value);
                max = Math.Max(max, value);
            }
        }

        if (min > max)
        {
            min = 0;
            max = 0;
        }

        if (double.IsFinite(ColorMinimum))
        {
            min = ColorMinimum;
        }

        if (double.IsFinite(ColorMaximum))
        {
            max = ColorMaximum;
        }

        if (ColorScale == TreemapChartColorScale.Diverging)
        {
            var midpoint = double.IsFinite(ColorMidpoint) ? ColorMidpoint : 0;
            var extent = Math.Max(Math.Abs(min - midpoint), Math.Abs(max - midpoint));
            min = midpoint - extent;
            max = midpoint + extent;
        }

        _colorMinimum = min;
        _colorMaximum = max;
        EffectiveColorMinimum = min;
        EffectiveColorMaximum = max;
    }

    private int GetMetricStep(double value)
    {
        var range = _colorMaximum - _colorMinimum;

        if (range <= 0)
        {
            return (TreemapChartTile.MetricStepCount + 1) / 2;
        }

        var position = Math.Clamp((value - _colorMinimum) / range, 0, 1);
        var step = (int)Math.Floor(position * TreemapChartTile.MetricStepCount) + 1;
        return Math.Min(step, TreemapChartTile.MetricStepCount);
    }

    private TreemapChartNode BuildTree(List<TreemapChartItem> top, Dictionary<TreemapChartItem, int> palette)
    {
        var level = top.Where(item => IsGroupVisible(GetGroupKey(item)));
        var map = palette;
        int? inherited = null;

        if (_path.Count > 0)
        {
            level = _path[^1].Children;
            map = null;
            inherited = palette.TryGetValue(_path[0], out var rootIndex) ? rootIndex : 0;
        }

        var root = new TreemapChartNode
        {
            Depth = -1,
            Children = BuildLevel(level, 0, inherited, map)
        };

        double total = 0;

        foreach (var node in root.Children!)
        {
            total += node.Value;
        }

        AssignShares(root, total, 0, null);
        return root;
    }

    private static void AssignShares(TreemapChartNode parent, double viewTotal, double scopeTotal, string? scopeLabel)
    {
        if (parent.Children is null)
        {
            return;
        }

        foreach (var node in parent.Children)
        {
            if (!node.IsVirtual)
            {
                node.Percent = viewTotal > 0 ? node.Value / viewTotal : double.NaN;

                if (scopeLabel is not null && scopeTotal > 0)
                {
                    node.GroupPercent = node.Value / scopeTotal;
                    node.GroupLabel = scopeLabel;
                }
            }

            AssignShares(node, viewTotal, node.Value, node.Label);
        }
    }

    private List<TreemapChartNode> BuildLevel(IEnumerable<TreemapChartItem> items, int depth, int? inheritedPalette, Dictionary<TreemapChartItem, int>? map)
    {
        List<TreemapChartNode> nodes = [];
        var order = 0;

        foreach (var item in items)
        {
            var paletteIndex = inheritedPalette ?? 0;

            if (inheritedPalette is null && map is not null)
            {
                map.TryGetValue(item, out paletteIndex);
            }

            var node = new TreemapChartNode
            {
                Item = item,
                Label = item.Label,
                Value = item.TotalValue,
                ColorValue = ResolveColorValue(item),
                PaletteIndex = paletteIndex,
                Order = order++,
                Depth = depth
            };

            if (item.HasChildren)
            {
                node.CanDrillDown = true;

                if (depth + 1 < Math.Max(1, MaxVisibleDepth))
                {
                    node.IsGroup = true;
                    node.Children = BuildLevel(item.Children, depth + 1, paletteIndex, null);
                }
            }

            nodes.Add(node);
        }

        return GroupAndSort(nodes);
    }

    private static double? ResolveColorValue(TreemapChartItem item)
    {
        if (item.ColorValue is double own && double.IsFinite(own))
        {
            return own;
        }

        if (!item.HasChildren)
        {
            return null;
        }

        double weighted = 0;
        double weight = 0;

        foreach (var child in item.Children)
        {
            var childValue = ResolveColorValue(child);
            var childWeight = child.TotalValue;

            if (childValue is null || childWeight <= 0)
            {
                continue;
            }

            weighted += childValue.Value * childWeight;
            weight += childWeight;
        }

        return weight > 0 ? weighted / weight : null;
    }

    private List<TreemapChartNode> GroupAndSort(List<TreemapChartNode> nodes)
    {
        List<TreemapChartNode> result = [];
        Dictionary<object, TreemapChartNode> clusters = [];

        foreach (var node in nodes)
        {
            if (node.Item?.Group is object key)
            {
                if (!clusters.TryGetValue(key, out var cluster))
                {
                    cluster = new TreemapChartNode
                    {
                        IsVirtual = true,
                        GroupKey = key,
                        Label = key.ToString(),
                        PaletteIndex = node.PaletteIndex,
                        Order = node.Order,
                        Depth = node.Depth,
                        Children = []
                    };

                    clusters[key] = cluster;
                    result.Add(cluster);
                }

                cluster.Children!.Add(node);
                cluster.Value += node.Value;
            }
            else
            {
                result.Add(node);
            }
        }

        foreach (var cluster in clusters.Values)
        {
            cluster.Children!.Sort(CompareNodes);
        }

        result.Sort(CompareNodes);
        return result;
    }

    private int CompareNodes(TreemapChartNode left, TreemapChartNode right)
    {
        var result = 0;

        switch (SortMode)
        {
            case TreemapChartSortMode.ByValue:
                result = right.Value.CompareTo(left.Value);
                break;
            case TreemapChartSortMode.ByLabel:
                result = string.Compare(left.Label, right.Label, StringComparison.CurrentCultureIgnoreCase);
                break;
        }

        return result != 0 ? result : left.Order.CompareTo(right.Order);
    }

    private static void CollectTileNodes(TreemapChartNode parent, List<TreemapChartNode> result)
    {
        if (parent.Children is null)
        {
            return;
        }

        foreach (var node in parent.Children)
        {
            if (!node.IsVirtual)
            {
                result.Add(node);
            }

            CollectTileNodes(node, result);
        }
    }

    private TreemapChartTile GetOrCreateTile(TreemapChartItem item, out bool isNew)
    {
        if (_tiles.TryGetValue(item, out var tile))
        {
            isNew = false;
            return tile;
        }

        isNew = true;
        tile = new TreemapChartTile();
        AttachTile(tile);
        _tiles[item] = tile;
        _panel!.Children.Add(tile);
        return tile;
    }

    private void RemoveTile(TreemapChartItem item)
    {
        if (!_tiles.TryGetValue(item, out var tile))
        {
            return;
        }

        DetachTile(tile);
        _panel?.Children.Remove(tile);
        _tiles.Remove(item);
    }

    private void AttachTile(TreemapChartTile tile)
    {
        tile.Click += OnTileClick;
        tile.DoubleClick += OnTileDoubleClick;
        tile.ContextRequested += OnTileContextRequested;
    }

    private void DetachTile(TreemapChartTile tile)
    {
        tile.Click -= OnTileClick;
        tile.DoubleClick -= OnTileDoubleClick;
        tile.ContextRequested -= OnTileContextRequested;
    }

    private void ResetTiles()
    {
        foreach (var tile in _tiles.Values)
        {
            DetachTile(tile);
            _panel?.Children.Remove(tile);
        }

        _tiles.Clear();
    }

    private void ConfigureTile(TreemapChartTile tile, TreemapChartNode node)
    {
        var item = node.Item!;
        var metric = ColorMode == TreemapChartColorMode.Metric && node.ColorValue.HasValue;

        tile.Item = item;
        tile.Label = node.Label;
        tile.Value = node.Value;
        tile.Group = item.Group;
        tile.Fill = ResolveTileFill(item, node.PaletteIndex, metric);
        tile.CornerRadius = ItemCornerRadius;
        tile.PaletteIndex = node.PaletteIndex;

        if (tile.PaletteMode != PaletteMode)
        {
            tile.PaletteMode = PaletteMode;
        }

        tile.IsGroup = node.IsGroup;
        tile.CanDrillDown = node.CanDrillDown && IsDrillDownEnabled;
        tile.ShowValue = ShowValues;
        tile.ShowHeader = ShowGroupHeaders;
        tile.ValueFormat = ValueFormat;
        tile.ColorValueFormat = ColorValueFormat;
        tile.ShowColorValue = ShowColorValues;
        tile.ShowPercent = ShowPercent;
        tile.PercentFormat = PercentFormat;
        tile.Percent = node.Percent;
        tile.GroupPercent = node.GroupPercent;
        tile.GroupLabel = node.GroupLabel;
        tile.HeaderHeight = ShowGroupHeaders ? GroupHeaderHeight : 0;
        tile.ColorScale = ColorScale;
        tile.ColorValue = metric ? node.ColorValue!.Value : double.NaN;
        tile.MetricStep = metric ? GetMetricStep(node.ColorValue!.Value) : 0;
        tile.IsSelected = _selectionSet.Contains(item);

        if (ToolTipTemplate is not null)
        {
            tile.ToolTipTemplate = ToolTipTemplate;
        }
        else
        {
            tile.ClearValue(TreemapChartTile.ToolTipTemplateProperty);
        }

        if (ItemTemplate is not null)
        {
            tile.ItemTemplate = ItemTemplate;
        }
        else
        {
            tile.ClearValue(TreemapChartTile.ItemTemplateProperty);
        }
    }

    private void UpdateBreadcrumb()
    {
        if (_breadcrumbBar is null)
        {
            return;
        }

        List<string> labels = [RootLabel];

        foreach (var item in _path)
        {
            labels.Add(item.Label ?? string.Empty);
        }

        if (_breadcrumbLabels is not null && _breadcrumbLabels.SequenceEqual(labels))
        {
            return;
        }

        _breadcrumbLabels = labels;
        _breadcrumbBar.ItemsSource = labels;
    }

    private void UpdateBreadcrumbState()
    {
        if (_breadcrumbBar is null)
        {
            return;
        }

        var visible = ShowBreadcrumb && IsDrillDownEnabled && (_hasHierarchy || _path.Count > 0);
        var wasVisible = _breadcrumbBar.Visibility == Visibility.Visible;

        _breadcrumbBar.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;

        if (visible && !wasVisible)
        {
            _breadcrumbLabels = null;
            _breadcrumbBar.ItemsSource = null;
            UpdateBreadcrumb();
        }
    }
}
