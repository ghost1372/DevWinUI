using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml.Input;
using System.Collections.Specialized;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Windows.Media.Core;
using Windows.Media.Playback;
using Windows.System;
using Windows.Win32;
using DispatcherQueueTimer = Microsoft.UI.Dispatching.DispatcherQueueTimer;

namespace DevWinUI;

[TemplatePart(Name = ImagePartName, Type = typeof(Image))]
[TemplatePart(Name = MediaPartName, Type = typeof(MediaPlayerElement))]
[TemplatePart(Name = CustomPartName, Type = typeof(ContentPresenter))]
[TemplatePart(Name = GesturePartName, Type = typeof(Grid))]
[TemplatePart(Name = CloseButtonPartName, Type = typeof(Button))]
[TemplatePart(Name = SegmentHostPartName, Type = typeof(Grid))]
[TemplatePart(Name = CaptionPartName, Type = typeof(TextBlock))]
[TemplatePart(Name = FooterPartName, Type = typeof(ContentPresenter))]
[TemplateVisualState(Name = NormalState, GroupName = InteractionStates)]
[TemplateVisualState(Name = HoldingState, GroupName = InteractionStates)]
[TemplateVisualState(Name = SourceEmptyState, GroupName = SourceStates)]
[TemplateVisualState(Name = SourceImageState, GroupName = SourceStates)]
[TemplateVisualState(Name = SourceMediaState, GroupName = SourceStates)]
[TemplateVisualState(Name = SourceCustomState, GroupName = SourceStates)]
[TemplateVisualState(Name = CaptionHiddenState, GroupName = CaptionStates)]
[TemplateVisualState(Name = CaptionVisibleState, GroupName = CaptionStates)]
[TemplateVisualState(Name = BottomScrimHiddenState, GroupName = ScrimStates)]
[TemplateVisualState(Name = BottomScrimVisibleState, GroupName = ScrimStates)]
[TemplateVisualState(Name = StageResetState, GroupName = StageStates)]
[TemplateVisualState(Name = StageShownState, GroupName = StageStates)]
[TemplateVisualState(Name = CloseButtonVisibleState, GroupName = CloseButtonStates)]
[TemplateVisualState(Name = CloseButtonCollapsedState, GroupName = CloseButtonStates)]
public partial class StoriesViewer : Control
{
    private const string ImagePartName = "PART_Image";
    private const string MediaPartName = "PART_Media";
    private const string CustomPartName = "PART_Custom";
    private const string GesturePartName = "PART_Gesture";
    private const string SegmentHostPartName = "PART_SegmentHost";
    private const string CaptionPartName = "PART_Caption";
    private const string FooterPartName = "PART_Footer";
    private const string CloseButtonPartName = "PART_CloseButton";

    private const string InteractionStates = "InteractionStates";
    private const string NormalState = "Normal";
    private const string HoldingState = "Holding";

    private const string SourceStates = "SourceStates";
    private const string SourceEmptyState = "SourceEmpty";
    private const string SourceImageState = "SourceImage";
    private const string SourceMediaState = "SourceMedia";
    private const string SourceCustomState = "SourceCustom";

    private const string CaptionStates = "CaptionStates";
    private const string CaptionHiddenState = "CaptionHidden";
    private const string CaptionVisibleState = "CaptionVisible";

    private const string ScrimStates = "ScrimStates";
    private const string BottomScrimHiddenState = "BottomScrimHidden";
    private const string BottomScrimVisibleState = "BottomScrimVisible";

    private const string StageStates = "StageStates";
    private const string StageResetState = "StageReset";
    private const string StageShownState = "StageShown";

    private const string CloseButtonStates = "CloseButtonStates";
    private const string CloseButtonVisibleState = "CloseButtonVisible";
    private const string CloseButtonCollapsedState = "CloseButtonCollapsed";

    private const double MaxLoadingMs = 8000;

    public StoryItem? CurrentItem
    {
        get
        {
            var list = _list;
            var index = SelectedIndex;
            return list != null && index >= 0 && index < list.Count ? list[index] : null;
        }
    }

    public event EventHandler<StoriesSelectionChangedEventArgs>? SelectionChanged;

    public event EventHandler<int>? StoryChanged;

    public event EventHandler<StoryChangingEventArgs>? StoryChanging;

    public event EventHandler? Completed;

    public event EventHandler? ReachedStart;

