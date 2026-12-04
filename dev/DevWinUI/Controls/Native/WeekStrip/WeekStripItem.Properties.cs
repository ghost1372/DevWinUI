namespace DevWinUI;

public partial class WeekStripItem
{
    public DateTimeOffset Date
    {
        get { return (DateTimeOffset)GetValue(DateProperty); }
        set { SetValue(DateProperty, value); }
    }

    public static readonly DependencyProperty DateProperty =
        DependencyProperty.Register(nameof(Date), typeof(DateTimeOffset), typeof(WeekStripItem), new PropertyMetadata(default(DateTimeOffset)));

    public bool IsToday
    {
        get { return (bool)GetValue(IsTodayProperty); }
        set { SetValue(IsTodayProperty, value); }
    }

    public static readonly DependencyProperty IsTodayProperty =
        DependencyProperty.Register(nameof(IsToday), typeof(bool), typeof(WeekStripItem), new PropertyMetadata(false, OnIsTodayChanged));

    public string DayName
    {
        get { return (string)GetValue(DayNameProperty); }
        set { SetValue(DayNameProperty, value); }
    }

    public static readonly DependencyProperty DayNameProperty =
        DependencyProperty.Register(nameof(DayName), typeof(string), typeof(WeekStripItem), new PropertyMetadata(string.Empty));

    public string DayNumber
    {
        get { return (string)GetValue(DayNumberProperty); }
        set { SetValue(DayNumberProperty, value); }
    }

    public static readonly DependencyProperty DayNumberProperty =
        DependencyProperty.Register(nameof(DayNumber), typeof(string), typeof(WeekStripItem), new PropertyMetadata(string.Empty));
}
