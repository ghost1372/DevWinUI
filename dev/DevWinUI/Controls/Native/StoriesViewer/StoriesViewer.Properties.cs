using System.Collections;

namespace DevWinUI;

public partial class StoriesViewer
{
    public IList<StoryItem>? Items
    {
        get { return (IList<StoryItem>?)GetValue(ItemsProperty); }
        set { SetValue(ItemsProperty, value); }
    }

    public static readonly DependencyProperty ItemsProperty =
        DependencyProperty.Register(nameof(Items), typeof(IList<StoryItem>), typeof(StoriesViewer), new PropertyMetadata(null, OnSourceChanged));

    public IEnumerable? ItemsSource
    {
        get { return (IEnumerable?)GetValue(ItemsSourceProperty); }
        set { SetValue(ItemsSourceProperty, value); }
    }

    public static readonly DependencyProperty ItemsSourceProperty =
        DependencyProperty.Register(nameof(ItemsSource), typeof(IEnumerable), typeof(StoriesViewer), new PropertyMetadata(null, OnSourceChanged));

    public DataTemplate? ItemTemplate
    {
        get { return (DataTemplate?)GetValue(ItemTemplateProperty); }
        set { SetValue(ItemTemplateProperty, value); }
    }

    public static readonly DependencyProperty ItemTemplateProperty =
        DependencyProperty.Register(nameof(ItemTemplate), typeof(DataTemplate), typeof(StoriesViewer), new PropertyMetadata(null));

    public int SelectedIndex
    {
        get { return (int)GetValue(SelectedIndexProperty); }
        set { SetValue(SelectedIndexProperty, value); }
    }

    public static readonly DependencyProperty SelectedIndexProperty =
        DependencyProperty.Register(nameof(SelectedIndex), typeof(int), typeof(StoriesViewer), new PropertyMetadata(0, OnSelectedIndexChanged));

    public TimeSpan DefaultDuration
    {
        get { return (TimeSpan)GetValue(DefaultDurationProperty); }
        set { SetValue(DefaultDurationProperty, value); }
    }

    public static readonly DependencyProperty DefaultDurationProperty =
        DependencyProperty.Register(nameof(DefaultDuration), typeof(TimeSpan), typeof(StoriesViewer), new PropertyMetadata(TimeSpan.FromSeconds(5)));

    public bool AutoPlay
    {
        get { return (bool)GetValue(AutoPlayProperty); }
        set { SetValue(AutoPlayProperty, value); }
    }

    public static readonly DependencyProperty AutoPlayProperty =
        DependencyProperty.Register(nameof(AutoPlay), typeof(bool), typeof(StoriesViewer), new PropertyMetadata(true));

    public bool IsPaused
    {
        get { return (bool)GetValue(IsPausedProperty); }
        set { SetValue(IsPausedProperty, value); }
    }

    public static readonly DependencyProperty IsPausedProperty =
        DependencyProperty.Register(nameof(IsPaused), typeof(bool), typeof(StoriesViewer), new PropertyMetadata(false));

    public bool Loop
    {
        get { return (bool)GetValue(LoopProperty); }
        set { SetValue(LoopProperty, value); }
    }

    public static readonly DependencyProperty LoopProperty =
        DependencyProperty.Register(nameof(Loop), typeof(bool), typeof(StoriesViewer), new PropertyMetadata(false, OnLoopChanged));

    public bool IsMuted
    {
        get { return (bool)GetValue(IsMutedProperty); }
        set { SetValue(IsMutedProperty, value); }
    }

    public static readonly DependencyProperty IsMutedProperty =
        DependencyProperty.Register(nameof(IsMuted), typeof(bool), typeof(StoriesViewer), new PropertyMetadata(false, OnIsMutedChanged));

    public bool PauseOnFocusLost
    {
        get { return (bool)GetValue(PauseOnFocusLostProperty); }
        set { SetValue(PauseOnFocusLostProperty, value); }
    }

    public static readonly DependencyProperty PauseOnFocusLostProperty =
        DependencyProperty.Register(nameof(PauseOnFocusLost), typeof(bool), typeof(StoriesViewer), new PropertyMetadata(false, OnPauseOnFocusLostChanged));

    public bool SkipFailedStories
    {
        get { return (bool)GetValue(SkipFailedStoriesProperty); }
        set { SetValue(SkipFailedStoriesProperty, value); }
    }

    public static readonly DependencyProperty SkipFailedStoriesProperty =
        DependencyProperty.Register(nameof(SkipFailedStories), typeof(bool), typeof(StoriesViewer), new PropertyMetadata(false));

    public bool ResumeAtFirstUnseen
    {
        get { return (bool)GetValue(ResumeAtFirstUnseenProperty); }
        set { SetValue(ResumeAtFirstUnseenProperty, value); }
    }

    public static readonly DependencyProperty ResumeAtFirstUnseenProperty =
        DependencyProperty.Register(nameof(ResumeAtFirstUnseen), typeof(bool), typeof(StoriesViewer), new PropertyMetadata(false));

    public int PreloadCount
    {
        get { return (int)GetValue(PreloadCountProperty); }
        set { SetValue(PreloadCountProperty, value); }
    }

    public static readonly DependencyProperty PreloadCountProperty =
        DependencyProperty.Register(nameof(PreloadCount), typeof(int), typeof(StoriesViewer), new PropertyMetadata(1));

    public double BackTapFraction
    {
        get { return (double)GetValue(BackTapFractionProperty); }
        set { SetValue(BackTapFractionProperty, value); }
    }

    public static readonly DependencyProperty BackTapFractionProperty =
        DependencyProperty.Register(nameof(BackTapFraction), typeof(double), typeof(StoriesViewer), new PropertyMetadata(0.3));

