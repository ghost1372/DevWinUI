using System.Collections;
using System.Collections.Specialized;
using System.Globalization;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Input;

namespace DevWinUI;

public sealed partial class MultiSelectComboBox : Control
{
    private const string ButtonPartName = "PART_Button";
    private const string ChipGroupPartName = "PART_ChipGroup";
    private const string PlaceholderPartName = "PART_PlaceholderBlock";
    private const string ClearButtonPartName = "PART_ClearButton";

    private const double MinDropDownWidth = 260;
    private const double MaxDropDownWidth = 800;
    private const double ChipMaxTextWidth = 140;

    private readonly ObservableCollection<MultiSelectComboBoxOption> _rows = [];
    private readonly HashSet<object> _collapsed = [];
    private Dictionary<object, Chip> _chips = [];
    private List<MultiSelectComboBoxOption> _roots = [];
    private List<object> _leaves = [];
    private HashSet<object> _draft = [];
    private INotifyCollectionChanged? _observed;
    private Button? _button;
    private Button? _clearButton;
    private ChipGroup? _chipGroup;
    private Chip? _overflowChip;
    private TextBlock? _placeholderBlock;
    private Flyout? _flyout;
    private MultiSelectComboBoxDropDown? _dropDown;

    public MultiSelectComboBox()
    {
        DefaultStyleKey = typeof(MultiSelectComboBox);

        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        IsEnabledChanged += OnIsEnabledChanged;
    }

    public IReadOnlyList<object> SelectedItems { get; private set; } = [];

    public bool IsDropDownOpen { get; private set; }

    public event SelectionChangedEventHandler? SelectionChanged;

    public event EventHandler? DropDownOpened;

    public event EventHandler? DropDownClosed;

    public event EventHandler<MultiSelectComboBoxChipRemovingEventArgs>? ChipRemoving;

    public event EventHandler<string>? SearchTextChanged;

    public event EventHandler? Applied;

    public event EventHandler<MultiSelectComboBoxItemExpandedEventArgs>? ItemExpandedChanged;

    public object? ItemsSource
    {
        get { return GetValue(ItemsSourceProperty); }
        set { SetValue(ItemsSourceProperty, value); }
    }

    public static readonly DependencyProperty ItemsSourceProperty =
        DependencyProperty.Register(nameof(ItemsSource), typeof(object), typeof(MultiSelectComboBox), new PropertyMetadata(null, OnItemsSourceChanged));

    public Func<object, string?>? DisplayMemberSelector
    {
        get;
        set
        {
            field = value;
            ReloadItems();
        }
    }

    public Func<object, IEnumerable?>? ChildrenSelector
    {
        get;
        set
        {
            field = value;
            ReloadItems();
        }
    }

    public Func<object, object?>? CountSelector
    {
        get;
        set
        {
            field = value;
            ReloadItems();
        }
    }

    public void SelectItems(IEnumerable<object> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        var nodes = AllOptions().ToDictionary(o => o.Item);
        Commit(items.SelectMany(i => nodes.TryGetValue(i, out var node)
            ? node.Leaves
            : Enumerable.Empty<object>()));
    }

    public void SelectAll()
    {
        Commit(_leaves);
    }

    public void ClearSelection()
    {
        Commit([]);
    }

    public void InvertSelection()
    {
        Commit(_leaves.Except(SelectedItems));
    }

    public void ExpandAll()
    {
        _collapsed.Clear();
        Refresh();
    }

    public void CollapseAll()
    {
        _collapsed.UnionWith(AllOptions().Where(o => o.Children.Count > 0).Select(o => o.Item));
        Refresh();
    }

    public void OpenDropDown()
    {
        if (_button is not null && _flyout is not null && IsLoaded && IsEnabled && !IsDropDownOpen)
        {
            _flyout.ShowAt(_button);
        }
    }

    public void CloseDropDown()
    {
        _flyout?.Hide();
    }

    /// <summary>True if the item is selected. A parent needs all its leaves selected.</summary>
    public bool IsSelected(object item)
    {
        return FindOption(item) is { } option && option.Leaves.All(SelectedItems.Contains);
    }

    /// <summary>Adds an item to the selection. Returns false if it is not in ItemsSource.</summary>
    public bool SelectItem(object item)
    {
        if (FindOption(item) is not { } option)
        {
            return false;
        }

        Commit(SelectedItems.Concat(option.Leaves));
        return true;
    }

