using System.Globalization;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace DevWinUI;

[TemplatePart(Name = PART_IncrementButton, Type = typeof(RepeatButton))]
[TemplatePart(Name = PART_DecrementButton, Type = typeof(RepeatButton))]
[TemplateVisualState(GroupName = CommonStates, Name = NormalState)]
[TemplateVisualState(GroupName = CommonStates, Name = PointerOverState)]
[TemplateVisualState(GroupName = CommonStates, Name = DisabledState)]
public partial class TimeSpanPickerSegment : Control
{
    private const string PART_IncrementButton = "PART_IncrementButton";
    private const string PART_DecrementButton = "PART_DecrementButton";
    private const string CommonStates = "CommonStates";
    private const string NormalState = "Normal";
    private const string PointerOverState = "PointerOver";
    private const string DisabledState = "Disabled";
    private const int LargeChangeMultiplier = 10;

    private RepeatButton? _incrementButton;
    private RepeatButton? _decrementButton;
    private bool _isPointerOver;

    public TimeSpanPickerSegment()
    {
        DefaultStyleKey = typeof(TimeSpanPickerSegment);
        IsEnabledChanged += OnIsEnabledChanged;
        UpdateDisplayValue();
    }

    public int Value
    {
        get { return (int)GetValue(ValueProperty); }
        set { SetValue(ValueProperty, value); }
    }

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(nameof(Value), typeof(int), typeof(TimeSpanPickerSegment), new PropertyMetadata(0, OnValueChanged));

    public int Minimum
    {
        get { return (int)GetValue(MinimumProperty); }
        set { SetValue(MinimumProperty, value); }
    }

    public static readonly DependencyProperty MinimumProperty =
        DependencyProperty.Register(nameof(Minimum), typeof(int), typeof(TimeSpanPickerSegment), new PropertyMetadata(0, OnRangeChanged));

    public int Maximum
    {
        get { return (int)GetValue(MaximumProperty); }
        set { SetValue(MaximumProperty, value); }
    }

    public static readonly DependencyProperty MaximumProperty =
        DependencyProperty.Register(nameof(Maximum), typeof(int), typeof(TimeSpanPickerSegment), new PropertyMetadata(59, OnRangeChanged));

    public int Increment
    {
        get { return (int)GetValue(IncrementProperty); }
        set { SetValue(IncrementProperty, value); }
    }

    public static readonly DependencyProperty IncrementProperty =
        DependencyProperty.Register(nameof(Increment), typeof(int), typeof(TimeSpanPickerSegment), new PropertyMetadata(1));

    public int Digits
    {
        get { return (int)GetValue(DigitsProperty); }
        set { SetValue(DigitsProperty, value); }
    }

    public static readonly DependencyProperty DigitsProperty =
        DependencyProperty.Register(nameof(Digits), typeof(int), typeof(TimeSpanPickerSegment), new PropertyMetadata(2, OnDigitsChanged));

    public bool IsWrapEnabled
    {
        get { return (bool)GetValue(IsWrapEnabledProperty); }
        set { SetValue(IsWrapEnabledProperty, value); }
    }

    public static readonly DependencyProperty IsWrapEnabledProperty =
        DependencyProperty.Register(nameof(IsWrapEnabled), typeof(bool), typeof(TimeSpanPickerSegment), new PropertyMetadata(true));

    public string Header
    {
        get { return (string)GetValue(HeaderProperty); }
        set { SetValue(HeaderProperty, value); }
    }

    public static readonly DependencyProperty HeaderProperty =
        DependencyProperty.Register(nameof(Header), typeof(string), typeof(TimeSpanPickerSegment), new PropertyMetadata(string.Empty));

    public string DisplayValue
    {
        get { return (string)GetValue(DisplayValueProperty); }
        private set { SetValue(DisplayValueProperty, value); }
    }

    public static readonly DependencyProperty DisplayValueProperty =
        DependencyProperty.Register(nameof(DisplayValue), typeof(string), typeof(TimeSpanPickerSegment), new PropertyMetadata(string.Empty));

    public int LargeChange => Math.Max(1, Increment) * LargeChangeMultiplier;

    public void StepUp() => Step(Math.Max(1, Increment), IsWrapEnabled);

    public void StepDown() => Step(-Math.Max(1, Increment), IsWrapEnabled);

