namespace DevWinUI;

public sealed partial class KeyframeTimeline
{
    private const string EasingGroupName = "KeyframeTimelineEasing";

    private readonly List<ClipboardEntry> _clipboard = [];
    private readonly Dictionary<KeyframeTimelineEasing, RadioMenuFlyoutItem> _easingItems = [];

    private MenuFlyout? _thumbFlyout;
    private MenuFlyoutItem? _pasteItem;

    private readonly record struct ClipboardEntry(
        KeyframeTimelineTrack Track,
        double Offset,
        double Value,
        KeyframeTimelineEasing Easing,
        Point ControlPoint1,
        Point ControlPoint2);

    public bool CanPaste => _clipboard.Any(entry => IsInteractiveTrack(entry.Track));

    public bool CopySelectedKeyframes()
    {
        _clipboard.Clear();

        if (_selected.Count == 0)
        {
            return false;
        }

        var origin = _selected.Min(keyframe => keyframe.Time);

        foreach (var keyframe in _selected)
        {
            var track = GetTrack(keyframe);
            if (track is null)
            {
                continue;
            }

            _clipboard.Add(new ClipboardEntry(
                track,
                keyframe.Time - origin,
                keyframe.Value,
                keyframe.Easing,
                keyframe.ControlPoint1,
                keyframe.ControlPoint2));
        }

        return _clipboard.Count > 0;
    }

    public int PasteKeyframes() => PasteKeyframes(Position);

    public int PasteKeyframes(double time)
    {
        var copies = _clipboard
            .Where(entry => IsInteractiveTrack(entry.Track) && time + entry.Offset <= Duration + TimeEpsilon)
            .Select(entry => (Entry: entry, Time: Math.Round(Math.Clamp(time + entry.Offset, 0, Duration), 6)))
            .ToList();

        return AddCopies(copies);
    }

    public int DuplicateSelectedKeyframes()
    {
        if (_selected.Count == 0)
        {
            return 0;
        }

        var snapshot = _selected
            .Select(keyframe => (Keyframe: keyframe, Track: GetTrack(keyframe)))
            .Where(item => item.Track is not null)
            .ToList();

        if (snapshot.Count == 0)
        {
            return 0;
        }

        var first = snapshot.Min(item => item.Keyframe.Time);
        var last = snapshot.Max(item => item.Keyframe.Time);
        var gap = last - first + (EffectiveSnapInterval > 0 ? EffectiveSnapInterval : 0.1);

        for (var n = 1; last + gap * n <= Duration + TimeEpsilon; n++)
        {
            var offset = gap * n;

            var copies = snapshot
                .Select(item => (
                    Entry: new ClipboardEntry(
                        item.Track!,
                        0,
                        item.Keyframe.Value,
                        item.Keyframe.Easing,
                        item.Keyframe.ControlPoint1,
                        item.Keyframe.ControlPoint2),
                    Time: Math.Round(item.Keyframe.Time + offset, 6)))
                .ToList();

            if (copies.All(copy => copy.Entry.Track.GetKeyframeAt(copy.Time, TimeEpsilon) is null))
            {
                return AddCopies(copies);
            }
        }

        return 0;
    }

    public int SetSelectedKeyframesEasing(KeyframeTimelineEasing easing)
    {
        var changes = new List<KeyframeTimelineEasingChange>();

        foreach (var keyframe in _selected.ToList())
        {
            if (keyframe.Easing == easing)
            {
                continue;
            }

            changes.Add(new KeyframeTimelineEasingChange(keyframe, keyframe.Easing, easing));
            keyframe.Easing = easing;
        }

        if (changes.Count > 0)
        {
            KeyframesEasingChanged?.Invoke(this, new KeyframeTimelineEasingChangedEventArgs(changes));
        }

        return changes.Count;
    }

