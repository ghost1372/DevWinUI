using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace DevWinUI;

public sealed partial class KeyframeTimeline
{
    protected override void OnKeyDown(KeyRoutedEventArgs e)
    {
        base.OnKeyDown(e);

        if (!IsEnabled || e.Handled)
        {
            return;
        }

        var control = IsKeyDown(VirtualKey.Control);
        var shift = IsKeyDown(VirtualKey.Shift);
        var alt = IsKeyDown(VirtualKey.Menu);
        var step = EffectiveSnapInterval > 0 ? EffectiveSnapInterval : 0.1;

        switch (e.Key)
        {
            case VirtualKey.Space:
                IsPlaying = !IsPlaying;
                e.Handled = true;
                break;
            case VirtualKey.Delete:
                e.Handled = RemoveSelectedKeyframes() > 0;
                break;
            case VirtualKey.Escape when _selected.Count > 0:
                ClearSelection();
                e.Handled = true;
                break;
            case VirtualKey.Left:
                e.Handled = HandleHorizontalKey(-1, control, shift, alt, step);
                break;
            case VirtualKey.Right:
                e.Handled = HandleHorizontalKey(1, control, shift, alt, step);
                break;
            case VirtualKey.Up:
                e.Handled = SelectAdjacentTrack(-1);
                break;
            case VirtualKey.Down:
                e.Handled = SelectAdjacentTrack(1);
                break;
            case VirtualKey.Tab when !control && !alt:
                e.Handled = SelectNextKeyframe(shift ? -1 : 1);
                break;
            case VirtualKey.I when !control && !alt:
                WorkAreaStart = Position;
                e.Handled = true;
                break;
            case VirtualKey.O when !control && !alt:
                WorkAreaEnd = Position;
                e.Handled = true;
                break;
            case VirtualKey.Home:
                Position = 0;
                e.Handled = true;
                break;
            case VirtualKey.End:
                Position = Duration;
                e.Handled = true;
                break;
            case VirtualKey.A when control:
                SelectAll();
                e.Handled = true;
                break;
            case VirtualKey.C when control:
                e.Handled = CopySelectedKeyframes();
                break;
            case VirtualKey.V when control:
                e.Handled = PasteKeyframes() > 0;
                break;
            case VirtualKey.D when control:
                e.Handled = DuplicateSelectedKeyframes() > 0;
                break;
            case VirtualKey.Application:
            case VirtualKey.F10 when shift:
                e.Handled = ShowThumbFlyout();
                break;
        }
    }

    private bool HandleHorizontalKey(int direction, bool control, bool shift, bool alt, double step)
    {
        if (alt)
        {
            return NudgeSelection(direction * step * (shift ? 10 : 1));
        }

        if (control)
        {
            return SelectAdjacentKeyframe(direction);
        }

        Position = Snap(Position + direction * step);
        return true;
    }

    private bool NudgeSelection(double delta)
    {
        if (_selected.Count == 0 || _mode != InteractionMode.None)
        {
            return false;
        }

        var starts = _selected.ToDictionary(keyframe => keyframe, keyframe => keyframe.Time);
        var (lower, upper) = GetDeltaBounds(starts);

        MoveGroup(starts, Math.Clamp(delta, lower, upper));
        CommitMoves(starts);

        if (_primary is not null)
        {
            EnsureKeyframeVisible(_primary);
        }

        return true;
    }

    private bool SelectAdjacentKeyframe(int direction)
    {
        var track = _primary is null
            ? GetDisplayedTracks().FirstOrDefault(candidate => IsInteractiveTrack(candidate) && candidate.Keyframes.Count > 0)
            : GetTrack(_primary);

        if (track is null)
        {
            return false;
        }

        var anchor = _primary?.Time ?? Position;
        var ordered = track.Keyframes.OrderBy(keyframe => keyframe.Time);

        var next = direction > 0
            ? ordered.FirstOrDefault(keyframe => keyframe.Time > anchor + TimeEpsilon)
            : ordered.LastOrDefault(keyframe => keyframe.Time < anchor - TimeEpsilon);

        if (next is null)
        {
            return _primary is not null;
        }

        SelectOnly(next);
        return true;
    }

    private bool SelectAdjacentTrack(int direction)
    {
        var tracks = GetDisplayedTracks();

        if (tracks.Count == 0)
        {
            return false;
        }

        var anchor = _primary?.Time ?? Position;
        var currentTrack = _primary is null ? null : GetTrack(_primary);
        var index = currentTrack is null
            ? (direction > 0 ? -1 : tracks.Count)
            : tracks.IndexOf(currentTrack);

        for (index += direction; index >= 0 && index < tracks.Count; index += direction)
        {
            if (!IsInteractiveTrack(tracks[index]))
            {
                continue;
            }

            var nearest = tracks[index].Keyframes.MinBy(keyframe => Math.Abs(keyframe.Time - anchor));
            if (nearest is not null)
            {
                SelectOnly(nearest);
                return true;
            }
        }

        return _primary is not null;
    }

    private bool SelectNextKeyframe(int direction)
    {
        if (_primary is null)
        {
            return false;
        }

        var ordered = GetOrderedKeyframes();
        var index = ordered.IndexOf(_primary) + direction;

        if (index < 0 || index >= ordered.Count)
        {
            return false;
        }

        SelectOnly(ordered[index]);
        return true;
    }
}
