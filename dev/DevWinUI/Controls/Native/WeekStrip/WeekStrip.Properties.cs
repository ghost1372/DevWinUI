using System.Globalization;

namespace DevWinUI;

public partial class WeekStrip
{
    public DateTimeOffset? SelectedDate
    {
        get { return (DateTimeOffset?)GetValue(SelectedDateProperty); }
        set { SetValue(SelectedDateProperty, value); }
    }

    public static readonly DependencyProperty SelectedDateProperty =
        DependencyProperty.Register(nameof(SelectedDate), typeof(DateTimeOffset?), typeof(WeekStrip), new PropertyMetadata(null, OnSelectedDateChanged));

    public Windows.Globalization.DayOfWeek FirstDayOfWeek
    {
        get { return (Windows.Globalization.DayOfWeek)GetValue(FirstDayOfWeekProperty); }
        set { SetValue(FirstDayOfWeekProperty, value); }
    }

    public static readonly DependencyProperty FirstDayOfWeekProperty =
        DependencyProperty.Register(nameof(FirstDayOfWeek), typeof(Windows.Globalization.DayOfWeek), typeof(WeekStrip), new PropertyMetadata((Windows.Globalization.DayOfWeek)(int)CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek, OnFirstDayOfWeekChanged));

    public bool IsTodayButtonVisible
    {
        get { return (bool)GetValue(IsTodayButtonVisibleProperty); }
        set { SetValue(IsTodayButtonVisibleProperty, value); }
    }

    public static readonly DependencyProperty IsTodayButtonVisibleProperty =
        DependencyProperty.Register(nameof(IsTodayButtonVisible), typeof(bool), typeof(WeekStrip), new PropertyMetadata(true, OnIsTodayButtonVisibleChanged));

    public string CalendarIdentifier
    {
        get { return (string)GetValue(CalendarIdentifierProperty); }
        set { SetValue(CalendarIdentifierProperty, value); }
    }

    public static readonly DependencyProperty CalendarIdentifierProperty =
        DependencyProperty.Register(nameof(CalendarIdentifier), typeof(string), typeof(WeekStrip), new PropertyMetadata(string.Empty, OnFormattingPropertyChanged));

    public WeekStripLanguageMode LanguageMode
    {
        get { return (WeekStripLanguageMode)GetValue(LanguageModeProperty); }
        set { SetValue(LanguageModeProperty, value); }
    }

    public static readonly DependencyProperty LanguageModeProperty =
        DependencyProperty.Register(nameof(LanguageMode), typeof(WeekStripLanguageMode), typeof(WeekStrip), new PropertyMetadata(WeekStripLanguageMode.Auto, OnFormattingPropertyChanged));

    public string CustomLanguage
    {
        get { return (string)GetValue(CustomLanguageProperty); }
        set { SetValue(CustomLanguageProperty, value); }
    }

    public static readonly DependencyProperty CustomLanguageProperty =
        DependencyProperty.Register(nameof(CustomLanguage), typeof(string), typeof(WeekStrip), new PropertyMetadata(Strings.WeekStrip_CustomLanguage.GetLocalized(), OnFormattingPropertyChanged));

    public WeekStripNumeralMode NumeralMode
    {
        get { return (WeekStripNumeralMode)GetValue(NumeralModeProperty); }
        set { SetValue(NumeralModeProperty, value); }
    }

    public static readonly DependencyProperty NumeralModeProperty =
        DependencyProperty.Register(nameof(NumeralMode), typeof(WeekStripNumeralMode), typeof(WeekStrip), new PropertyMetadata(WeekStripNumeralMode.Auto, OnFormattingPropertyChanged));

    public string TodayText
    {
        get { return (string)GetValue(TodayTextProperty); }
        set { SetValue(TodayTextProperty, value); }
    }

    public static readonly DependencyProperty TodayTextProperty =
        DependencyProperty.Register(nameof(TodayText), typeof(string), typeof(WeekStrip), new PropertyMetadata(Strings.WeekStrip_TodayText.GetLocalized()));

    public string PreviousWeekText
    {
        get { return (string)GetValue(PreviousWeekTextProperty); }
        set { SetValue(PreviousWeekTextProperty, value); }
    }

    public static readonly DependencyProperty PreviousWeekTextProperty =
        DependencyProperty.Register(nameof(PreviousWeekText), typeof(string), typeof(WeekStrip), new PropertyMetadata(Strings.WeekStrip_PreviousWeekText.GetLocalized()));

    public string NextWeekText
    {
        get { return (string)GetValue(NextWeekTextProperty); }
        set { SetValue(NextWeekTextProperty, value); }
    }

    public static readonly DependencyProperty NextWeekTextProperty =
        DependencyProperty.Register(nameof(NextWeekText), typeof(string), typeof(WeekStrip), new PropertyMetadata(Strings.WeekStrip_NextWeekText.GetLocalized()));

    public event TypedEventHandler<WeekStrip, WeekStripSelectedDateChangedEventArgs>? SelectedDateChanged;
}