    public event EventHandler<double>? ProgressChanged;

    public event EventHandler? HoldStarted;

    public event EventHandler? HoldEnded;

    public event EventHandler? SwipedUp;

    public event EventHandler? SwipedDown;

    public event EventHandler<StoryFailedEventArgs>? StoryFailed;

    public event EventHandler? Closed;

    private Image? _image;
    private MediaPlayerElement? _media;
    private ContentPresenter? _custom;
    private Grid? _gesture;
    private Grid? _segmentHost;
    private TextBlock? _caption;
    private ContentPresenter? _footer;
    private Button? _closeButton;

    private readonly List<ScaleTransform> _scales = [];
    private readonly List<Border> _fills = [];
    private readonly List<Border> _tracks = [];
    private readonly ConditionalWeakTable<object, StoryItem> _wrappers = [];

    private IList<StoryItem>? _list;
    private INotifyCollectionChanged? _observed;
    private bool _attached;
    private bool _templateApplied;

    private StoryItem? _shownItem;
    private StoryItem? _subscribedItem;
    private int _reportedIndex = -1;
    private StoryItem? _reportedItem;

    private double _elapsedMs;
    private bool _loading;
    private double _loadingMs;
    private bool _finished;
    private bool _blocked;
    private bool _pressed;
    private bool _holding;
    private bool _footerFocused;
    private bool _windowInactive;
    private bool _hasCaption;
    private int _consecutiveFailures;

    private Point _pressPoint;
    private readonly Stopwatch _pressWatch = new();
    private readonly DispatcherQueueTimer _holdTimer;

    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private long _last;
    private bool _framesRunning;

    private MediaPlayer? _player;
    private MediaSource? _mediaSource;
    private bool _mediaActive;
    private bool _mediaPlaying;
    private bool _mediaReleased;
    private IntPtr _windowHandle;

    public StoriesViewer()
    {
        DefaultStyleKey = typeof(StoriesViewer);

        _holdTimer = DispatcherQueue.CreateTimer();
        _holdTimer.IsRepeating = false;
        _holdTimer.Interval = HoldThreshold;
        _holdTimer.Tick += OnHoldTimerTick;

        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        UnhookParts();

        _image = GetTemplateChild(ImagePartName) as Image;
        _media = GetTemplateChild(MediaPartName) as MediaPlayerElement;
        _custom = GetTemplateChild(CustomPartName) as ContentPresenter;
        _gesture = GetTemplateChild(GesturePartName) as Grid;
        _segmentHost = GetTemplateChild(SegmentHostPartName) as Grid;
        _caption = GetTemplateChild(CaptionPartName) as TextBlock;
        _footer = GetTemplateChild(FooterPartName) as ContentPresenter;
        _closeButton = GetTemplateChild(CloseButtonPartName) as Button;

        HookParts();

        _templateApplied = true;

        if (_media != null && _player != null)
        {
            _media.SetMediaPlayer(_player);
        }

        UpdateInteractionState();
        UpdateCloseButtonState();
        BuildList();
        RebuildSegments();
        ShowStory();
    }

    private void HookParts()
    {
        if (_gesture != null)
        {
            _gesture.PointerPressed += OnPressed;
            _gesture.PointerReleased += OnReleased;
            _gesture.PointerCanceled += OnPointerCanceled;
            _gesture.PointerCaptureLost += OnPointerCaptureLost;
        }

        if (_footer != null)
        {
            _footer.GotFocus += OnFooterGotFocus;
            _footer.LostFocus += OnFooterLostFocus;
        }

        _closeButton?.Click += OnCloseButtonClick;
    }

    private void UnhookParts()
    {
        if (_gesture != null)
        {
            _gesture.PointerPressed -= OnPressed;
            _gesture.PointerReleased -= OnReleased;
            _gesture.PointerCanceled -= OnPointerCanceled;
            _gesture.PointerCaptureLost -= OnPointerCaptureLost;
        }

        if (_footer != null)
        {
            _footer.GotFocus -= OnFooterGotFocus;
            _footer.LostFocus -= OnFooterLostFocus;
        }

        _closeButton?.Click -= OnCloseButtonClick;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _windowHandle = IntPtr.Zero;
        Attach();
        StartFrames();

        if (!_templateApplied)
        {
            return;
        }

        if (_mediaReleased)
        {
            _mediaReleased = false;
            RebuildSegments();
            ShowStory();
        }
        else
        {
            ReapplyAfterChange();
        }
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        Detach();
        StopFrames();
        _windowInactive = false;
        ReleaseMedia();
    }

