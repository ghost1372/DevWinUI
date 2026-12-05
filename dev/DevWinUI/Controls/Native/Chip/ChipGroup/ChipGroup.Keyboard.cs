using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Input;
using Windows.System;
using Windows.UI.Core;

namespace DevWinUI;

public partial class ChipGroup
{
    private Chip? _currentChip;
    private Chip? _removingChip;
    private int _removingIndex;
    private int _pendingFocusIndex = -1;

    protected override void OnKeyDown(KeyRoutedEventArgs e)
    {
        base.OnKeyDown(e);

        if (e.Handled || XamlRoot is null || FocusManager.GetFocusedElement(XamlRoot) is not Chip focused)
        {
            return;
        }

        var targets = GetFocusTargets(GetChips());
        var index = targets.IndexOf(focused);
        if (index < 0)
        {
            return;
        }

        var isRightToLeft = FlowDirection == FlowDirection.RightToLeft;
        var forward = isRightToLeft ? VirtualKey.Left : VirtualKey.Right;
        var backward = isRightToLeft ? VirtualKey.Right : VirtualKey.Left;

        // "Next" runs along the orientation; the other pair of arrows jumps between rows or columns.
        var next = IsVertical ? VirtualKey.Down : forward;
        var previous = IsVertical ? VirtualKey.Up : backward;

        var isControlDown = InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Control).HasFlag(CoreVirtualKeyStates.Down);
        if (isControlDown && (e.Key == next || e.Key == previous))
        {
            e.Handled = MoveByKeyboard(focused, e.Key == next ? 1 : -1);
            return;
        }

        Chip? target = null;
        if (e.Key == next)
        {
            if (index == targets.Count - 1 && IsInputEnabled && _input is not null)
            {
                e.Handled = _input.Focus(FocusState.Keyboard);
                return;
            }

            target = targets[Math.Min(index + 1, targets.Count - 1)];
        }
        else if (e.Key == previous)
        {
            target = targets[Math.Max(index - 1, 0)];
        }
        else if (e.Key == VirtualKey.Home)
        {
            target = targets[0];
        }
        else if (e.Key == VirtualKey.End)
        {
            target = targets[^1];
        }
        else if (IsVertical && (e.Key == forward || e.Key == backward))
        {
            target = FindInAdjacentColumn(targets, focused, e.Key == forward);
        }
        else if (!IsVertical && e.Key is VirtualKey.Up or VirtualKey.Down)
        {
            target = FindInAdjacentRow(targets, focused, e.Key == VirtualKey.Down);
        }

