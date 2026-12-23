using System.Collections;

namespace DevWinUI;

public partial class ChipGroup : ItemsControl
{
    private const string RootPartName = "PART_Root";
    private const string OverflowPartName = "PART_Overflow";
    private const string InputPartName = "PART_Input";
    private const string DropIndicatorPartName = "PART_DropIndicator";

    private bool _isRefreshQueued;
    private bool _haveItemsChanged;
    public event EventHandler<ChipEditCommittingEventArgs>? ChipEditCommitting;
    internal bool IsVertical => Orientation == Orientation.Vertical;

    public ChipGroup()
    {
        DefaultStyleKey = typeof(ChipGroup);
        SelectedItems = _selectedItems;
        _selectedItems.CollectionChanged += OnSelectedItemsCollectionChanged;
        Loaded += (_, _) =>
        {
            Panel?.InvalidateArrange();
            QueueRefresh();
        };
        Unloaded += OnUnloaded;
    }

    public event EventHandler<ChipRemoveRequestedEventArgs>? ChipRemoveRequested;

    public event EventHandler<ChipClickEventArgs>? ChipClick;

    internal ChipGroupRoot? Root { get; private set; }

    internal ChipPanel? Panel => ItemsPanelRoot as ChipPanel;

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        DetachOverflow();
        DetachInput();

        Root = GetTemplateChild(RootPartName) as ChipGroupRoot;
        _overflowChip = GetTemplateChild(OverflowPartName) as Chip;
        _input = GetTemplateChild(InputPartName) as AutoSuggestBox;

        _dropIndicator = GetTemplateChild(DropIndicatorPartName) as Border;

        if (Root is not null)
        {
            Root.DropIndicator = _dropIndicator;
            Root.Owner = this;
            Root.Overflow = _overflowChip;
            Root.Input = _input;
        }

