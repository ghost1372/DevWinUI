namespace DevWinUI;

public sealed partial class KeyframeTimeline
{
    private readonly ObservableCollection<KeyframeTimelineKeyframe> _selected = [];
    private KeyframeTimelineKeyframe? _primary;

    public ReadOnlyObservableCollection<KeyframeTimelineKeyframe> SelectedKeyframes { get; }

    public KeyframeTimelineKeyframe? SelectedKeyframe
    {
        get => _primary;
        set => SetSelection(value is null ? [] : [value], value);
    }

    public event TypedEventHandler<KeyframeTimeline, KeyframeTimelineKeyframe?>? SelectedKeyframeChanged;

    public event TypedEventHandler<KeyframeTimeline, EventArgs>? SelectionChanged;

    public void SelectAll() => SetSelection(GetOrderedKeyframes(), _primary);

    public void ClearSelection() => SetSelection([], null);

    private void SetSelection(List<KeyframeTimelineKeyframe> keyframes, KeyframeTimelineKeyframe? preferredPrimary)
    {
        var next = new HashSet<KeyframeTimelineKeyframe>(keyframes);
        var current = new HashSet<KeyframeTimelineKeyframe>(_selected);

        var primary = preferredPrimary is not null && next.Contains(preferredPrimary)
            ? preferredPrimary
            : _primary is not null && next.Contains(_primary)
                ? _primary
                : keyframes.LastOrDefault();

        var changed = false;

        foreach (var keyframe in _selected.Where(keyframe => !next.Contains(keyframe)).ToList())
        {
            keyframe.IsSelected = false;
            _selected.Remove(keyframe);
            changed = true;
        }

        foreach (var keyframe in keyframes)
        {
            if (current.Contains(keyframe) || !next.Contains(keyframe))
            {
                continue;
            }

            keyframe.IsSelected = true;
            _selected.Add(keyframe);
            current.Add(keyframe);
            changed = true;
        }

        var primaryChanged = !ReferenceEquals(_primary, primary);
        _primary = primary;

        if (primaryChanged)
        {
            SelectedKeyframeChanged?.Invoke(this, primary);
        }

        if (changed || primaryChanged)
        {
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private void SelectOnly(KeyframeTimelineKeyframe keyframe)
    {
        SetSelection([keyframe], keyframe);
        EnsureKeyframeVisible(keyframe);
    }

    private void ToggleSelection(KeyframeTimelineKeyframe keyframe)
    {
        var next = _selected.ToList();
        var added = !next.Remove(keyframe);

        if (added)
        {
            next.Add(keyframe);
        }

        SetSelection(next, added ? keyframe : null);
    }

    private void ExtendSelectionTo(KeyframeTimelineKeyframe keyframe)
    {
        var anchor = _primary ?? keyframe;
        var anchorTrack = GetTrack(anchor);
        var targetTrack = GetTrack(keyframe);

        if (anchorTrack is null || targetTrack is null)
        {
            SelectOnly(keyframe);
            return;
        }

        var anchorIndex = _rows.FindIndex(row => ReferenceEquals(row.Track, anchorTrack));
        var targetIndex = _rows.FindIndex(row => ReferenceEquals(row.Track, targetTrack));

        if (anchorIndex < 0 || targetIndex < 0)
        {
            SelectOnly(keyframe);
            return;
        }

        var firstTrack = Math.Min(anchorIndex, targetIndex);
        var lastTrack = Math.Max(anchorIndex, targetIndex);
        var start = Math.Min(anchor.Time, keyframe.Time) - TimeEpsilon;
        var end = Math.Max(anchor.Time, keyframe.Time) + TimeEpsilon;
        var range = new List<KeyframeTimelineKeyframe>();

        for (var i = firstTrack; i <= lastTrack; i++)
        {
            if (_rows[i].Track is { } track && IsInteractiveTrack(track))
            {
                range.AddRange(track.Keyframes.Where(candidate => candidate.Time >= start && candidate.Time <= end));
            }
        }

        SetSelection(range, anchor);
    }

    private List<KeyframeTimelineKeyframe> GetOrderedKeyframes() =>
        [.. GetDisplayedTracks()
            .Where(IsInteractiveTrack)
            .SelectMany((track, index) => track.Keyframes.Select(keyframe => (Keyframe: keyframe, Index: index)))
            .OrderBy(item => item.Keyframe.Time)
            .ThenBy(item => item.Index)
            .Select(item => item.Keyframe)];
}