    public TimeSpan HoldThreshold
    {
        get { return (TimeSpan)GetValue(HoldThresholdProperty); }
        set { SetValue(HoldThresholdProperty, value); }
    }

    public static readonly DependencyProperty HoldThresholdProperty =
        DependencyProperty.Register(nameof(HoldThreshold), typeof(TimeSpan), typeof(StoriesViewer), new PropertyMetadata(TimeSpan.FromMilliseconds(250), OnHoldThresholdChanged));

    public double SwipeThreshold
    {
        get { return (double)GetValue(SwipeThresholdProperty); }
        set { SetValue(SwipeThresholdProperty, value); }
    }

    public static readonly DependencyProperty SwipeThresholdProperty =
        DependencyProperty.Register(nameof(SwipeThreshold), typeof(double), typeof(StoriesViewer), new PropertyMetadata(60.0));

    public bool CloseOnSwipeDown
    {
        get { return (bool)GetValue(CloseOnSwipeDownProperty); }
        set { SetValue(CloseOnSwipeDownProperty, value); }
    }

    public static readonly DependencyProperty CloseOnSwipeDownProperty =
        DependencyProperty.Register(nameof(CloseOnSwipeDown), typeof(bool), typeof(StoriesViewer), new PropertyMetadata(false));

    public bool IsCloseButtonVisible
    {
        get { return (bool)GetValue(IsCloseButtonVisibleProperty); }
        set { SetValue(IsCloseButtonVisibleProperty, value); }
    }

    public static readonly DependencyProperty IsCloseButtonVisibleProperty =
        DependencyProperty.Register(nameof(IsCloseButtonVisible), typeof(bool), typeof(StoriesViewer), new PropertyMetadata(true, OnIsCloseButtonVisibleChanged));

    public double Progress
    {
        get { return (double)GetValue(ProgressProperty); }
        private set { SetValue(ProgressProperty, value); }
    }

    public static readonly DependencyProperty ProgressProperty =
        DependencyProperty.Register(nameof(Progress), typeof(double), typeof(StoriesViewer), new PropertyMetadata(0.0));

    public bool IsHolding
    {
        get { return (bool)GetValue(IsHoldingProperty); }
        private set { SetValue(IsHoldingProperty, value); }
    }

    public static readonly DependencyProperty IsHoldingProperty =
        DependencyProperty.Register(nameof(IsHolding), typeof(bool), typeof(StoriesViewer), new PropertyMetadata(false, OnIsHoldingChanged));

    public object? HeaderContent
    {
        get { return GetValue(HeaderContentProperty); }
        set { SetValue(HeaderContentProperty, value); }
    }

    public static readonly DependencyProperty HeaderContentProperty =
        DependencyProperty.Register(nameof(HeaderContent), typeof(object), typeof(StoriesViewer), new PropertyMetadata(null));

    public object? FooterContent
    {
        get { return GetValue(FooterContentProperty); }
        set { SetValue(FooterContentProperty, value); }
    }

    public static readonly DependencyProperty FooterContentProperty =
        DependencyProperty.Register(nameof(FooterContent), typeof(object), typeof(StoriesViewer), new PropertyMetadata(null, OnFooterContentChanged));

    public Stretch ImageStretch
    {
        get { return (Stretch)GetValue(ImageStretchProperty); }
        set { SetValue(ImageStretchProperty, value); }
    }

    public static readonly DependencyProperty ImageStretchProperty =
        DependencyProperty.Register(nameof(ImageStretch), typeof(Stretch), typeof(StoriesViewer), new PropertyMetadata(Stretch.UniformToFill));

    public Brush? ProgressBrush
    {
        get { return (Brush?)GetValue(ProgressBrushProperty); }
        set { SetValue(ProgressBrushProperty, value); }
    }

    public static readonly DependencyProperty ProgressBrushProperty =
        DependencyProperty.Register(nameof(ProgressBrush), typeof(Brush), typeof(StoriesViewer), new PropertyMetadata(null, OnBrushChanged));

    public Brush? TrackBrush
    {
        get { return (Brush?)GetValue(TrackBrushProperty); }
        set { SetValue(TrackBrushProperty, value); }
    }

    public static readonly DependencyProperty TrackBrushProperty =
        DependencyProperty.Register(nameof(TrackBrush), typeof(Brush), typeof(StoriesViewer), new PropertyMetadata(null, OnBrushChanged));

    public double SegmentHeight
    {
        get { return (double)GetValue(SegmentHeightProperty); }
        set { SetValue(SegmentHeightProperty, value); }
    }

    public static readonly DependencyProperty SegmentHeightProperty =
        DependencyProperty.Register(nameof(SegmentHeight), typeof(double), typeof(StoriesViewer), new PropertyMetadata(3.0, OnSegmentLayoutChanged));

    public double SegmentSpacing
    {
        get { return (double)GetValue(SegmentSpacingProperty); }
        set { SetValue(SegmentSpacingProperty, value); }
    }

    public static readonly DependencyProperty SegmentSpacingProperty =
        DependencyProperty.Register(nameof(SegmentSpacing), typeof(double), typeof(StoriesViewer), new PropertyMetadata(4.0, OnSegmentLayoutChanged));

    public Thickness ChromePadding
    {
        get { return (Thickness)GetValue(ChromePaddingProperty); }
        set { SetValue(ChromePaddingProperty, value); }
    }

    public static readonly DependencyProperty ChromePaddingProperty =
        DependencyProperty.Register(nameof(ChromePadding), typeof(Thickness), typeof(StoriesViewer), new PropertyMetadata(new Thickness(12, 12, 12, 16)));

    public int ItemCount
    {
        get { return _list?.Count ?? 0; }
    }
}