    public void Pause()
    {
        IsPaused = true;
    }

    public void Resume()
    {
        IsPaused = false;
    }

    public void Next()
    {
        Advance(false);
    }

    public void Previous()
    {
        if (ItemCount == 0)
        {
            return;
        }

        if (SelectedIndex > 0)
        {
            Navigate(SelectedIndex - 1, false);
        }
        else
        {
            ShowStory();
            ReachedStart?.Invoke(this, EventArgs.Empty);
        }
    }

    public void GoTo(int index)
    {
        Navigate(index, false);
    }

    public void Restart()
    {
        if (ItemCount == 0)
        {
            return;
        }

        if (SelectedIndex == 0)
        {
            ShowStory();
        }
        else
        {
            SelectedIndex = 0;
        }
    }

    public void RestartCurrent()
    {
        ShowStory();
    }

    public bool GoToFirstUnseen()
    {
        var index = FirstUnseenIndex();
        if (index < 0)
        {
            return false;
        }

        GoTo(index);
        return true;
    }

    public void Preload(int count)
    {
        var list = _list;
        if (list == null || list.Count == 0)
        {
            return;
        }

        for (var k = 1; k <= count; k++)
        {
            var j = SelectedIndex + k;
            if (j >= list.Count)
            {
                if (!Loop)
                {
                    break;
                }

                j %= list.Count;
            }

            if (j == SelectedIndex)
            {
                break;
            }

            _ = list[j].ResolveImage();
        }
    }

    public void Close()
    {
        IsPaused = true;
        Closed?.Invoke(this, EventArgs.Empty);
    }

