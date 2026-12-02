namespace DevWinUI;

public sealed partial class SankeySelectionChangedEventArgs(
    IReadOnlyList<SankeyNode> addedNodes, IReadOnlyList<SankeyNode> removedNodes,
    IReadOnlyList<SankeyLink> addedLinks, IReadOnlyList<SankeyLink> removedLinks,
    IReadOnlyList<string> addedLegendEntries, IReadOnlyList<string> removedLegendEntries) : EventArgs
{
    public IReadOnlyList<SankeyNode> AddedNodes { get; } = addedNodes;

    public IReadOnlyList<SankeyNode> RemovedNodes { get; } = removedNodes;

    public IReadOnlyList<SankeyLink> AddedLinks { get; } = addedLinks;

    public IReadOnlyList<SankeyLink> RemovedLinks { get; } = removedLinks;

    public IReadOnlyList<string> AddedLegendEntries { get; } = addedLegendEntries;

    public IReadOnlyList<string> RemovedLegendEntries { get; } = removedLegendEntries;
}
