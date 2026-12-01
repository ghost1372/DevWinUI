using System.Collections.Specialized;
using System.ComponentModel;

namespace DevWinUI;

public sealed partial class SunburstChartHierarchy
{
    private void WatchTree()
    {
        UnwatchAll();

        HashSet<SunburstNode> visited = [];

        void Walk(SunburstNode? node)
        {
            if (node is null || !visited.Add(node))
            {
                return;
            }

            node.PropertyChanged += OnNodePropertyChanged;

            var collection = node.Children as INotifyCollectionChanged;
            collection?.CollectionChanged += OnNodeChildrenChanged;

            _watched[node] = collection;

            if (node.Children is not null)
            {
                foreach (var child in node.Children)
                {
                    Walk(child);
                }
            }
        }

        if (ItemsSource is not null)
        {
            foreach (var root in ItemsSource)
            {
                Walk(root);
            }
        }

        _watchDirty = false;
    }

    private void UnwatchAll()
    {
        foreach (var pair in _watched)
        {
            pair.Key.PropertyChanged -= OnNodePropertyChanged;
            pair.Value?.CollectionChanged -= OnNodeChildrenChanged;
        }

        _watched.Clear();
        _watchDirty = true;
    }

    private void OnNodePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SunburstNode.Children) || string.IsNullOrEmpty(e.PropertyName))
        {
            _watchDirty = true;
        }

        RequestRefresh(false);
    }

    private void OnNodeChildrenChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        _watchDirty = true;
        RequestRefresh(false);
    }
}
