using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace DevWinUI;

public partial class SunburstNode : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    public string Label
    {
        get;
        set { Set(ref field, value); }
    } = string.Empty;

    public double Value
    {
        get;
        set { Set(ref field, value); }
    }

    public Brush? Fill
    {
        get;
        set { Set(ref field, value); }
    }

    public double RadialScale
    {
        get;
        set { Set(ref field, value); }
    } = 1;

    public object? Tag
    {
        get;
        set { Set(ref field, value); }
    }

    public IList<SunburstNode> Children
    {
        get;
        set { Set(ref field, value); }
    } = new ObservableCollection<SunburstNode>();

    private void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return;
        }

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
