using System.Globalization;
using System.Text;
using Microsoft.UI.Xaml.Automation;
using Windows.Globalization;
using Windows.Globalization.DateTimeFormatting;
using Calendar = Windows.Globalization.Calendar;

namespace DevWinUI;

[TemplatePart(Name = HeaderTextPartName, Type = typeof(TextBlock))]
[TemplatePart(Name = TodayButtonPartName, Type = typeof(Button))]
[TemplatePart(Name = PreviousButtonPartName, Type = typeof(Button))]
[TemplatePart(Name = NextButtonPartName, Type = typeof(Button))]
[TemplatePart(Name = DaysGridPartName, Type = typeof(Grid))]
[TemplateVisualState(Name = TodayButtonVisibleStateName, GroupName = TodayButtonStatesGroupName)]
[TemplateVisualState(Name = TodayButtonCollapsedStateName, GroupName = TodayButtonStatesGroupName)]
public partial class WeekStrip : Control
{
    private const string HeaderTextPartName = "PART_HeaderText";
    private const string TodayButtonPartName = "PART_TodayButton";
    private const string PreviousButtonPartName = "PART_PreviousButton";
    private const string NextButtonPartName = "PART_NextButton";
    private const string DaysGridPartName = "PART_DaysGrid";
    private const string TodayButtonStatesGroupName = "TodayButtonStates";
    private const string TodayButtonVisibleStateName = "TodayButtonVisible";
    private const string TodayButtonCollapsedStateName = "TodayButtonCollapsed";
    private const string EnglishLanguage = "en-US";
    private const char LatinZero = '0';
    private const char ArabicIndicZero = '\u0660';
    private const char PersianZero = '\u06F0';
    private const int DaysInWeek = 7;

    private readonly WeekStripItem[] _items = new WeekStripItem[DaysInWeek];

    private TextBlock? _headerText;
    private Button? _todayButton;
    private Button? _previousButton;
    private Button? _nextButton;
    private Grid? _daysGrid;
    private DateTime _weekStart = DateTime.MinValue;
    private string[] _languages = [];
    private string _region = string.Empty;
    private string _activeCalendarIdentifier = string.Empty;
    private char _zeroDigit = '0';
    private Calendar _calendar = null!;
    private DateTimeFormatter _dayNameFormatter = null!;
    private DateTimeFormatter _dayNumberFormatter = null!;
    private DateTimeFormatter _fullDateFormatter = null!;
    private DateTimeFormatter _monthYearFormatter = null!;
    private DateTimeFormatter _shortMonthFormatter = null!;
    private DateTimeFormatter _shortMonthYearFormatter = null!;

    public WeekStrip()
    {
        DefaultStyleKey = typeof(WeekStrip);

        for (var i = 0; i < DaysInWeek; i++)
        {
            var item = new WeekStripItem();
            item.Click += OnItemClick;
            _items[i] = item;
        }

        RefreshFormatters();
    }

    public string FormatLongDate(DateTimeOffset date)
    {
        return Format(_fullDateFormatter, date);
    }

    public void GoToToday()
    {
        var today = DateTime.Today;
        SelectedDate = new DateTimeOffset(today);
        ShowWeek(today);
    }

    public void NextWeek()
    {
        ShowWeek(_weekStart.AddDays(DaysInWeek));
    }

    public void PreviousWeek()
    {
        ShowWeek(_weekStart.AddDays(-DaysInWeek));
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        DetachParts();

        _headerText = GetTemplateChild(HeaderTextPartName) as TextBlock;
        _todayButton = GetTemplateChild(TodayButtonPartName) as Button;
        _previousButton = GetTemplateChild(PreviousButtonPartName) as Button;
        _nextButton = GetTemplateChild(NextButtonPartName) as Button;
        _daysGrid = GetTemplateChild(DaysGridPartName) as Grid;

        _todayButton?.Click += OnTodayButtonClick;

        _previousButton?.Click += OnPreviousButtonClick;

        _nextButton?.Click += OnNextButtonClick;

        BuildDaysGrid();
        UpdateTodayButtonState(false);
        ShowWeek(SelectedDate?.Date ?? DateTime.Today, true);
    }

