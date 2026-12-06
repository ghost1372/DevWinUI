namespace DevWinUIGallery.Views;

public sealed partial class WordCloudPage : Page
{
    private const string SampleText =
        "WinUI controls are built from templates and styles. A custom control exposes dependency properties, " +
        "raises events and draws its visuals on a canvas. Animations make interfaces feel responsive, while " +
        "accessibility keeps controls usable with a keyboard or a screen reader. Good controls handle resizing, " +
        "theming and data binding without extra work. Layout code should stay fast even with hundreds of items, " +
        "so collision checks use a spatial grid. Controls, templates, layout, animation, binding and themes " +
        "are the core ideas behind every reusable control library.";

    public WordCloudPage()
    {
        InitializeComponent();

        Cloud.Items = CreateDefaultItems();
        Cloud.ItemInvoked += Cloud_ItemInvoked;
        Cloud.SelectionChanged += Cloud_SelectionChanged;

        SourceText.Text = SampleText;
    }

    private static List<WordCloudItem> CreateDefaultItems()
    {
        return
        [
            new("WinUI", 100), new("XAML", 85), new("C#", 80), new("Controls", 70), new("Fluent", 65), new("Windows", 60),
            new("Template", 52), new("Animation", 48), new("Binding", 45), new("Layout", 42), new("Canvas", 38), new("Shader", 36),
            new("Theme", 34), new("Brush", 30), new("Geometry", 28), new("Pointer", 26), new("Gallery", 25), new("Library", 24),
            new("Chart", 22), new("Gauge", 20), new("Graph", 20), new("Timeline", 18), new("Marquee", 16), new("Particles", 16),
            new("Gradient", 15), new("Ribbon", 14), new("Radial", 14), new("Sunburst", 13), new("Notification", 12), new("Card", 12),
            new("Hover", 10), new("Drag", 10), new("Dock", 9), new("Acrylic", 9), new("Mica", 8), new("Grid", 8)
        ];
    }

    private void Cloud_ItemInvoked(object? sender, WordCloudItem item)
    {
        ResultText.Text = $"{item.Text} ({item.Weight})";
    }

    private void Cloud_SelectionChanged(object? sender, EventArgs e)
    {
        SelectionText.Text = Cloud.SelectedItems.Count == 0
            ? string.Empty
            : $"Selected: {string.Join(", ", Cloud.SelectedItems.Select(i => i.Text))}";
    }

    private void Shuffle_Click(object sender, RoutedEventArgs e)
    {
        Cloud.Seed = Random.Shared.Next();
    }

    private void ClearSelection_Click(object sender, RoutedEventArgs e)
    {
        Cloud.ClearSelection();
    }

    private void Generate_Click(object sender, RoutedEventArgs e)
    {
        Cloud.ClearSelection();
        Cloud.Items = WordCloudItem.FromText(SourceText.Text, 80);
        ResultText.Text = string.Empty;
    }

    private void ControlExample_ResetRequested(object? sender, EventArgs e)
    {
        Cloud.Shape = WordCloudShape.Rectangle;
        Cloud.Orientation = WordCloudOrientation.Mixed;
        Cloud.WeightScale = WordCloudWeightScale.Sqrt;
        Cloud.Seed = 1;

        Cloud.FillMode = WordCloudFillMode.Gradient;
        Cloud.FillOpacity = 0.85;
        Cloud.GradientHueShift = 45;

        Cloud.AnimateOnBuild = true;
        Cloud.DimOnHover = true;
        Cloud.SelectionMode = WordCloudSelectionMode.Single;
        Cloud.SelectionVisual = WordCloudSelectionVisual.Underline;

        Cloud.ClearSelection();
        Cloud.Items = CreateDefaultItems();
        SourceText.Text = SampleText;
        ResultText.Text = string.Empty;
    }
}
