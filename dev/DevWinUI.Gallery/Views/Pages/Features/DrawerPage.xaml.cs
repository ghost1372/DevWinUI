namespace DevWinUIGallery.Views;

public sealed partial class DrawerPage : Page
{
    public DrawerPage()
    {
        InitializeComponent();
    }

    public TimeSpan ToDuration(double milliseconds)
    {
        return TimeSpan.FromMilliseconds(milliseconds);
    }

    private void Open_Click(object sender, RoutedEventArgs e) => SampleDrawer.IsOpen = true;

    private void Close_Click(object sender, RoutedEventArgs e) => SampleDrawer.IsOpen = false;

    private void Drawer_Opened(Drawer sender, object? args) => StatusText.Text = "Opened";

    private void Drawer_Closed(Drawer sender, object? args) => StatusText.Text = "Closed";
}
