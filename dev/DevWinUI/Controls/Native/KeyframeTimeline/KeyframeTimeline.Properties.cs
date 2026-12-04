namespace DevWinUI;

public partial class KeyframeTimeline
{
    public double Duration
    {
        get { return (double)GetValue(DurationProperty); }
        set { SetValue(DurationProperty, value); }
    }

    public static readonly DependencyProperty DurationProperty =
        DependencyProperty.Register(nameof(Duration), typeof(double), typeof(KeyframeTimeline), new PropertyMetadata(10.0, OnDurationChanged));

    public double Position
    {
        get { return (double)GetValue(PositionProperty); }
        set { SetValue(PositionProperty, value); }
    }

    public static readonly DependencyProperty PositionProperty =
        DependencyProperty.Register(nameof(Position), typeof(double), typeof(KeyframeTimeline), new PropertyMetadata(0.0, OnPositionChanged));

    public double PixelsPerSecond
    {
        get { return (double)GetValue(PixelsPerSecondProperty); }
        set { SetValue(PixelsPerSecondProperty, value); }
    }

    public static readonly DependencyProperty PixelsPerSecondProperty =
        DependencyProperty.Register(nameof(PixelsPerSecond), typeof(double), typeof(KeyframeTimeline), new PropertyMetadata(100.0, OnPixelsPerSecondChanged));

    public KeyframeTimelineTimeFormat TimeFormat
    {
        get { return (KeyframeTimelineTimeFormat)GetValue(TimeFormatProperty); }
        set { SetValue(TimeFormatProperty, value); }
    }

    public static readonly DependencyProperty TimeFormatProperty =
        DependencyProperty.Register(nameof(TimeFormat), typeof(KeyframeTimelineTimeFormat), typeof(KeyframeTimeline), new PropertyMetadata(KeyframeTimelineTimeFormat.Seconds, OnTimeFormatChanged));

    public double FramesPerSecond
    {
        get { return (double)GetValue(FramesPerSecondProperty); }
        set { SetValue(FramesPerSecondProperty, value); }
    }

    public static readonly DependencyProperty FramesPerSecondProperty =
        DependencyProperty.Register(nameof(FramesPerSecond), typeof(double), typeof(KeyframeTimeline), new PropertyMetadata(30.0, OnFramesPerSecondChanged));

    public double TrackHeight
    {
        get { return (double)GetValue(TrackHeightProperty); }
        set { SetValue(TrackHeightProperty, value); }
    }

    public static readonly DependencyProperty TrackHeightProperty =
        DependencyProperty.Register(nameof(TrackHeight), typeof(double), typeof(KeyframeTimeline), new PropertyMetadata(DefaultTrackHeight, OnTrackHeightChanged));

    public double GroupHeight
    {
        get { return (double)GetValue(GroupHeightProperty); }
        set { SetValue(GroupHeightProperty, value); }
    }

    public static readonly DependencyProperty GroupHeightProperty =
        DependencyProperty.Register(nameof(GroupHeight), typeof(double), typeof(KeyframeTimeline), new PropertyMetadata(DefaultGroupHeight, OnGroupHeightChanged));

    public double RulerHeight
    {
        get { return (double)GetValue(RulerHeightProperty); }
        set { SetValue(RulerHeightProperty, value); }
    }

    public static readonly DependencyProperty RulerHeightProperty =
        DependencyProperty.Register(nameof(RulerHeight), typeof(double), typeof(KeyframeTimeline), new PropertyMetadata(DefaultRulerHeight, OnRulerHeightChanged));

    public double HeaderWidth
    {
        get { return (double)GetValue(HeaderWidthProperty); }
        set { SetValue(HeaderWidthProperty, value); }
    }

    public static readonly DependencyProperty HeaderWidthProperty =
        DependencyProperty.Register(nameof(HeaderWidth), typeof(double), typeof(KeyframeTimeline), new PropertyMetadata(DefaultHeaderWidth, OnHeaderWidthChanged));

    public double WorkAreaStart
    {
        get { return (double)GetValue(WorkAreaStartProperty); }
        set { SetValue(WorkAreaStartProperty, value); }
    }

    public static readonly DependencyProperty WorkAreaStartProperty =
        DependencyProperty.Register(nameof(WorkAreaStart), typeof(double), typeof(KeyframeTimeline), new PropertyMetadata(0.0, OnWorkAreaStartChanged));

