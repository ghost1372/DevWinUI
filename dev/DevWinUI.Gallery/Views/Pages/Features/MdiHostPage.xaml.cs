using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Xaml.Media;
using WinRT.Interop;

namespace DevWinUIGallery.Views;

public sealed partial class MdiHostPage : Page
{
    private const string DefaultEmptyText = "Child windows are real windows owned by this one";

    private int _count;

    public MdiHostPage()
    {
        InitializeComponent();
    }

    private Window CreateChildWindow()
    {
        var window = new Window
        {
            Title = $"Window {++_count}",
            SystemBackdrop = new MicaBackdrop { Kind = MicaKind.BaseAlt },
        };

        window.Content = new MdiChildContent(WindowNative.GetWindowHandle(window));
        return window;
    }

    private void NewButton_Click(object sender, RoutedEventArgs e) => Mdi.Open(CreateChildWindow(), 420, 300);

    private void CascadeButton_Click(object sender, RoutedEventArgs e) => Mdi.Cascade();

    private void TileButton_Click(object sender, RoutedEventArgs e) => Mdi.Tile();

    private void CloseAllButton_Click(object sender, RoutedEventArgs e) => Mdi.CloseAll();

    private void Mdi_ActiveWindowChanged(MdiHost sender, Window? window)
    {
        ActiveText.Text = window is null ? "No child window active" : $"Active: {window.Title}";
    }

    private void ControlExample_ResetRequested(object? sender, EventArgs e)
    {
        Mdi.CloseAll();
        Mdi.ConfineToHost = false;
        Mdi.ShowTaskbar = true;
        Mdi.MinimizeStyle = MdiMinimizeStyle.Taskbar;
        Mdi.EmptyText = DefaultEmptyText;

        _count = 0;
    }
}
