using System.Collections.Specialized;

namespace DevWinUI;

public partial class ChipGroup
{
    private readonly ObservableCollection<object> _selectedItems = [];
    private List<object> _selectionSnapshot = [];
    private bool _isUpdatingSelection;

    public event EventHandler<ChipSelectionChangedEventArgs>? SelectionChanged;

    public IList<object> SelectedItems { get; }

    internal void ToggleSelection(object? item)
    {
        if (item is null || SelectionMode == ChipSelectionMode.None)
        {
            return;
        }

        if (_selectedItems.Contains(item))
        {
            Deselect(item);
        }
        else
        {
            Select(item);
        }
    }

    internal void Select(object item)
    {
        if (_selectedItems.Contains(item))
        {
            return;
        }

        UpdateSelection(() =>
        {
            if (SelectionMode == ChipSelectionMode.Single)
            {
                _selectedItems.Clear();
            }

            _selectedItems.Add(item);
        });
    }

    internal void Deselect(object item)
    {
        if (_selectedItems.Contains(item))
        {
            UpdateSelection(() => _selectedItems.Remove(item));
        }
    }

    private void UpdateSelection(Action change)
    {
        _isUpdatingSelection = true;
        change();
        _isUpdatingSelection = false;
        CompleteSelectionChange();
    }

    private void CompleteSelectionChange()
    {
        var added = _selectedItems.Except(_selectionSnapshot).ToList();
        var removed = _selectionSnapshot.Except(_selectedItems).ToList();
        _selectionSnapshot = [.. _selectedItems];

        _isUpdatingSelection = true;
        SelectedItem = _selectedItems.Count > 0 ? _selectedItems[0] : null;
        _isUpdatingSelection = false;

        // Update the chips now so handlers see a consistent state.
        foreach (var entry in GetChips().Where(entry => entry.Chip.IsOwnedBy(this)))
        {
            entry.Chip.SyncSelection(entry.Item is not null && _selectedItems.Contains(entry.Item));
        }

        if (added.Count > 0 || removed.Count > 0)
        {
            SelectionChanged?.Invoke(this, new ChipSelectionChangedEventArgs(added, removed));
        }
    }

    private void PruneSelection()
    {
        var stale = _selectedItems.Where(item => !Items.Contains(item)).ToList();
        if (stale.Count > 0)
        {
            UpdateSelection(() =>
            {
                foreach (var item in stale)
                {
                    _selectedItems.Remove(item);
                }
            });
        }
    }

    private void OnSelectedItemsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (_isUpdatingSelection)
        {
            return;
        }

        // A collection cannot be edited from its own change notification, so trim afterwards.
        if (SelectionMode == ChipSelectionMode.Single && _selectedItems.Count > 1)
        {
            DispatcherQueue.TryEnqueue(() => UpdateSelection(() =>
            {
                while (_selectedItems.Count > 1)
                {
                    _selectedItems.RemoveAt(0);
                }
            }));
            return;
        }

        CompleteSelectionChange();
    }

    private static void OnSelectedItemChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var group = (ChipGroup)d;
        if (group._isUpdatingSelection)
        {
            return;
        }

        group.UpdateSelection(() =>
        {
            group._selectedItems.Clear();
            if (e.NewValue is not null)
            {
                group._selectedItems.Add(e.NewValue);
            }
        });
    }

    private static void OnSelectionModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var group = (ChipGroup)d;
        var mode = (ChipSelectionMode)e.NewValue;

        if (mode == ChipSelectionMode.None && group._selectedItems.Count > 0)
        {
            group.UpdateSelection(group._selectedItems.Clear);
        }
        else if (mode == ChipSelectionMode.Single && group._selectedItems.Count > 1)
        {
            group.UpdateSelection(() =>
            {
                while (group._selectedItems.Count > 1)
                {
                    group._selectedItems.RemoveAt(group._selectedItems.Count - 1);
                }
            });
        }

        group.QueueRefresh();
    }
}
