using System.Globalization;
using System.Text;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace DevWinUI;

[TemplatePart(Name = PART_FlyoutButton, Type = typeof(Button))]
[TemplatePart(Name = PART_AcceptButton, Type = typeof(Button))]
[TemplatePart(Name = PART_DismissButton, Type = typeof(Button))]
[TemplatePart(Name = PART_DaysSegment, Type = typeof(TimeSpanPickerSegment))]
[TemplatePart(Name = PART_HoursSegment, Type = typeof(TimeSpanPickerSegment))]
[TemplatePart(Name = PART_MinutesSegment, Type = typeof(TimeSpanPickerSegment))]
[TemplatePart(Name = PART_SecondsSegment, Type = typeof(TimeSpanPickerSegment))]
[TemplatePart(Name = PART_MillisecondsSegment, Type = typeof(TimeSpanPickerSegment))]
[TemplateVisualState(GroupName = CommonStates, Name = NormalState)]
[TemplateVisualState(GroupName = CommonStates, Name = DisabledState)]
[TemplateVisualState(GroupName = ValueStates, Name = HasValueState)]
[TemplateVisualState(GroupName = ValueStates, Name = NoValueState)]
[TemplateVisualState(GroupName = HeaderStates, Name = HeaderVisibleState)]
[TemplateVisualState(GroupName = HeaderStates, Name = HeaderCollapsedState)]
[TemplateVisualState(GroupName = IconStates, Name = IconVisibleState)]
[TemplateVisualState(GroupName = IconStates, Name = IconCollapsedState)]
[TemplateVisualState(GroupName = IconPlacementStates, Name = IconLeftState)]
[TemplateVisualState(GroupName = IconPlacementStates, Name = IconRightState)]
public partial class TimeSpanPicker : Control
{
    private const string PART_FlyoutButton = "PART_FlyoutButton";
    private const string PART_AcceptButton = "PART_AcceptButton";
    private const string PART_DismissButton = "PART_DismissButton";
    private const string PART_DaysSegment = "PART_DaysSegment";
    private const string PART_HoursSegment = "PART_HoursSegment";
    private const string PART_MinutesSegment = "PART_MinutesSegment";
    private const string PART_SecondsSegment = "PART_SecondsSegment";
    private const string PART_MillisecondsSegment = "PART_MillisecondsSegment";

    private const string CommonStates = "CommonStates";
    private const string NormalState = "Normal";
    private const string DisabledState = "Disabled";
    private const string ValueStates = "ValueStates";
    private const string HasValueState = "HasValue";
    private const string NoValueState = "NoValue";
    private const string HeaderStates = "HeaderStates";
    private const string HeaderVisibleState = "HeaderVisible";
    private const string HeaderCollapsedState = "HeaderCollapsed";
    private const string IconStates = "IconStates";
    private const string IconVisibleState = "IconVisible";
    private const string IconCollapsedState = "IconCollapsed";
    private const string IconPlacementStates = "IconPlacementStates";
    private const string IconLeftState = "IconLeft";
    private const string IconRightState = "IconRight";

    private Button? _flyoutButton;
    private Flyout? _flyout;
    private FrameworkElement? _flyoutContent;
    private Button? _acceptButton;
    private Button? _dismissButton;
    private TimeSpanPickerSegment? _daysSegment;
    private TimeSpanPickerSegment? _hoursSegment;
    private TimeSpanPickerSegment? _minutesSegment;
    private TimeSpanPickerSegment? _secondsSegment;
    private TimeSpanPickerSegment? _millisecondsSegment;

    public event TypedEventHandler<TimeSpanPicker, TimeSpanPickerValueChangedEventArgs>? ValueChanged;

    public TimeSpanPicker()
    {
        DefaultStyleKey = typeof(TimeSpanPicker);
        IsEnabledChanged += OnIsEnabledChanged;
        UpdateDisplayText();
    }

    public void ShowFlyout()
    {
        if (_flyout != null && _flyoutButton != null)
        {
            _flyout.ShowAt(_flyoutButton);
        }
    }

    public void HideFlyout()
    {
        _flyout?.Hide();
    }

    protected override void OnApplyTemplate()
    {
        DetachTemplateParts();

        base.OnApplyTemplate();

        _flyoutButton = GetTemplateChild(PART_FlyoutButton) as Button;
        _flyout = _flyoutButton?.Flyout as Flyout;
        _flyoutContent = _flyout?.Content as FrameworkElement;
        _acceptButton = GetPart<Button>(PART_AcceptButton);
        _dismissButton = GetPart<Button>(PART_DismissButton);
        _daysSegment = GetPart<TimeSpanPickerSegment>(PART_DaysSegment);
        _hoursSegment = GetPart<TimeSpanPickerSegment>(PART_HoursSegment);
        _minutesSegment = GetPart<TimeSpanPickerSegment>(PART_MinutesSegment);
        _secondsSegment = GetPart<TimeSpanPickerSegment>(PART_SecondsSegment);
        _millisecondsSegment = GetPart<TimeSpanPickerSegment>(PART_MillisecondsSegment);

        AttachTemplateParts();
        UpdateDisplayText();
        UpdateStates(false);
    }

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (TimeSpanPicker)d;
        var newValue = (TimeSpan?)e.NewValue;

