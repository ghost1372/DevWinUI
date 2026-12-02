namespace DevWinUI;

public sealed partial class NetworkGraphForce
{
    private readonly List<NetworkGraphNode> _selection = [];
    private readonly HashSet<NetworkGraphNode> _selectedSet = [];
    private bool _updatingSelection;

    public bool IsSelected(NetworkGraphNode node)
    {
        return node != null && _selectedSet.Contains(node);
    }

    public void Select(NetworkGraphNode node)
    {
        if (node == null)
        {
            return;
        }

        if (SelectionMode == NetworkGraphSelectionMode.Multiple)
        {
            SetSelection([.. _selection, node]);
        }
        else
        {
            SetSelection([node]);
        }
    }

    public void Deselect(NetworkGraphNode node)
    {
        if (node == null || !_selectedSet.Contains(node))
        {
            return;
        }

        SetSelection([.. _selection.Where(n => !ReferenceEquals(n, node))]);
    }

    public void ToggleSelection(NetworkGraphNode node)
    {
        if (node == null)
        {
            return;
        }

        if (_selectedSet.Contains(node))
        {
            Deselect(node);
        }
        else
        {
            Select(node);
        }
    }

    public void SelectAll()
    {
        if (SelectionMode == NetworkGraphSelectionMode.Multiple)
        {
            SetSelection(_nodes);
        }
    }

    public void ClearSelection()
    {
        SetSelection([]);
    }

    private void SetSelection(List<NetworkGraphNode> nodes)
    {
        var next = new List<NetworkGraphNode>();
        var nextSet = new HashSet<NetworkGraphNode>();

        if (SelectionMode != NetworkGraphSelectionMode.None)
        {
            foreach (var node in nodes)
            {
                if (node != null && nextSet.Add(node))
                {
                    next.Add(node);
                }
            }

            if (SelectionMode == NetworkGraphSelectionMode.Single && next.Count > 1)
            {
                var last = next[^1];
                next.Clear();
                nextSet.Clear();
                next.Add(last);
                nextSet.Add(last);
            }
        }

        var removed = _selection.Where(n => !nextSet.Contains(n)).ToList();
        var added = next.Where(n => !_selectedSet.Contains(n)).ToList();
        var primary = next.Count > 0 ? next[^1] : null;

        if (removed.Count == 0 && added.Count == 0 && ReferenceEquals(primary, SelectedNode))
        {
            return;
        }

        _selection.Clear();
        _selection.AddRange(next);
        _selectedSet.Clear();
        _selectedSet.UnionWith(nextSet);

        foreach (var node in removed)
        {
            RefreshNode(node);
        }

        foreach (var node in added)
        {
            RefreshNode(node);
        }

        UpdateHighlight();

        _updatingSelection = true;

        try
        {
            SelectedNode = primary;
        }
        finally
        {
            _updatingSelection = false;
        }

        if (removed.Count > 0 || added.Count > 0)
        {
            SelectionChanged?.Invoke(this, new NetworkGraphSelectionChangedEventArgs(added, removed));
        }
    }

    private void ReconcileSelection()
    {
        if (_selection.Count == 0)
        {
            return;
        }

        var current = new HashSet<NetworkGraphNode>(_nodes);
        var kept = new List<NetworkGraphNode>();

        foreach (var selected in _selection)
        {
            var match = current.Contains(selected) ? selected : _nodes.FirstOrDefault(n => n.Id == selected.Id);
            if (match != null)
            {
                kept.Add(match);
            }
        }

        SetSelection(kept);
    }
}