    /// <summary>Removes an item from the selection. Returns false if it is not in ItemsSource.</summary>
    public bool DeselectItem(object item)
    {
        if (FindOption(item) is not { } option)
        {
            return false;
        }

        Commit(SelectedItems.Except(option.Leaves));
        return true;
    }

    /// <summary>Selects or deselects an item. Returns false if it is not in ItemsSource.</summary>
    public bool ToggleItem(object item)
    {
        return IsSelected(item) ? DeselectItem(item) : SelectItem(item);
    }

    /// <summary>The selected items' display text, joined with a separator. If null, SelectedItemsSeparator is used.</summary>
    public string GetSelectedText(string? separator = null)
    {
        return string.Join(separator ?? SelectedItemsSeparator, SelectedItems.Select(GetText));
    }

    /// <summary>Expands or collapses a parent. Returns false if the item has no children.</summary>
    public bool SetItemExpanded(object item, bool expanded)
    {
        if (FindOption(item) is not { Children.Count: > 0 } option)
        {
            return false;
        }

        SetExpanded(option, expanded);
        return true;
    }

    /// <summary>Re-reads the items. Call it after changing a child collection or an item's text.</summary>
    public void RefreshItems()
    {
        ReloadItems();
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        DetachParts();

        _button = GetTemplateChild(ButtonPartName) as Button;
        _chipGroup = GetTemplateChild(ChipGroupPartName) as ChipGroup;
        _placeholderBlock = GetTemplateChild(PlaceholderPartName) as TextBlock;
        _clearButton = GetTemplateChild(ClearButtonPartName) as Button;

        _clearButton?.Click += OnBoxClearClick;

        if (_chipGroup is not null)
        {
            _chipGroup.ChipRemoveRequested += OnChipRemoveRequested;
            _chipGroup.Tapped += OnChipGroupTapped;
            _chipGroup.PointerEntered += OnChipGroupPointerEntered;
            _chipGroup.PointerExited += OnChipGroupPointerExited;
            _chipGroup.PointerPressed += OnChipGroupPointerPressed;
            _chipGroup.PointerReleased += OnChipGroupPointerReleased;
        }

        if (_button?.Flyout is Flyout flyout)
        {
            _flyout = flyout;
            _flyout.Opened += OnFlyoutOpened;
            _flyout.Closed += OnFlyoutClosed;

            _dropDown = flyout.Content as MultiSelectComboBoxDropDown;
            if (_dropDown is not null)
            {
                _dropDown.ItemInvoked += OnDropDownItemInvoked;
                _dropDown.SearchTextChanged += OnDropDownSearchTextChanged;
                _dropDown.SelectAllInvoked += OnDropDownSelectAllInvoked;
                _dropDown.ClearInvoked += OnDropDownClearInvoked;
                _dropDown.ApplyInvoked += OnDropDownApplyInvoked;
            }
        }

        Refresh();
    }

    private void DetachParts()
    {
        _clearButton?.Click -= OnBoxClearClick;

        if (_chipGroup is not null)
        {
            _chipGroup.ChipRemoveRequested -= OnChipRemoveRequested;
            _chipGroup.Tapped -= OnChipGroupTapped;
            _chipGroup.PointerEntered -= OnChipGroupPointerEntered;
            _chipGroup.PointerExited -= OnChipGroupPointerExited;
            _chipGroup.PointerPressed -= OnChipGroupPointerPressed;
            _chipGroup.PointerReleased -= OnChipGroupPointerReleased;
        }

        if (_flyout is not null)
        {
            _flyout.Opened -= OnFlyoutOpened;
            _flyout.Closed -= OnFlyoutClosed;
        }

        if (_dropDown is not null)
        {
            _dropDown.ItemInvoked -= OnDropDownItemInvoked;
            _dropDown.SearchTextChanged -= OnDropDownSearchTextChanged;
            _dropDown.SelectAllInvoked -= OnDropDownSelectAllInvoked;
            _dropDown.ClearInvoked -= OnDropDownClearInvoked;
            _dropDown.ApplyInvoked -= OnDropDownApplyInvoked;
        }

        _button = null;
        _chipGroup = null;
        _overflowChip = null;
        _chips = [];
        _placeholderBlock = null;
        _clearButton = null;
        _flyout = null;
        _dropDown = null;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Observe();
        ReloadItems();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        // When an element is moved in the tree, Unloaded can arrive after the new Loaded.
        if (!IsLoaded)
        {
            StopObserving();
        }
    }

