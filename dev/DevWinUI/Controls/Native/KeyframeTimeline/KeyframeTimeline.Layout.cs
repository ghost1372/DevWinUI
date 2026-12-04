using Microsoft.UI.Xaml.Shapes;

namespace DevWinUI;

public sealed partial class KeyframeTimeline
{
    private readonly List<RowInfo> _rows = [];
    private readonly Dictionary<KeyframeTimelineTrack, double> _rowTops = [];
    private readonly Dictionary<KeyframeTimelineTrack, List<SpanInfo>> _spans = [];
    private readonly List<SummaryMarker> _summaryMarkers = [];
    private readonly List<KeyframeTimelineTrackGroup> _watchedGroups = [];

    private Rectangle? _durationDivider;
    private bool _needsHeaders;
    private bool _rebuildQueued;
    private bool _queuedHeaders;

    private readonly record struct RowInfo(KeyframeTimelineTrack? Track, KeyframeTimelineTrackGroup? Group, double Top, double Height);

    private readonly record struct SpanInfo(Rectangle Rect, KeyframeTimelineKeyframe From, KeyframeTimelineKeyframe To);

    private readonly record struct SummaryMarker(Rectangle Rect, double Time);

    private bool IsDisplayed(KeyframeTimelineTrack track) => track.IsVisible && _rowTops.ContainsKey(track);

    private bool IsInteractiveTrack(KeyframeTimelineTrack track) => IsDisplayed(track) && !track.IsLocked;

    private bool IsInteractive(KeyframeTimelineKeyframe keyframe) =>
        _thumbs.TryGetValue(keyframe, out var thumb) && !thumb.Track.IsLocked;

    private List<KeyframeTimelineTrack> GetDisplayedTracks() =>
        [.. _rows.Where(row => row.Track is not null).Select(row => row.Track!)];

    private void QueueRebuild(bool includeHeaders)
    {
        _queuedHeaders |= includeHeaders;

        if (_rebuildQueued)
        {
            return;
        }

        _rebuildQueued = true;

        DispatcherQueue.TryEnqueue(() =>
        {
            var headers = _queuedHeaders;
            _rebuildQueued = false;
            _queuedHeaders = false;
            Rebuild(headers);
        });
    }

    private void Rebuild(bool includeHeaders = false)
    {
        if (_surface is null || _headerPanel is null)
        {
            return;
        }

        _needsHeaders |= includeHeaders;

        if (!_isLoaded || _rebuildSuspended > 0)
        {
            _needsRebuild = true;
            return;
        }

        _needsRebuild = false;

        var rebuildHeaders = _needsHeaders;
        _needsHeaders = false;

        FinishDrag();
        DetachModel();
        _thumbs.Clear();
        _stretchRects.Clear();
        _spans.Clear();
        _summaryMarkers.Clear();
        _durationDivider = null;
        _rowTops.Clear();
        _surface.Children.Clear();

        if (rebuildHeaders)
        {
            _headerPanel.Children.Clear();
        }

        var width = GetSurfaceWidth();
        var height = BuildRows();
        _surface.Width = width;
        _surface.Height = height;

        _stretchRects.Add(AddRect(_surface, 0, 0, width, RulerHeight, nameof(RulerBackground)));

        if (rebuildHeaders)
        {
            var rulerCell = new Border { Height = RulerHeight };
            Bind(rulerCell, Border.BackgroundProperty, nameof(RulerBackground));
            _headerPanel.Children.Add(rulerCell);
        }

        _rulerLayer = new Canvas { IsHitTestVisible = false };
        _surface.Children.Add(_rulerLayer);

        foreach (var track in Tracks)
        {
            track.Keyframes.CollectionChanged += OnKeyframesChanged;
            track.PropertyChanged += OnTrackPropertyChanged;
            _watchedTracks.Add(track);

            if (track.Group is { } group && !_watchedGroups.Contains(group))
            {
                group.PropertyChanged += OnGroupPropertyChanged;
                _watchedGroups.Add(group);
            }
        }

        for (var i = 0; i < _rows.Count; i++)
        {
            var row = _rows[i];

            if (row.Group is { } group)
            {
                BuildGroupRow(group, row, width, rebuildHeaders);
            }
            else if (row.Track is { } track)
            {
                BuildTrackRow(track, row, width, i % 2 == 1, rebuildHeaders);
            }
        }

        _durationDivider = AddRect(_surface, XAt(Duration), 0, 1, height, nameof(DividerBrush));

        _playheadLine?.Height = height;

        _snapGuide?.Height = height;

        _workAreaStartShade?.Height = height;

        _workAreaEndShade?.Height = height;

        UpdateRuler(true);
        UpdatePlayhead();
        UpdateWorkArea();

        if (_selected.Any(keyframe => !IsInteractive(keyframe)))
        {
            SetSelection([.. _selected.Where(IsInteractive)], _primary);
        }
    }

