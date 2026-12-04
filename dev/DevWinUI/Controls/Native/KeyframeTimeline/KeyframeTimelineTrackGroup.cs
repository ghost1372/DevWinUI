using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace DevWinUI;

public sealed partial class KeyframeTimelineTrackGroup(string name) : INotifyPropertyChanged
{
    public string Name
    {
        get;
        set => SetField(ref field, value);
    } = name;

    public bool IsExpanded
    {
        get;
        set => SetField(ref field, value);
    } = true;

    public object? Tag { get; set; }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void SetField<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return;
        }

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
