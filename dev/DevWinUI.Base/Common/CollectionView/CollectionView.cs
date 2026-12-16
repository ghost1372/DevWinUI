using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.UI.Dispatching;

namespace DevWinUI;

public sealed partial class CollectionView<T> : ObservableCollection<T>, IDisposable
{
    private static readonly PropertyChangedEventArgs CountArgs = new("Count");
    private static readonly PropertyChangedEventArgs IndexerArgs = new("Item[]");
    private static readonly PropertyChangedEventArgs SearchTextArgs = new(nameof(SearchText));
    private static readonly NotifyCollectionChangedEventArgs ResetArgs = new(NotifyCollectionChangedAction.Reset);

    private readonly List<T> _view;
    private readonly List<Func<T, string?>> _searchFields = [];
    private readonly List<string> _observed = [];
    private readonly List<INotifyPropertyChanged> _watched = [];
    private readonly PropertyChangedEventHandler _itemHandler;
    private readonly DispatcherQueueHandler _liveRefreshHandler;
    private readonly DispatcherQueue? _queue;

    private IReadOnlyList<T>? _source;
    private INotifyCollectionChanged? _sourceNotifier;
    private T[] _items = [];
    private int[] _matched = [];
    private int[] _sorted = [];
    private int _itemCount;
    private int _matchedCount;
    private bool _matchedValid;
    private string _evaluatedText = string.Empty;

    private int[] _tokenRanges = [];
    private int _tokenCount;
    private DispatcherQueueTimer? _timer;

    private int _deferCount;
    private int _liveQueued;
    private bool _pending;
    private bool _isLive;

    public CollectionView(IReadOnlyList<T>? source = null)
    {
        _view = (List<T>)Items;
        _queue = DispatcherQueue.GetForCurrentThread();
        _itemHandler = OnItemPropertyChanged;
        _liveRefreshHandler = OnLiveRefresh;
        SortDescriptions = new CollectionViewSortDescriptionCollection<T>(RefreshCore);
        Source = source;
    }

    /// <summary>
    /// The sort levels applied to the view. The first entry is the primary sort.
    /// </summary>
    public CollectionViewSortDescriptionCollection<T> SortDescriptions { get; }

    /// <summary>
    /// The list this view projects. If it implements <see cref="INotifyCollectionChanged"/> the view follows its changes.
    /// For a source that does not notify, call <see cref="Refresh"/> after changing it.
    /// </summary>
    public IReadOnlyList<T>? Source
    {
        get { return _source; }
        set
        {
            if (ReferenceEquals(_source, value))
            {
                return;
            }

            UnwatchAll();

            _sourceNotifier?.CollectionChanged -= OnSourceChanged;

            _source = value;
            _sourceNotifier = value as INotifyCollectionChanged;

            _sourceNotifier?.CollectionChanged += OnSourceChanged;

            _matchedValid = false;
            WatchAll();
            RefreshCore();
        }
    }

    /// <summary>
    /// An optional predicate applied before the search.
    /// </summary>
    public Predicate<T>? Filter
    {
        get;
        set
        {
            field = value;
            _matchedValid = false;
            RefreshCore();
        }
    }

    /// <summary>
    /// When true, the view re-evaluates when observed properties of the items change.
    /// </summary>
    public bool IsLive
    {
        get { return _isLive; }
        set
        {
            if (_isLive == value)
            {
                return;
            }

            _isLive = value;
            if (value)
            {
                WatchAll();
            }
            else
            {
                UnwatchAll();
            }
        }
    }

    /// <summary>
    /// Whitespace separated tokens. An item matches when every token is found in at least one search field.
    /// </summary>
    public string SearchText
    {
        get;
        set
        {
            value ??= string.Empty;
            if (string.Equals(field, value, StringComparison.Ordinal))
            {
                return;
            }

            field = value;
            ParseTokens();
            OnPropertyChanged(SearchTextArgs);
            ScheduleSearchRefresh();
        }
    } = string.Empty;

    public StringComparison SearchComparison
    {
        get;
        set
        {
            if (field == value)
            {
                return;
            }

            field = value;
            _matchedValid = false;
            RefreshCore();
        }
    } = StringComparison.OrdinalIgnoreCase;

    /// <summary>
    /// Debounce delay applied to <see cref="SearchText"/> changes. Zero or less refreshes immediately.
    /// </summary>
    public TimeSpan SearchDelay { get; set; }

