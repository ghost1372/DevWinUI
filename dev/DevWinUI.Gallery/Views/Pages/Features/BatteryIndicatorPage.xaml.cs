namespace DevWinUIGallery.Views;

public sealed partial class BatteryIndicatorPage : Page
{
    private const int MaxLogLines = 6;
    private readonly Queue<string> _log = new();

    public BatteryIndicatorPage()
    {
        InitializeComponent();
    }

    private void Main_LevelChanged(BatteryIndicator sender, BatteryLevelChangedEventArgs e)
    {
        Log($"LevelChanged {e.OldLevel:0} -> {e.NewLevel:0}");
    }

    private void Main_StateChanged(BatteryIndicator sender, BatteryStateChangedEventArgs e)
    {
        Log($"StateChanged {e.OldState} -> {e.NewState}");
    }

    private void Main_IsChargingChanged(BatteryIndicator sender, bool isCharging)
    {
        Log($"IsChargingChanged {isCharging}");
    }

    private void BatteryIndicator_ResetRequested(object? sender, EventArgs e)
    {
        Main.Level = 72;
        Main.IsCharging = false;
        Main.GreenWhenCharging = true;
        Main.ShowPercentage = true;
        Main.DisplayMode = BatteryDisplayMode.Bar;
        Main.Orientation = Orientation.Horizontal;
        Main.BoltPosition = BatteryBoltPosition.Beside;
        SldSegmentCount.Value = 5;

        _log.Clear();
        EventLog.Text = "No events yet";
    }

    private void Log(string line)
    {
        _log.Enqueue(line);
        while (_log.Count > MaxLogLines)
        {
            _log.Dequeue();
        }

        EventLog.Text = string.Join("\n", _log);
    }
}
