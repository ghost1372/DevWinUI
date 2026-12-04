using System.Collections.Specialized;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace DevWinUI;

public sealed partial class KeyframeTimelineTrack : INotifyPropertyChanged
{
    private readonly List<KeyframeTimelineKeyframe> _observed = [];
    private KeyframeTimelineKeyframe[]? _sorted;
    private string _name;

    public KeyframeTimelineTrack(string name)
    {
        _name = name;
        Keyframes.CollectionChanged += OnKeyframesChanged;
    }

    public string Name
    {
        get => _name;
        set => SetField(ref _name, value);
    }

    public bool IsVisible
    {
        get;
        set => SetField(ref field, value);
    } = true;

    public bool IsLocked
    {
        get;
        set => SetField(ref field, value);
    }

    public bool IsMuted
    {
        get;
        set => SetField(ref field, value);
    }

    public KeyframeTimelineTrackGroup? Group
    {
        get;
        set => SetField(ref field, value);
    }

    public double DefaultValue { get; set; }

    public object? Tag { get; set; }

    public ObservableCollection<KeyframeTimelineKeyframe> Keyframes { get; } = [];

    public event PropertyChangedEventHandler? PropertyChanged;

    public double Evaluate(double time) => IsMuted ? DefaultValue : EvaluateCurve(time);

    public KeyframeTimelineKeyframe? GetKeyframeAt(double time, double tolerance = 1e-6)
    {
        return Keyframes.FirstOrDefault(k => Math.Abs(k.Time - time) <= tolerance);
    }

    internal double EvaluateCurve(double time)
    {
        var keys = _sorted ??= [.. Keyframes.OrderBy(k => k.Time)];

        if (keys.Length == 0)
        {
            return DefaultValue;
        }

        if (double.IsNaN(time) || time <= keys[0].Time)
        {
            return keys[0].Value;
        }

        var last = keys[^1];
        if (time >= last.Time)
        {
            return last.Value;
        }

        var index = FindSegment(keys, time);
        var from = keys[index];
        var to = keys[index + 1];
        var span = to.Time - from.Time;

        if (span <= 0)
        {
            return to.Value;
        }

        var eased = KeyframeTimelineEasingFunctions.Ease(from, (time - from.Time) / span);
        return from.Value + (to.Value - from.Value) * eased;
    }

    private static int FindSegment(KeyframeTimelineKeyframe[] keys, double time)
    {
        var low = 0;
        var high = keys.Length - 1;

        while (high - low > 1)
        {
            var middle = (low + high) / 2;

            if (keys[middle].Time <= time)
            {
                low = middle;
            }
            else
            {
                high = middle;
            }
        }

        return low;
    }

    private void OnKeyframesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        foreach (var keyframe in _observed)
        {
            keyframe.PropertyChanged -= OnKeyframePropertyChanged;
        }

        _observed.Clear();

        foreach (var keyframe in Keyframes)
        {
            keyframe.PropertyChanged += OnKeyframePropertyChanged;
            _observed.Add(keyframe);
        }

        _sorted = null;
    }

    private void OnKeyframePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is null or nameof(KeyframeTimelineKeyframe.Time))
        {
            _sorted = null;
        }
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