    private static void OnSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((StoriesViewer)d).RefreshSource();
    }

    private static void OnSelectedIndexChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((StoriesViewer)d).ShowStory();
    }

    private static void OnLoopChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var viewer = (StoriesViewer)d;
        if ((bool)e.NewValue && viewer._finished)
        {
            viewer.Restart();
        }
    }

    private static void OnIsMutedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var viewer = (StoriesViewer)d;
        viewer._player?.IsMuted = (bool)e.NewValue;
    }

    private static void OnPauseOnFocusLostChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (!(bool)e.NewValue)
        {
            ((StoriesViewer)d)._windowInactive = false;
        }
    }

    private static void OnHoldThresholdChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((StoriesViewer)d)._holdTimer.Interval = (TimeSpan)e.NewValue;
    }

    private static void OnIsHoldingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((StoriesViewer)d).UpdateInteractionState();
    }

    private static void OnIsCloseButtonVisibleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((StoriesViewer)d).UpdateCloseButtonState();
    }

    private static void OnFooterContentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((StoriesViewer)d).UpdateScrimState();
    }

    private static void OnBrushChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((StoriesViewer)d).ApplyBrushes();
    }

    private static void OnSegmentLayoutChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((StoriesViewer)d).RebuildSegments();
    }

    private void RefreshSource()
    {
        Detach();
        _observed = (ItemsSource ?? (object?)Items) as INotifyCollectionChanged;
        BuildList();

        if (IsLoaded)
        {
            Attach();
        }

        RebuildSegments();

        var index = ResumeAtFirstUnseen ? FirstUnseenIndex() : -1;
        if (index >= 0 && index != SelectedIndex)
        {
            SelectedIndex = index;
        }
        else
        {
            ShowStory();
        }
    }

    private void BuildList()
    {
        var source = ItemsSource;
        if (source == null)
        {
            _list = Items;
            return;
        }

        List<StoryItem> wrapped = [];
        foreach (var item in source)
        {
            if (item == null)
            {
                continue;
            }

            wrapped.Add(item as StoryItem ?? _wrappers.GetValue(item, key => new StoryItem { Content = key, Tag = key }));
        }

        _list = wrapped;
    }

    private int FirstUnseenIndex()
    {
        var list = _list;
        if (list == null)
        {
            return -1;
        }

        for (var k = 0; k < list.Count; k++)
        {
            if (!list[k].IsSeen)
            {
                return k;
            }
        }

        return -1;
    }

    private void Attach()
    {
        if (_attached || _observed == null)
        {
            return;
        }

        _observed.CollectionChanged += OnCollectionChanged;
        _attached = true;
    }

    private void Detach()
    {
        if (!_attached || _observed == null)
        {
            return;
        }

        _observed.CollectionChanged -= OnCollectionChanged;
        _attached = false;
    }

    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        ReapplyAfterChange();
    }

    private void ReapplyAfterChange()
    {
        BuildList();
        RebuildSegments();

        if (_shownItem != null && ReferenceEquals(CurrentItem, _shownItem))
        {
            UpdateFills();
        }
        else
        {
            ShowStory();
        }
    }

    private bool Navigate(int index, bool automatic)
    {
        var list = _list;
        var count = list?.Count ?? 0;
        if (count == 0)
        {
            return false;
        }

        index = Math.Clamp(index, 0, count - 1);
        if (index == SelectedIndex)
        {
            ShowStory();
            return true;
        }

        StoryChangingEventArgs args = new(SelectedIndex, index, CurrentItem, list![index], automatic);
        StoryChanging?.Invoke(this, args);
        if (args.Cancel)
        {
            return false;
        }

        SelectedIndex = index;
        return true;
    }

    private void Advance(bool automatic)
    {
        var list = _list;
        if (list == null || list.Count == 0)
        {
            return;
        }

        if (SelectedIndex < list.Count - 1)
        {
            if (!Navigate(SelectedIndex + 1, automatic) && automatic)
            {
                HoldAtEnd();
            }
        }
        else if (Loop)
        {
            if (!Navigate(0, automatic) && automatic)
            {
                HoldAtEnd();
            }
        }
        else
        {
            Finish();
        }
    }

    private void HoldAtEnd()
    {
        _blocked = true;
        _elapsedMs = CurrentDurationMs;
        UpdateFills();
    }

    private void Finish()
    {
        if (_finished)
        {
            return;
        }

        _finished = true;
        UpdateFills();
        Completed?.Invoke(this, EventArgs.Empty);
    }

    private void ShowStory()
    {
        if (!_templateApplied)
        {
            return;
        }

        var list = _list;
        var count = list?.Count ?? 0;
        _subscribedItem?.LoadStateChanged -= OnItemLoadStateChanged;
        _subscribedItem = null;

        _elapsedMs = 0;
        _loadingMs = 0;
        _loading = false;
        _finished = false;
        _blocked = false;
        CurrentDurationMs = 0;

        if (count == 0)
        {
            _shownItem = null;
            SetImage(null);
            SetCustom(null, null);
            StopMedia();
            SetSourceState(SourceEmptyState);
            SetCaption(null);
            UpdateFills();
            ReportSelection(-1, null);
            return;
        }

        var index = Math.Clamp(SelectedIndex, 0, count - 1);
        if (index != SelectedIndex)
        {
            SelectedIndex = index;
            return;
        }

        var item = list![index];
        _shownItem = item;
        item.IsSeen = true;

        string? immediateFailure = null;

        if (item.Content != null)
        {
            SetImage(null);
            StopMedia();
            SetCustom(item.Content, item.Content is UIElement ? null : ItemTemplate);
            SetSourceState(SourceCustomState);
            _consecutiveFailures = 0;
        }
        else
        {
            SetCustom(null, null);

            if (item.MediaUri != null)
            {
                SetImage(null);
                StartMedia(item.MediaUri);
                SetSourceState(SourceMediaState);
                _loading = true;
            }
            else
            {
                StopMedia();
                item.LoadStateChanged += OnItemLoadStateChanged;
                _subscribedItem = item;

                SetImage(item.ResolveImage());
                SetSourceState(SourceImageState);

                switch (item.LoadState)
                {
                    case StoryLoadState.Loading:
                        _loading = true;
                        break;
                    case StoryLoadState.Failed:
                        immediateFailure = item.LoadError ?? Strings.StoriesViewer_PictureFailed.GetLocalized();
                        break;
                    default:
                        _consecutiveFailures = 0;
                        break;
                }
            }
        }

        SetCaption(item.Caption);
        UpdateFills();

        VisualStateManager.GoToState(this, StageResetState, false);
        VisualStateManager.GoToState(this, StageShownState, true);

        Preload(PreloadCount);

        ReportSelection(index, item);
        StoryChanged?.Invoke(this, index);

        if (immediateFailure != null)
        {
            HandleFailure(immediateFailure);
        }
    }

    private void SetImage(ImageSource? source)
    {
        _image?.Source = source;
    }

    private void SetCustom(object? content, DataTemplate? template)
    {
        if (_custom == null)
        {
            return;
        }

        _custom.ContentTemplate = template;
        _custom.Content = content;
    }

    private void SetCaption(string? text)
    {
        _hasCaption = !string.IsNullOrWhiteSpace(text);

        _caption?.Text = text ?? string.Empty;

        VisualStateManager.GoToState(this, _hasCaption ? CaptionVisibleState : CaptionHiddenState, false);
        UpdateScrimState();
    }

    private void SetSourceState(string state)
    {
        VisualStateManager.GoToState(this, state, false);
    }

    private void UpdateInteractionState()
    {
        VisualStateManager.GoToState(this, IsHolding ? HoldingState : NormalState, true);
    }

    private void UpdateCloseButtonState()
    {
        VisualStateManager.GoToState(this, IsCloseButtonVisible ? CloseButtonVisibleState : CloseButtonCollapsedState, false);
    }

    private void UpdateScrimState()
    {
        var visible = _hasCaption || FooterContent != null;
        VisualStateManager.GoToState(this, visible ? BottomScrimVisibleState : BottomScrimHiddenState, false);
    }

    private void ReportSelection(int index, StoryItem? item)
    {
        if (index == _reportedIndex && ReferenceEquals(item, _reportedItem))
        {
            return;
        }

        StoriesSelectionChangedEventArgs args = new(_reportedIndex, index, _reportedItem, item);
        _reportedIndex = index;
        _reportedItem = item;
        SelectionChanged?.Invoke(this, args);
    }

    private void OnItemLoadStateChanged(object? sender, EventArgs e)
    {
        if (sender is not StoryItem item || !ReferenceEquals(item, _shownItem))
        {
            return;
        }

        if (item.LoadState == StoryLoadState.Opened)
        {
            _loading = false;
            _consecutiveFailures = 0;
        }
        else if (item.LoadState == StoryLoadState.Failed)
        {
            HandleFailure(item.LoadError);
        }
    }

    private void HandleFailure(string? message)
    {
        _loading = false;
        var item = _shownItem;
        if (item == null)
        {
            return;
        }

        StoryFailed?.Invoke(this, new StoryFailedEventArgs(SelectedIndex, item, message));

        if (SkipFailedStories && _consecutiveFailures < ItemCount)
        {
            _consecutiveFailures++;
            Next();
        }
    }

    private void EnsureMedia()
    {
        if (_player != null)
        {
            return;
        }

        _player = new MediaPlayer
        {
            AutoPlay = false,
            IsLoopingEnabled = false,
            IsMuted = IsMuted
        };
        _player.MediaOpened += OnPlayerMediaOpened;
        _player.MediaFailed += OnPlayerMediaFailed;
        _media?.SetMediaPlayer(_player);
    }

    private void OnPlayerMediaOpened(MediaPlayer sender, object args)
    {
        DispatcherQueue.TryEnqueue(OnMediaOpened);
    }

    private void OnPlayerMediaFailed(MediaPlayer sender, MediaPlayerFailedEventArgs args)
    {
        var message = args.ErrorMessage;
        DispatcherQueue.TryEnqueue(() => OnMediaFailed(message));
    }

    private void StartMedia(Uri uri)
    {
        EnsureMedia();
        _mediaActive = true;
        _mediaPlaying = false;

        var old = _mediaSource;
        _mediaSource = MediaSource.CreateFromUri(uri);
        _player!.Source = _mediaSource;
        old?.Dispose();
    }

    private void StopMedia()
    {
        _mediaActive = false;
        if (_player == null)
        {
            return;
        }

        if (_mediaPlaying)
        {
            try { _player.Pause(); } catch { }
        }

        _mediaPlaying = false;
        _player.Source = null;
        _mediaSource?.Dispose();
        _mediaSource = null;
    }

    private void ReleaseMedia()
    {
        if (_player == null)
        {
            return;
        }

        StopMedia();
        _player.MediaOpened -= OnPlayerMediaOpened;
        _player.MediaFailed -= OnPlayerMediaFailed;
        _media?.SetMediaPlayer(null);
        _player.Dispose();
        _player = null;
        _mediaReleased = true;
    }

    private void SyncMedia()
    {
        if (_player == null)
        {
            return;
        }

        var want = _mediaActive && IsRunning;
        if (want == _mediaPlaying)
        {
            return;
        }

        _mediaPlaying = want;
        try
        {
            if (want)
            {
                _player.Play();
            }
            else
            {
                _player.Pause();
            }
        }
        catch
        {
        }
    }

    private void OnMediaOpened()
    {
        if (!_mediaActive || _player == null)
        {
            return;
        }

        CurrentDurationMs = _player.PlaybackSession.NaturalDuration.TotalMilliseconds;
        _loading = false;
        _consecutiveFailures = 0;
    }

    private void OnMediaFailed(string message)
    {
        if (_mediaActive)
        {
            HandleFailure(message);
        }
    }

    private bool IsRunning
    {
        get
        {
            return AutoPlay && !IsPaused && !_pressed && !_loading && !_finished && !_blocked &&
                   !_windowInactive && !_footerFocused && ItemCount > 0;
        }
    }

    private double CurrentDurationMs
    {
        get
        {
            double ms;
            var duration = CurrentItem?.Duration;
            if (duration.HasValue)
            {
                ms = duration.Value.TotalMilliseconds;
            }
            else if (_mediaActive && field > 0)
            {
                ms = field;
            }
            else
            {
                ms = DefaultDuration.TotalMilliseconds;
            }

            return Math.Max(100, ms);
        }

        set;
    }

    private void StartFrames()
    {
        if (_framesRunning)
        {
            return;
        }

        _framesRunning = true;
        _last = _clock.ElapsedMilliseconds;
        CompositionTarget.Rendering += OnFrame;
    }

    private void StopFrames()
    {
        if (!_framesRunning)
        {
            return;
        }

        _framesRunning = false;
        CompositionTarget.Rendering -= OnFrame;
    }

    private void OnFrame(object? sender, object e)
    {
        var now = _clock.ElapsedMilliseconds;
        double dt = Math.Min(100, now - _last);
        _last = now;

        if (_loading)
        {
            _loadingMs += dt;
            if (_loadingMs > MaxLoadingMs)
            {
                HandleFailure(Strings.StoriesViewer_LoadTimeout.GetLocalized());
                return;
            }
        }
        else
        {
            _loadingMs = 0;
        }

        UpdateWindowActivity();
        SyncMedia();
        if (!IsRunning)
        {
            return;
        }

        _elapsedMs += dt;
        UpdateFills();

        if (_elapsedMs >= CurrentDurationMs)
        {
            Advance(true);
        }
    }

    private void UpdateWindowActivity()
    {
        if (!PauseOnFocusLost)
        {
            _windowInactive = false;
            return;
        }

        if (_windowHandle == IntPtr.Zero)
        {
            var environment = XamlRoot?.ContentIslandEnvironment;
            if (environment == null)
            {
                return;
            }

            _windowHandle = Win32Interop.GetWindowFromWindowId(environment.AppWindowId);
        }

        _windowInactive = _windowHandle != IntPtr.Zero && PInvoke.GetForegroundWindow() != _windowHandle;
    }

    private void OnCloseButtonClick(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void OnFooterGotFocus(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is Microsoft.UI.Xaml.Controls.TextBox or PasswordBox or RichEditBox)
        {
            _footerFocused = true;
        }
    }

    private void OnFooterLostFocus(object sender, RoutedEventArgs e)
    {
        _footerFocused = false;
    }

    private void OnHoldTimerTick(DispatcherQueueTimer sender, object args)
    {
        if (!_pressed)
        {
            return;
        }

        _holding = true;
        IsHolding = true;
        HoldStarted?.Invoke(this, EventArgs.Empty);
    }

    private void OnPressed(object sender, PointerRoutedEventArgs e)
    {
        if (_pressed || _gesture == null)
        {
            return;
        }

        if (e.Pointer.PointerDeviceType == Microsoft.UI.Input.PointerDeviceType.Mouse &&
            !e.GetCurrentPoint(_gesture).Properties.IsLeftButtonPressed)
        {
            return;
        }

        _gesture.CapturePointer(e.Pointer);
        Focus(FocusState.Pointer);

        _pressed = true;
        _pressPoint = e.GetCurrentPoint(_gesture).Position;
        _pressWatch.Restart();
        _holdTimer.Interval = HoldThreshold;
        _holdTimer.Start();
    }

    private void OnReleased(object sender, PointerRoutedEventArgs e)
    {
        if (!_pressed || _gesture == null)
        {
            return;
        }

        var position = e.GetCurrentPoint(_gesture).Position;
        var dx = position.X - _pressPoint.X;
        var dy = position.Y - _pressPoint.Y;
        var isTap = _pressWatch.ElapsedMilliseconds < HoldThreshold.TotalMilliseconds &&
                     Math.Abs(dx) < 12 && Math.Abs(dy) < 12;

        EndPress();
        _gesture.ReleasePointerCapture(e.Pointer);

        if (isTap)
        {
            var back = Math.Clamp(BackTapFraction, 0, 1);
            if (position.X < _gesture.ActualWidth * back)
            {
                Previous();
            }
            else
            {
                Next();
            }

            return;
        }

        if (Math.Abs(dy) >= SwipeThreshold && Math.Abs(dy) > Math.Abs(dx) * 1.5)
        {
            if (dy < 0)
            {
                SwipedUp?.Invoke(this, EventArgs.Empty);
            }
            else
            {
                SwipedDown?.Invoke(this, EventArgs.Empty);
                if (CloseOnSwipeDown)
                {
                    Close();
                }
            }
        }
    }

    private void OnPointerCanceled(object sender, PointerRoutedEventArgs e)
    {
        EndPress();
    }

    private void OnPointerCaptureLost(object sender, PointerRoutedEventArgs e)
    {
        EndPress();
    }

    private void EndPress()
    {
        var wasHolding = _holding;
        _pressed = false;
        _holding = false;
        _holdTimer.Stop();

        if (wasHolding)
        {
            IsHolding = false;
            HoldEnded?.Invoke(this, EventArgs.Empty);
        }
    }

    protected override void OnKeyDown(KeyRoutedEventArgs e)
    {
        if (e.OriginalSource is Control control && !ReferenceEquals(control, this))
        {
            base.OnKeyDown(e);
            return;
        }

        switch (e.Key)
        {
            case VirtualKey.Right:
                Next();
                e.Handled = true;
                break;
            case VirtualKey.Left:
                Previous();
                e.Handled = true;
                break;
            case VirtualKey.Space:
                IsPaused = !IsPaused;
                e.Handled = true;
                break;
            case VirtualKey.Escape:
                Close();
                e.Handled = true;
                break;
            default:
                base.OnKeyDown(e);
                break;
        }
    }

    private void ApplyBrushes()
    {
        foreach (var fill in _fills)
        {
            fill.Background = ProgressBrush;
        }

        foreach (var track in _tracks)
        {
            track.Background = TrackBrush;
        }
    }

    private void RebuildSegments()
    {
        if (_segmentHost == null)
        {
            return;
        }

        _segmentHost.Children.Clear();
        _segmentHost.ColumnDefinitions.Clear();
        _scales.Clear();
        _fills.Clear();
        _tracks.Clear();

        var count = _list?.Count ?? 0;
        var height = SegmentHeight;
        var gap = SegmentSpacing;

        for (var i = 0; i < count; i++)
        {
            _segmentHost.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            ScaleTransform scale = new() { ScaleX = 0 };
            Border fill = new()
            {
                Background = ProgressBrush,
                CornerRadius = new CornerRadius(height / 2),
                RenderTransformOrigin = new Point(0, 0.5),
                RenderTransform = scale
            };
            Border track = new()
            {
                Height = height,
                Background = TrackBrush,
                CornerRadius = new CornerRadius(height / 2),
                Margin = new Thickness(i == 0 ? 0 : gap / 2, 0, i == count - 1 ? 0 : gap / 2, 0),
                Child = fill
            };

            Grid.SetColumn(track, i);
            _segmentHost.Children.Add(track);
            _scales.Add(scale);
            _fills.Add(fill);
            _tracks.Add(track);
        }

        UpdateFills();
    }

    private void UpdateFills()
    {
        var index = SelectedIndex;
        var progress = _finished ? 1 : Math.Clamp(_elapsedMs / CurrentDurationMs, 0, 1);

        for (var k = 0; k < _scales.Count; k++)
        {
            _scales[k].ScaleX = k < index ? 1 : k == index ? progress : 0;
        }

        if (progress != Progress)
        {
            Progress = progress;
            ProgressChanged?.Invoke(this, progress);
        }
    }
}
