using System.ComponentModel;
using Windows.Foundation;

namespace DevWinUIGallery.Views;

public sealed partial class KeyframeTimelinePage : Page
{
    private readonly Stack<Action> _undo = new();
    private KeyframeTimelineTrack _offsetTrack = null!;
    private KeyframeTimelineTrack _scaleTrack = null!;
    private KeyframeTimelineTrack _opacityTrack = null!;
    private KeyframeTimelineTrack _rotationTrack = null!;
    private KeyframeTimelineKeyframe? _watched;
    private bool _updatingInspector;

    public KeyframeTimelinePage()
    {
        InitializeComponent();

        LoadTracks();

        Timeline.RegisterPropertyChangedCallback(KeyframeTimeline.TimeFormatProperty, (_, _) => UpdateStatus());
        Timeline.RegisterPropertyChangedCallback(KeyframeTimeline.FramesPerSecondProperty, (_, _) => UpdateStatus());

        TrackPicker.ItemsSource = Timeline.Tracks;
        TrackPicker.SelectedIndex = 0;
        EasingPicker.ItemsSource = Enum.GetValues<KeyframeTimelineEasing>();

        Unloaded += OnUnloaded;

        ApplyPreview();
        UpdateStatus();
        UpdateInspector();
    }

    public string GetPlayGlyph(bool isPlaying) => isPlaying ? "\uE769" : "\uE768";

    public string GetPlayText(bool isPlaying) => isPlaying ? "Pause" : "Play";

    private static KeyframeTimelineTrack CreateTrack(string name, double defaultValue, params (double Time, double Value, KeyframeTimelineEasing Easing)[] keys)
    {
        var track = new KeyframeTimelineTrack(name) { DefaultValue = defaultValue };

        foreach (var (time, value, easing) in keys)
        {
            track.Keyframes.Add(new KeyframeTimelineKeyframe(time, value, easing));
        }

        return track;
    }

    private void LoadTracks()
    {
        foreach (var track in Timeline.Tracks)
        {
            track.PropertyChanged -= OnTrackPropertyChanged;
        }

        Timeline.Tracks.Clear();

        _offsetTrack = CreateTrack("Offset X", 0,
            (0, 0, KeyframeTimelineEasing.EaseInOut),
            (3, 420, KeyframeTimelineEasing.Hold),
            (6, 420, KeyframeTimelineEasing.EaseOut),
            (10, 0, KeyframeTimelineEasing.Linear));

        _scaleTrack = CreateTrack("Scale", 1,
            (0, 1, KeyframeTimelineEasing.EaseOut),
            (2, 1.4, KeyframeTimelineEasing.EaseInOut),
            (4, 0.8, KeyframeTimelineEasing.CubicBezier),
            (8, 1, KeyframeTimelineEasing.Linear));

        _opacityTrack = CreateTrack("Opacity", 1,
            (0, 1, KeyframeTimelineEasing.Linear),
            (5, 0.3, KeyframeTimelineEasing.EaseIn),
            (9, 1, KeyframeTimelineEasing.Linear));

        _rotationTrack = CreateTrack("Rotation", 0,
            (0, 0, KeyframeTimelineEasing.CubicBezier),
            (6, 180, KeyframeTimelineEasing.EaseInOut),
            (12, 360, KeyframeTimelineEasing.Linear));

        var transform = new KeyframeTimelineTrackGroup("Transform");
        _offsetTrack.Group = transform;
        _scaleTrack.Group = transform;
        _rotationTrack.Group = transform;

        Timeline.Tracks.Add(_offsetTrack);
        Timeline.Tracks.Add(_scaleTrack);
        Timeline.Tracks.Add(_opacityTrack);
        Timeline.Tracks.Add(_rotationTrack);

        foreach (var track in Timeline.Tracks)
        {
            track.PropertyChanged += OnTrackPropertyChanged;
        }
    }

    private void ApplyPreview()
    {
        var time = Timeline.Position;
        var scale = _scaleTrack.Evaluate(time);

        PreviewTransform.TranslateX = _offsetTrack.Evaluate(time);
        PreviewTransform.ScaleX = scale;
        PreviewTransform.ScaleY = scale;
        PreviewTransform.Rotation = _rotationTrack.Evaluate(time);
        PreviewCard.Opacity = Math.Clamp(_opacityTrack.Evaluate(time), 0, 1);
    }

    private void UpdateStatus()
    {
        if (WorkAreaText == null)
        {
            return;
        }

        WorkAreaText.Text = $"Work area: {Timeline.FormatTime(Timeline.WorkAreaStart)} to {Timeline.FormatTime(Timeline.WorkAreaEnd)}";
        PositionText.Text = $"Playhead: {Timeline.FormatTime(Timeline.Position)}";

        var count = Timeline.SelectedKeyframes.Count;
        var keyframe = Timeline.SelectedKeyframe;

        SelectedText.Text = count > 1
            ? $"{count} keyframes selected"
            : keyframe is not null && Timeline.FindTrack(keyframe) is { } track
                ? $"{track.Name} keyframe at {Timeline.FormatTime(keyframe.Time)}"
                : "No keyframe selected";
    }

