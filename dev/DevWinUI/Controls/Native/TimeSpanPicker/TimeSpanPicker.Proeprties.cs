namespace DevWinUI;

public partial class TimeSpanPicker
{
    public TimeSpan? Value
    {
        get { return (TimeSpan?)GetValue(ValueProperty); }
        set { SetValue(ValueProperty, value); }
    }

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(nameof(Value), typeof(TimeSpan?), typeof(TimeSpanPicker), new PropertyMetadata(null, OnValueChanged));

    public TimeSpan Minimum
    {
        get { return (TimeSpan)GetValue(MinimumProperty); }
        set { SetValue(MinimumProperty, value); }
    }

    public static readonly DependencyProperty MinimumProperty =
        DependencyProperty.Register(nameof(Minimum), typeof(TimeSpan), typeof(TimeSpanPicker), new PropertyMetadata(TimeSpan.Zero, OnRangeChanged));

    public TimeSpan Maximum
    {
        get { return (TimeSpan)GetValue(MaximumProperty); }
        set { SetValue(MaximumProperty, value); }
    }

    public static readonly DependencyProperty MaximumProperty =
        DependencyProperty.Register(nameof(Maximum), typeof(TimeSpan), typeof(TimeSpanPicker), new PropertyMetadata(TimeSpan.FromDays(1) - TimeSpan.FromTicks(1), OnRangeChanged));

    public object Header
    {
        get { return (object)GetValue(HeaderProperty); }
        set { SetValue(HeaderProperty, value); }
    }

    public static readonly DependencyProperty HeaderProperty =
        DependencyProperty.Register(nameof(Header), typeof(object), typeof(TimeSpanPicker), new PropertyMetadata(null, OnHeaderChanged));

    public DataTemplate HeaderTemplate
    {
        get { return (DataTemplate)GetValue(HeaderTemplateProperty); }
        set { SetValue(HeaderTemplateProperty, value); }
    }

    public static readonly DependencyProperty HeaderTemplateProperty =
        DependencyProperty.Register(nameof(HeaderTemplate), typeof(DataTemplate), typeof(TimeSpanPicker), new PropertyMetadata(null, OnHeaderChanged));

    public string PlaceholderText
    {
        get { return (string)GetValue(PlaceholderTextProperty); }
        set { SetValue(PlaceholderTextProperty, value); }
    }

    public static readonly DependencyProperty PlaceholderTextProperty =
        DependencyProperty.Register(nameof(PlaceholderText), typeof(string), typeof(TimeSpanPicker), new PropertyMetadata(Strings.TimeSpanPicker_PlaceholderText.GetLocalized(), OnDisplayPropertyChanged));

    public string DisplayText
    {
        get { return (string)GetValue(DisplayTextProperty); }
        private set { SetValue(DisplayTextProperty, value); }
    }

    public static readonly DependencyProperty DisplayTextProperty =
        DependencyProperty.Register(nameof(DisplayText), typeof(string), typeof(TimeSpanPicker), new PropertyMetadata(string.Empty));

    public IconSource Icon
    {
        get { return (IconSource)GetValue(IconProperty); }
        set { SetValue(IconProperty, value); }
    }

    public static readonly DependencyProperty IconProperty =
        DependencyProperty.Register(nameof(Icon), typeof(IconSource), typeof(TimeSpanPicker), new PropertyMetadata(null, OnIconPropertyChanged));

    public bool IsIconVisible
    {
        get { return (bool)GetValue(IsIconVisibleProperty); }
        set { SetValue(IsIconVisibleProperty, value); }
    }

    public static readonly DependencyProperty IsIconVisibleProperty =
        DependencyProperty.Register(nameof(IsIconVisible), typeof(bool), typeof(TimeSpanPicker), new PropertyMetadata(true, OnIconPropertyChanged));

    public TimeSpanPickerIconPlacement IconPlacement
    {
        get { return (TimeSpanPickerIconPlacement)GetValue(IconPlacementProperty); }
        set { SetValue(IconPlacementProperty, value); }
    }

    public static readonly DependencyProperty IconPlacementProperty =
        DependencyProperty.Register(nameof(IconPlacement), typeof(TimeSpanPickerIconPlacement), typeof(TimeSpanPicker), new PropertyMetadata(TimeSpanPickerIconPlacement.Right, OnIconPropertyChanged));

    public TextAlignment TextAlignment
    {
        get { return (TextAlignment)GetValue(TextAlignmentProperty); }
        set { SetValue(TextAlignmentProperty, value); }
    }

    public static readonly DependencyProperty TextAlignmentProperty =
        DependencyProperty.Register(nameof(TextAlignment), typeof(TextAlignment), typeof(TimeSpanPicker), new PropertyMetadata(TextAlignment.Left));

    public bool IsDaysVisible
    {
        get { return (bool)GetValue(IsDaysVisibleProperty); }
        set { SetValue(IsDaysVisibleProperty, value); }
    }

    public static readonly DependencyProperty IsDaysVisibleProperty =
        DependencyProperty.Register(nameof(IsDaysVisible), typeof(bool), typeof(TimeSpanPicker), new PropertyMetadata(false, OnDisplayPropertyChanged));

    public bool IsHoursVisible
    {
        get { return (bool)GetValue(IsHoursVisibleProperty); }
        set { SetValue(IsHoursVisibleProperty, value); }
    }