    private static void OnSelectedDateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((WeekStrip)d).OnSelectedDateChanged((DateTimeOffset?)e.OldValue, (DateTimeOffset?)e.NewValue);
    }

    private static void OnFormattingPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((WeekStrip)d).OnFormattingPropertyChanged();
    }

    private static void OnFirstDayOfWeekChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((WeekStrip)d).OnFirstDayOfWeekChanged();
    }

    private static void OnIsTodayButtonVisibleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((WeekStrip)d).UpdateTodayButtonState(true);
    }

    private void OnSelectedDateChanged(DateTimeOffset? oldDate, DateTimeOffset? newDate)
    {
        if (newDate.HasValue)
        {
            ShowWeek(newDate.Value.Date);
        }
        else
        {
            UpdateSelection();
        }

        SelectedDateChanged?.Invoke(this, new WeekStripSelectedDateChangedEventArgs(oldDate, newDate));
    }

    private void OnFormattingPropertyChanged()
    {
        RefreshFormatters();

        if (_weekStart != DateTime.MinValue)
        {
            ShowWeek(_weekStart, true);
        }
    }

    private void OnFirstDayOfWeekChanged()
    {
        if (_weekStart == DateTime.MinValue)
        {
            return;
        }

        var weekEnd = _weekStart.AddDays(DaysInWeek);
        var selected = SelectedDate?.Date;
        var anchor = selected.HasValue && selected.Value >= _weekStart && selected.Value < weekEnd
            ? selected.Value
            : _weekStart.AddDays(DaysInWeek / 2);

        ShowWeek(anchor, true);
    }

    private void OnItemClick(object sender, RoutedEventArgs e)
    {
        SelectedDate = ((WeekStripItem)sender).Date;
    }

    private void OnTodayButtonClick(object sender, RoutedEventArgs e)
    {
        GoToToday();
    }

    private void OnPreviousButtonClick(object sender, RoutedEventArgs e)
    {
        PreviousWeek();
    }

    private void OnNextButtonClick(object sender, RoutedEventArgs e)
    {
        NextWeek();
    }

    private void DetachParts()
    {
        _todayButton?.Click -= OnTodayButtonClick;

        _previousButton?.Click -= OnPreviousButtonClick;

        _nextButton?.Click -= OnNextButtonClick;

        if (_daysGrid != null)
        {
            _daysGrid.Children.Clear();
            _daysGrid.ColumnDefinitions.Clear();
        }
    }

    private void BuildDaysGrid()
    {
        if (_daysGrid == null)
        {
            return;
        }

        for (var i = 0; i < DaysInWeek; i++)
        {
            _daysGrid.ColumnDefinitions.Add(new ColumnDefinition());
            Grid.SetColumn(_items[i], i);
            _daysGrid.Children.Add(_items[i]);
        }
    }

    private void UpdateTodayButtonState(bool useTransitions)
    {
        VisualStateManager.GoToState(this, IsTodayButtonVisible ? TodayButtonVisibleStateName : TodayButtonCollapsedStateName, useTransitions);
    }

    private void RefreshFormatters()
    {
        var cultureLanguage = CultureInfo.CurrentCulture.Name;

        if (string.IsNullOrEmpty(cultureLanguage))
        {
            cultureLanguage = EnglishLanguage;
        }

        var cultureCalendar = new Calendar((string[])[cultureLanguage]).GetCalendarSystem();
        var requestedCalendar = string.IsNullOrEmpty(CalendarIdentifier) ? cultureCalendar : CalendarIdentifier;

        _region = new GeographicRegion().CodeTwoLetter;

        try
        {
            CreateFormatters(cultureLanguage, cultureCalendar, requestedCalendar);
        }
        catch (ArgumentException)
        {
            CreateFormatters(cultureLanguage, cultureCalendar, cultureCalendar);
        }
    }

    private void CreateFormatters(string cultureLanguage, string cultureCalendar, string calendarIdentifier)
    {
        _activeCalendarIdentifier = calendarIdentifier;
        _languages = [ResolveLanguage(cultureLanguage, calendarIdentifier == cultureCalendar)];
        _zeroDigit = ResolveZeroDigit(calendarIdentifier);
        _calendar = new Calendar(_languages, _activeCalendarIdentifier, ClockIdentifiers.TwentyFourHour);
        Language = ResolveTextLanguage();

        _dayNameFormatter = CreateFormatter("dayofweek.abbreviated");
        _dayNumberFormatter = CreateFormatter("day");
        _fullDateFormatter = CreateFormatter("longdate");
        _monthYearFormatter = CreateFormatter("month.full year");
        _shortMonthFormatter = CreateFormatter("month.abbreviated");
        _shortMonthYearFormatter = CreateFormatter("month.abbreviated year");
    }

    private DateTimeFormatter CreateFormatter(string template)
    {
        return new DateTimeFormatter(template, _languages, _region, _activeCalendarIdentifier, ClockIdentifiers.TwentyFourHour);
    }

    private string ResolveLanguage(string cultureLanguage, bool isCultureCalendar)
    {
        return LanguageMode switch
        {
            WeekStripLanguageMode.Culture => cultureLanguage,
            WeekStripLanguageMode.English => EnglishLanguage,
            WeekStripLanguageMode.Custom => !string.IsNullOrWhiteSpace(CustomLanguage) && Windows.Globalization.Language.IsWellFormed(CustomLanguage)
                                ? CustomLanguage
                                : cultureLanguage,
            _ => isCultureCalendar ? cultureLanguage : EnglishLanguage,
        };
    }

    private char ResolveZeroDigit(string calendarIdentifier)
    {
        switch (NumeralMode)
        {
            case WeekStripNumeralMode.Latin:
                return LatinZero;
            case WeekStripNumeralMode.Arabic:
                return ArabicIndicZero;
            case WeekStripNumeralMode.Persian:
                return PersianZero;
            default:
                if (calendarIdentifier == CalendarIdentifiers.Persian)
                {
                    return PersianZero;
                }

                if (calendarIdentifier == CalendarIdentifiers.Hijri || calendarIdentifier == CalendarIdentifiers.UmAlQura)
                {
                    return ArabicIndicZero;
                }

                return LatinZero;
        }
    }

    private string ResolveTextLanguage()
    {
        if (_zeroDigit == ArabicIndicZero)
        {
            return "ar-SA";
        }

        return _zeroDigit == PersianZero ? "fa-IR" : EnglishLanguage;
    }

    private string Format(DateTimeFormatter formatter, DateTimeOffset value)
    {
        var text = formatter.Format(value);
        var hasRightToLeftLetters = false;

        foreach (var c in text)
        {
            if (char.IsLetter(c) && c >= '\u0590' && c <= '\u08FF')
            {
                hasRightToLeftLetters = true;
                break;
            }
        }

        var isolateNumbers = hasRightToLeftLetters && _zeroDigit == LatinZero;
        var builder = new StringBuilder(text.Length + 8);
        var inNumber = false;

        foreach (var c in text)
        {
            if (!hasRightToLeftLetters && (c == '\u200E' || c == '\u200F' || c == '\u061C'))
            {
                continue;
            }

            if (char.IsDigit(c))
            {
                if (isolateNumbers && !inNumber)
                {
                    builder.Append('\u2066');
                    inNumber = true;
                }

                builder.Append((char)(_zeroDigit + (int)char.GetNumericValue(c)));
                continue;
            }

            if (inNumber)
            {
                builder.Append('\u2069');
                inNumber = false;
            }

            builder.Append(c);
        }

        if (inNumber)
        {
            builder.Append('\u2069');
        }

        return builder.ToString();
    }

    private DateTime GetWeekStart(DateTime date)
    {
        var offset = ((int)date.DayOfWeek - (int)FirstDayOfWeek + DaysInWeek) % DaysInWeek;
        return date.Date.AddDays(-offset);
    }

    private void ShowWeek(DateTime anchor, bool force = false)
    {
        var start = GetWeekStart(anchor);

        if (!force && start == _weekStart)
        {
            UpdateSelection();
            return;
        }

        _weekStart = start;
        var today = DateTime.Today;

        for (var i = 0; i < DaysInWeek; i++)
        {
            var date = start.AddDays(i);
            var offset = new DateTimeOffset(date);
            var item = _items[i];

            item.Date = offset;
            item.DayName = Format(_dayNameFormatter, offset);
            item.DayNumber = Format(_dayNumberFormatter, offset);
            item.IsToday = date == today;
            AutomationProperties.SetName(item, Format(_fullDateFormatter, offset));
        }

        UpdateSelection();
        UpdateHeader();
    }

    private void UpdateSelection()
    {
        var selected = SelectedDate?.Date;

        foreach (var item in _items)
        {
            item.IsChecked = selected.HasValue && item.Date.Date == selected.Value;
        }
    }

    private void UpdateHeader()
    {
        if (_headerText == null)
        {
            return;
        }

        var start = new DateTimeOffset(_weekStart);
        var end = new DateTimeOffset(_weekStart.AddDays(DaysInWeek - 1));

        _calendar.SetDateTime(start);
        var startYear = _calendar.Year;
        var startMonth = _calendar.Month;

        _calendar.SetDateTime(end);
        var endYear = _calendar.Year;
        var endMonth = _calendar.Month;

        if (startYear != endYear)
        {
            _headerText.Text = $"{Format(_shortMonthYearFormatter, start)} – {Format(_shortMonthYearFormatter, end)}";
        }
        else if (startMonth != endMonth)
        {
            _headerText.Text = $"{Format(_shortMonthFormatter, start)} – {Format(_shortMonthYearFormatter, end)}";
        }
        else
        {
            _headerText.Text = Format(_monthYearFormatter, start);
        }
    }
}
