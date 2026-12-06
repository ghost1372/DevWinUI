using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace DevWinUIGallery.Views;

public sealed partial class ChipPage : Page
{
    private static readonly string[] DefaultTags = ["WinUI", "XAML", "C#", "Fluent", "Windows App SDK", "Accessibility"];

    // Chips that were removed from a static (non-bound) group, so Reset can put them back.
    private readonly List<(ChipGroup Group, object Item, int Index)> _removed = [];

    public ChipPage()
    {
        InitializeComponent();
    }

    public ObservableCollection<string> Tags { get; } = new(DefaultTags);

    public ObservableCollection<string> Topics { get; } = ["Design", "Code", "Docs", "Testing"];

    public ObservableCollection<string> ManyTags { get; } = ["Alpha", "Bravo", "Charlie", "Delta", "Echo", "Foxtrot", "Golf", "Hotel", "India", "Juliett", "Kilo", "Lima"];

    public ObservableCollection<string> InputTags { get; } = ["WinUI", "XAML"];

    public ObservableCollection<string> Backlog { get; } = ["Research", "Prototype", "Review"];

    public ObservableCollection<string> Done { get; } = ["Setup"];

    public ObservableCollection<string> EditableTags { get; } = ["Rename me", "And me"];

    public ObservableCollection<string> VerticalTags { get; } = ["Design", "Development", "QA"];

    public string[] SuggestedTags { get; } = ["Accessibility", "Animation", "Composition", "Fluent", "Performance"];

    private int ToInt(double value)
    {
        return double.IsNaN(value) ? 0 : (int)value;
    }

    private static void Fill(ObservableCollection<string> collection, params string[] items)
    {
        collection.Clear();
        foreach (var item in items)
        {
            collection.Add(item);
        }
    }

    private void RestoreRemoved(ChipGroup? group = null)
    {
        // Undo in reverse order so every chip returns to its original index.
        for (int i = _removed.Count - 1; i >= 0; i--)
        {
            var (owner, item, index) = _removed[i];
            if (group is not null && owner != group)
            {
                continue;
            }

            owner.Items.Insert(Math.Min(index, owner.Items.Count), item);
            _removed.RemoveAt(i);
        }
    }

    #region Static chips

    private void StaticChips_ChipRemoveRequested(object? sender, ChipRemoveRequestedEventArgs e)
    {
        if (sender is ChipGroup group && e.Item is not null)
        {
            var index = group.Items.IndexOf(e.Item);
            if (index >= 0)
            {
                group.Items.RemoveAt(index);
                _removed.Add((group, e.Item, index));
            }
        }
    }

    private void GroupDefaults_ResetRequested(object? sender, EventArgs e)
    {
        DefaultsGroup.DefaultKind = ChipKind.Outline;
        DefaultsGroup.DefaultShape = ChipShape.Pill;
        DefaultsGroup.DefaultSize = ChipSize.Medium;
        DefaultsGroup.DefaultIsRemovable = true;
        DefaultsGroup.Orientation = Orientation.Horizontal;
        DefaultsGroup.ChipSpacing = 10;
        DefaultsGroup.AreChipsStretched = false;
        DefaultsGroup.IsEnabled = true;
        RestoreRemoved(DefaultsGroup);
    }

    private void Decorations_ResetRequested(object? sender, EventArgs e)
    {
        RestoreRemoved();
    }

    private void Progress_ResetRequested(object? sender, EventArgs e)
    {
        ProgressSlider.Value = 40;
    }

    #endregion

    #region Removable tags

    private void Tags_ChipRemoveRequested(object? sender, ChipRemoveRequestedEventArgs e)
    {
        if (e.Item is string tag && Tags.Remove(tag))
        {
            StatusText.Text = $"Removed {tag}";
        }
    }

    private void AddTag_Click(object sender, RoutedEventArgs e)
    {
        AddTag();
    }

    private void NewTagBox_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Enter)
        {
            AddTag();
            e.Handled = true;
        }
    }

    private void AddTag()
    {
        var text = NewTagBox.Text.Trim();
        if (text.Length > 0 && !Tags.Contains(text))
        {
            Tags.Add(text);
            StatusText.Text = $"Added {text}";
        }

        NewTagBox.Text = string.Empty;
    }

    private void Tags_ResetRequested(object? sender, EventArgs e)
    {
        Fill(Tags, DefaultTags);
        NewTagBox.Text = string.Empty;
        StatusText.Text = string.Empty;
    }

    #endregion

    #region Selection

    private void Filters_SelectionChanged(object? sender, ChipSelectionChangedEventArgs e)
    {
        // Static chips are their own items; bound groups report the data item.
        if (sender is ChipGroup group && SelectionText is not null)
        {
            var names = group.SelectedItems.Select(item => item is Chip chip ? chip.Text : item.ToString());
            SelectionText.Text = $"Selected: {string.Join(", ", names)}";
        }
    }

    private void Selection_ResetRequested(object? sender, EventArgs e)
    {
        TopicsGroup.SelectedItems.Clear();
        SelectionText.Text = string.Empty;
    }

    private void SelectionStyles_ResetRequested(object? sender, EventArgs e)
    {
        StyledGroup.DefaultSelectionStyle = ChipSelectionStyle.Matching;
    }

    #endregion

    #region Click, overflow, input, reorder, editing, vertical

    private void Actions_ChipClick(object? sender, ChipClickEventArgs e)
    {
        ClickText.Text = $"Clicked {e.Chip.Text}";
    }

    private void Clickable_ResetRequested(object? sender, EventArgs e)
    {
        ClickText.Text = string.Empty;
    }

    private void Overflow_ResetRequested(object? sender, EventArgs e)
    {
        MaxRowsBox.Value = 1;
        OverflowGroup.AppearAnimation = ChipAnimation.Scale;
        OverflowGroup.AreAnimationsEnabled = true;
    }

    private void InputTags_ChipRemoveRequested(object? sender, ChipRemoveRequestedEventArgs e)
    {
        if (e.Item is string tag)
        {
            InputTags.Remove(tag);
        }
    }

    private void Input_ResetRequested(object? sender, EventArgs e)
    {
        InputGroup.IsInputEnabled = true;
        InputGroup.AllowDuplicates = false;
        InputGroup.InputPlaceholderText = "Add a tag";
        Fill(InputTags, "WinUI", "XAML");
    }

    private void Reorder_ResetRequested(object? sender, EventArgs e)
    {
        BacklogGroup.CanReorderChips = true;
        BacklogGroup.AllowChipTransfer = true;
        Fill(Backlog, "Research", "Prototype", "Review");
        Fill(Done, "Setup");
    }

    private void Editing_ResetRequested(object? sender, EventArgs e)
    {
        EditableGroup.DefaultIsEditable = true;
        Fill(EditableTags, "Rename me", "And me");
    }

    private void VerticalTags_ChipRemoveRequested(object? sender, ChipRemoveRequestedEventArgs e)
    {
        if (e.Item is string tag)
        {
            VerticalTags.Remove(tag);
        }
    }

    private void Vertical_ResetRequested(object? sender, EventArgs e)
    {
        Fill(VerticalTags, "Design", "Development", "QA");
    }

    #endregion
}