    private void UpdateInspector()
    {
        var keyframe = Timeline.SelectedKeyframe;
        var hasSelection = keyframe is not null;

        _updatingInspector = true;

        ValueBox.Value = keyframe?.Value ?? double.NaN;
        EasingPicker.SelectedIndex = keyframe is null ? -1 : (int)keyframe.Easing;
        X1Box.Value = keyframe?.ControlPoint1.X ?? double.NaN;
        Y1Box.Value = keyframe?.ControlPoint1.Y ?? double.NaN;
        X2Box.Value = keyframe?.ControlPoint2.X ?? double.NaN;
        Y2Box.Value = keyframe?.ControlPoint2.Y ?? double.NaN;

        _updatingInspector = false;

        ValueBox.IsEnabled = hasSelection;
        EasingPicker.IsEnabled = hasSelection;
        DeleteButton.IsEnabled = hasSelection;
        BezierPanel.Visibility = keyframe?.Easing == KeyframeTimelineEasing.CubicBezier ? Visibility.Visible : Visibility.Collapsed;
    }

    private void PushUndo(Action undo, string description)
    {
        _undo.Push(undo);
        UndoButton.IsEnabled = true;
        EventText.Text = description;
    }

    private void Undo()
    {
        if (!_undo.TryPop(out var undo))
        {
            return;
        }

        undo();
        UndoButton.IsEnabled = _undo.Count > 0;
        EventText.Text = "Undid last edit";

        ApplyPreview();
        UpdateStatus();
        UpdateInspector();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        foreach (var track in Timeline.Tracks)
        {
            track.PropertyChanged -= OnTrackPropertyChanged;
        }

        if (_watched is not null)
        {
            _watched.PropertyChanged -= OnWatchedKeyframeChanged;
            _watched = null;
        }
    }

    private void PlayButton_Click(object sender, RoutedEventArgs e)
    {
        if (Timeline.IsPlaying)
        {
            Timeline.Pause();
        }
        else
        {
            Timeline.Play();
        }
    }

    private void StopButton_Click(object sender, RoutedEventArgs e) => Timeline.Stop();

    private void UndoButton_Click(object sender, RoutedEventArgs e) => Undo();

    private void FitButton_Click(object sender, RoutedEventArgs e) => Timeline.ZoomToFit();

    private void ResetWorkAreaButton_Click(object sender, RoutedEventArgs e) => Timeline.ResetWorkArea();

    private void AddButton_Click(object sender, RoutedEventArgs e)
    {
        if (TrackPicker.SelectedItem is not KeyframeTimelineTrack track)
        {
            return;
        }

        if (track.IsLocked)
        {
            EventText.Text = $"{track.Name} is locked";
            return;
        }

        Timeline.AddKeyframe(track, Timeline.Position);
    }

    private void DeleteButton_Click(object sender, RoutedEventArgs e) => Timeline.RemoveSelectedKeyframes();

    private void Timeline_PositionChanged(KeyframeTimeline sender, double position)
    {
        ApplyPreview();
        UpdateStatus();
    }

    private void Timeline_SelectedKeyframeChanged(KeyframeTimeline sender, KeyframeTimelineKeyframe? keyframe)
    {
        if (_watched is not null)
        {
            _watched.PropertyChanged -= OnWatchedKeyframeChanged;
        }

        _watched = keyframe;

        if (keyframe is not null)
        {
            keyframe.PropertyChanged += OnWatchedKeyframeChanged;

            if (sender.FindTrack(keyframe) is { } track)
            {
                TrackPicker.SelectedItem = track;
            }
        }

        UpdateInspector();
        UpdateStatus();
    }

    private void Timeline_SelectionChanged(KeyframeTimeline sender, EventArgs e) => UpdateStatus();

    private void Timeline_WorkAreaChanged(KeyframeTimeline sender, EventArgs e) => UpdateStatus();

