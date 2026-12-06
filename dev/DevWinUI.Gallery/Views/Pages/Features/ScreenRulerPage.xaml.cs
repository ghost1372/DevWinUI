namespace DevWinUIGallery.Views;

public sealed partial class ScreenRulerPage : Page
{
    private const int DefaultTolerance = 10;
    private const int DefaultLiveIntervalMs = 100;

    public ScreenRulerPage()
    {
        InitializeComponent();

        Ruler.MeasurementChanged += OnMeasurementChanged;
        Ruler.MeasurementCompleted += OnMeasurementCompleted;
        Ruler.Copied += OnCopied;

        // NumberBox values are applied from code, so apply the defaults once.
        ApplyTolerance();
        ApplyLiveInterval();

        Unloaded += OnUnloaded;
    }

    // The ruler is not part of the visual tree. The options bind to it directly,
    // so changing the mode in the toolbar updates the Mode option too.
    public ScreenRuler Ruler { get; } = new();

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        Ruler.Stop();
    }

    private void OnStartClick(object sender, RoutedEventArgs e)
    {
        Ruler.Start();
    }

    private void OnStopClick(object sender, RoutedEventArgs e)
    {
        Ruler.Stop();
    }

    private void OnMeasurementChanged(object? sender, EventArgs e)
    {
        LiveTextBlock.Text = $"Live: {Ruler.MeasuredText} at {Ruler.MeasuredBounds.X}, {Ruler.MeasuredBounds.Y}";
    }

    private void OnMeasurementCompleted(object? sender, EventArgs e)
    {
        ResultTextBlock.Text = $"{Ruler.MeasuredMode}: {Ruler.MeasuredText} at {Ruler.MeasuredBounds.X}, {Ruler.MeasuredBounds.Y}";
    }

    private void OnCopied(object? sender, string text)
    {
        CopiedTextBlock.Text = $"Clipboard: {text}";
    }

    private void ToleranceBox_ValueChanged(NumberBox sender, NumberBoxValueChangedEventArgs args)
    {
        ApplyTolerance();
    }

    private void LiveIntervalBox_ValueChanged(NumberBox sender, NumberBoxValueChangedEventArgs args)
    {
        ApplyLiveInterval();
    }

    private void ApplyTolerance()
    {
        Ruler.Tolerance = double.IsNaN(ToleranceBox.Value) ? DefaultTolerance : (int)ToleranceBox.Value;
    }

    private void ApplyLiveInterval()
    {
        Ruler.LiveCaptureInterval = TimeSpan.FromMilliseconds(double.IsNaN(LiveIntervalBox.Value) ? 0d : LiveIntervalBox.Value);
    }

    private void ControlExample_ResetRequested(object? sender, EventArgs e)
    {
        // Measurement
        Ruler.Mode = ScreenRulerMode.Spacing;
        Ruler.Unit = ScreenRulerUnit.Pixel;
        LineOption.Reset();
        ToleranceBox.Value = DefaultTolerance;
        LiveIntervalBox.Value = DefaultLiveIntervalMs;

        // Behavior
        Ruler.IsContinuousCapture = true;
        Ruler.CopyToClipboard = true;
        Ruler.CopyPosition = false;
        Ruler.IsToolbarVisible = true;

        ResultTextBlock.Text = "No measurement yet";
        LiveTextBlock.Text = "Live: -";
        CopiedTextBlock.Text = "Clipboard: -";
    }
}
