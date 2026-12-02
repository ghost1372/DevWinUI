using System.ComponentModel;
using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml.Markup;

namespace DevWinUI;

[ContentProperty(Name = nameof(Children))]
public sealed partial class SpeedDialItem : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    public string Glyph
    {
        get;
        set => Set(ref field, value ?? string.Empty);
    } = string.Empty;

    public string Label
    {
        get;
        set => Set(ref field, value ?? string.Empty);
    } = string.Empty;

    public bool IsEnabled
    {
        get;
        set => Set(ref field, value);
    } = true;

    public object? Tag { get; set; }

    public ObservableCollection<SpeedDialItem> Children { get; } = [];

    private void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (Equals(field, value))
        {
            return;
        }

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