    public CollectionView<T> AddSearchField(Func<T, string?> selector, string? propertyName = null)
    {
        ArgumentNullException.ThrowIfNull(selector);
        _searchFields.Add(selector);

        if (propertyName is not null)
        {
            ObserveProperty(propertyName);
        }

        _matchedValid = false;
        RefreshCore();
        return this;
    }

    public CollectionView<T> ClearSearchFields()
    {
        _searchFields.Clear();
        _matchedValid = false;
        RefreshCore();
        return this;
    }

    public CollectionView<T> ObserveProperty(string propertyName)
    {
        ArgumentNullException.ThrowIfNull(propertyName);
        if (!_observed.Contains(propertyName))
        {
            _observed.Add(propertyName);
        }

        return this;
    }

    public CollectionView<T> ClearObservedProperties()
    {
        _observed.Clear();
        return this;
    }

    /// <summary>
    /// Suspends refreshes until the returned scope is disposed.
    /// </summary>
    public CollectionViewDeferScope DeferRefresh()
    {
        _deferCount++;
        return new CollectionViewDeferScope(this);
    }

    public void Refresh()
    {
        if (_isLive && _sourceNotifier is null)
        {
            WatchAll();
        }

        _matchedValid = false;
        RefreshCore();
    }

    public void Dispose()
    {
        _isLive = false;
        UnwatchAll();
        _sourceNotifier?.CollectionChanged -= OnSourceChanged;
        _sourceNotifier = null;

        if (_timer is not null)
        {
            _timer.Stop();
            _timer.Tick -= OnTimerTick;
            _timer = null;
        }

        _source = null;
        _matchedValid = false;
        _items = [];
        _matched = [];
        _sorted = [];
        _itemCount = 0;
        _matchedCount = 0;
    }

    protected override void InsertItem(int index, T item)
    {
        throw new NotSupportedException();
    }

    protected override void RemoveItem(int index)
    {
        throw new NotSupportedException();
    }

    protected override void SetItem(int index, T item)
    {
        throw new NotSupportedException();
    }

    protected override void MoveItem(int oldIndex, int newIndex)
    {
        throw new NotSupportedException();
    }

    protected override void ClearItems()
    {
        throw new NotSupportedException();
    }

    private void RefreshCore()
    {
        if (_deferCount > 0)
        {
            _pending = true;
            return;
        }

        _pending = false;

        var source = _source;
        if (source is null)
        {
            if (_itemCount > 0)
            {
                Array.Clear(_items, 0, _itemCount);
            }

            _itemCount = 0;
            _matchedCount = 0;
            _matchedValid = false;
            Apply();
            return;
        }

        if (!_matchedValid)
        {
            Snapshot(source);
            EvaluateAll();
            _matchedValid = true;
        }
        else if (!string.Equals(SearchText, _evaluatedText, StringComparison.Ordinal))
        {
            if (CanNarrow())
            {
                NarrowSearch();
            }
            else
            {
                EvaluateAll();
            }
        }

        _evaluatedText = SearchText;
        BuildSorted();
        Apply();
    }

    private void Snapshot(IReadOnlyList<T> source)
    {
        var count = source.Count;
        EnsureCapacity(count);

        if (_itemCount > count)
        {
            Array.Clear(_items, count, _itemCount - count);
        }

        if (source is ICollection<T> collection)
        {
            collection.CopyTo(_items, 0);
        }
        else
        {
            for (var i = 0; i < count; i++)
            {
                _items[i] = source[i];
            }
        }

        _itemCount = count;
    }

    private void EvaluateAll()
    {
        ReadOnlySpan<T> items = _items.AsSpan(0, _itemCount);
        var matched = _matched;
        var count = 0;

        for (var i = 0; i < items.Length; i++)
        {
            if (Matches(items[i]))
            {
                matched[count++] = i;
            }
        }

        _matchedCount = count;
    }

    private bool CanNarrow()
    {
        var comparison = SearchComparison;
        if (comparison != StringComparison.Ordinal && comparison != StringComparison.OrdinalIgnoreCase)
        {
            return false;
        }

        return SearchText.StartsWith(_evaluatedText, comparison);
    }

    private void NarrowSearch()
    {
        var items = _items;
        var matched = _matched;
        var kept = 0;

        for (var i = 0; i < _matchedCount; i++)
        {
            var index = matched[i];
            if (PassesSearch(items[index]))
            {
                matched[kept++] = index;
            }
        }

        _matchedCount = kept;
    }

