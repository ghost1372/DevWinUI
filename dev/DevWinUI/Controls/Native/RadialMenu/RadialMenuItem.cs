using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace DevWinUI;

public partial class RadialMenuItem : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    public string Label
    {
        get;
        set { SetProperty(ref field, value); }
    } = string.Empty;

    public string Glyph
    {
        get;
        set { SetProperty(ref field, value); }
    } = string.Empty;

    public FontFamily? GlyphFontFamily
    {
        get;
        set { SetProperty(ref field, value); }
    }

    public ImageSource? ImageSource
    {
        get;
        set { SetProperty(ref field, value); }
    }

    public Brush? Fill
    {
        get;
        set { SetProperty(ref field, value); }
    }

    public Brush? RimFill
    {
        get;
        set { SetProperty(ref field, value); }
    }

    public Brush? Foreground
    {
        get;
        set { SetProperty(ref field, value); }
    }

    public Brush? GlyphForeground
    {
        get;
        set { SetProperty(ref field, value); }
    }

    public double Weight
    {
        get;
        set { SetProperty(ref field, value); }
    } = 1;

    public bool IsSpacer
    {
        get;
        set { SetProperty(ref field, value); }
    }

    public bool IsEnabled
    {
        get;
        set { SetProperty(ref field, value); }
    } = true;

    public bool IsCheckable
    {
        get;
        set { SetProperty(ref field, value); }
    }

    public bool IsChecked
    {
        get;
        set { SetProperty(ref field, value); }
    }

    public bool ShowNode
    {
        get;
        set { SetProperty(ref field, value); }
    } = true;

    public string Shortcut
    {
        get;
        set { SetProperty(ref field, value); }
    } = string.Empty;

    public string Description
    {
        get;
        set { SetProperty(ref field, value); }
    } = string.Empty;

    public ICommand? Command
    {
        get;
        set { SetProperty(ref field, value); }
    }

    public object? Tag { get; set; }

    public ObservableCollection<RadialMenuItem> Children { get; } = [];

    private void SetProperty<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return;
        }

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
