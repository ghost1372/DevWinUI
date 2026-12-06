namespace DevWinUIGallery.Views;

public sealed partial class SignalStrengthPage : Page
{
    private const int MaxLogLines = 6;
    private const string EmptyLogText = "No events yet";

    private readonly Queue<string> _log = new();

    public SignalStrengthPage()
    {
        InitializeComponent();
    }

    public string GetStatus(int level, int barCount, bool isOffline, SignalQuality quality)
    {
        if (isOffline)
        {
            return "Offline";
        }

        var bars = Math.Max(1, barCount);
        return $"{Math.Clamp(level, 0, bars)} / {bars} bars, {quality}";
    }

    private void OnMainLevelChanged(SignalStrength sender, SignalLevelChangedEventArgs e)
    {
        Log($"LevelChanged {e.OldLevel} -> {e.NewLevel}");
    }

    private void OnMainQualityChanged(SignalStrength sender, SignalQualityChangedEventArgs e)
    {
        Log($"QualityChanged {e.OldQuality} -> {e.NewQuality}");
    }

    private void OnMainOfflineChanged(SignalStrength sender, bool isOffline)
    {
        Log($"IsOfflineChanged {isOffline}");
    }

    private void ControlExample_ResetRequested(object? sender, EventArgs e)
    {
        SldBarCount.Value = 4;
        SldLevel.Value = 3;
        SldBarSpacing.Value = 2;
        SldInactiveOpacity.Value = 0.28;
        SldWeakThreshold.Value = 0.25;
        SldFairThreshold.Value = 0.5;
        TglOffline.IsOn = false;
        TglColorByLevel.IsOn = false;
        TglAnimated.IsOn = true;

        _log.Clear();
        EventLog.Text = EmptyLogText;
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
}
