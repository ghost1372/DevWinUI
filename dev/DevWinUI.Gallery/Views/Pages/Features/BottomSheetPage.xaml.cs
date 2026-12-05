namespace DevWinUIGallery.Views;

public sealed partial class BottomSheetPage : Page
{
    public BottomSheetPage()
    {
        InitializeComponent();
    }

    private void Show_Click(object sender, RoutedEventArgs e) => SheetMain.Show();

    private void Hide_Click(object sender, RoutedEventArgs e) => SheetMain.Hide();

    private void Expand_Click(object sender, RoutedEventArgs e) => SheetMain.Expand();

    private void Collapse_Click(object sender, RoutedEventArgs e) => SheetMain.Collapse();
}