    private void BuildSorted()
    {
        var count = _matchedCount;
        _matched.AsSpan(0, count).CopyTo(_sorted);

        var sorts = SortDescriptions;
        if (sorts.Count == 0 || count < 2)
        {
            return;
        }

        var indices = _sorted.AsSpan(0, count);
        ReadOnlySpan<T> items = _items.AsSpan(0, _itemCount);

        try
        {
            // Prepared inside the try block so that buffers are released even if a key selector throws.
            for (var i = 1; i < sorts.Count; i++)
            {
                sorts[i].PrepareSecondary(items, indices, _itemCount);
            }

            sorts[0].SortPrimary(items, indices, sorts);
        }
        finally
        {
            for (var i = 1; i < sorts.Count; i++)
            {
                sorts[i].Release();
            }
        }
    }

    private void Apply()
    {
        var view = _view;
        var count = _matchedCount;
        var oldCount = view.Count;
        var items = _items;
        var sorted = _sorted;

        if (oldCount == count)
        {
            var i = 0;
            while (i < count && SameItem(view[i], items[sorted[i]]))
            {
                i++;
            }

            if (i == count)
            {
                return;
            }
        }

        CollectionsMarshal.SetCount(view, count);
        var destination = CollectionsMarshal.AsSpan(view);
        for (var i = 0; i < count; i++)
        {
            destination[i] = items[sorted[i]];
        }

        if (oldCount != count)
        {
            OnPropertyChanged(CountArgs);
        }

        OnPropertyChanged(IndexerArgs);
        OnCollectionChanged(ResetArgs);
    }

    private bool TryApplyIncremental(NotifyCollectionChangedEventArgs e)
    {
        if (_source is null || !string.Equals(SearchText, _evaluatedText, StringComparison.Ordinal))
        {
            return false;
        }

        return e.Action switch
        {
            NotifyCollectionChangedAction.Add => e.NewItems is { Count: 1 } && TryAdd(e.NewStartingIndex),
            NotifyCollectionChangedAction.Remove => e.OldItems is { Count: 1 } && TryRemove(e.OldStartingIndex),
            _ => false,
        };
    }