    public double WorkAreaEnd
    {
        get { return (double)GetValue(WorkAreaEndProperty); }
        set { SetValue(WorkAreaEndProperty, value); }
    }

    public static readonly DependencyProperty WorkAreaEndProperty =
        DependencyProperty.Register(nameof(WorkAreaEnd), typeof(double), typeof(KeyframeTimeline), new PropertyMetadata(10.0, OnWorkAreaEndChanged));

    public double SnapInterval
    {
        get { return (double)GetValue(SnapIntervalProperty); }
        set { SetValue(SnapIntervalProperty, value); }
    }

    public static readonly DependencyProperty SnapIntervalProperty =
        DependencyProperty.Register(nameof(SnapInterval), typeof(double), typeof(KeyframeTimeline), new PropertyMetadata(0.1));

    public bool SnapToPlayhead
    {
        get { return (bool)GetValue(SnapToPlayheadProperty); }
        set { SetValue(SnapToPlayheadProperty, value); }
    }

    public static readonly DependencyProperty SnapToPlayheadProperty =
        DependencyProperty.Register(nameof(SnapToPlayhead), typeof(bool), typeof(KeyframeTimeline), new PropertyMetadata(true));

    public bool SnapToKeyframes
    {
        get { return (bool)GetValue(SnapToKeyframesProperty); }
        set { SetValue(SnapToKeyframesProperty, value); }
    }

    public static readonly DependencyProperty SnapToKeyframesProperty =
        DependencyProperty.Register(nameof(SnapToKeyframes), typeof(bool), typeof(KeyframeTimeline), new PropertyMetadata(true));

    public double SnapThreshold
    {
        get { return (double)GetValue(SnapThresholdProperty); }
        set { SetValue(SnapThresholdProperty, value); }
    }

    public static readonly DependencyProperty SnapThresholdProperty =
        DependencyProperty.Register(nameof(SnapThreshold), typeof(double), typeof(KeyframeTimeline), new PropertyMetadata(8.0));

    public bool FollowPlayhead
    {
        get { return (bool)GetValue(FollowPlayheadProperty); }
        set { SetValue(FollowPlayheadProperty, value); }
    }

    public static readonly DependencyProperty FollowPlayheadProperty =
        DependencyProperty.Register(nameof(FollowPlayhead), typeof(bool), typeof(KeyframeTimeline), new PropertyMetadata(true));

    public bool IsPlaying
    {
        get { return (bool)GetValue(IsPlayingProperty); }
        set { SetValue(IsPlayingProperty, value); }
    }

    public static readonly DependencyProperty IsPlayingProperty =
        DependencyProperty.Register(nameof(IsPlaying), typeof(bool), typeof(KeyframeTimeline), new PropertyMetadata(false, OnIsPlayingChanged));

    public bool IsLooping
    {
        get { return (bool)GetValue(IsLoopingProperty); }
        set { SetValue(IsLoopingProperty, value); }
    }

    public static readonly DependencyProperty IsLoopingProperty =
        DependencyProperty.Register(nameof(IsLooping), typeof(bool), typeof(KeyframeTimeline), new PropertyMetadata(false));

    public double PlaybackRate
    {
        get { return (double)GetValue(PlaybackRateProperty); }
        set { SetValue(PlaybackRateProperty, value); }
    }

    public static readonly DependencyProperty PlaybackRateProperty =
        DependencyProperty.Register(nameof(PlaybackRate), typeof(double), typeof(KeyframeTimeline), new PropertyMetadata(1.0, OnPlaybackRateChanged));

    public KeyframeTimelineEasing DefaultEasing
    {
        get { return (KeyframeTimelineEasing)GetValue(DefaultEasingProperty); }
        set { SetValue(DefaultEasingProperty, value); }
    }

    public static readonly DependencyProperty DefaultEasingProperty =
        DependencyProperty.Register(nameof(DefaultEasing), typeof(KeyframeTimelineEasing), typeof(KeyframeTimeline), new PropertyMetadata(KeyframeTimelineEasing.Linear));

    public Brush? RulerBackground
    {
        get { return (Brush?)GetValue(RulerBackgroundProperty); }
        set { SetValue(RulerBackgroundProperty, value); }
    }

