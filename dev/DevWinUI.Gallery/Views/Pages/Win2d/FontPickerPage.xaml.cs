using Microsoft.UI.Xaml.Media;

namespace DevWinUIGallery.Views;

public sealed partial class FontPickerPage : Page
{
    public List<FontItem> CustomFonts { get; } =
    [
        new("Segoe UI"),
        new("Consolas"),
        new("Georgia"),
        new("Cambria"),
        new("Code", "Cascadia Code")
    ];

    public FontPickerPage()
    {
        InitializeComponent();
    }

    public FontFamily ToFamily(string? name)
    {
        return new FontFamily(string.IsNullOrWhiteSpace(name) ? "Segoe UI" : name);
    }

    private void Previous_Click(object sender, RoutedEventArgs e) => Picker.SelectPrevious();

    private void Next_Click(object sender, RoutedEventArgs e) => Picker.SelectNext();

    private void Clear_Click(object sender, RoutedEventArgs e) => Picker.ClearSelection();

    private void Open_Click(object sender, RoutedEventArgs e) => Picker.OpenDropDown();

    private void AddFont_Click(object sender, RoutedEventArgs e) => PickerCustom.AddFont(new FontItem("Bahnschrift"));

    private void RemoveFont_Click(object sender, RoutedEventArgs e) => PickerCustom.RemoveFont("Georgia");
}
