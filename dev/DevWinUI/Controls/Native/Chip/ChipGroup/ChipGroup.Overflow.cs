using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;

namespace DevWinUI;

public partial class ChipGroup
{
    private Chip? _overflowChip;
    private Flyout? _overflowFlyout;
    private List<Chip> _hiddenChips = [];
    private readonly Dictionary<Chip, Chip> _mirrors = [];
    private ChipPanel? _flyoutPanel;

    private void AttachOverflow()
    {
        _overflowChip?.Click += OnOverflowClick;
        ApplyOverflowBrushes();
    }

    private void DetachOverflow()
    {
        _overflowChip?.Click -= OnOverflowClick;
        _overflowFlyout?.Hide();
    }

    private void UpdateOverflow(List<ChipEntry> chips)
    {
        _hiddenChips = [.. chips.Where(entry => entry.IsHidden).Select(entry => entry.Chip)];

        if (_overflowChip is null)
        {
            return;
        }

        var count = _hiddenChips.Count;
        _overflowChip.Visibility = count > 0 ? Visibility.Visible : Visibility.Collapsed;

        if (count == 0)
        {
            _overflowFlyout?.Hide();
            return;
        }

        _overflowChip.Text = $"+{count}";
        AutomationProperties.SetName(_overflowChip, string.Format(System.Globalization.CultureInfo.CurrentCulture, OverflowAutomationNameFormat, count));

        if (_overflowFlyout is { IsOpen: true })
        {
            SyncOverflowContent();
        }
    }

    private static void SetAccessibility(Chip chip, bool isHidden)
    {
        AutomationProperties.SetAccessibilityView(chip, isHidden ? AccessibilityView.Raw : AccessibilityView.Content);
    }

    private void OnOverflowClick(object? sender, EventArgs e)
    {
        if (_overflowChip is null || _hiddenChips.Count == 0)
        {
            return;
        }

        _overflowFlyout ??= new Flyout();

        // A fresh panel each time it opens, so nothing animates just because the flyout appeared.
        _mirrors.Clear();
        _flyoutPanel = new ChipPanel { IsWrapping = true, AnimationSource = this };
        _overflowFlyout.Content = new ScrollViewer { MaxWidth = 280, MaxHeight = 240, Content = _flyoutPanel };
        SyncOverflowContent();
        _overflowFlyout.ShowAt(_overflowChip);
    }

    // Updates the flyout in place: rebuilding it would replay every chip's animation on each click.
    private void SyncOverflowContent()
    {
        if (_flyoutPanel is not { } panel)
        {
            return;
        }

        foreach (var source in _mirrors.Keys.Where(source => !_hiddenChips.Contains(source)).ToList())
        {
            panel.Children.Remove(_mirrors[source]);
            _mirrors.Remove(source);
        }

        for (var i = 0; i < _hiddenChips.Count; i++)
        {
            var source = _hiddenChips[i];
            if (!_mirrors.TryGetValue(source, out var mirror))
            {
                mirror = CreateMirror(source);
                _mirrors[source] = mirror;
                panel.Children.Insert(Math.Min(i, panel.Children.Count), mirror);
            }
            else if (panel.Children.IndexOf(mirror) != i)
            {
                ChipAnimator.SetExit(mirror, false);
                panel.Children.Remove(mirror);
                panel.Children.Insert(Math.Min(i, panel.Children.Count), mirror);
            }

            SyncMirror(source, mirror);
        }
    }

    // The originals stay in the group; a mirror forwards clicks and removal to its original.
    private Chip CreateMirror(Chip source)
    {
        var mirror = new Chip();

        mirror.Click += (_, _) =>
        {
            source.Activate();
            mirror.IsSelected = source.IsSelected;
            QueueRefresh();
        };
        mirror.RemoveRequested += (_, _) =>
        {
            source.RequestRemove();
            QueueRefresh();
        };

        return mirror;
    }

    private static void SyncMirror(Chip source, Chip mirror)
    {
        mirror.Text = source.Text;
        mirror.Badge = source.Badge;
        mirror.IconSource = source.IconSource;
        mirror.FadeBrush = source.FadeBrush;
        mirror.SelectionStyle = source.EffectiveSelectionStyle;
        mirror.SelectedBackground = source.SelectedBackground;
        mirror.SelectedBorderBrush = source.SelectedBorderBrush;
        mirror.SelectedForeground = source.SelectedForeground;
        CopyLocal(source, mirror, Chip.StackedBrushProperty);
        CopyLocal(source, mirror, Chip.StackedLayerBrushProperty);
        CopyLocal(source, mirror, Chip.StackedBackLayerBrushProperty);
        mirror.Kind = source.EffectiveKind;
        mirror.IsRemovable = source.CanRemove;
        mirror.Size = source.EffectiveSize;
        mirror.Shape = source.EffectiveShape;
        mirror.Status = source.Status;
        mirror.TintColor = source.TintColor;
        mirror.Progress = source.Progress;
        mirror.StatusDescription = source.StatusDescription;
        mirror.AvatarSource = source.AvatarSource;
        mirror.AvatarDisplayName = source.AvatarDisplayName;
        mirror.SelectedIconSource = source.EffectiveSelectedIcon;
        mirror.IsSelectedIconVisible = source.ShowsSelectedIcon;
        mirror.IsSelected = source.IsSelected;
        mirror.IsEnabled = source.IsEnabled;
        mirror.IsClickEnabled = source.IsInteractive;
        mirror.RemoveButtonAutomationNameFormat = source.RemoveButtonAutomationNameFormat;
    }

    private static void CopyLocal(Chip source, Chip mirror, DependencyProperty property)
    {
        var value = source.ReadLocalValue(property);
        if (value is Microsoft.UI.Xaml.Media.Brush)
        {
            mirror.SetValue(property, value);
        }
    }
}
