namespace DevWinUIGallery.Views;

public sealed partial class AnalogClockPage : Page
{
    private static readonly string[] DesignStyleKeys =
    [
        "ClassicAnalogClockStyle",
        "DarkAnalogClockStyle",
        "OceanAnalogClockStyle",
        "GoldAnalogClockStyle",
        "WallAnalogClockStyle",
        "BlueRingAnalogClockStyle",
        "KidsAnalogClockStyle",
        "CalendarAnalogClockStyle"
    ];

    // Properties a design style can set. They are cleared first so one design
    // does not leave values behind for the next one.
    private static readonly DependencyProperty[] DesignProperties =
    [
        AnalogClock.BezelThicknessProperty,
        AnalogClock.NumeralStyleProperty,
        AnalogClock.NumeralPlacementProperty,
        AnalogClock.NumeralFontWeightProperty,
        AnalogClock.HandStyleProperty,
        AnalogClock.ShowHourTicksProperty,
        AnalogClock.ShowMinuteTicksProperty,
        AnalogClock.RotateNumeralsProperty,
        AnalogClock.ShowMinuteNumeralsProperty,
        AnalogClock.ShowGlareProperty,
        AnalogClock.LabelProperty,
        AnalogClock.LeftInfoFormatProperty,
        AnalogClock.RightInfoFormatProperty,
        AnalogClock.BottomInfoFormatProperty
    ];

    public AnalogClockPage()
    {
        InitializeComponent();
        ApplyDesign(CmbDesign.SelectedIndex);
        UpdateOffset();
    }

    public static bool Invert(bool value) => !value;

    private void ApplyDesign(int index)
    {
        foreach (var property in DesignProperties)
        {
            MainClock.ClearValue(property);
        }

        var key = DesignStyleKeys[Math.Clamp(index, 0, DesignStyleKeys.Length - 1)];
        MainClock.Style = (Style)Application.Current.Resources[key];
    }

    private void UpdateOffset()
    {
        if (MainClock is null || TglLocal is null || OffsetBox is null)
        {
            return;
        }

        if (TglLocal.IsOn)
        {
            MainClock.UtcOffsetHours = double.NaN;
        }
        else if (!double.IsNaN(OffsetBox.Value))
        {
            MainClock.UtcOffsetHours = OffsetBox.Value;
        }
    }

    private void Design_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (MainClock is not null)
        {
            ApplyDesign(CmbDesign.SelectedIndex);
        }
    }

    private void UseLocalTime_Toggled(object sender, RoutedEventArgs e)
    {
        UpdateOffset();
    }

    private void OffsetBox_ValueChanged(NumberBox sender, NumberBoxValueChangedEventArgs args)
    {
        UpdateOffset();
    }

    private void ControlExample_ResetRequested(object? sender, EventArgs e)
    {
        CmbDesign.SelectedIndex = 0;
        ApplyDesign(0);

        // Properties that no design style sets.
        MainClock.LabelPlacement = AnalogClockLabelPlacement.Top;
        MainClock.ShowSecondHand = true;
        MainClock.SmoothSecondHand = false;
        MainClock.ShowInfoBorders = true;

        MainClock.IsRunning = true;
        MainClock.Time = new TimeSpan(10, 10, 0);

        TglLocal.IsOn = true;
        OffsetBox.Value = 0;
        UpdateOffset();
    }
}
