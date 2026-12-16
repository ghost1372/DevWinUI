using System.Buffers;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace DevWinUI;

/// <summary>
/// Describes one level of sorting for a <see cref="CollectionView{T}"/>.
/// </summary>
public abstract partial class CollectionViewSortDescription<T>
{
    private ListSortDirection _direction;

    internal CollectionViewSortDescription(ListSortDirection direction, string? name)
    {
        _direction = direction;
        Name = name;
    }

    internal event EventHandler? Changed;

    /// <summary>
    /// Optional property name. When the view is live, a change of this property triggers a refresh.
    /// </summary>
    public string? Name { get; }

    /// <summary>
    /// Gets or sets the sort direction. Changing it refreshes the owning view.
    /// </summary>
    public ListSortDirection Direction
    {
        get { return _direction; }
        set
        {
            if (_direction == value)
            {
                return;
            }

            _direction = value;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    public abstract int Compare(T x, T y);

    internal abstract void SortPrimary(ReadOnlySpan<T> items, Span<int> indices, CollectionViewSortDescriptionCollection<T> sorts);

    internal abstract void PrepareSecondary(ReadOnlySpan<T> items, ReadOnlySpan<int> indices, int itemCount);

    internal abstract int CompareCached(int a, int b);

    internal abstract void Release();
}

/// <summary>
/// A sort level that orders items by a key selected from each item.
/// </summary>
public sealed partial class CollectionViewSortDescription<T, TKey> : CollectionViewSortDescription<T>
{
    private readonly Func<T, TKey> _key;
    private readonly IComparer<TKey> _comparer;
    private readonly IComparer<TKey>? _customComparer;
    private TKey[]? _cached;

    public CollectionViewSortDescription(Func<T, TKey> key, ListSortDirection direction = ListSortDirection.Ascending, IComparer<TKey>? comparer = null, string? name = null)
        : base(direction, name)
    {
        ArgumentNullException.ThrowIfNull(key);
        _key = key;
        _customComparer = comparer;
        _comparer = comparer ?? Comparer<TKey>.Default;
    }

    public override int Compare(T x, T y)
    {
        if (Direction == ListSortDirection.Ascending)
        {
            return _comparer.Compare(_key(x), _key(y));
        }

        return _comparer.Compare(_key(y), _key(x));
    }

    internal override void SortPrimary(ReadOnlySpan<T> items, Span<int> indices, CollectionViewSortDescriptionCollection<T> sorts)
    {
        var count = indices.Length;
        var rented = ArrayPool<TKey>.Shared.Rent(count);

        try
        {
            var keys = rented.AsSpan(0, count);
            var key = _key;

            for (var i = 0; i < count; i++)
            {
                keys[i] = key(items[indices[i]]);
            }

            if (_customComparer is null)
            {
                MemoryExtensions.Sort(keys, indices);
            }
            else
            {
                MemoryExtensions.Sort(keys, indices, _customComparer);
            }

            if (Direction == ListSortDirection.Descending)
            {
                keys.Reverse();
                indices.Reverse();
            }

            FixEqualRuns(keys, indices, sorts);
        }
        finally
        {
            ArrayPool<TKey>.Shared.Return(rented, RuntimeHelpers.IsReferenceOrContainsReferences<TKey>());
        }
    }

    internal override void PrepareSecondary(ReadOnlySpan<T> items, ReadOnlySpan<int> indices, int itemCount)
    {
        var cached = ArrayPool<TKey>.Shared.Rent(itemCount);
        _cached = cached;

        var key = _key;
        for (var i = 0; i < indices.Length; i++)
        {
            var index = indices[i];
            cached[index] = key(items[index]);
        }
    }

    internal override int CompareCached(int a, int b)
    {
        var cached = _cached!;

        if (Direction == ListSortDirection.Ascending)
        {
            return _comparer.Compare(cached[a], cached[b]);
        }

        return _comparer.Compare(cached[b], cached[a]);
    }

    internal override void Release()
    {
        var cached = _cached;
        if (cached is null)
        {
            return;
        }

        _cached = null;
        ArrayPool<TKey>.Shared.Return(cached, RuntimeHelpers.IsReferenceOrContainsReferences<TKey>());
    }

    private void FixEqualRuns(ReadOnlySpan<TKey> keys, Span<int> indices, CollectionViewSortDescriptionCollection<T> sorts)
    {
        var count = keys.Length;
        var start = 0;

        for (var i = 1; i <= count; i++)
        {
            if (i < count && _comparer.Compare(keys[i], keys[start]) == 0)
            {
                continue;
            }

            var length = i - start;
            if (length > 1)
            {
                var run = indices.Slice(start, length);
                if (sorts.Count > 1)
                {
                    run.Sort(new CollectionViewLevelComparer<T>(sorts, 1));
                }
                else
                {
                    run.Sort();
                }
            }

            start = i;
        }
    }
}

public static partial class CollectionViewSortDescription
{
    public static CollectionViewSortDescription<T, TKey> Create<T, TKey>(Func<T, TKey> key, ListSortDirection direction = ListSortDirection.Ascending, IComparer<TKey>? comparer = null, string? name = null)
    {
        return new CollectionViewSortDescription<T, TKey>(key, direction, comparer, name);
    }
}
