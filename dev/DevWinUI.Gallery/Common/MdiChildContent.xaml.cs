namespace DevWinUIGallery.Views;

public sealed partial class MdiChildContent : UserControl
{
    private int _clicks;

    public MdiChildContent(IntPtr handle)
    {
        InitializeComponent();
        HandleText.Text = $"Real window, HWND 0x{handle.ToInt64():X}";
    }

    private void CounterButton_Click(object sender, RoutedEventArgs e)
    {
        CounterText.Text = $"Clicks: {++_clicks}";
    }
}
