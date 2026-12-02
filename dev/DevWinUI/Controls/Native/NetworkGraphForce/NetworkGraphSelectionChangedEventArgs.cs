namespace DevWinUI;

public sealed partial class NetworkGraphSelectionChangedEventArgs : EventArgs
{
    internal NetworkGraphSelectionChangedEventArgs(IReadOnlyList<NetworkGraphNode> addedNodes, IReadOnlyList<NetworkGraphNode> removedNodes)
    {
        AddedNodes = addedNodes;
        RemovedNodes = removedNodes;
    }

    public IReadOnlyList<NetworkGraphNode> AddedNodes { get; }

    public IReadOnlyList<NetworkGraphNode> RemovedNodes { get; }
}