    private void OnIsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        UpdateVisualStates();
    }

    // A long-lived collection must not keep this control alive, hence the unsubscribe on unload.
    private void Observe()
    {
        StopObserving();
        _observed = ItemsSource as INotifyCollectionChanged;
        _observed?.CollectionChanged += OnSourceChanged;
    }

    private void StopObserving()
    {
        _observed?.CollectionChanged -= OnSourceChanged;
        _observed = null;
    }

    private void OnSourceChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        ReloadItems();
    }

    private void ReloadItems()
    {
        var visited = new HashSet<object>();
        _roots = BuildOptions(ItemsSource as IEnumerable, 0, visited);
        _leaves = [.. _roots.SelectMany(r => r.Leaves)];

        var draft = _draft;
        Commit(SelectedItems);

        if (IsPending)
        {
            _draft = [.. _leaves.Where(draft.Contains)];
            Refresh();
        }
    }

    private List<MultiSelectComboBoxOption> BuildOptions(IEnumerable? source, int level, HashSet<object> visited)
    {
        var result = new List<MultiSelectComboBoxOption>();
        if (source is null)
        {
            return result;
        }

        foreach (var item in source.Cast<object?>().OfType<object>())
        {
            if (!visited.Add(item))
            {
                continue;
            }

            var text = GetText(item);
            var option = new MultiSelectComboBoxOption(item, text, CountSelector?.Invoke(item), level, SetExpanded);

            if (ChildrenSelector?.Invoke(item) is { } children and not string)
            {
                option.Children.AddRange(BuildOptions(children, level + 1, visited));
            }

            if (option.Children.Count == 0)
            {
                option.Leaves.Add(item);
            }
            else
            {
                option.Leaves.AddRange(option.Children.SelectMany(c => c.Leaves));
            }

            result.Add(option);
        }

        return result;
    }

    private string GetText(object item)
    {
        return DisplayMemberSelector?.Invoke(item) ?? item.ToString() ?? string.Empty;
    }

    private IEnumerable<MultiSelectComboBoxOption> AllOptions()
    {
        var stack = new Stack<MultiSelectComboBoxOption>(_roots);
        while (stack.Count > 0)
        {
            var option = stack.Pop();
            yield return option;
            foreach (var child in option.Children)
            {
                stack.Push(child);
            }
        }
    }

    private MultiSelectComboBoxOption? FindOption(object item)
    {
        return AllOptions().FirstOrDefault(o => Equals(o.Item, item));
    }

    private bool IsPending
    {
        get { return ShowApplyButton && IsDropDownOpen; }
    }

    private HashSet<object> WorkingSet()
    {
        return IsPending ? [.. _draft] : [.. SelectedItems];
    }

    private void ChangeFromDropDown(HashSet<object> wanted)
    {
        if (IsPending)
        {
            _draft = wanted;
            Refresh();
        }
        else
        {
            Commit(wanted);
        }
    }

    private void Commit(IEnumerable<object> wanted)
    {
        var set = new HashSet<object>(wanted);
        var next = _leaves.Where(set.Contains).ToArray();

        var added = next.Except(SelectedItems).ToList();
        var removed = SelectedItems.Except(next).ToList();

        SelectedItems = Array.AsReadOnly(next);
        _draft = [.. next];
        Refresh();

        if (added.Count > 0 || removed.Count > 0)
        {
            SelectionChanged?.Invoke(this, new SelectionChangedEventArgs(removed, added));
        }
    }

    private void Refresh()
    {
        var working = WorkingSet();
        var query = (_dropDown?.SearchText ?? string.Empty).Trim();
        var filtering = query.Length > 0;

        RefreshRows(working, query, filtering);
        RefreshDropDown(working, filtering);
        RefreshClosedState();
    }

    private void RefreshRows(HashSet<object> working, string query, bool filtering)
    {
        var visible = new List<MultiSelectComboBoxOption>();

        foreach (var root in _roots)
        {
            Match(root, query, false);
        }

        foreach (var root in _roots)
        {
            Collect(root);
        }

        // Updating in place keeps the scroll position when expanding or ticking.
        var keep = new HashSet<MultiSelectComboBoxOption>(visible);
        for (var i = _rows.Count - 1; i >= 0; i--)
        {
            if (!keep.Contains(_rows[i]))
            {
                _rows.RemoveAt(i);
            }
        }

        for (var i = 0; i < visible.Count; i++)
        {
            if (i >= _rows.Count || !ReferenceEquals(_rows[i], visible[i]))
            {
                _rows.Insert(i, visible[i]);
            }
        }

        void Collect(MultiSelectComboBoxOption option)
        {
            if (!option.IsMatch)
            {
                return;
            }

            var count = option.Leaves.Count(working.Contains);
            var state = count == 0 ? false : count == option.Leaves.Count ? true : (bool?)null;
            var expanded = filtering || !_collapsed.Contains(option.Item);

            var label = option.Count is null ? option.Text : Format(ItemCountFormat, option.Text, option.Count);
            var stateFormat = state switch
            {
                true => SelectedItemFormat,
                false => UnselectedItemFormat,
                _ => PartlySelectedItemFormat,
            };
            var strings = new MultiSelectOptionStrings(
                label,
                Format(stateFormat, label),
                Format(expanded ? CollapseItemFormat : ExpandItemFormat, option.Text));

            option.Update(strings, state, expanded, !filtering, SelectionVisual);
            visible.Add(option);

            if (expanded)
            {
                foreach (var child in option.Children)
                {
                    Collect(child);
                }
            }
        }
    }

    // A row is shown if it, an ancestor or a descendant matches the search.
    private static bool Match(MultiSelectComboBoxOption option, string query, bool ancestorMatches)
    {
        var self = ancestorMatches || query.Length == 0 ||
                    option.Text.Contains(query, StringComparison.CurrentCultureIgnoreCase);

        var childMatches = false;
        foreach (var child in option.Children)
        {
            childMatches |= Match(child, query, self);
        }

        option.IsMatch = self || childMatches;
        option.ScopeLeaves.Clear();

        if (option.Children.Count > 0)
        {
            option.ScopeLeaves.AddRange(option.Children.SelectMany(c => c.ScopeLeaves));
        }
        else if (option.IsMatch)
        {
            option.ScopeLeaves.Add(option.Item);
        }

        return option.IsMatch;
    }

    private void RefreshDropDown(HashSet<object> working, bool filtering)
    {
        if (_dropDown is null)
        {
            return;
        }

        var scope = _roots.SelectMany(r => r.ScopeLeaves).ToList();
        var scopeSelected = scope.Count(working.Contains);

        _dropDown.Update(new MultiSelectDropDownState(
            Items: _rows,
            ShowSearchBox: ShowSearchBox,
            ShowSelectAll: ShowSelectAll,
            SelectAllText: Format(SelectAllFormat, filtering ? SelectAllResultsText : SelectAllText, scope.Count),
            SelectAllState: scopeSelected == 0 ? false : scopeSelected == scope.Count ? true : (bool?)null,
            IsSelectAllEnabled: scope.Count > 0,
            ShowNoMatches: filtering && _rows.Count == 0,
            CountText: _leaves.Count > 0 ? Format(CountFormat, working.Count, _leaves.Count) : NoItemsText ?? string.Empty,
            IsClearEnabled: working.Count > 0,
            ShowApplyButton: ShowApplyButton));
    }

    private void RefreshClosedState()
    {
        var n = SelectedItems.Count;
        var compact = IsCompact;
        var placeholder = PlaceholderText ?? string.Empty;
        var joined = GetSelectedText();

        _placeholderBlock?.Text = compact && n > 0 ? Format(CompactPlaceholderFormat, placeholder, n) : placeholder;

        if (_chipGroup is not null)
        {
            SyncChips(_chipGroup, compact ? [] : BuildChips());
        }

        if (_button is not null)
        {
            ToolTipService.SetToolTip(_button, n == 0 ? null : joined);

            var header = Header ?? string.Empty;
            var label = header.Length > 0 ? header : placeholder;
            AutomationProperties.SetName(_button, n == 0 ? label : Format(SelectionAutomationFormat, label, joined));
        }

        UpdateVisualStates();
    }

    private static string Format(string? format, params object?[] args)
    {
        return string.IsNullOrEmpty(format) ? string.Empty : string.Format(CultureInfo.CurrentCulture, format, args);
    }

    // One chip per top-level item; a parent's chip counts its selected leaves.
    private List<Chip> BuildChips()
    {
        var selected = new HashSet<object>(SelectedItems);
        var entries = new List<(MultiSelectComboBoxOption Root, List<object> Items)>();

        foreach (var root in _roots)
        {
            var items = root.Leaves.Where(selected.Contains).ToList();
            if (items.Count > 0)
            {
                entries.Add((root, items));
            }
        }

        var max = Math.Max(0, MaxVisibleChips);
        var chips = new List<Chip>();
        var next = new Dictionary<object, Chip>();

        if (entries.Count > max && OverflowStyle == MultiSelectComboBoxOverflowStyle.Summary)
        {
            chips.Add(GetOverflowChip(Format(SummaryChipFormat, SelectedItems.Count)));
        }
        else
        {
            foreach (var (root, items) in entries.Take(max))
            {
                if (!_chips.TryGetValue(root.Item, out var chip))
                {
                    chip = new Chip { MaxTextWidth = ChipMaxTextWidth };
                }

                chip.Text = root.Text;
                chip.Badge = root.Children.Count > 0 ? items.Count.ToString(CultureInfo.CurrentCulture) : string.Empty;
                chip.RemoveButtonAutomationNameFormat = RemoveChipFormat;
                chip.Tag = items;

                next[root.Item] = chip;
                chips.Add(chip);
            }

            if (entries.Count > max)
            {
                chips.Add(GetOverflowChip(Format(OverflowChipFormat, entries.Count - max)));
            }
        }

        _chips = next;
        return chips;
    }

    private Chip GetOverflowChip(string text)
    {
        _overflowChip ??= new Chip { IsRemovable = false };
        _overflowChip.Text = text;
        _overflowChip.Kind = OverflowStyle switch
        {
            MultiSelectComboBoxOverflowStyle.Stacked => ChipKind.Stacked,
            MultiSelectComboBoxOverflowStyle.Solid => ChipKind.Solid,
            MultiSelectComboBoxOverflowStyle.Light => ChipKind.Light,
            MultiSelectComboBoxOverflowStyle.Fade => ChipKind.Fade,
            _ => ChipKind.Accent,
        };

        return _overflowChip;
    }

    // Updated in place so chips that stay keep their animation state and focus.
    private static void SyncChips(ChipGroup group, List<Chip> chips)
    {
        var items = group.Items;
        var wanted = new HashSet<Chip>(chips);

        for (var i = items.Count - 1; i >= 0; i--)
        {
            if (items[i] is not Chip chip || !wanted.Contains(chip))
            {
                items.RemoveAt(i);
            }
        }

        for (var i = 0; i < chips.Count; i++)
        {
            if (i < items.Count && ReferenceEquals(items[i], chips[i]))
            {
                continue;
            }

            var existing = items.IndexOf(chips[i]);
            if (existing >= 0)
            {
                items.RemoveAt(existing);
            }

            items.Insert(i, chips[i]);
        }
    }

    private void UpdateVisualStates()
    {
        var n = SelectedItems.Count;
        var compact = IsCompact;

        VisualStateManager.GoToState(this, IsEnabled ? "Normal" : "Disabled", false);
        VisualStateManager.GoToState(this, string.IsNullOrEmpty(Header) ? "HeaderCollapsed" : "HeaderVisible", false);
        VisualStateManager.GoToState(this, string.IsNullOrEmpty(Description) ? "DescriptionCollapsed" : "DescriptionVisible", false);
        VisualStateManager.GoToState(this, compact ? "Compact" : "Standard", false);
        VisualStateManager.GoToState(this, compact || n == 0 ? "PlaceholderVisible" : "PlaceholderCollapsed", false);
        VisualStateManager.GoToState(this, !compact && n > 0 ? "ChipsVisible" : "ChipsCollapsed", false);
        VisualStateManager.GoToState(this, !compact && ShowClearButton && n > 0 ? "ClearButtonVisible" : "ClearButtonCollapsed", false);
        VisualStateManager.GoToState(this, IsDropDownOpen ? "Open" : "Closed", false);
    }

    private void SetExpanded(MultiSelectComboBoxOption option, bool expanded)
    {
        var changed = expanded ? _collapsed.Remove(option.Item) : _collapsed.Add(option.Item);
        if (!changed)
        {
            return;
        }

        Refresh();
        ItemExpandedChanged?.Invoke(this, new MultiSelectComboBoxItemExpandedEventArgs(option.Item, expanded));
    }

    private void OnChipRemoveRequested(object? sender, ChipRemoveRequestedEventArgs e)
    {
        if (e.Chip.Tag is not IReadOnlyList<object> items)
        {
            return;
        }

        var args = new MultiSelectComboBoxChipRemovingEventArgs(e.Chip.Text, items);
        ChipRemoving?.Invoke(this, args);
        if (args.Cancel)
        {
            return;
        }

        Commit(SelectedItems.Except(items));

        // The chip group restores focus to a neighbouring chip, but nothing is left to take it when the last chip goes.
        if (SelectedItems.Count == 0)
        {
            _button?.Focus(FocusState.Programmatic);
        }
    }

    // Chips sit above the button, so clicks on them and on the empty space around them are forwarded to it.
    private void OnChipGroupTapped(object sender, TappedRoutedEventArgs e)
    {
        if (IsFromButton(e.OriginalSource))
        {
            return;
        }

        e.Handled = true;
        _button?.Focus(FocusState.Pointer);
        OpenDropDown();
    }

    private void OnChipGroupPointerEntered(object sender, PointerRoutedEventArgs e)
    {
        GoToButtonState("PointerOver");
    }

    private void OnChipGroupPointerExited(object sender, PointerRoutedEventArgs e)
    {
        GoToButtonState("Normal");
    }

    private void OnChipGroupPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        GoToButtonState("Pressed");
    }

    private void OnChipGroupPointerReleased(object sender, PointerRoutedEventArgs e)
    {
        GoToButtonState("PointerOver");
    }

    private void GoToButtonState(string state)
    {
        if (_button is { IsEnabled: true })
        {
            VisualStateManager.GoToState(_button, state, false);
        }
    }

    private bool IsFromButton(object source)
    {
        var current = source as DependencyObject;
        while (current is not null && !ReferenceEquals(current, _chipGroup))
        {
            if (current is Button)
            {
                return true;
            }

            current = VisualTreeHelper.GetParent(current);
        }

        return false;
    }

    private void OnBoxClearClick(object sender, RoutedEventArgs e)
    {
        _button?.Focus(FocusState.Programmatic);
        ClearSelection();
    }

    private void OnDropDownItemInvoked(MultiSelectComboBoxOption option)
    {
        var working = WorkingSet();
        if (option.ScopeLeaves.All(working.Contains))
        {
            working.ExceptWith(option.ScopeLeaves);
        }
        else
        {
            working.UnionWith(option.ScopeLeaves);
        }

        ChangeFromDropDown(working);
    }

    private void OnDropDownSearchTextChanged(object? sender, string text)
    {
        Refresh();
        SearchTextChanged?.Invoke(this, text);
    }

    private void OnDropDownSelectAllInvoked(object? sender, EventArgs e)
    {
        var scope = _roots.SelectMany(r => r.ScopeLeaves).ToList();
        var working = WorkingSet();

        if (scope.All(working.Contains))
        {
            working.ExceptWith(scope);
        }
        else
        {
            working.UnionWith(scope);
        }

        ChangeFromDropDown(working);
    }

    private void OnDropDownClearInvoked(object? sender, EventArgs e)
    {
        ChangeFromDropDown([]);
    }

    private void OnDropDownApplyInvoked(object? sender, EventArgs e)
    {
        Commit(_draft);
        _flyout?.Hide();
        Applied?.Invoke(this, EventArgs.Empty);
    }

    private void OnFlyoutOpened(object? sender, object e)
    {
        IsDropDownOpen = true;
        _draft = [.. SelectedItems];

        if (_dropDown is not null && _button is not null)
        {
            _dropDown.Width = Math.Clamp(_button.ActualWidth - 2, MinDropDownWidth, MaxDropDownWidth);
        }

        Refresh();

        if (ShowSearchBox)
        {
            _dropDown?.FocusSearch();
        }

        DropDownOpened?.Invoke(this, EventArgs.Empty);
    }

    private void OnFlyoutClosed(object? sender, object e)
    {
        IsDropDownOpen = false;

        _dropDown?.SearchText = string.Empty;

        Refresh();
        DropDownClosed?.Invoke(this, EventArgs.Empty);
    }
}