    private void OnTrackPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(KeyframeTimelineTrack.IsMuted))
        {
            ApplyPreview();
        }
    }

    private void Timeline_KeyframesAdded(KeyframeTimeline sender, KeyframeTimelineKeyframesEventArgs e)
    {
        var items = e.Items;

        PushUndo(
            () =>
            {
                foreach (var item in items)
                {
                    item.Track.Keyframes.Remove(item.Keyframe);
                }
            },
            items.Count == 1
                ? $"Added {items[0].Track.Name} keyframe at {Timeline.FormatTime(items[0].Keyframe.Time)}"
                : $"Added {items.Count} keyframes");

        ApplyPreview();
    }

    private void Timeline_KeyframesRemoved(KeyframeTimeline sender, KeyframeTimelineKeyframesEventArgs e)
    {
        var items = e.Items;

        PushUndo(
            () =>
            {
                foreach (var item in items)
                {
                    item.Track.Keyframes.Add(item.Keyframe);
                }
            },
            items.Count == 1
                ? $"Removed {items[0].Track.Name} keyframe at {Timeline.FormatTime(items[0].Keyframe.Time)}"
                : $"Removed {items.Count} keyframes");

        ApplyPreview();
    }

    private void Timeline_KeyframeMoving(KeyframeTimeline sender, KeyframeTimelineMovingEventArgs e)
    {
        if (KeepOrderBox.IsChecked != true)
        {
            return;
        }

        var gap = Math.Max(sender.EffectiveSnapInterval, 0.01);
        var lower = 0.0;
        var upper = sender.Duration;

        foreach (var other in e.Track.Keyframes)
        {
            if (ReferenceEquals(other, e.Keyframe) || sender.SelectedKeyframes.Contains(other))
            {
                continue;
            }

            if (other.Time < e.OldTime)
            {
                lower = Math.Max(lower, other.Time + gap);
            }
            else if (other.Time > e.OldTime)
            {
                upper = Math.Min(upper, other.Time - gap);
            }
        }

        if (lower > upper)
        {
            e.Cancel = true;
            return;
        }

        e.NewTime = Math.Clamp(e.NewTime, lower, upper);
    }

    private void Timeline_KeyframesMoved(KeyframeTimeline sender, KeyframeTimelineKeyframesMovedEventArgs e)
    {
        var moves = e.Moves;

        PushUndo(
            () =>
            {
                foreach (var move in moves)
                {
                    move.Keyframe.Time = move.OldTime;
                }
            },
            moves.Count == 1
                ? $"Moved {moves[0].Track.Name} keyframe from {Timeline.FormatTime(moves[0].OldTime)} to {Timeline.FormatTime(moves[0].NewTime)}"
                : $"Moved {moves.Count} keyframes");
    }

    private void Timeline_KeyframesEasingChanged(KeyframeTimeline sender, KeyframeTimelineEasingChangedEventArgs e)
    {
        var changes = e.Changes;

        PushUndo(
            () =>
            {
                foreach (var change in changes)
                {
                    change.Keyframe.Easing = change.OldEasing;
                }
            },
            changes.Count == 1
                ? $"Changed easing to {changes[0].NewEasing}"
                : $"Changed easing of {changes.Count} keyframes to {changes[0].NewEasing}");
    }

    private void OnWatchedKeyframeChanged(object? sender, PropertyChangedEventArgs e)
    {
        ApplyPreview();
        UpdateStatus();
        UpdateInspector();
    }

    private void ValueBox_ValueChanged(NumberBox sender, NumberBoxValueChangedEventArgs args)
    {
        if (_updatingInspector
            || Timeline.SelectedKeyframe is not { } keyframe
            || double.IsNaN(args.NewValue)
            || keyframe.Value == args.NewValue)
        {
            return;
        }

        var oldValue = keyframe.Value;
        keyframe.Value = args.NewValue;
        PushUndo(() => keyframe.Value = oldValue, $"Changed value to {args.NewValue:0.###}");
    }

    private void EasingPicker_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_updatingInspector
            || Timeline.SelectedKeyframe is not { } keyframe
            || EasingPicker.SelectedItem is not KeyframeTimelineEasing easing
            || keyframe.Easing == easing)
        {
            return;
        }

        var oldEasing = keyframe.Easing;
        keyframe.Easing = easing;
        PushUndo(() => keyframe.Easing = oldEasing, $"Changed easing to {easing}");
    }

    private void BezierBox_ValueChanged(NumberBox sender, NumberBoxValueChangedEventArgs args)
    {
        if (_updatingInspector
            || Timeline.SelectedKeyframe is not { } keyframe
            || double.IsNaN(X1Box.Value)
            || double.IsNaN(Y1Box.Value)
            || double.IsNaN(X2Box.Value)
            || double.IsNaN(Y2Box.Value))
        {
            return;
        }

        var oldPoint1 = keyframe.ControlPoint1;
        var oldPoint2 = keyframe.ControlPoint2;
        var point1 = new Point(X1Box.Value, Y1Box.Value);
        var point2 = new Point(X2Box.Value, Y2Box.Value);

        if (point1 == oldPoint1 && point2 == oldPoint2)
        {
            return;
        }

        keyframe.ControlPoint1 = point1;
        keyframe.ControlPoint2 = point2;

        PushUndo(() =>
        {
            keyframe.ControlPoint1 = oldPoint1;
            keyframe.ControlPoint2 = oldPoint2;
        }, "Changed Bézier curve");
    }

    private void ControlExample_ResetRequested(object? sender, EventArgs e)
    {
        Timeline.Stop();
        Timeline.ClearSelection();

        Timeline.IsLooping = true;
        Timeline.PlaybackRate = 1;
        Timeline.TimeFormat = KeyframeTimelineTimeFormat.Seconds;
        Timeline.FramesPerSecond = 30;
        Timeline.SnapToPlayhead = true;
        Timeline.SnapToKeyframes = true;
        Timeline.PixelsPerSecond = 100;
        Timeline.ResetWorkArea();

        KeepOrderBox.IsChecked = true;

        _undo.Clear();
        UndoButton.IsEnabled = false;
        EventText.Text = "No edits yet";

        LoadTracks();
        TrackPicker.SelectedIndex = 0;

        ApplyPreview();
        UpdateStatus();
        UpdateInspector();
    }
}
