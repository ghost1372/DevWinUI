namespace DevWinUIGallery.Views;

public sealed partial class ThermometerGaugeLiquidPage : Page
{
    public ThermometerGaugeLiquidPage()
    {
        InitializeComponent();
        ShowStatus("Value", Gauge.Value);
    }

    public TimeSpan ToMilliseconds(double milliseconds) => TimeSpan.FromMilliseconds(milliseconds);

    private void MinBox_ValueChanged(NumberBox sender, NumberBoxValueChangedEventArgs args)
    {
        if (Gauge is null)
        {
            return;
        }

        if (!double.IsFinite(args.NewValue) || args.NewValue >= Gauge.Maximum)
        {
            sender.Value = Gauge.Minimum;
            return;
        }

        Gauge.Minimum = args.NewValue;
    }

    private void MaxBox_ValueChanged(NumberBox sender, NumberBoxValueChangedEventArgs args)
    {
        if (Gauge is null)
        {
            return;
        }

        if (!double.IsFinite(args.NewValue) || args.NewValue <= Gauge.Minimum)
        {
            sender.Value = Gauge.Maximum;
            return;
        }

        Gauge.Maximum = args.NewValue;
    }

    private void Gauge_ValueChanged(ThermometerGaugeLiquid sender, ThermometerGaugeValueChangedEventArgs args)
    {
        ShowStatus("Target", args.NewValue);
    }

    private void Gauge_AnimationCompleted(ThermometerGaugeLiquid sender, object? args)
    {
        ShowStatus("Settled at", sender.DisplayedValue);
    }

    private void SetMinimum_Click(object sender, RoutedEventArgs e)
    {
        Gauge.Value = Gauge.Minimum;
    }

    private void SetMaximum_Click(object sender, RoutedEventArgs e)
    {
        Gauge.Value = Gauge.Maximum;
    }

    private void ControlExample_ResetRequested(object? sender, EventArgs e)
    {
        Gauge.Minimum = -20;
        Gauge.Maximum = 50;
        Gauge.Value = 22;
        Gauge.Caption = "Temperature";
        Gauge.Description = "Temperature is an important factor in many aspects of our lives";
        Gauge.Unit = "°C";

        Gauge.ShowTicks = true;
        Gauge.ShowMinorTicks = true;
        Gauge.ShowLabels = true;
        Gauge.TickPlacement = ThermometerTickPlacement.Right;
        Gauge.MajorTickInterval = 10;
        SldMinorTicks.Value = 4;

        Gauge.ShowReadout = true;
        Gauge.ShowMarker = true;
        Gauge.ColorizeReadout = false;
        Gauge.ReadoutPlacement = ThermometerSide.Left;
        Gauge.ReadoutStyle = ThermometerReadoutStyle.Text;
        Gauge.ReadoutFontSize = 12;
        Gauge.LargeReadoutFontSize = 44;

        Gauge.ColorMode = ThermometerColorMode.Fixed;
        Gauge.ColorPreset = ThermometerColorPreset.Custom;
        Gauge.IsColorGradient = true;
        Gauge.IsLiquidTopRounded = false;
        Gauge.ShowFrame = true;
        Gauge.FrameThickness = 2;

        Gauge.IsAnimated = true;
        Gauge.IsEnabled = true;
        SldAnimationDuration.Value = 400;

        ShowStatus("Value", Gauge.Value);
    }

    private void ShowStatus(string label, double value)
    {
        if (StatusText is not null)
        {
            StatusText.Text = $"{label}: {value:0.#}{Gauge?.Unit}";
        }
    }
}
