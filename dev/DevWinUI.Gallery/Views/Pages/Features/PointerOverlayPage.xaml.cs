using Windows.Foundation;

namespace DevWinUIGallery.Views;

public sealed partial class PointerOverlayPage : Page
{
    public PointerOverlayPage()
    {
        InitializeComponent();
    }

    public static Size ToSize(double value)
    {
        return new Size(value, value);
    }
}
