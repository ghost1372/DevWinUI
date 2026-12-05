namespace DevWinUIGallery.Views;

public sealed partial class NetworkGraphForcePage : Page
{
    public NetworkGraphForcePage()
    {
        InitializeComponent();

        List<NetworkGraphNode> nodes =
        [
            new() { Id = "core", Label = "Core", Group = 0 },
            new() { Id = "ui", Label = "UI", Group = 1 },
            new() { Id = "data", Label = "Data", Group = 2 },
            new() { Id = "net", Label = "Network", Group = 3 },
            new() { Id = "button", Label = "Button", Group = 1 },
            new() { Id = "grid", Label = "Grid", Group = 1 },
            new() { Id = "chart", Label = "Chart", Group = 1 },
            new() { Id = "sql", Label = "SQL", Group = 2 },
            new() { Id = "cache", Label = "Cache", Group = 2 },
            new() { Id = "http", Label = "HTTP", Group = 3 },
            new() { Id = "socket", Label = "Socket", Group = 3 },
            new() { Id = "auth", Label = "Auth", Group = 4 },
            new() { Id = "log", Label = "Log", Group = 4 }
        ];

        List<NetworkGraphEdge> edges =
        [
            new() { Source = "core", Target = "ui", Weight = 2 },
            new() { Source = "core", Target = "data", Weight = 2 },
            new() { Source = "core", Target = "net", Weight = 2 },
            new() { Source = "core", Target = "auth" },
            new() { Source = "core", Target = "log" },
            new() { Source = "ui", Target = "button" },
            new() { Source = "ui", Target = "grid" },
            new() { Source = "ui", Target = "chart" },
            new() { Source = "data", Target = "sql" },
            new() { Source = "data", Target = "cache" },
            new() { Source = "net", Target = "http" },
            new() { Source = "net", Target = "socket" },
            new() { Source = "auth", Target = "http" },
            new() { Source = "cache", Target = "http" },
            new() { Source = "chart", Target = "data" }
        ];

        Graph.Nodes = nodes;
        Graph.Edges = edges;
    }

    private void Graph_SelectionChanged(object? sender, NetworkGraphSelectionChangedEventArgs e)
    {
        if (SelectionText is null)
        {
            return;
        }

        SelectionText.Text = Graph.SelectedNodes.Count == 0
            ? "Selected: none"
            : "Selected: " + string.Join(", ", Graph.SelectedNodes.Select(n => n.Label));
    }

    private void SelectAll_Click(object sender, RoutedEventArgs e)
    {
        Graph.SelectAll();
    }

    private void ClearSelection_Click(object sender, RoutedEventArgs e)
    {
        Graph.ClearSelection();
    }

    private void Reheat_Click(object sender, RoutedEventArgs e)
    {
        Graph.Reheat();
    }

    private void ResetLayout_Click(object sender, RoutedEventArgs e)
    {
        Graph.ResetLayout();
    }

    private void UnpinAll_Click(object sender, RoutedEventArgs e)
    {
        Graph.UnpinAll();
    }

    private void ZoomToFit_Click(object sender, RoutedEventArgs e)
    {
        Graph.ZoomToFit();
    }

    private void ControlExample_ResetRequested(object? sender, EventArgs e)
    {
        Graph.SelectionMode = NetworkGraphSelectionMode.Single;
        Graph.LinkDistance = 80;
        Graph.Repulsion = 4000;
        Graph.CenterGravity = 0.03;
        Graph.SpringStrength = 0.08;
        Graph.Damping = 0.6;
        Graph.NodeRadius = 8;
        Graph.ShowLabels = true;
        Graph.PinOnDrag = true;

        Graph.ClearSelection();
        Graph.ResetLayout();
        Graph.ZoomToFit();
    }
}