    private double BuildRows()
    {
        _rows.Clear();

        var top = RulerHeight;
        var emitted = new HashSet<KeyframeTimelineTrackGroup>();

        void AddRow(KeyframeTimelineTrack? rowTrack, KeyframeTimelineTrackGroup? rowGroup)
        {
            var height = rowGroup is not null ? GroupHeight : TrackHeight;
            _rows.Add(new RowInfo(rowTrack, rowGroup, top, height));
            top += height;
        }

        foreach (var track in Tracks)
        {
            if (track.Group is not { } group)
            {
                AddRow(track, null);
                continue;
            }

            if (!emitted.Add(group))
            {
                continue;
            }

            AddRow(null, group);

            if (!group.IsExpanded)
            {
                continue;
            }

            foreach (var member in Tracks)
            {
                if (ReferenceEquals(member.Group, group))
                {
                    AddRow(member, null);
                }
            }
        }

        return top;
    }

    private void BuildGroupRow(KeyframeTimelineTrackGroup group, RowInfo row, double width, bool rebuildHeaders)
    {
        if (_surface is null || _headerPanel is null)
        {
            return;
        }

        _stretchRects.Add(AddRect(_surface, 0, row.Top, width, row.Height, nameof(RulerBackground)));
        _stretchRects.Add(AddRect(_surface, 0, row.Top + row.Height - 1, width, 1, nameof(DividerBrush)));

        if (rebuildHeaders)
        {
            var header = new KeyframeTimelineGroupHeader(group) { Height = row.Height };
            header.Connect(group);
            Bind(header, Control.BackgroundProperty, nameof(RulerBackground));
            Bind(header, Control.BorderBrushProperty, nameof(DividerBrush));
            _headerPanel.Children.Add(header);
        }

        if (!group.IsExpanded)
        {
            AddGroupSummary(group, row);
        }
    }

    private void BuildTrackRow(KeyframeTimelineTrack track, RowInfo row, double width, bool isAlternate, bool rebuildHeaders)
    {
        if (_surface is null || _headerPanel is null)
        {
            return;
        }

        if (isAlternate)
        {
            _stretchRects.Add(AddRect(_surface, 0, row.Top, width, row.Height, nameof(AlternateRowBackground)));
        }

        _stretchRects.Add(AddRect(_surface, 0, row.Top + row.Height - 1, width, 1, nameof(DividerBrush)));
        _rowTops[track] = row.Top;

        if (rebuildHeaders)
        {
            var header = new KeyframeTimelineTrackHeader(track, track.Group is not null) { Height = row.Height };
            header.Connect(track);

            if (isAlternate)
            {
                Bind(header, Control.BackgroundProperty, nameof(AlternateRowBackground));
            }

            Bind(header, Control.BorderBrushProperty, nameof(DividerBrush));
            _headerPanel.Children.Add(header);
        }

        if (!track.IsVisible)
        {
            return;
        }

        UpdateSpans(track);

        foreach (var keyframe in track.Keyframes)
        {
            var thumb = CreateThumb(keyframe, track, row.Top);
            _thumbs[keyframe] = thumb;
            keyframe.PropertyChanged += OnKeyframePropertyChanged;
            _surface.Children.Add(thumb);
        }
    }

    private void AddGroupSummary(KeyframeTimelineTrackGroup group, RowInfo row)
    {
        if (_surface is null)
        {
            return;
        }

        var times = Tracks
            .Where(track => ReferenceEquals(track.Group, group) && track.IsVisible)
            .SelectMany(track => track.Keyframes)
            .Select(keyframe => Math.Round(keyframe.Time, 6))
            .Distinct();

        foreach (var time in times)
        {
            var marker = new Rectangle
            {
                Width = SummarySize,
                Height = SummarySize,
                IsHitTestVisible = false,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = new RotateTransform { Angle = 45 },
            };

            Bind(marker, Shape.FillProperty, nameof(TickBrush));
            Canvas.SetLeft(marker, XAt(time) - SummarySize / 2);
            Canvas.SetTop(marker, row.Top + (row.Height - SummarySize) / 2);
            _surface.Children.Add(marker);
            _summaryMarkers.Add(new SummaryMarker(marker, time));
        }
    }

