namespace DevWinUI;

internal readonly struct CollectionViewLevelComparer<T>(CollectionViewSortDescriptionCollection<T> sorts, int level) : IComparer<int>
{
    private readonly CollectionViewSortDescriptionCollection<T> _sorts = sorts;
    private readonly int _level = level;

    public int Compare(int a, int b)
    {
        for (var i = _level; i < _sorts.Count; i++)
        {
            var result = _sorts[i].CompareCached(a, b);
            if (result != 0)
            {
                return result;
            }
        }

        return a.CompareTo(b);
    }
}
