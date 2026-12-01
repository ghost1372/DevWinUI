namespace DevWinUI;

public sealed partial class ChordSelectionChangedEventArgs(
    IReadOnlyList<ChordGroup> selectedGroups,
    IReadOnlyList<ChordLink> selectedLinks,
    IReadOnlyList<ChordGroup> addedGroups,
    IReadOnlyList<ChordGroup> removedGroups,
    IReadOnlyList<ChordLink> addedLinks,
    IReadOnlyList<ChordLink> removedLinks) : EventArgs
{
    public IReadOnlyList<ChordGroup> SelectedGroups { get; } = selectedGroups;
    public IReadOnlyList<ChordLink> SelectedLinks { get; } = selectedLinks;
    public IReadOnlyList<ChordGroup> AddedGroups { get; } = addedGroups;
    public IReadOnlyList<ChordGroup> RemovedGroups { get; } = removedGroups;
    public IReadOnlyList<ChordLink> AddedLinks { get; } = addedLinks;
    public IReadOnlyList<ChordLink> RemovedLinks { get; } = removedLinks;
}
