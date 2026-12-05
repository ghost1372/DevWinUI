using Microsoft.UI.Xaml.Media;

namespace DevWinUIGallery.Views;

public sealed partial class DropCapTextLargePage : Page
{
    public string[] CapFonts { get; } = ["Default", "Georgia", "Cambria", "Segoe UI"];

    public DropCapTextLargePage()
    {
        InitializeComponent();
    }

    public FontFamily? ToFontFamily(object? name)
    {
        return name is string font && font != "Default" ? new FontFamily(font) : null;
    }

    public double ToHeightRatio(object? name)
    {
        return name switch
        {
            "Georgia" => 0.69,
            "Cambria" => 0.67,
            _ => 0.72
        };
    }

    public TextAlignment ToAlignment(bool justify)
    {
        return justify ? TextAlignment.Justify : TextAlignment.Left;
    }

    public double ToIndent(bool indent)
    {
        return indent ? 24 : 0;
    }
}
