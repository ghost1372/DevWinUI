using System.Globalization;

namespace DevWinUIGallery.Views;

public sealed partial class WeekStripPage : Page
{
    public WeekStripPage()
    {
        InitializeComponent();

        Strip.SelectedDate = DateTimeOffset.Now;

        // Formatting options change how the selected date is written.
        Strip.RegisterPropertyChangedCallback(WeekStrip.CalendarIdentifierProperty, (_, _) => UpdateSelectedText(Strip.SelectedDate));
        Strip.RegisterPropertyChangedCallback(WeekStrip.LanguageModeProperty, (_, _) => UpdateSelectedText(Strip.SelectedDate));
        Strip.RegisterPropertyChangedCallback(WeekStrip.CustomLanguageProperty, (_, _) => UpdateSelectedText(Strip.SelectedDate));
        Strip.RegisterPropertyChangedCallback(WeekStrip.NumeralModeProperty, (_, _) => UpdateSelectedText(Strip.SelectedDate));
    }

    private static Visibility GetCustomLanguageVisibility(WeekStripLanguageMode mode)
    {
        return mode == WeekStripLanguageMode.Custom ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Strip_SelectedDateChanged(WeekStrip sender, WeekStripSelectedDateChangedEventArgs args)
    {
        UpdateSelectedText(args.NewDate);
    }

    private void Clear_Click(object sender, RoutedEventArgs e)
    {
        Strip.SelectedDate = null;
    }

    private void UpdateSelectedText(DateTimeOffset? date)
    {
        SelectedText.Text = date.HasValue ? Strip.FormatLongDate(date.Value) : "None";
    }

    private void ControlExample_ResetRequested(object? sender, EventArgs e)
    {
        Strip.FirstDayOfWeek = (Windows.Globalization.DayOfWeek)(int)CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek;
        Strip.CalendarIdentifier = string.Empty;
        Strip.LanguageMode = WeekStripLanguageMode.Auto;
        Strip.CustomLanguage = "en-US";
        Strip.NumeralMode = WeekStripNumeralMode.Auto;
        Strip.IsTodayButtonVisible = true;
        Strip.TodayText = "Today";
        Strip.PreviousWeekText = "Previous week";
        Strip.NextWeekText = "Next week";
        Strip.SelectedDate = DateTimeOffset.Now;
    }
}