        if (target is not null)
        {
            FocusChip(target, FocusState.Keyboard);
            e.Handled = true;
        }
    }

    internal void SetCurrentChip(Chip chip)
    {
        if (ReferenceEquals(chip, _overflowChip))
        {
            return;
        }

        _currentChip = chip;
        UpdateTabStops(GetChips());
    }

    internal void PrepareFocusAfterRemoval(Chip chip)
    {
        _removingChip = null;

        if (!IsFocusWithin(chip))
        {
            return;
        }

        _removingIndex = GetFocusTargets(GetChips()).IndexOf(chip);
        _removingChip = chip;
    }

    private void RestoreFocusAfterRemoval(List<ChipEntry> chips)
    {
        if (_removingChip is not { } removed)
        {
            return;
        }

        _removingChip = null;
        if (chips.Any(entry => ReferenceEquals(entry.Chip, removed)))
        {
            return;
        }

        var targets = GetFocusTargets(chips);
        if (targets.Count > 0)
        {
            FocusChip(targets[Math.Clamp(_removingIndex, 0, targets.Count - 1)], FocusState.Keyboard);
        }
        else if (IsInputEnabled)
        {
            _input?.Focus(FocusState.Programmatic);
        }
    }

    private bool IsFocusWithin(Chip chip)
    {
        return XamlRoot is not null && FocusManager.GetFocusedElement(XamlRoot) is DependencyObject focused && IsWithin(focused, chip);
    }

    // The chip may be rebuilt after a move or edit, so wait until it exists and accepts focus.
    private void RestorePendingFocus(List<ChipEntry> chips)
    {
        if (_pendingFocusIndex < 0)
        {
            return;
        }

        if (_pendingFocusIndex >= Items.Count)
        {
            _pendingFocusIndex = -1;
            return;
        }

        var chip = chips.FirstOrDefault(entry => entry.Index == _pendingFocusIndex).Chip;
        if (chip is { IsLoaded: true, CanTakeGroupFocus: true })
        {
            _pendingFocusIndex = -1;
            _currentChip = chip;
            UpdateTabStops(chips);
            chip.Focus(FocusState.Keyboard);
        }
    }

    private List<Chip> GetFocusTargets(List<ChipEntry> chips)
    {
        var targets = chips.Where(entry => !entry.IsHidden && entry.Chip.CanTakeGroupFocus).Select(entry => entry.Chip).ToList();

        if (_overflowChip is { Visibility: Visibility.Visible, IsEnabled: true })
        {
            targets.Add(_overflowChip);
        }

        return targets;
    }

    // Only one chip accepts Tab; arrows move between the rest.
    private void UpdateTabStops(List<ChipEntry> chips)
    {
        var available = chips.Where(entry => !entry.IsHidden && entry.Chip.CanTakeGroupFocus).ToList();

        var current = available.FirstOrDefault(entry => ReferenceEquals(entry.Chip, _currentChip)).Chip
            ?? available.FirstOrDefault(entry => entry.Chip.IsSelected).Chip
            ?? available.FirstOrDefault().Chip;

        // Enable the new stop first so focus always has somewhere to stay.
        current?.SetGroupTabStop(true);

        foreach (var entry in chips)
        {
            if (!ReferenceEquals(entry.Chip, current))
            {
                entry.Chip.SetGroupTabStop(false);
            }
        }
    }

    private void FocusChip(Chip chip, FocusState state)
    {
        if (ReferenceEquals(chip, _overflowChip))
        {
            chip.IsTabStop = true;
        }
        else
        {
            chip.SetGroupTabStop(true);
        }

        chip.Focus(state);
    }

    private Chip? FindInAdjacentRow(List<Chip> targets, Chip from, bool isDown)
    {
        var origin = GetCenter(from);
        var candidates = targets
            .Select(chip => (Chip: chip, Center: GetCenter(chip)))
            .Where(c => isDown ? c.Center.Y > origin.Y + from.ActualHeight / 2 : c.Center.Y < origin.Y - from.ActualHeight / 2)
            .OrderBy(c => Math.Abs(c.Center.Y - origin.Y))
            .ToList();

        if (candidates.Count == 0)
        {
            return null;
        }

        var rowY = candidates[0].Center.Y;
        return candidates
            .Where(c => Math.Abs(c.Center.Y - rowY) < from.ActualHeight / 2)
            .OrderBy(c => Math.Abs(c.Center.X - origin.X))
            .First()
            .Chip;
    }

    // Positions are in the group's own coordinates, which already mirror for right-to-left.
    private Chip? FindInAdjacentColumn(List<Chip> targets, Chip from, bool isForward)
    {
        var origin = GetCenter(from);
        var candidates = targets
            .Select(chip => (Chip: chip, Center: GetCenter(chip)))
            .Where(c => isForward ? c.Center.X > origin.X + from.ActualWidth / 2 : c.Center.X < origin.X - from.ActualWidth / 2)
            .ToList();

        if (candidates.Count == 0)
        {
            return null;
        }

        var columnX = candidates.OrderBy(c => Math.Abs(c.Center.X - origin.X)).First().Center.X;
        return candidates
            .Where(c => Math.Abs(c.Center.X - columnX) < from.ActualWidth)
            .OrderBy(c => Math.Abs(c.Center.Y - origin.Y))
            .First()
            .Chip;
    }

    private Point GetCenter(Chip chip)
    {
        return chip.TransformToVisual(this).TransformPoint(new Point(chip.ActualWidth / 2, chip.ActualHeight / 2));
    }

    private static bool IsWithin(DependencyObject element, DependencyObject ancestor)
    {
        for (var current = element; current is not null; current = VisualTreeHelper.GetParent(current))
        {
            if (ReferenceEquals(current, ancestor))
            {
                return true;
            }
        }

        return false;
    }
}