    private void UpdateSpans(KeyframeTimelineTrack track)
    {
        if (_surface is null || !track.IsVisible || !_rowTops.TryGetValue(track, out var top))
        {
            return;
        }

        if (_spans.TryGetValue(track, out var existing))
        {
            foreach (var span in existing)
            {
                _surface.Children.Remove(span.Rect);
            }

            existing.Clear();
        }
        else
        {
            existing = [];
            _spans[track] = existing;
        }

        var keyframes = track.Keyframes.OrderBy(keyframe => keyframe.Time).ToList();

        for (var i = 0; i < keyframes.Count - 1; i++)
        {
            var left = XAt(keyframes[i].Time);
            var right = XAt(keyframes[i + 1].Time);

            if (right - left <= 0)
            {
                continue;
            }

            var rect = AddRect(_surface, left, top + (TrackHeight - SpanHeight) / 2, right - left, SpanHeight, nameof(SpanBrush));
            rect.RadiusX = SpanHeight / 2;
            rect.RadiusY = SpanHeight / 2;
            existing.Add(new SpanInfo(rect, keyframes[i], keyframes[i + 1]));
        }
    }

    private void Relayout()
    {
        if (_surface is null || _headerPanel is null)
        {
            return;
        }

        if (!_isLoaded || _rebuildSuspended > 0 || _needsRebuild)
        {
            _needsRebuild = true;
            return;
        }

        UpdateSurfaceWidth();

        if (_durationDivider is not null)
        {
            Canvas.SetLeft(_durationDivider, XAt(Duration));
        }

        foreach (var (keyframe, thumb) in _thumbs)
        {
            Canvas.SetLeft(thumb, XAt(keyframe.Time) - KeyframeSize / 2);
        }

        foreach (var spans in _spans.Values)
        {
            foreach (var span in spans)
            {
                var left = XAt(span.From.Time);
                Canvas.SetLeft(span.Rect, left);
                span.Rect.Width = XAt(span.To.Time) - left;
            }
        }

        foreach (var (marker, time) in _summaryMarkers)
        {
            Canvas.SetLeft(marker, XAt(time) - SummarySize / 2);
        }

        UpdateRuler(true);
        UpdatePlayhead();
        UpdateWorkArea();
    }

    private double GetSurfaceWidth()
    {
        var viewport = _scroller is not null && _scroller.ActualWidth > 0 ? _scroller.ActualWidth : 0;
        return Math.Max(ContentWidth, viewport);
    }

    private void UpdateSurfaceWidth()
    {
        if (_surface is null || _stretchRects.Count == 0)
        {
            return;
        }

        var width = GetSurfaceWidth();
        if (_surface.Width == width)
        {
            return;
        }

        _surface.Width = width;

        foreach (var rect in _stretchRects)
        {
            rect.Width = width;
        }

        UpdateWorkArea();
    }

    private Rectangle AddRect(Canvas target, double left, double top, double width, double height, string brushPath)
    {
        var rect = new Rectangle
        {
            Width = width,
            Height = height,
            IsHitTestVisible = false,
        };

        Bind(rect, Shape.FillProperty, brushPath);
        Canvas.SetLeft(rect, left);
        Canvas.SetTop(rect, top);
        target.Children.Add(rect);
        return rect;
    }

    private KeyframeTimelineKeyframeThumb CreateThumb(KeyframeTimelineKeyframe keyframe, KeyframeTimelineTrack track, double rowTop)
    {
        var thumb = new KeyframeTimelineKeyframeThumb(this, keyframe, track)
        {
            IsSelected = keyframe.IsSelected,
            Easing = keyframe.Easing,
            IsEnabled = !track.IsLocked,
            IsHitTestVisible = !track.IsLocked,
            ContextFlyout = _thumbFlyout ??= CreateThumbFlyout(),
        };

        Canvas.SetTop(thumb, rowTop + (TrackHeight - KeyframeSize) / 2);
        Canvas.SetLeft(thumb, XAt(keyframe.Time) - KeyframeSize / 2);
        Canvas.SetZIndex(thumb, keyframe.IsSelected ? 5 : 1);

        thumb.PointerPressed += Thumb_PointerPressed;
        thumb.PointerMoved += Thumb_PointerMoved;
        thumb.PointerReleased += Thumb_PointerReleased;
        thumb.PointerCaptureLost += Thumb_PointerCaptureLost;
        thumb.DoubleTapped += Thumb_DoubleTapped;
        thumb.ContextRequested += Thumb_ContextRequested;

        return thumb;
    }

    private void UpdatePlayhead()
    {
        if (_playheadLine is null || _playheadHandle is null)
        {
            return;
        }

        var x = XAt(Position);
        Canvas.SetLeft(_playheadLine, x - _playheadLine.Width / 2);
        Canvas.SetLeft(_playheadHandle, x - _playheadHandle.Width / 2);
    }
}