        AttachOverflow();
        AttachInput();
        QueueRefresh();
    }

    protected override bool IsItemItsOwnContainerOverride(object item)
    {
        return item is Chip;
    }

    protected override DependencyObject GetContainerForItemOverride()
    {
        // With a template, the default container hosts it and the template supplies the Chip.
        return ItemTemplate is null && ItemTemplateSelector is null
            ? new Chip()
            : base.GetContainerForItemOverride();
    }

    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);

        if (element is Chip chip && !ReferenceEquals(chip, item))
        {
            chip.Text = item?.ToString() ?? string.Empty;
        }

        QueueRefresh();
    }

    protected override void OnItemsChanged(object e)
    {
        base.OnItemsChanged(e);
        Panel?.ForgetRemovedChildren();
        _haveItemsChanged = true;
        InvalidateChipLayout();
        QueueRefresh();
    }

    internal static ChipGroup? FindOwner(Chip chip, out DependencyObject container)
    {
        DependencyObject current = chip;
        var parent = VisualTreeHelper.GetParent(current);

        while (parent is not null)
        {
            if (parent is ChipPanel panel && ItemsControl.GetItemsOwner(panel) is ChipGroup group)
            {
                container = current;
                return group;
            }

            current = parent;
            parent = VisualTreeHelper.GetParent(current);
        }

        container = chip;
        return null;
    }

    internal static ChipRemoveRequestedEventArgs? CreateRemoveArgs(Chip chip, out ChipGroup? owner)
    {
        owner = FindOwner(chip, out var container);
        return owner is null ? null : new ChipRemoveRequestedEventArgs(chip, owner.ItemFromContainer(container));
    }

    internal static ChipClickEventArgs? CreateClickArgs(Chip chip)
    {
        var owner = FindOwner(chip, out var container);
        return owner is null ? null : new ChipClickEventArgs(chip, owner.ItemFromContainer(container));
    }

    internal void RaiseChipRemoveRequested(ChipRemoveRequestedEventArgs args)
    {
        FindOwner(args.Chip, out var container);
        var index = RemoveOnRequest && CanModifyItems ? IndexFromContainer(container) : -1;

        ChipRemoveRequested?.Invoke(this, args);

        if (index >= 0 && index < Items.Count && Equals(Items[index], args.Item))
        {
            RemoveItemAt(index);
        }
    }

    internal void RaiseChipClick(ChipClickEventArgs args)
    {
        ChipClick?.Invoke(this, args);
    }

    internal void QueueRefresh()
    {
        if (_isRefreshQueued)
        {
            return;
        }

        // The queue is already gone once the window has shut down.
        _isRefreshQueued = DispatcherQueue?.TryEnqueue(Refresh) ?? false;
    }

    internal void InvalidateChipLayout()
    {
        Panel?.InvalidateMeasure();
        Root?.InvalidateMeasure();
    }

    private List<ChipEntry> GetChips()
    {
        var chips = new List<ChipEntry>();
        if (Panel is not { } panel)
        {
            return chips;
        }

        for (var i = 0; i < panel.Children.Count; i++)
        {
            var container = panel.Children[i];
            if (FindChip(container) is { } chip)
            {
                chips.Add(new ChipEntry(chip, ItemFromContainer(container), i, i >= panel.FirstHiddenIndex));
            }
        }

        return chips;
    }

    private static Chip? FindChip(DependencyObject element)
    {
        if (element is Chip chip)
        {
            return chip;
        }

        var count = VisualTreeHelper.GetChildrenCount(element);
        for (var i = 0; i < count; i++)
        {
            if (FindChip(VisualTreeHelper.GetChild(element, i)) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    private void Refresh()
    {
        _isRefreshQueued = false;

        // A refresh queued just before closing must not touch a dismantled tree.
        if (!IsLoaded)
        {
            return;
        }

        Panel?.ForgetRemovedChildren();

        if (_haveItemsChanged)
        {
            _haveItemsChanged = false;
            PruneSelection();
        }

        var chips = GetChips();
        foreach (var entry in chips)
        {
            entry.Chip.SetOwner(this, entry.Item);
            if (SelectionMode != ChipSelectionMode.None)
            {
                entry.Chip.SyncSelection(entry.Item is not null && _selectedItems.Contains(entry.Item));
            }

            entry.Chip.UpdateInteraction();
            entry.Chip.SetGroupStretch(IsVertical && AreChipsStretched);
            SetAccessibility(entry.Chip, entry.IsHidden);
        }

        UpdateDragSupport(chips);
        UpdateOverflow(chips);
        UpdateTabStops(chips);
        UpdateInputVisibility();
        RestoreFocusAfterRemoval(chips);
        RestorePendingFocus(chips);
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (IsLoaded)
        {
            return;
        }

        _overflowFlyout?.Hide();
        _drag = null;

        // Exit animations must not outlive the page or window.
        if (Panel is { } panel)
        {
            foreach (var child in panel.Children)
            {
                ChipAnimator.SetExit(child, false);
            }
        }
    }

    private static void OnLayoutPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var group = (ChipGroup)d;
        group.InvalidateChipLayout();
        group.Panel?.InvalidateArrange();
        group.QueueRefresh();
    }

    private readonly record struct ChipEntry(Chip Chip, object? Item, int Index, bool IsHidden);

    internal bool CommitChipEdit(Chip chip, ChipEditCommittingEventArgs args)
    {
        if (!AllowDuplicates
            && !string.Equals(args.OldText, args.NewText, StringComparison.CurrentCultureIgnoreCase)
            && ContainsText(args.NewText))
        {
            return false;
        }

        ChipEditCommitting?.Invoke(this, args);

        if (args.Cancel || string.IsNullOrWhiteSpace(args.NewText))
        {
            return false;
        }

        if (args.Handled)
        {
            return true;
        }

        // Strings are immutable, so the list entry is replaced and the chip rebuilt from it.
        if (args.Item is string oldItem && ItemsSource is IList { IsReadOnly: false } list)
        {
            var index = list.IndexOf(oldItem);
            if (index >= 0)
            {
                var selectedIndex = _selectedItems.IndexOf(oldItem);
                if (IsFocusWithin(chip))
                {
                    _pendingFocusIndex = index;
                }

                list[index] = args.NewText;

                if (selectedIndex >= 0)
                {
                    UpdateSelection(() => _selectedItems[selectedIndex] = args.NewText);
                }

                QueueRefresh();
                return true;
            }
        }

        chip.Text = args.NewText;
        return true;
    }

    private void ApplyOverflowBrushes()
    {
        Apply(Chip.StackedBrushProperty, OverflowBrush);
        Apply(Control.ForegroundProperty, OverflowForeground);
        Apply(Chip.StackedLayerBrushProperty, OverflowLayerBrush);
        Apply(Chip.StackedBackLayerBrushProperty, OverflowBackLayerBrush);

        void Apply(DependencyProperty property, Brush? brush)
        {
            // Clearing hands the property back to the style, so theme changes keep working.
            if (brush is null)
            {
                _overflowChip?.ClearValue(property);
            }
            else
            {
                _overflowChip?.SetValue(property, brush);
            }
        }
    }
}
