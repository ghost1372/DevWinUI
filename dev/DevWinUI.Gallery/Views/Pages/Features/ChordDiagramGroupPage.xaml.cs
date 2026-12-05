namespace DevWinUIGallery.Views;

public sealed partial class ChordDiagramGroupPage : Page
{
    public string[] Categories { get; } = ["None", "Product", "Business", "Operations"];

    public ChordDiagramGroupPage()
    {
        InitializeComponent();

        Chord.Groups = new List<ChordGroup>
        {
            new() { Id = "design", Label = "Design", Category = "Product", BarValue = 42, RingValues = new double?[] { 1.2, 0.6, -0.4 } },
            new() { Id = "eng", Label = "Engineering", Category = "Product", BarValue = 88, RingValues = new double?[] { 0.8, -0.9, 1.4 } },
            new() { Id = "mkt", Label = "Marketing", Category = "Business", BarValue = 35, RingValues = new double?[] { -1.1, 0.2, 0.5 } },
            new() { Id = "sales", Label = "Sales", Category = "Business", BarValue = 64, RingValues = new double?[] { 0.3, 1.0, -1.3 } },
            new() { Id = "support", Label = "Support", Category = "Operations", BarValue = 51, RingValues = new double?[] { -0.6, -0.2, 0.9 } },
            new() { Id = "legal", Label = "Legal", Category = "Operations", BarValue = 18, RingValues = new double?[] { null, -1.5, 0.0 } }
        };

        Chord.Links = new List<ChordLink>
        {
            new() { Source = "design", Target = "eng", Value = 30, TargetValue = 20 },
            new() { Source = "design", Target = "mkt", Value = 18 },
            new() { Source = "eng", Target = "support", Value = 24 },
            new() { Source = "eng", Target = "sales", Value = 10 },
            new() { Source = "mkt", Target = "sales", Value = 28 },
            new() { Source = "sales", Target = "support", Value = 16 },
            new() { Source = "sales", Target = "legal", Value = 12 },
            new() { Source = "support", Target = "legal", Value = 6 },
            new() { Source = "mkt", Target = "legal", Value = 8 }
        };
    }

    public string? HighlightOf(object? value)
    {
        return value is string category && category != "None" ? category : null;
    }

    private void SelectAll_Click(object sender, RoutedEventArgs e)
    {
        Chord.SelectAll();
    }

    private void ClearSelection_Click(object sender, RoutedEventArgs e)
    {
        Chord.ClearSelection();
    }

    private void RotateClockwise_Click(object sender, RoutedEventArgs e)
    {
        Chord.Rotate(15);
    }

    private void RotateCounterClockwise_Click(object sender, RoutedEventArgs e)
    {
        Chord.Rotate(-15);
    }

    private void ResetRotation_Click(object sender, RoutedEventArgs e)
    {
        Chord.ResetRotation();
    }

    private void Chord_GroupHovered(object? sender, ChordGroup? group)
    {
        HoverText.Text = group == null ? string.Empty : $"{group.Label}: {Chord.GetGroupTotal(group.Id):0.##}";
    }

    private void Chord_LinkHovered(object? sender, ChordLink? link)
    {
        HoverText.Text = link == null ? string.Empty : $"{link.Source} ↔ {link.Target}: {link.Value:0.##}";
    }

    private void Chord_SelectionChanged(object? sender, ChordSelectionChangedEventArgs e)
    {
        var parts = new List<string>();

        if (e.SelectedGroups.Count > 0)
        {
            parts.Add($"Groups: {string.Join(", ", e.SelectedGroups.Select(g => g.Label))}");
        }

        if (e.SelectedLinks.Count > 0)
        {
            parts.Add($"Links: {string.Join(", ", e.SelectedLinks.Select(l => $"{l.Source}-{l.Target}"))}");
        }

        SelectionText.Text = string.Join(" | ", parts);
    }
}
