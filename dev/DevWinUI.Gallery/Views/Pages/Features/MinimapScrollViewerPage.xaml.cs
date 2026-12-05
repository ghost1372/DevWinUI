using System.Text;
using Microsoft.UI.Xaml.Controls;

namespace DevWinUIGallery.Views;

public sealed partial class MinimapScrollViewerPage : Page
{
    private const int LineCount = 600;

    private static readonly int[] DefaultMarkerLines = [40, 180, 330, 520];

    private readonly List<int> _markerLines = new(DefaultMarkerLines);

    public string Code { get; } = BuildCode();

    public MinimapScrollViewerPage()
    {
        InitializeComponent();
        ApplyMarkers();
    }

    private void AddMarker_Click(object sender, RoutedEventArgs e)
    {
        _markerLines.Add(Random.Shared.Next(1, LineCount + 1));
        ApplyMarkers();
    }

    private void ClearMarkers_Click(object sender, RoutedEventArgs e)
    {
        _markerLines.Clear();
        ApplyMarkers();
    }

    private void ControlExample_ResetRequested(object? sender, EventArgs e)
    {
        Viewer.Mode = MinimapScrollViewerMinimapMode.VisualStudio;
        Viewer.MapWidth = 110;
        Viewer.MaxScale = 0.2;
        Viewer.UseSyntaxColors = false;
        Viewer.PreviewWidth = 640;
        Viewer.PreviewHeight = 240;

        _markerLines.Clear();
        _markerLines.AddRange(DefaultMarkerLines);
        ApplyMarkers();
    }

    private void ApplyMarkers()
    {
        Viewer.SetLineMarkers(_markerLines.Select(line => new MinimapScrollViewerMinimapLineMarker(line)));
    }

    private static string BuildCode()
    {
        var builder = new StringBuilder();
        for (var i = 1; i <= LineCount; i++)
        {
            builder.AppendLine($"    <PropertyGroup Label=\"Group{i}\"><Value>{i}</Value></PropertyGroup>");
        }

        return builder.ToString();
    }
}
