using System.ComponentModel;

namespace DevWinUI;

internal partial class KeyframeTimelineGroupHeader
{
    private KeyframeTimelineTrackGroup? _source;

    public static readonly DependencyProperty GroupNameProperty =
        DependencyProperty.Register(nameof(GroupName), typeof(string), typeof(KeyframeTimelineGroupHeader), new PropertyMetadata(string.Empty));

    public string GroupName
    {
        get => (string)GetValue(GroupNameProperty);
        set => SetValue(GroupNameProperty, value);
    }

    internal void Connect(KeyframeTimelineTrackGroup group)
    {
        _source = group;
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

        GroupName = _source.Name;
    }
}
