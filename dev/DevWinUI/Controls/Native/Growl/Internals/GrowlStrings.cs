namespace DevWinUI;

internal static partial class GrowlStrings
{
    public static string Close => Strings.GrowlCard_Close.GetLocalized();

    public static string AgeNow => Strings.GrowlCard_AgeNow.GetLocalized();

    public static string AgeMinutes(int value) => Strings.GrowlCard_AgeMinutesFormat.GetLocalized(value);

    public static string AgeHours(int value) => Strings.GrowlCard_AgeHoursFormat.GetLocalized(value);

    public static string AgeDays(int value) => Strings.GrowlCard_AgeDaysFormat.GetLocalized(value);

    public static string AgeWeeks(int value) => Strings.GrowlCard_AgeWeeksFormat.GetLocalized(value);

    public static string AgeMonths(int value) => Strings.GrowlCard_AgeMonthsFormat.GetLocalized(value);

    public static string AgeYears(int value) => Strings.GrowlCard_AgeYearsFormat.GetLocalized(value);

    public static string DurationSeconds(int seconds) => Strings.GrowlCard_CountdownSecondsFormat.GetLocalized(seconds);

    public static string DurationMinutes(int minutes, int seconds) => string.Format(System.Globalization.CultureInfo.CurrentCulture, "{0}:{1:00}", minutes, seconds);
}
