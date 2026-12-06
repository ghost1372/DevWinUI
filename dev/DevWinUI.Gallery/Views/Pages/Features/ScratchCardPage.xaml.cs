using Windows.ApplicationModel.DataTransfer;

namespace DevWinUIGallery.Views;

public sealed partial class ScratchCardPage : Page
{
    private const int MaxLogLines = 6;

    private readonly Queue<string> _log = new();
    private int _lastLoggedPercent = -1;

    public ScratchCardPage()
    {
        InitializeComponent();
    }

    private string GetStatus(bool isRevealed, double progress)
    {
        return isRevealed ? "Revealed!" : $"Scratched {progress:P0}";
    }

    private bool IsNotRevealed(bool isRevealed)
    {
        return !isRevealed;
    }

    private void ImageCoverSwitch_Toggled(object sender, RoutedEventArgs e)
    {
        if (Demo is null)
        {
            return;
        }

        Demo.CoverImageUri = ImageCoverSwitch.IsOn ? new Uri("ms-appx:///Assets/AppIcon.png") : null;
    }

    private void Reset_Click(object sender, RoutedEventArgs e)
    {
        Demo.Reset();
    }

    private void Reveal_Click(object sender, RoutedEventArgs e)
    {
        Demo.Reveal();
    }

    private void EventCard_ScratchStarted(ScratchCard sender, object args)
    {
        Log("ScratchStarted");
    }

    private void EventCard_ProgressChanged(ScratchCard sender, double progress)
    {
        // ProgressChanged fires while scratching, so only log every 10%.
        var percent = (int)(progress * 10) * 10;
        if (percent == _lastLoggedPercent)
        {
            return;
        }

        _lastLoggedPercent = percent;
        Log($"ProgressChanged {percent}%");
    }

    private void EventCard_Revealed(ScratchCard sender, object args)
    {
        Log("Revealed");
    }

    private void EventCard_CardReset(ScratchCard sender, object args)
    {
        _lastLoggedPercent = -1;
        Log("CardReset");
    }

    private void EventCardReset_Click(object sender, RoutedEventArgs e)
    {
        EventCard.Reset();
    }

    private void CouponCard_Revealed(ScratchCard sender, object args)
    {
        CopyCodeButton.IsEnabled = true;
    }

    private void CopyCode_Click(object sender, RoutedEventArgs e)
    {
        var package = new DataPackage();
        package.SetText("DEVWIN-2026");
        Clipboard.SetContent(package);
    }

    private void Log(string line)
    {
        if (EventLog is null)
        {
            return;
        }

        _log.Enqueue(line);
        while (_log.Count > MaxLogLines)
        {
            _log.Dequeue();
        }

        EventLog.Text = string.Join("\n", _log);
    }

    private void ControlExample_ResetRequested(object? sender, EventArgs e)
    {
        Demo.BrushSize = 24;
        Demo.RevealThreshold = 0.55;
        Demo.AutoReveal = true;
        Demo.AllowKeyboardReveal = true;

        ImageCoverSwitch.IsOn = false;
        Demo.HintText = "SCRATCH HERE";
        Demo.ConfettiCount = 80;

        Demo.Reset();
    }
}