    protected override void OnApplyTemplate()
    {
        _incrementButton?.Click -= OnIncrementButtonClick;
        _decrementButton?.Click -= OnDecrementButtonClick;

        base.OnApplyTemplate();

        _incrementButton = GetTemplateChild(PART_IncrementButton) as RepeatButton;
        _decrementButton = GetTemplateChild(PART_DecrementButton) as RepeatButton;

        _incrementButton?.Click += OnIncrementButtonClick;
        _decrementButton?.Click += OnDecrementButtonClick;

        UpdateCommonState(false);
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new TimeSpanPickerSegmentAutomationPeer(this);
    }

    protected override void OnKeyDown(KeyRoutedEventArgs e)
    {
        switch (e.Key)
        {
            case VirtualKey.Up:
                StepUp();
                break;
            case VirtualKey.Down:
                StepDown();
                break;
            case VirtualKey.PageUp:
                Step(LargeChange, false);
                break;
            case VirtualKey.PageDown:
                Step(-LargeChange, false);
                break;
            case VirtualKey.Home:
                Value = Minimum;
                break;
            case VirtualKey.End:
                Value = Maximum;
                break;
            default:
                base.OnKeyDown(e);
                return;
        }

        e.Handled = true;
    }

    protected override void OnPointerWheelChanged(PointerRoutedEventArgs e)
    {
        base.OnPointerWheelChanged(e);

        if (!IsEnabled)
        {
            return;
        }

        var delta = e.GetCurrentPoint(this).Properties.MouseWheelDelta;
        if (delta == 0)
        {
            return;
        }

        if (delta > 0)
        {
            StepUp();
        }
        else
        {
            StepDown();
        }

        e.Handled = true;
    }

    protected override void OnTapped(TappedRoutedEventArgs e)
    {
        base.OnTapped(e);
        Focus(FocusState.Pointer);
    }

    protected override void OnPointerEntered(PointerRoutedEventArgs e)
    {
        base.OnPointerEntered(e);
        SetPointerOver(true);
    }

    protected override void OnPointerExited(PointerRoutedEventArgs e)
    {
        base.OnPointerExited(e);
        SetPointerOver(false);
    }

    protected override void OnPointerCanceled(PointerRoutedEventArgs e)
    {
        base.OnPointerCanceled(e);
        SetPointerOver(false);
    }

    protected override void OnPointerCaptureLost(PointerRoutedEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        SetPointerOver(false);
    }

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var segment = (TimeSpanPickerSegment)d;
        var value = (int)e.NewValue;
        var coerced = segment.Coerce(value);

        if (coerced != value)
        {
            segment.Value = coerced;
            return;
        }

        segment.UpdateDisplayValue();

        if (FrameworkElementAutomationPeer.FromElement(segment) is TimeSpanPickerSegmentAutomationPeer peer)
        {
            peer.RaiseValueChanged((int)e.OldValue, value);
        }
    }

    private static void OnRangeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var segment = (TimeSpanPickerSegment)d;
        var coerced = segment.Coerce(segment.Value);

        if (coerced != segment.Value)
        {
            segment.Value = coerced;
        }
    }

    private static void OnDigitsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((TimeSpanPickerSegment)d).UpdateDisplayValue();
    }

    private void OnIsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        UpdateCommonState(true);
    }

    private void OnIncrementButtonClick(object sender, RoutedEventArgs e)
    {
        StepUp();
    }

    private void OnDecrementButtonClick(object sender, RoutedEventArgs e)
    {
        StepDown();
    }

    private void Step(int delta, bool wrap)
    {
        var min = Minimum;
        var max = Math.Max(min, Maximum);
        var next = (long)Value + delta;

        if (next > max)
        {
            next = wrap ? min : max;
        }
        else if (next < min)
        {
            next = wrap ? max - (max - min) % Math.Max(1, Increment) : min;
        }

        Value = (int)next;
    }

    private int Coerce(int value)
    {
        return Math.Clamp(value, Minimum, Math.Max(Minimum, Maximum));
    }

    private void UpdateDisplayValue()
    {
        DisplayValue = Value.ToString("D" + Math.Max(1, Digits), CultureInfo.CurrentCulture);
    }

    private void SetPointerOver(bool isPointerOver)
    {
        _isPointerOver = isPointerOver;
        UpdateCommonState(true);
    }

    private void UpdateCommonState(bool useTransitions)
    {
        var state = !IsEnabled ? DisabledState : _isPointerOver ? PointerOverState : NormalState;
        VisualStateManager.GoToState(this, state, useTransitions);
    }
}
