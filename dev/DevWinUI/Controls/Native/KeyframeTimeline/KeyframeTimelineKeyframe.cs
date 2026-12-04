using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace DevWinUI;

public sealed partial class KeyframeTimelineKeyframe : INotifyPropertyChanged
{
    private double _time;
    private double _value;
    private KeyframeTimelineEasing _easing;
    private Point _controlPoint1 = new(0.42, 0);
    private Point _controlPoint2 = new(0.58, 1);

    public KeyframeTimelineKeyframe(double time)
    {
        _time = time;
    }

    public KeyframeTimelineKeyframe(double time, double value, KeyframeTimelineEasing easing = KeyframeTimelineEasing.Linear)
    {
        _time = time;
        _value = value;
        _easing = easing;
    }

    public double Time
    {
        get => _time;
        set => SetField(ref _time, value);
    }

    public double Value
    {
        get => _value;
        set => SetField(ref _value, value);
    }

    public KeyframeTimelineEasing Easing
    {
        get => _easing;
        set => SetField(ref _easing, value);
    }

    public Point ControlPoint1
    {
        get => _controlPoint1;
        set => SetField(ref _controlPoint1, new Point(Math.Clamp(value.X, 0, 1), value.Y));
    }

    public Point ControlPoint2
    {
        get => _controlPoint2;
        set => SetField(ref _controlPoint2, new Point(Math.Clamp(value.X, 0, 1), value.Y));
    }

    public bool IsSelected
    {
        get;
        internal set => SetField(ref field, value);
    }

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
