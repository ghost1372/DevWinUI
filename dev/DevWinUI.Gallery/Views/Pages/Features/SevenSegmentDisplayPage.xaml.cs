using System.Globalization;

namespace DevWinUIGallery.Views;

public sealed partial class SevenSegmentDisplayPage : Page
{
    // Ticks faster than once a second so the shown second never lags or skips.
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(250) };

    public SevenSegmentDisplayPage()
    {
        InitializeComponent();

        _timer.Tick += OnTimerTick;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        ShowTime();
        _timer.Start();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _timer.Stop();
    }

    private void OnTimerTick(object? sender, object e)
    {
        ShowTime();
    }

    private void ShowTime()
    {
        ClockDisplay.Text = DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
    }

    private TimeSpan ToFadeDuration(double milliseconds)
    {
        return TimeSpan.FromMilliseconds(milliseconds);
    }
}
