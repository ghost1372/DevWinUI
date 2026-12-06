using System.Collections.ObjectModel;
using Microsoft.UI.Xaml.Media;

namespace DevWinUIGallery.Views;

public sealed partial class SampleStory
{
    public string Emoji { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public Brush? Background { get; init; }
}

public sealed partial class StoriesViewerPage : Page
{
    private readonly ObservableCollection<string> _log = [];

    public StoriesViewerPage()
    {
        InitializeComponent();

        Viewer.Items = new ObservableCollection<StoryItem>
        {
            Make("🌅", "Good morning", "SunriseBrush", "First light over the bay.", 4),
            Make("☕", "Coffee break", "CoffeeBrush", "Flat white, no sugar.", 5),
            Make("🏔️", "Weekend hike", "HikeBrush", "Six hours up, worth every step.", 6),
            Make("🎧", "Now playing", "MusicBrush", "Lo-fi beats for the evening.", 4),
            Make("🌙", "Good night", "NightBrush", "See you tomorrow.", 5)
        };

        Loaded += OnPageLoaded;
    }

    private void OnPageLoaded(object sender, RoutedEventArgs e)
    {
        Viewer.Focus(FocusState.Programmatic);
    }

    private StoryItem Make(string emoji, string title, string brushKey, string caption, double seconds)
    {
        return new StoryItem
        {
            Id = title,
            Title = title,
            Content = new SampleStory
            {
                Emoji = emoji,
                Title = title,
                Background = (Brush)Resources[brushKey]
            },
            Caption = caption,
            Duration = TimeSpan.FromSeconds(seconds)
        };
    }

    private void Log(string line)
    {
        _log.Add(line);
        while (_log.Count > 6)
        {
            _log.RemoveAt(0);
        }

        LogText.Text = string.Join(Environment.NewLine, _log);
    }

    private void Viewer_SelectionChanged(object? sender, StoriesSelectionChangedEventArgs e)
    {
        Status.Text = e.NewIndex < 0
            ? "No stories"
            : $"Story {e.NewIndex + 1} of {Viewer.ItemCount}  ({e.NewItem?.Title})";
        Log($"selection {e.OldIndex} -> {e.NewIndex}");
    }

    private void Viewer_StoryChanged(object? sender, int index)
    {
        ReplayButton.Visibility = Visibility.Collapsed;
    }

    private void Viewer_StoryChanging(object? sender, StoryChangingEventArgs e)
    {
        if (TglBlock.IsOn)
        {
            e.Cancel = true;
            Log($"blocked {e.CurrentIndex} -> {e.NewIndex}{(e.IsAutomatic ? " (timer)" : string.Empty)}");
        }
    }

    private void Viewer_Completed(object? sender, EventArgs e)
    {
        Status.Text = "Finished";
        ReplayButton.Visibility = Visibility.Visible;
    }

    private void Viewer_ReachedStart(object? sender, EventArgs e)
    {
        Status.Text = "Already at the first story";
    }

    private void Viewer_HoldStarted(object? sender, EventArgs e)
    {
        Log("hold started");
    }

    private void Viewer_HoldEnded(object? sender, EventArgs e)
    {
        Log("hold ended");
    }

    private void Viewer_SwipedUp(object? sender, EventArgs e)
    {
        Log("swiped up");
    }

    private void Viewer_StoryFailed(object? sender, StoryFailedEventArgs e)
    {
        Log($"story {e.Index} failed: {e.Message}");
    }

    private void Viewer_Closed(object? sender, EventArgs e)
    {
        Status.Text = "Closed (swipe down / Esc / X)";
        Log("closed");
    }

    private void Like_Click(object sender, RoutedEventArgs e)
    {
        Log($"liked {Viewer.CurrentItem?.Title}");
    }

    private void Replay_Click(object sender, RoutedEventArgs e)
    {
        Viewer.Restart();
    }

    private void RestartCurrent_Click(object sender, RoutedEventArgs e)
    {
        Viewer.RestartCurrent();
    }

    private void FirstUnseen_Click(object sender, RoutedEventArgs e)
    {
        if (!Viewer.GoToFirstUnseen())
        {
            Log("all stories seen");
        }
    }

    private void ControlExample_ResetRequested(object? sender, EventArgs e)
    {
        Viewer.IsPaused = false;
        Viewer.Loop = false;
        Viewer.IsMuted = false;
        Viewer.IsCloseButtonVisible = true;
        TglBlock.IsOn = false;

        ReplayButton.Visibility = Visibility.Collapsed;
        _log.Clear();
        LogText.Text = string.Empty;
        Status.Text = string.Empty;

        Viewer.Restart();
    }
}
