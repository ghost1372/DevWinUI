using System.Collections;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace DevWinUI;

public partial class ChipGroup
{
    private AutoSuggestBox? _input;

    public event EventHandler<ChipSubmittedEventArgs>? ChipSubmitted;

    private void AttachInput()
    {
        if (_input is null)
        {
            return;
        }

        _input.TextChanged += OnInputTextChanged;
        _input.QuerySubmitted += OnInputQuerySubmitted;
        _input.PreviewKeyDown += OnInputPreviewKeyDown;
        _input.LostFocus += OnInputLostFocus;
        UpdateInputVisibility();
    }

    private void DetachInput()
    {
        if (_input is null)
        {
            return;
        }

        _input.TextChanged -= OnInputTextChanged;
        _input.QuerySubmitted -= OnInputQuerySubmitted;
        _input.PreviewKeyDown -= OnInputPreviewKeyDown;
        _input.LostFocus -= OnInputLostFocus;
    }
    private void OnInputLostFocus(object sender, RoutedEventArgs e)
    {
        if (!SubmitOnLostFocus || _input is null || XamlRoot is null)
        {
            return;
        }

        if (e.OriginalSource is Microsoft.UI.Xaml.Controls.TextBox { ContextFlyout.IsOpen: true } or Microsoft.UI.Xaml.Controls.TextBox { SelectionFlyout.IsOpen: true })
        {
            return;
        }

        if (_input.IsSuggestionListOpen && FocusManager.GetFocusedElement(XamlRoot) is Microsoft.UI.Xaml.Controls.Primitives.SelectorItem)
        {
            return;
        }

        if (TrySubmit(_input.Text))
        {
            _input.Text = string.Empty;
            _input.ItemsSource = null;
        }
    }
    private void UpdateInputVisibility()
    {
        if (_input is null)
        {
            return;
        }

        _input.Visibility = IsInputEnabled ? Visibility.Visible : Visibility.Collapsed;
        _input.PlaceholderText = InputPlaceholderText;
    }

    private void OnInputTextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
    {
        if (args.Reason != AutoSuggestionBoxTextChangeReason.UserInput)
        {
            return;
        }

        var text = sender.Text;
        if (text.Contains(','))
        {
            // Everything before the last comma is complete; the rest is still being typed.
            var parts = text.Split(',');
            var rejected = parts[..^1].Where(part => part.Trim().Length > 0 && !TrySubmit(part)).ToList();
            rejected.Add(parts[^1].TrimStart());
            sender.Text = string.Join(",", rejected.Where(part => part.Length > 0));
            sender.ItemsSource = null;
            return;
        }

        var query = text.Trim();
        sender.ItemsSource = query.Length == 0 || Suggestions is null
            ? null
            : Suggestions
                .Where(s => s.Contains(query, StringComparison.CurrentCultureIgnoreCase) && (AllowDuplicates || !ContainsText(s)))
                .ToList();
    }

    private void OnInputQuerySubmitted(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs args)
    {
        if (TrySubmit(args.ChosenSuggestion as string ?? args.QueryText))
        {
            sender.Text = string.Empty;
            sender.ItemsSource = null;
        }
    }

    private void OnInputPreviewKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (_input is null || _input.Text.Length > 0)
        {
            return;
        }

        var chips = GetChips();

        if (e.Key == VirtualKey.Back && !e.KeyStatus.WasKeyDown)
        {
            // Hidden chips are skipped so nothing disappears out of sight.
            var last = chips.LastOrDefault(entry => !entry.IsHidden).Chip;
            if (last is not null && last.RequestRemove())
            {
                e.Handled = true;
                _input.Focus(FocusState.Programmatic);
            }
        }
        else if (e.Key == (IsVertical ? VirtualKey.Up : FlowDirection == FlowDirection.RightToLeft ? VirtualKey.Right : VirtualKey.Left))
        {
            var targets = GetFocusTargets(chips);
            if (targets.Count > 0)
            {
                FocusChip(targets[^1], FocusState.Keyboard);
                e.Handled = true;
            }
        }
    }

    private bool TrySubmit(string value)
    {
        var text = value.Trim();
        if (text.Length == 0 || (!AllowDuplicates && ContainsText(text)))
        {
            return false;
        }

        var args = new ChipSubmittedEventArgs(text);
        ChipSubmitted?.Invoke(this, args);

        if (args.Cancel)
        {
            return false;
        }

        if (args.Handled)
        {
            return true;
        }

        if (ItemsSource is null)
        {
            Items.Add(new Chip { Text = args.Text, IsRemovable = true });
            return true;
        }

        if (ItemsSource is IList { IsReadOnly: false, IsFixedSize: false } list)
        {
            list.Add(args.Item);
            return true;
        }

        return false;
    }

    private bool ContainsText(string text)
    {
        return Items.Any(item => string.Equals(item is Chip chip ? chip.Text : item?.ToString(), text, StringComparison.CurrentCultureIgnoreCase))
            || GetChips().Any(entry => string.Equals(entry.Chip.Text, text, StringComparison.CurrentCultureIgnoreCase));
    }

    private static void OnInputPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var group = (ChipGroup)d;
        group.UpdateInputVisibility();
        group.InvalidateChipLayout();
    }
}