    private bool TryAdd(int k)
    {
        var source = _source!;
        if (k < 0 || k > _itemCount || source.Count != _itemCount + 1)
        {
            return false;
        }

        var item = source[k];
        EnsureCapacity(_itemCount + 1);

        _items.AsSpan(k, _itemCount - k).CopyTo(_items.AsSpan(k + 1));
        _items[k] = item;
        _itemCount++;

        ShiftUp(_matched, _matchedCount, k);
        ShiftUp(_sorted, _matchedCount, k);

        if (!Matches(item))
        {
            return true;
        }

        var matchedPosition = LowerBound(_matched, _matchedCount, k);
        var sortedPosition = SortDescriptions.Count == 0 ? matchedPosition : FindSortedPosition(item, k);

        InsertAt(_matched, _matchedCount, matchedPosition, k);
        InsertAt(_sorted, _matchedCount, sortedPosition, k);
        _matchedCount++;

        _view.Insert(sortedPosition, item);
        OnPropertyChanged(CountArgs);
        OnPropertyChanged(IndexerArgs);
        OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, item, sortedPosition));
        return true;
    }

    private bool TryRemove(int k)
    {
        var source = _source!;
        if (k < 0 || k >= _itemCount || source.Count != _itemCount - 1)
        {
            return false;
        }

        var matchedPosition = LowerBound(_matched, _matchedCount, k);
        var wasMatched = matchedPosition < _matchedCount && _matched[matchedPosition] == k;
        var sortedPosition = -1;

        if (wasMatched)
        {
            sortedPosition = SortDescriptions.Count == 0
                ? matchedPosition
                : _sorted.AsSpan(0, _matchedCount).IndexOf(k);

            if (sortedPosition < 0)
            {
                return false;
            }
        }

        var removed = _items[k];

        if (wasMatched)
        {
            RemoveAt(_matched, _matchedCount, matchedPosition);
            RemoveAt(_sorted, _matchedCount, sortedPosition);
            _matchedCount--;
        }

        _items.AsSpan(k + 1, _itemCount - k - 1).CopyTo(_items.AsSpan(k));
        _itemCount--;
        _items[_itemCount] = default!;

        ShiftDown(_matched, _matchedCount, k);
        ShiftDown(_sorted, _matchedCount, k);

        if (!wasMatched)
        {
            return true;
        }

        _view.RemoveAt(sortedPosition);
        OnPropertyChanged(CountArgs);
        OnPropertyChanged(IndexerArgs);
        OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Remove, removed, sortedPosition));
        return true;
    }

    private int FindSortedPosition(T item, int itemIndex)
    {
        var low = 0;
        var high = _matchedCount;
        var sorted = _sorted;
        var items = _items;

        while (low < high)
        {
            var middle = low + ((high - low) >> 1);
            var middleIndex = sorted[middle];

            if (CompareFull(items[middleIndex], middleIndex, item, itemIndex) <= 0)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return low;
    }

    private int CompareFull(T x, int xIndex, T y, int yIndex)
    {
        var sorts = SortDescriptions;
        for (var i = 0; i < sorts.Count; i++)
        {
            var result = sorts[i].Compare(x, y);
            if (result != 0)
            {
                return result;
            }
        }

        return xIndex.CompareTo(yIndex);
    }

    private void EnsureCapacity(int needed)
    {
        if (_items.Length < needed)
        {
            var items = new T[Math.Max(needed, Math.Max(4, _items.Length * 2))];
            Array.Copy(_items, items, _itemCount);
            _items = items;
        }

        if (_matched.Length < needed)
        {
            var matched = new int[Math.Max(needed, Math.Max(4, _matched.Length * 2))];
            Array.Copy(_matched, matched, _matchedCount);
            _matched = matched;
        }

        if (_sorted.Length < needed)
        {
            var sorted = new int[Math.Max(needed, Math.Max(4, _sorted.Length * 2))];
            Array.Copy(_sorted, sorted, _matchedCount);
            _sorted = sorted;
        }
    }

    private static bool SameItem(T a, T b)
    {
        if (typeof(T).IsValueType)
        {
            return EqualityComparer<T>.Default.Equals(a, b);
        }

        return ReferenceEquals(a, b);
    }

    private static int LowerBound(int[] array, int count, int value)
    {
        var low = 0;
        var high = count;

        while (low < high)
        {
            var middle = low + ((high - low) >> 1);
            if (array[middle] < value)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return low;
    }

    private static void InsertAt(int[] array, int count, int position, int value)
    {
        array.AsSpan(position, count - position).CopyTo(array.AsSpan(position + 1));
        array[position] = value;
    }

    private static void RemoveAt(int[] array, int count, int position)
    {
        array.AsSpan(position + 1, count - position - 1).CopyTo(array.AsSpan(position));
    }

    private static void ShiftUp(int[] array, int count, int from)
    {
        for (var i = 0; i < count; i++)
        {
            if (array[i] >= from)
            {
                array[i]++;
            }
        }
    }

    private static void ShiftDown(int[] array, int count, int above)
    {
        for (var i = 0; i < count; i++)
        {
            if (array[i] > above)
            {
                array[i]--;
            }
        }
    }

    private void ParseTokens()
    {
        var text = SearchText;
        var count = 0;
        var i = 0;

        while (i < text.Length)
        {
            while (i < text.Length && char.IsWhiteSpace(text[i]))
            {
                i++;
            }

            var start = i;
            while (i < text.Length && !char.IsWhiteSpace(text[i]))
            {
                i++;
            }

            if (i > start)
            {
                if (_tokenRanges.Length < (count + 1) * 2)
                {
                    Array.Resize(ref _tokenRanges, Math.Max(8, _tokenRanges.Length * 2));
                }

                _tokenRanges[count * 2] = start;
                _tokenRanges[count * 2 + 1] = i - start;
                count++;
            }
        }

        _tokenCount = count;
    }

    private bool Matches(T item)
    {
        var filter = Filter;
        if (filter is not null && !filter(item))
        {
            return false;
        }

        return PassesSearch(item);
    }

    private bool PassesSearch(T item)
    {
        var tokenCount = _tokenCount;
        if (tokenCount == 0)
        {
            return true;
        }

        var fields = _searchFields;
        if (fields.Count == 0)
        {
            return true;
        }

        ReadOnlySpan<char> search = SearchText;
        var ranges = _tokenRanges;
        var comparison = SearchComparison;

        for (var t = 0; t < tokenCount; t++)
        {
            var token = search.Slice(ranges[t * 2], ranges[t * 2 + 1]);
            var found = false;

            for (var f = 0; f < fields.Count; f++)
            {
                var text = fields[f](item);
                if (text is not null && text.AsSpan().IndexOf(token, comparison) >= 0)
                {
                    found = true;
                    break;
                }
            }

            if (!found)
            {
                return false;
            }
        }

        return true;
    }

    private void WatchAll()
    {
        UnwatchAll();

        if (!_isLive || _source is null || typeof(T).IsValueType)
        {
            return;
        }

        var source = _source;
        for (var i = 0; i < source.Count; i++)
        {
            if (source[i] is INotifyPropertyChanged notifier)
            {
                notifier.PropertyChanged += _itemHandler;
                _watched.Add(notifier);
            }
        }
    }

    private void UnwatchAll()
    {
        for (var i = 0; i < _watched.Count; i++)
        {
            _watched[i].PropertyChanged -= _itemHandler;
        }

        _watched.Clear();
    }

    private void Watch(IList? items)
    {
        if (items is null)
        {
            return;
        }

        for (var i = 0; i < items.Count; i++)
        {
            if (items[i] is INotifyPropertyChanged notifier)
            {
                notifier.PropertyChanged += _itemHandler;
                _watched.Add(notifier);
            }
        }
    }

    private void Unwatch(IList? items)
    {
        if (items is null)
        {
            return;
        }

        for (var i = 0; i < items.Count; i++)
        {
            if (items[i] is INotifyPropertyChanged notifier)
            {
                notifier.PropertyChanged -= _itemHandler;
                RemoveWatched(notifier);
            }
        }
    }

    // Reference-based removal: List.Remove uses Equals, which is wrong for types with value equality (e.g. records)
    // and would drop a different instance from the list while it is still subscribed.
    private void RemoveWatched(INotifyPropertyChanged notifier)
    {
        var watched = _watched;
        for (var i = watched.Count - 1; i >= 0; i--)
        {
            if (ReferenceEquals(watched[i], notifier))
            {
                var last = watched.Count - 1;
                watched[i] = watched[last];
                watched.RemoveAt(last);
                return;
            }
        }
    }

    private void SyncWatchers(NotifyCollectionChangedEventArgs e)
    {
        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Add:
                Watch(e.NewItems);
                break;
            case NotifyCollectionChangedAction.Remove:
                Unwatch(e.OldItems);
                break;
            case NotifyCollectionChangedAction.Replace:
                Unwatch(e.OldItems);
                Watch(e.NewItems);
                break;
            case NotifyCollectionChangedAction.Move:
                break;
            default:
                WatchAll();
                break;
        }
    }

    private bool IsObserved(string? propertyName)
    {
        if (string.IsNullOrEmpty(propertyName))
        {
            return true;
        }

        for (var i = 0; i < _observed.Count; i++)
        {
            if (string.Equals(_observed[i], propertyName, StringComparison.Ordinal))
            {
                return true;
            }
        }

        var sorts = SortDescriptions;
        for (var i = 0; i < sorts.Count; i++)
        {
            var name = sorts[i].Name;
            if (name is not null && string.Equals(name, propertyName, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private void OnItemPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (!_isLive || !IsObserved(e.PropertyName))
        {
            return;
        }

        if (_queue is null)
        {
            _matchedValid = false;
            RefreshCore();
            return;
        }

        if (Interlocked.Exchange(ref _liveQueued, 1) == 1)
        {
            return;
        }

        if (!_queue.TryEnqueue(_liveRefreshHandler))
        {
            Interlocked.Exchange(ref _liveQueued, 0);
        }
    }

    private void OnLiveRefresh()
    {
        Interlocked.Exchange(ref _liveQueued, 0);
        if (_isLive)
        {
            _matchedValid = false;
            RefreshCore();
        }
    }

    private void ScheduleSearchRefresh()
    {
        if (SearchDelay <= TimeSpan.Zero || _queue is null)
        {
            RefreshCore();
            return;
        }

        if (_timer is null)
        {
            _timer = _queue.CreateTimer();
            _timer.IsRepeating = false;
            _timer.Tick += OnTimerTick;
        }

        _timer.Interval = SearchDelay;
        _timer.Stop();
        _timer.Start();
    }

    private void OnTimerTick(DispatcherQueueTimer sender, object args)
    {
        sender.Stop();
        RefreshCore();
    }

    private void OnSourceChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (_isLive)
        {
            SyncWatchers(e);
        }

        if (_matchedValid && _deferCount == 0 && TryApplyIncremental(e))
        {
            return;
        }

        _matchedValid = false;
        RefreshCore();
    }

    private void EndDefer()
    {
        // DeferScope is a struct, so a copy can be disposed more than once. Never let the counter go negative.
        if (_deferCount > 0 && --_deferCount == 0 && _pending)
        {
            RefreshCore();
        }
    }
    public readonly struct CollectionViewDeferScope : IDisposable
    {
        private readonly CollectionView<T> _owner;

        internal CollectionViewDeferScope(CollectionView<T> owner)
        {
            _owner = owner;
        }

        public void Dispose()
        {
            // default(DeferScope) has no owner; disposing it must be a no-op instead of throwing.
            _owner?.EndDefer();
        }
    }
}