    public static readonly DependencyProperty IsHoursVisibleProperty =
        DependencyProperty.Register(nameof(IsHoursVisible), typeof(bool), typeof(TimeSpanPicker), new PropertyMetadata(true, OnDisplayPropertyChanged));

    public bool IsMinutesVisible
    {
        get { return (bool)GetValue(IsMinutesVisibleProperty); }
        set { SetValue(IsMinutesVisibleProperty, value); }
    }

    public static readonly DependencyProperty IsMinutesVisibleProperty =
        DependencyProperty.Register(nameof(IsMinutesVisible), typeof(bool), typeof(TimeSpanPicker), new PropertyMetadata(true, OnDisplayPropertyChanged));

    public bool IsSecondsVisible
    {
        get { return (bool)GetValue(IsSecondsVisibleProperty); }
        set { SetValue(IsSecondsVisibleProperty, value); }
    }

    public static readonly DependencyProperty IsSecondsVisibleProperty =
        DependencyProperty.Register(nameof(IsSecondsVisible), typeof(bool), typeof(TimeSpanPicker), new PropertyMetadata(true, OnDisplayPropertyChanged));

    public bool IsMillisecondsVisible
    {
        get { return (bool)GetValue(IsMillisecondsVisibleProperty); }
        set { SetValue(IsMillisecondsVisibleProperty, value); }
    }

    public static readonly DependencyProperty IsMillisecondsVisibleProperty =
        DependencyProperty.Register(nameof(IsMillisecondsVisible), typeof(bool), typeof(TimeSpanPicker), new PropertyMetadata(false, OnDisplayPropertyChanged));

    public int HourIncrement
    {
        get { return (int)GetValue(HourIncrementProperty); }
        set { SetValue(HourIncrementProperty, value); }
    }

    public static readonly DependencyProperty HourIncrementProperty =
        DependencyProperty.Register(nameof(HourIncrement), typeof(int), typeof(TimeSpanPicker), new PropertyMetadata(1));

    public int MinuteIncrement
    {
        get { return (int)GetValue(MinuteIncrementProperty); }
        set { SetValue(MinuteIncrementProperty, value); }
    }

    public static readonly DependencyProperty MinuteIncrementProperty =
        DependencyProperty.Register(nameof(MinuteIncrement), typeof(int), typeof(TimeSpanPicker), new PropertyMetadata(1));

    public int SecondIncrement
    {
        get { return (int)GetValue(SecondIncrementProperty); }
        set { SetValue(SecondIncrementProperty, value); }
    }

    public static readonly DependencyProperty SecondIncrementProperty =
        DependencyProperty.Register(nameof(SecondIncrement), typeof(int), typeof(TimeSpanPicker), new PropertyMetadata(1));

    public int MillisecondIncrement
    {
        get { return (int)GetValue(MillisecondIncrementProperty); }
        set { SetValue(MillisecondIncrementProperty, value); }
    }

    public static readonly DependencyProperty MillisecondIncrementProperty =
        DependencyProperty.Register(nameof(MillisecondIncrement), typeof(int), typeof(TimeSpanPicker), new PropertyMetadata(1));

    public string DaysHeader
    {
        get { return (string)GetValue(DaysHeaderProperty); }
        set { SetValue(DaysHeaderProperty, value); }
    }

    public static readonly DependencyProperty DaysHeaderProperty =
        DependencyProperty.Register(nameof(DaysHeader), typeof(string), typeof(TimeSpanPicker), new PropertyMetadata(Strings.TimeSpanPicker_DaysHeader.GetLocalized()));

    public string HoursHeader
    {
        get { return (string)GetValue(HoursHeaderProperty); }
        set { SetValue(HoursHeaderProperty, value); }
    }

    public static readonly DependencyProperty HoursHeaderProperty =
        DependencyProperty.Register(nameof(HoursHeader), typeof(string), typeof(TimeSpanPicker), new PropertyMetadata(Strings.TimeSpanPicker_HoursHeader.GetLocalized()));

    public string MinutesHeader
    {
        get { return (string)GetValue(MinutesHeaderProperty); }
        set { SetValue(MinutesHeaderProperty, value); }
    }

    public static readonly DependencyProperty MinutesHeaderProperty =
        DependencyProperty.Register(nameof(MinutesHeader), typeof(string), typeof(TimeSpanPicker), new PropertyMetadata(Strings.TimeSpanPicker_MinutesHeader.GetLocalized()));

    public string SecondsHeader
    {
        get { return (string)GetValue(SecondsHeaderProperty); }
        set { SetValue(SecondsHeaderProperty, value); }
    }

    public static readonly DependencyProperty SecondsHeaderProperty =
        DependencyProperty.Register(nameof(SecondsHeader), typeof(string), typeof(TimeSpanPicker), new PropertyMetadata(Strings.TimeSpanPicker_SecondsHeader.GetLocalized()));

    public string MillisecondsHeader
    {
        get { return (string)GetValue(MillisecondsHeaderProperty); }
        set { SetValue(MillisecondsHeaderProperty, value); }
    }

    public static readonly DependencyProperty MillisecondsHeaderProperty =
        DependencyProperty.Register(nameof(MillisecondsHeader), typeof(string), typeof(TimeSpanPicker), new PropertyMetadata(Strings.TimeSpanPicker_MillisecondsHeader.GetLocalized()));
}
