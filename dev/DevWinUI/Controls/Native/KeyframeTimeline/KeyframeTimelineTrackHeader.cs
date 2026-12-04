using System.ComponentModel;
using Microsoft.UI.Xaml.Automation.Peers;

namespace DevWinUI;

internal sealed partial class KeyframeTimelineTrackHeader : Control
{
    public KeyframeTimelineTrackHeader(KeyframeTimelineTrack track, bool isGrouped)
    {
        DefaultStyleKey = typeof(KeyframeTimelineTrackHeader);
        DataContext = track;
        Track = track;
        IsGrouped = isGrouped;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    public KeyframeTimelineTrack Track { get; }

    public bool IsGrouped
    {
        get { return (bool)GetValue(IsGroupedProperty); }
        set { SetValue(IsGroupedProperty, value); }
    }

    public static readonly DependencyProperty IsGroupedProperty =
        DependencyProperty.Register(nameof(IsGrouped), typeof(bool), typeof(KeyframeTimelineTrackHeader), new PropertyMetadata(false, OnIsGroupedChanged));

    protected override AutomationPeer OnCreateAutomationPeer() => new KeyframeTimelineTrackHeaderAutomationPeer(this);

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        UpdateVisibilityState(false);
        UpdateGroupingState(false);
    }

    private static void OnIsGroupedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((KeyframeTimelineTrackHeader)d).UpdateGroupingState(true);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Track.PropertyChanged += OnTrackPropertyChanged;
        UpdateVisibilityState(false);
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        Track.PropertyChanged -= OnTrackPropertyChanged;
    }

    private void OnTrackPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is null or nameof(KeyframeTimelineTrack.IsVisible))
        {
            UpdateVisibilityState(true);
        }
    }

    private void UpdateVisibilityState(bool useTransitions)
    {
        VisualStateManager.GoToState(this, Track.IsVisible ? "Visible" : "Hidden", useTransitions);
    }

    private void UpdateGroupingState(bool useTransitions)
    {
        VisualStateManager.GoToState(this, IsGrouped ? "Grouped" : "Ungrouped", useTransitions);
    }
}
