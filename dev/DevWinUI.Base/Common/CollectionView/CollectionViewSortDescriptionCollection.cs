namespace DevWinUI;

/// <summary>
/// The ordered list of sort levels of a <see cref="CollectionView{T}"/>.
/// </summary>
public sealed partial class CollectionViewSortDescriptionCollection<T> : Collection<CollectionViewSortDescription<T>>
{
    private readonly Action _changed;
    private readonly EventHandler _itemChanged;

    internal CollectionViewSortDescriptionCollection(Action changed)
    {
        _changed = changed;
        _itemChanged = OnItemChanged;
    }

    protected override void InsertItem(int index, CollectionViewSortDescription<T> item)
    {
        ArgumentNullException.ThrowIfNull(item);
        base.InsertItem(index, item);
        item.Changed += _itemChanged;
        _changed();
    }

    protected override void SetItem(int index, CollectionViewSortDescription<T> item)
    {
        ArgumentNullException.ThrowIfNull(item);
        this[index].Changed -= _itemChanged;
        base.SetItem(index, item);
        item.Changed += _itemChanged;
        _changed();
    }

    protected override void RemoveItem(int index)
    {
        this[index].Changed -= _itemChanged;
        base.RemoveItem(index);
        _changed();
    }

    protected override void ClearItems()
    {
        if (Count == 0)
        {
            return;
        }

        for (var i = 0; i < Count; i++)
        {
            this[i].Changed -= _itemChanged;
        }

        base.ClearItems();
        _changed();
    }

    private void OnItemChanged(object? sender, EventArgs e)
    {
        _changed();
    }
}