    public static readonly DependencyProperty RulerBackgroundProperty =
        DependencyProperty.Register(nameof(RulerBackground), typeof(Brush), typeof(KeyframeTimeline), new PropertyMetadata(null));

    public Brush? AlternateRowBackground
    {
        get { return (Brush?)GetValue(AlternateRowBackgroundProperty); }
        set { SetValue(AlternateRowBackgroundProperty, value); }
    }

    public static readonly DependencyProperty AlternateRowBackgroundProperty =
        DependencyProperty.Register(nameof(AlternateRowBackground), typeof(Brush), typeof(KeyframeTimeline), new PropertyMetadata(null));

    public Brush? DividerBrush
    {
        get { return (Brush?)GetValue(DividerBrushProperty); }
        set { SetValue(DividerBrushProperty, value); }
    }

    public static readonly DependencyProperty DividerBrushProperty =
        DependencyProperty.Register(nameof(DividerBrush), typeof(Brush), typeof(KeyframeTimeline), new PropertyMetadata(null));

    public Brush? TickBrush
    {
        get { return (Brush?)GetValue(TickBrushProperty); }
        set { SetValue(TickBrushProperty, value); }
    }

    public static readonly DependencyProperty TickBrushProperty =
        DependencyProperty.Register(nameof(TickBrush), typeof(Brush), typeof(KeyframeTimeline), new PropertyMetadata(null));

    public Brush? PlayheadBrush
    {
        get { return (Brush?)GetValue(PlayheadBrushProperty); }
        set { SetValue(PlayheadBrushProperty, value); }
    }

    public static readonly DependencyProperty PlayheadBrushProperty =
        DependencyProperty.Register(nameof(PlayheadBrush), typeof(Brush), typeof(KeyframeTimeline), new PropertyMetadata(null));

    public Brush? SelectionFillBrush
    {
        get { return (Brush?)GetValue(SelectionFillBrushProperty); }
        set { SetValue(SelectionFillBrushProperty, value); }
    }

    public static readonly DependencyProperty SelectionFillBrushProperty =
        DependencyProperty.Register(nameof(SelectionFillBrush), typeof(Brush), typeof(KeyframeTimeline), new PropertyMetadata(null));

    public Brush? SelectionStrokeBrush
    {
        get { return (Brush?)GetValue(SelectionStrokeBrushProperty); }
        set { SetValue(SelectionStrokeBrushProperty, value); }
    }

    public static readonly DependencyProperty SelectionStrokeBrushProperty =
        DependencyProperty.Register(nameof(SelectionStrokeBrush), typeof(Brush), typeof(KeyframeTimeline), new PropertyMetadata(null));

    public Brush? SnapGuideBrush
    {
        get { return (Brush?)GetValue(SnapGuideBrushProperty); }
        set { SetValue(SnapGuideBrushProperty, value); }
    }

    public static readonly DependencyProperty SnapGuideBrushProperty =
        DependencyProperty.Register(nameof(SnapGuideBrush), typeof(Brush), typeof(KeyframeTimeline), new PropertyMetadata(null));

    public Brush? SpanBrush
    {
        get { return (Brush?)GetValue(SpanBrushProperty); }
        set { SetValue(SpanBrushProperty, value); }
    }

    public static readonly DependencyProperty SpanBrushProperty =
        DependencyProperty.Register(nameof(SpanBrush), typeof(Brush), typeof(KeyframeTimeline), new PropertyMetadata(null));

    public Brush? WorkAreaBrush
    {
        get { return (Brush?)GetValue(WorkAreaBrushProperty); }
        set { SetValue(WorkAreaBrushProperty, value); }
    }

    public static readonly DependencyProperty WorkAreaBrushProperty =
        DependencyProperty.Register(nameof(WorkAreaBrush), typeof(Brush), typeof(KeyframeTimeline), new PropertyMetadata(null));

    public Brush? WorkAreaShadeBrush
    {
        get { return (Brush?)GetValue(WorkAreaShadeBrushProperty); }
        set { SetValue(WorkAreaShadeBrushProperty, value); }
    }

    public static readonly DependencyProperty WorkAreaShadeBrushProperty =
        DependencyProperty.Register(nameof(WorkAreaShadeBrush), typeof(Brush), typeof(KeyframeTimeline), new PropertyMetadata(null));

}
