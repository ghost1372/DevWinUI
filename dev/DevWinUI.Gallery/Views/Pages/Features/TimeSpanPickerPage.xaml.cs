namespace DevWinUIGallery.Views;

public sealed partial class TimeSpanPickerPage : Page
{
    public TimeSpanPickerPage()
    {
        InitializeComponent();

        PrecisePicker.Value = new TimeSpan(2, 6, 30, 0, 250);
    }

    private void DurationPicker_ValueChanged(TimeSpanPicker sender, TimeSpanPickerValueChangedEventArgs args)
    {
        DurationText.Text = args.NewValue is TimeSpan value ? $"Selected: {value}" : "No value";
    }

    private void ClearButton_Click(object sender, RoutedEventArgs e)
    {
        DurationPicker.Value = null;
    }
}
