using Microsoft.UI.Xaml.Markup;

namespace DevWinUI;

[ContentProperty(Name = nameof(Brushes))]
public sealed partial class StreamGraphPalette
{
    public string DisplayName { get; set; } = string.Empty;

    public IList<Brush> Brushes { get; } = [];
}
