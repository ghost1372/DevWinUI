using Microsoft.UI.Dispatching;

namespace DevWinUIGallery.Views;

public sealed partial class BackToTopPage : Page
{
    private static readonly DependencyProperty[] LocalizedProperties =
    [
        BackToTop.BackToTopTextProperty,
        BackToTop.GoToBottomTextProperty,
        BackToTop.BackToStartTextProperty,
        BackToTop.GoToEndTextProperty,
        BackToTop.ReturnToolTipTextProperty,
        BackToTop.ProgressAnnouncementFormatProperty,
        BackToTop.TopShortcutTextProperty,
        BackToTop.BottomShortcutTextProperty,
        BackToTop.BadgeNameFormatProperty,
        BackToTop.NewContentAnnouncementFormatProperty,
        BackToTop.ReadingTimeFormatProperty,
        BackToTop.ReadingTimeLessThanMinuteTextProperty
    ];

    private int _clicks;
    private int _messageNumber;

    public BackToTopPage()
    {
        InitializeComponent();

        // A section can also be added from code.
        MainBackToTop.Sections.Add(new BackToTopSection { Title = "Appendix", Element = AppendixHeader });

        MainBackToTop.Invoked += OnInvoked;
        MainBackToTop.ScrollCompleted += OnScrollCompleted;
        LanguageBox.SelectionChanged += OnLanguageChanged;

        // The chat sample is only in the visual tree while its tab is selected.
        // Jump to the newest message every time it becomes visible.
        ChatList.Loaded += (_, _) => DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, ScrollChatToEnd);

        for (int i = 0; i < 30; i++)
        {
            ChatMessages.Add(CreateMessage());
        }
    }

    public ObservableCollection<string> ChatMessages { get; } = [];

    public IReadOnlyList<string> ChapterItems { get; } = Enumerable.Range(1, 8).Select(i => $"Item {i}").ToList();

    public IReadOnlyList<string> GalleryItems { get; } = Enumerable.Range(1, 40).Select(i => $"Card {i}").ToList();

    private string FormatProgress(double progress)
    {
        return $"Scroll progress: {progress:P0}";
    }

    private string FormatState(bool isShown, bool isReturning)
    {
        if (isReturning)
        {
            return "Button: returning";
        }

        return isShown ? "Button: shown" : "Button: hidden";
    }

    private string FormatSection(BackToTopSection? section)
    {
        return $"Section: {section?.Title ?? "none"}";
    }

    private int ToInt(double value)
    {
        return double.IsNaN(value) ? 0 : (int)value;
    }

    private TimeSpan ToSeconds(double value)
    {
        return TimeSpan.FromSeconds(double.IsNaN(value) ? 3 : value);
    }

    private void OnLanguageChanged(object sender, SelectionChangedEventArgs e)
    {
        ApplyLanguage(MainBackToTop);
        ApplyLanguage(GalleryBackToTop);
        ApplyLanguage(ChatBackToTop);
    }

    private void ApplyLanguage(BackToTop button)
    {
        // Clearing the values brings back the built-in English texts.
        foreach (DependencyProperty property in LocalizedProperties)
        {
            button.ClearValue(property);
        }

        if (LanguageBox.SelectedIndex != 1)
        {
            return;
        }

        button.BackToTopText = "Nach oben";
        button.GoToBottomText = "Nach unten";
        button.BackToStartText = "Zum Anfang";
        button.GoToEndText = "Zum Ende";
        button.ReturnToolTipText = "Zurück zur vorherigen Stelle";
        button.ProgressAnnouncementFormat = "{0:P0} gescrollt";
        button.TopShortcutText = "Strg+Pos1";
        button.BottomShortcutText = "Strg+Ende";
        button.BadgeNameFormat = "{0}, {1} neu";
        button.NewContentAnnouncementFormat = "{0} neue Einträge";
        button.ReadingTimeFormat = "ca. {0} Min. übrig";
        button.ReadingTimeLessThanMinuteText = "weniger als eine Minute übrig";
    }

    private void OnReceiveMessageClick(object sender, RoutedEventArgs e)
    {
        ReceiveMessages(1);
    }

    private void OnReceiveBurstClick(object sender, RoutedEventArgs e)
    {
        ReceiveMessages(5);
    }

    private void ReceiveMessages(int count)
    {
        // Returns true when the reader is away from the bottom. The badge then counts the new messages.
        bool isAway = ChatBackToTop.NotifyNewContent(count);

        for (int i = 0; i < count; i++)
        {
            ChatMessages.Add(CreateMessage());
        }

        if (!isAway)
        {
            DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, ScrollChatToEnd);
        }
    }

    private void ScrollChatToEnd()
    {
        if (ChatMessages.Count > 0)
        {
            ChatList.ScrollIntoView(ChatMessages[^1]);
        }
    }

    private string CreateMessage()
    {
        return $"Message {++_messageNumber}";
    }

    private void OnInvoked(object? sender, EventArgs e)
    {
        ClickText.Text = $"Clicks: {++_clicks}";
        ScrollText.Text = "Scroll: started";
    }

    private void OnScrollCompleted(object? sender, EventArgs e)
    {
        ScrollText.Text = "Scroll: finished";
    }

    private void ControlExample_ResetRequested(object? sender, EventArgs e)
    {
        // Appearance
        MainBackToTop.Edge = BackToTopScrollEdge.Top;
        MainBackToTop.ExpandMode = BackToTopExpandMode.OnHover;
        RingOption.Reset();
        MainBackToTop.ShowPercentage = false;
        MainBackToTop.ShowReadingTime = true;
        BadgeBox.Value = 0;

        // Ticks
        MainBackToTop.ShowTicks = true;
        MainBackToTop.TickSize = BackToTopTickSize.Large;
        TickCountBox.Value = 0;
        MainBackToTop.SnapToTicks = true;
        MainBackToTop.EnableTickPulse = true;
        MainBackToTop.AutoDetectSections = true;

        // Behavior
        MainBackToTop.ScrollAnimated = true;
        MainBackToTop.EnableReturnToPosition = true;
        MainBackToTop.EnableKeyboardShortcut = false;
        MainBackToTop.EnableScrubbing = true;

        // Visibility
        MainBackToTop.AutoHiding = true;
        MainBackToTop.ShowOnlyWhenScrollingUp = false;
        MainBackToTop.ShowThreshold = 200;
        MainBackToTop.HideHysteresis = 40;

        // Idle
        MainBackToTop.IdleMode = BackToTopIdleMode.None;
        IdleSecondsBox.Value = 3;

        LanguageBox.SelectedIndex = 0;
    }
}
