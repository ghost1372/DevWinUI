using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace DevWinUI;

public sealed partial class GradientEditorStop : INotifyPropertyChanged
{
    private double _offset;
    private Color _color = Color.FromArgb(255, 255, 255, 255);

    public GradientEditorStop()
    {
    }

    public GradientEditorStop(double offset, Color color)
    {
        _offset = NormalizeOffset(offset, 0);
        _color = color;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public double Offset
    {
        get { return _offset; }
        set { SetField(ref _offset, NormalizeOffset(value, _offset)); }
    }

    public Color Color
    {
        get { return _color; }
        set { SetField(ref _color, value); }
    }

    private static double NormalizeOffset(double value, double fallback)
    {
        return double.IsNaN(value) ? fallback : Math.Clamp(value, 0, 1);
    }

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