        if (newValue.HasValue)
        {
            var coerced = picker.Clamp(newValue.Value);
            if (coerced != newValue.Value)
            {
                picker.Value = coerced;
                return;
            }
        }

        picker.UpdateDisplayText();
        picker.UpdateValueState(true);
        picker.ValueChanged?.Invoke(picker, new TimeSpanPickerValueChangedEventArgs((TimeSpan?)e.OldValue, newValue));
    }

    private static void OnRangeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (TimeSpanPicker)d;
        if (picker.Value is TimeSpan value)
        {
            var coerced = picker.Clamp(value);
            if (coerced != value)
            {
                picker.Value = coerced;
            }
        }
    }

    private static void OnHeaderChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (TimeSpanPicker)d;
        picker.UpdateHeaderState(true);
        picker.UpdateAutomationName();
    }

    private static void OnIconPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((TimeSpanPicker)d).UpdateIconStates(true);
    }

    private static void OnDisplayPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((TimeSpanPicker)d).UpdateDisplayText();
    }

    private void OnIsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        UpdateCommonState(true);
    }

    private void OnFlyoutOpening(object? sender, object e)
    {
        ConfigureSegments();
        LoadSegmentValues(Clamp(Value ?? GetEffectiveMinimum()));
    }

    private void OnFlyoutOpened(object? sender, object e)
    {
        foreach (var info in GetSegmentInfos())
        {
            if (info.IsVisible && info.Segment != null)
            {
                info.Segment.Focus(FocusState.Programmatic);
                break;
            }
        }
    }

    private void OnFlyoutContentKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Enter && e.OriginalSource is TimeSpanPickerSegment)
        {
            AcceptSelection();
            e.Handled = true;
        }
    }

    private void OnAcceptButtonClick(object sender, RoutedEventArgs e)
    {
        AcceptSelection();
    }

    private void OnDismissButtonClick(object sender, RoutedEventArgs e)
    {
        _flyout?.Hide();
    }

    private void AcceptSelection()
    {
        if (TryComposeValue(out var value))
        {
            Value = value;
        }

        _flyout?.Hide();
    }

    private void AttachTemplateParts()
    {
        _flyout?.Opening += OnFlyoutOpening;
        _flyout?.Opened += OnFlyoutOpened;
        _flyoutContent?.KeyDown += OnFlyoutContentKeyDown;
        _acceptButton?.Click += OnAcceptButtonClick;
        _dismissButton?.Click += OnDismissButtonClick;
    }

    private void DetachTemplateParts()
    {
        _flyout?.Opening -= OnFlyoutOpening;
        _flyout?.Opened -= OnFlyoutOpened;
        _flyoutContent?.KeyDown -= OnFlyoutContentKeyDown;
        _acceptButton?.Click -= OnAcceptButtonClick;
        _dismissButton?.Click -= OnDismissButtonClick;
    }

    private T? GetPart<T>(string name) where T : class
    {
        return GetTemplateChild(name) as T ?? _flyoutContent?.FindName(name) as T;
    }

    private (TimeSpanPickerSegment? Segment, bool IsVisible, long UnitTicks, int Increment, string Header, int Digits)[] GetSegmentInfos()
    {
        return
        [
            (_daysSegment, IsDaysVisible, TimeSpan.TicksPerDay, 1, DaysHeader, 1),
            (_hoursSegment, IsHoursVisible, TimeSpan.TicksPerHour, HourIncrement, HoursHeader, 2),
            (_minutesSegment, IsMinutesVisible, TimeSpan.TicksPerMinute, MinuteIncrement, MinutesHeader, 2),
            (_secondsSegment, IsSecondsVisible, TimeSpan.TicksPerSecond, SecondIncrement, SecondsHeader, 2),
            (_millisecondsSegment, IsMillisecondsVisible, TimeSpan.TicksPerMillisecond, MillisecondIncrement, MillisecondsHeader, 3),
        ];
    }

    private void ConfigureSegments()
    {
        var maximumTicks = GetEffectiveMaximum().Ticks;
        var higherUnitTicks = 0L;

        foreach (var info in GetSegmentInfos())
        {
            info.Segment?.Visibility = info.IsVisible ? Visibility.Visible : Visibility.Collapsed;

            if (!info.IsVisible)
            {
                continue;
            }

            if (info.Segment != null)
            {
                var maximum = higherUnitTicks == 0
                    ? maximumTicks / info.UnitTicks
                    : higherUnitTicks / info.UnitTicks - 1;

                info.Segment.Minimum = 0;
                info.Segment.Maximum = (int)Math.Min(maximum, int.MaxValue);
                info.Segment.Increment = Math.Max(1, info.Increment);
                info.Segment.Digits = info.Digits;
                info.Segment.Header = info.Header ?? string.Empty;
            }

            higherUnitTicks = info.UnitTicks;
        }
    }

    private void LoadSegmentValues(TimeSpan value)
    {
        var remaining = value.Ticks;

        foreach (var info in GetSegmentInfos())
        {
            if (!info.IsVisible)
            {
                continue;
            }

            var units = remaining / info.UnitTicks;
            remaining %= info.UnitTicks;

            info.Segment?.Value = (int)Math.Min(units, int.MaxValue);
        }
    }

    private bool TryComposeValue(out TimeSpan value)
    {
        var ticks = 0L;
        var hasSegment = false;

        foreach (var info in GetSegmentInfos())
        {
            if (info.IsVisible && info.Segment != null)
            {
                ticks += info.Segment.Value * info.UnitTicks;
                hasSegment = true;
            }
        }

        value = Clamp(TimeSpan.FromTicks(ticks));
        return hasSegment;
    }

    private string FormatValue(TimeSpan value)
    {
        var builder = new StringBuilder();
        var remaining = value.Ticks;
        var previousUnitTicks = 0L;

        foreach (var info in GetSegmentInfos())
        {
            if (!info.IsVisible)
            {
                continue;
            }

            var units = remaining / info.UnitTicks;
            remaining %= info.UnitTicks;

            if (previousUnitTicks != 0)
            {
                var useDot = info.UnitTicks == TimeSpan.TicksPerMillisecond || previousUnitTicks == TimeSpan.TicksPerDay;
                builder.Append(useDot ? '.' : ':');
            }

            builder.Append(units.ToString("D" + info.Digits, CultureInfo.CurrentCulture));
            previousUnitTicks = info.UnitTicks;
        }

        return builder.Length == 0 ? value.ToString("c", CultureInfo.CurrentCulture) : builder.ToString();
    }

    private TimeSpan GetEffectiveMinimum()
    {
        return Minimum < TimeSpan.Zero ? TimeSpan.Zero : Minimum;
    }

    private TimeSpan GetEffectiveMaximum()
    {
        var minimum = GetEffectiveMinimum();
        return Maximum < minimum ? minimum : Maximum;
    }

    private TimeSpan Clamp(TimeSpan value)
    {
        var minimum = GetEffectiveMinimum();
        var maximum = GetEffectiveMaximum();

        if (value < minimum)
        {
            return minimum;
        }

        return value > maximum ? maximum : value;
    }

    private void UpdateDisplayText()
    {
        DisplayText = Value is TimeSpan value ? FormatValue(value) : PlaceholderText ?? string.Empty;
        UpdateAutomationName();
    }

    private void UpdateAutomationName()
    {
        if (_flyoutButton == null)
        {
            return;
        }

        var header = Header?.ToString() ?? string.Empty;
        var name = string.IsNullOrWhiteSpace(header) ? DisplayText : $"{header} {DisplayText}";
        AutomationProperties.SetName(_flyoutButton, name);
    }

    private void UpdateStates(bool useTransitions)
    {
        UpdateCommonState(useTransitions);
        UpdateValueState(useTransitions);
        UpdateHeaderState(useTransitions);
        UpdateIconStates(useTransitions);
    }

    private void UpdateIconStates(bool useTransitions)
    {
        var isIconVisible = IsIconVisible && Icon != null;
        VisualStateManager.GoToState(this, isIconVisible ? IconVisibleState : IconCollapsedState, useTransitions);
        VisualStateManager.GoToState(this, IconPlacement == TimeSpanPickerIconPlacement.Left ? IconLeftState : IconRightState, useTransitions);
    }

    private void UpdateCommonState(bool useTransitions)
    {
        VisualStateManager.GoToState(this, IsEnabled ? NormalState : DisabledState, useTransitions);
    }

    private void UpdateValueState(bool useTransitions)
    {
        VisualStateManager.GoToState(this, Value.HasValue ? HasValueState : NoValueState, useTransitions);
    }

    private void UpdateHeaderState(bool useTransitions)
    {
        var hasHeader = Header is string text ? !string.IsNullOrEmpty(text) : Header != null || HeaderTemplate != null;
        VisualStateManager.GoToState(this, hasHeader ? HeaderVisibleState : HeaderCollapsedState, useTransitions);
    }
}