    private int AddCopies(IReadOnlyList<(ClipboardEntry Entry, double Time)> copies)
    {
        var added = new List<KeyframeTimelineEventArgs>();

        _rebuildSuspended++;

        try
        {
            foreach (var (entry, time) in copies)
            {
                if (entry.Track.GetKeyframeAt(time, TimeEpsilon) is not null)
                {
                    continue;
                }

                var keyframe = new KeyframeTimelineKeyframe(time, entry.Value, entry.Easing)
                {
                    ControlPoint1 = entry.ControlPoint1,
                    ControlPoint2 = entry.ControlPoint2,
                };

                entry.Track.Keyframes.Add(keyframe);
                added.Add(new KeyframeTimelineEventArgs(keyframe, entry.Track));
            }

            if (added.Count > 0)
            {
                SetSelection([.. added.Select(item => item.Keyframe)], null);
            }
        }
        finally
        {
            ResumeRebuild();
        }

        if (added.Count == 0)
        {
            return 0;
        }

        foreach (var item in added)
        {
            KeyframeAdded?.Invoke(this, item);
        }

        KeyframesAdded?.Invoke(this, new KeyframeTimelineKeyframesEventArgs(added));

        if (_primary is not null)
        {
            EnsureKeyframeVisible(_primary);
        }

        return added.Count;
    }

    private bool ShowThumbFlyout()
    {
        if (_thumbFlyout is null || _primary is null || !_thumbs.TryGetValue(_primary, out var thumb))
        {
            return false;
        }

        _thumbFlyout.ShowAt(thumb);
        return true;
    }

    private MenuFlyout CreateThumbFlyout()
    {
        var flyout = new MenuFlyout();
        flyout.Opening += ThumbFlyout_Opening;

        _pasteItem = CreateMenuItem(Strings.KeyframeTimeline_PasteAtPlayhead.GetLocalized(), "Ctrl+V", (_, _) => PasteKeyframes());

        flyout.Items.Add(CreateMenuItem(Strings.KeyframeTimeline_Delete.GetLocalized(), "Del", (_, _) => RemoveSelectedKeyframes()));
        flyout.Items.Add(CreateMenuItem(Strings.KeyframeTimeline_Duplicate.GetLocalized(), "Ctrl+D", (_, _) => DuplicateSelectedKeyframes()));
        flyout.Items.Add(CreateMenuItem(Strings.KeyframeTimeline_Copy.GetLocalized(), "Ctrl+C", (_, _) => CopySelectedKeyframes()));
        flyout.Items.Add(_pasteItem);
        flyout.Items.Add(new MenuFlyoutSeparator());

        var easingMenu = new MenuFlyoutSubItem { Text = Strings.KeyframeTimeline_SetEasing.GetLocalized() };

        foreach (var easing in Enum.GetValues<KeyframeTimelineEasing>())
        {
            var item = new RadioMenuFlyoutItem
            {
                Text = GetEasingDisplayName(easing),
                GroupName = EasingGroupName,
                Tag = easing,
            };

            item.Click += EasingItem_Click;
            _easingItems[easing] = item;
            easingMenu.Items.Add(item);
        }

        flyout.Items.Add(easingMenu);
        return flyout;
    }

    private static MenuFlyoutItem CreateMenuItem(string text, string accelerator, RoutedEventHandler handler)
    {
        var item = new MenuFlyoutItem
        {
            Text = text,
            KeyboardAcceleratorTextOverride = accelerator,
        };

        item.Click += handler;
        return item;
    }

    internal static string GetEasingDisplayName(KeyframeTimelineEasing easing) => easing switch
    {
        KeyframeTimelineEasing.EaseIn => Strings.KeyframeTimeline_EaseIn.GetLocalized(),
        KeyframeTimelineEasing.EaseOut => Strings.KeyframeTimeline_EaseOut.GetLocalized(),
        KeyframeTimelineEasing.EaseInOut => Strings.KeyframeTimeline_EaseInOut.GetLocalized(),
        KeyframeTimelineEasing.CubicBezier => Strings.KeyframeTimeline_CubicBezier.GetLocalized(),
        _ => easing.ToString(),
    };

    private void ThumbFlyout_Opening(object? sender, object e)
    {
        _pasteItem?.IsEnabled = CanPaste;

        var current = _primary?.Easing;

        foreach (var (easing, item) in _easingItems)
        {
            item.IsChecked = easing == current;
        }
    }

    private void EasingItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is RadioMenuFlyoutItem { Tag: KeyframeTimelineEasing easing })
        {
            SetSelectedKeyframesEasing(easing);
        }
    }
}
