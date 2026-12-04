using System.ComponentModel;

namespace DevWinUI;

internal partial class KeyframeTimelineTrackHeader
{
    private KeyframeTimelineTrack? _source;

    public static readonly DependencyProperty TrackNameProperty =
        DependencyProperty.Register(nameof(TrackName), typeof(string), typeof(KeyframeTimelineTrackHeader), new PropertyMetadata(string.Empty));

    public string TrackName
    {
        get => (string)GetValue(TrackNameProperty);
        set => SetValue(TrackNameProperty, value);
    }

    public static readonly DependencyProperty IsTrackVisibleProperty =
        DependencyProperty.Register(nameof(IsTrackVisible), typeof(bool), typeof(KeyframeTimelineTrackHeader), new PropertyMetadata(true, OnIsTrackVisibleChanged));

    public bool IsTrackVisible
    {
        get => (bool)GetValue(IsTrackVisibleProperty);
        set => SetValue(IsTrackVisibleProperty, value);
    }

    public static readonly DependencyProperty IsTrackLockedProperty =
        DependencyProperty.Register(nameof(IsTrackLocked), typeof(bool), typeof(KeyframeTimelineTrackHeader), new PropertyMetadata(false, OnIsTrackLockedChanged));

    public bool IsTrackLocked
    {
        get => (bool)GetValue(IsTrackLockedProperty);
        set => SetValue(IsTrackLockedProperty, value);
    }

    public static readonly DependencyProperty IsTrackMutedProperty =
        DependencyProperty.Register(nameof(IsTrackMuted), typeof(bool), typeof(KeyframeTimelineTrackHeader), new PropertyMetadata(false, OnIsTrackMutedChanged));

    public bool IsTrackMuted
    {
        get => (bool)GetValue(IsTrackMutedProperty);
        set => SetValue(IsTrackMutedProperty, value);
    }

    internal void Connect(KeyframeTimelineTrack track)
    {
        _source = track;
        Pull();
        Loaded += Source_Loaded;
        Unloaded += Source_Unloaded;
    }

    private void Source_Loaded(object sender, RoutedEventArgs e)
    {
        if (_source is null)
        {
            return;
        }

        _source.PropertyChanged -= Source_PropertyChanged;
        _source.PropertyChanged += Source_PropertyChanged;
        Pull();
    }

    private void Source_Unloaded(object sender, RoutedEventArgs e) =>
        _source?.PropertyChanged -= Source_PropertyChanged;

    private void Source_PropertyChanged(object? sender, PropertyChangedEventArgs e) => Pull();

    private void Pull()
    {
        if (_source is null)
        {
            return;
        }

        TrackName = _source.Name;
        IsTrackVisible = _source.IsVisible;
        IsTrackLocked = _source.IsLocked;
        IsTrackMuted = _source.IsMuted;
    }

    private static void OnIsTrackVisibleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var header = (KeyframeTimelineTrackHeader)d;
        var value = (bool)e.NewValue;

        if (header._source is { } source && source.IsVisible != value)
        {
            source.IsVisible = value;
        }
    }

    private static void OnIsTrackLockedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var header = (KeyframeTimelineTrackHeader)d;
        var value = (bool)e.NewValue;

        if (header._source is { } source && source.IsLocked != value)
        {
            source.IsLocked = value;
        }
    }

    private static void OnIsTrackMutedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var header = (KeyframeTimelineTrackHeader)d;
        var value = (bool)e.NewValue;

        if (header._source is { } source && source.IsMuted != value)
        {
            source.IsMuted = value;
        }
    }
}
