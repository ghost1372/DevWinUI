using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Input;

namespace DevWinUI;

internal sealed partial class KeyframeTimelineKeyframeThumb : Control
{
    private bool _isPointerOver;
    private bool _isPressed;

    public KeyframeTimelineKeyframeThumb(KeyframeTimeline timeline, KeyframeTimelineKeyframe keyframe, KeyframeTimelineTrack track)
    {
        DefaultStyleKey = typeof(KeyframeTimelineKeyframeThumb);
        Timeline = timeline;
        Keyframe = keyframe;
        Track = track;
        IsEnabledChanged += (_, _) => UpdateVisualState(true);
    }

    public KeyframeTimeline Timeline { get; }

    public KeyframeTimelineKeyframe Keyframe { get; }

    public KeyframeTimelineTrack Track { get; }

    public bool IsSelected
    {
        get { return (bool)GetValue(IsSelectedProperty); }
        set { SetValue(IsSelectedProperty, value); }
    }

    public static readonly DependencyProperty IsSelectedProperty =
        DependencyProperty.Register(nameof(IsSelected), typeof(bool), typeof(KeyframeTimelineKeyframeThumb), new PropertyMetadata(false, OnIsSelectedChanged));

    public KeyframeTimelineEasing Easing
    {
        get { return (KeyframeTimelineEasing)GetValue(EasingProperty); }
        set { SetValue(EasingProperty, value); }
    }

    public static readonly DependencyProperty EasingProperty =
        DependencyProperty.Register(nameof(Easing), typeof(KeyframeTimelineEasing), typeof(KeyframeTimelineKeyframeThumb), new PropertyMetadata(KeyframeTimelineEasing.Linear, OnEasingChanged));

    protected override AutomationPeer OnCreateAutomationPeer() => new KeyframeTimelineKeyframeThumbAutomationPeer(this);

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        UpdateVisualState(false);
        UpdateEasingState(false);
    }

    protected override void OnPointerEntered(PointerRoutedEventArgs e)
    {
        base.OnPointerEntered(e);
        _isPointerOver = true;
        UpdateVisualState(true);
    }

    protected override void OnPointerExited(PointerRoutedEventArgs e)
    {
        base.OnPointerExited(e);
        _isPointerOver = false;
        UpdateVisualState(true);
    }

    protected override void OnPointerPressed(PointerRoutedEventArgs e)
    {
        base.OnPointerPressed(e);
        _isPressed = true;
        UpdateVisualState(true);
    }

    protected override void OnPointerReleased(PointerRoutedEventArgs e)
    {
        base.OnPointerReleased(e);
        _isPressed = false;

        var position = e.GetCurrentPoint(this).Position;
        _isPointerOver = position.X >= 0 && position.Y >= 0 && position.X <= ActualWidth && position.Y <= ActualHeight;

        UpdateVisualState(true);
    }

    protected override void OnPointerCaptureLost(PointerRoutedEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _isPressed = false;
        UpdateVisualState(true);
    }

    protected override void OnPointerCanceled(PointerRoutedEventArgs e)
    {
        base.OnPointerCanceled(e);
        _isPressed = false;
        _isPointerOver = false;
        UpdateVisualState(true);
    }

    private static void OnIsSelectedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var thumb = (KeyframeTimelineKeyframeThumb)d;
        thumb.UpdateVisualState(true);

        if (AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged)
            && FrameworkElementAutomationPeer.FromElement(thumb) is KeyframeTimelineKeyframeThumbAutomationPeer peer)
        {
            peer.RaiseIsSelectedChanged((bool)e.OldValue, (bool)e.NewValue);
        }
    }

    private static void OnEasingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((KeyframeTimelineKeyframeThumb)d).UpdateEasingState(true);
    }

    private void UpdateVisualState(bool useTransitions)
    {
        string state;

        if (!IsEnabled)
        {
            state = "Disabled";
        }
        else if (IsSelected)
        {
            state = _isPressed ? "PressedSelected" : _isPointerOver ? "PointerOverSelected" : "Selected";
        }
        else
        {
            state = _isPressed ? "Pressed" : _isPointerOver ? "PointerOver" : "Normal";
        }

        VisualStateManager.GoToState(this, state, useTransitions);
    }

    private void UpdateEasingState(bool useTransitions)
    {
        VisualStateManager.GoToState(this, Easing.ToString(), useTransitions);
    }
}
