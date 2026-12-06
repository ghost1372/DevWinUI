using System.Globalization;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Shapes;

namespace DevWinUI;

[TemplatePart(Name = "PART_BezelMarks", Type = typeof(Canvas))]
[TemplatePart(Name = "PART_Dial", Type = typeof(Canvas))]
[TemplatePart(Name = "PART_FaceMarks", Type = typeof(Canvas))]
[TemplatePart(Name = "PART_HourHand", Type = typeof(Canvas))]
[TemplatePart(Name = "PART_MinuteHand", Type = typeof(Canvas))]
[TemplatePart(Name = "PART_SecondHand", Type = typeof(Canvas))]
[TemplatePart(Name = "PART_HourShape", Type = typeof(Polygon))]
[TemplatePart(Name = "PART_MinuteShape", Type = typeof(Polygon))]
[TemplatePart(Name = "PART_SecondShape", Type = typeof(Polygon))]
[TemplatePart(Name = "PART_LeftInfoText", Type = typeof(TextBlock))]
[TemplatePart(Name = "PART_RightInfoText", Type = typeof(TextBlock))]
[TemplatePart(Name = "PART_BottomInfoText", Type = typeof(TextBlock))]
[TemplateVisualState(Name = "Normal", GroupName = "CommonStates")]
[TemplateVisualState(Name = "Disabled", GroupName = "CommonStates")]
[TemplateVisualState(Name = "SecondHandVisible", GroupName = "SecondHandStates")]
[TemplateVisualState(Name = "SecondHandHidden", GroupName = "SecondHandStates")]
[TemplateVisualState(Name = "GlareVisible", GroupName = "GlareStates")]
[TemplateVisualState(Name = "GlareHidden", GroupName = "GlareStates")]
[TemplateVisualState(Name = "LabelVisible", GroupName = "LabelStates")]
[TemplateVisualState(Name = "LabelHidden", GroupName = "LabelStates")]
[TemplateVisualState(Name = "LabelTop", GroupName = "LabelPlacementStates")]
[TemplateVisualState(Name = "LabelBottom", GroupName = "LabelPlacementStates")]
[TemplateVisualState(Name = "RoundedHands", GroupName = "HandStyleStates")]
[TemplateVisualState(Name = "TaperedHands", GroupName = "HandStyleStates")]
[TemplateVisualState(Name = "LeftInfoVisible", GroupName = "LeftInfoStates")]
[TemplateVisualState(Name = "LeftInfoHidden", GroupName = "LeftInfoStates")]
[TemplateVisualState(Name = "RightInfoVisible", GroupName = "RightInfoStates")]
[TemplateVisualState(Name = "RightInfoHidden", GroupName = "RightInfoStates")]
[TemplateVisualState(Name = "BottomInfoVisible", GroupName = "BottomInfoStates")]
[TemplateVisualState(Name = "BottomInfoHidden", GroupName = "BottomInfoStates")]
[TemplateVisualState(Name = "InfoBordersVisible", GroupName = "InfoBorderStates")]
[TemplateVisualState(Name = "InfoBordersHidden", GroupName = "InfoBorderStates")]
public partial class AnalogClock : Control
{
    private static readonly string[] RomanNumerals =
        ["XII", "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X", "XI"];

    private const string PersianDigits = "۰۱۲۳۴۵۶۷۸۹";

    private readonly DispatcherTimer _timer = new();
    private bool _isLoaded;
    private bool _rendering;
    private bool _faceQueued;
    private int _lastSecond = -1;
    private double _bezel = 6;
    private TimeZoneInfo? _zone;

    private Canvas? _bezelMarks;
    private Canvas? _faceMarks;
    private ScaleTransform? _dialScale;
    private RotateTransform? _hourRotation;
    private RotateTransform? _minuteRotation;
    private RotateTransform? _secondRotation;
    private Polygon? _hourShape;
    private Polygon? _minuteShape;
    private Polygon? _secondShape;
    private TextBlock? _leftInfoText;
    private TextBlock? _rightInfoText;
    private TextBlock? _bottomInfoText;

    public AnalogClock()
    {
        DefaultStyleKey = typeof(AnalogClock);

        _timer.Tick += OnTimerTick;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        IsEnabledChanged += OnIsEnabledChanged;
    }

    private bool IsSmooth
    {
        get { return SmoothSecondHand && ShowSecondHand; }
    }

    private bool IsOutside
    {
        get { return NumeralPlacement == AnalogClockNumeralPlacement.Outside && NumeralStyle != AnalogClockNumeralStyle.None; }
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _bezelMarks = GetPart<Canvas>("PART_BezelMarks");
        _faceMarks = GetPart<Canvas>("PART_FaceMarks");
        _dialScale = GetPart<Canvas>("PART_Dial")?.RenderTransform as ScaleTransform;
        _hourRotation = GetPart<Canvas>("PART_HourHand")?.RenderTransform as RotateTransform;
        _minuteRotation = GetPart<Canvas>("PART_MinuteHand")?.RenderTransform as RotateTransform;
        _secondRotation = GetPart<Canvas>("PART_SecondHand")?.RenderTransform as RotateTransform;
        _hourShape = GetPart<Polygon>("PART_HourShape");
        _minuteShape = GetPart<Polygon>("PART_MinuteShape");
        _secondShape = GetPart<Polygon>("PART_SecondShape");
        _leftInfoText = GetPart<TextBlock>("PART_LeftInfoText");
        _rightInfoText = GetPart<TextBlock>("PART_RightInfoText");
        _bottomInfoText = GetPart<TextBlock>("PART_BottomInfoText");

        ResolveZone();
        ApplyBezelScale();
        BuildFace();
        UpdateVisualStates();
        Refresh();
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new AnalogClockAutomationPeer(this);
    }

    internal string GetAccessibleName()
    {
        var time = GetNow().ToString("t", CultureInfo.CurrentCulture);
        return string.IsNullOrEmpty(Label) ? time : $"{Label}, {time}";
    }

    private T? GetPart<T>(string name) where T : DependencyObject
    {
        return GetTemplateChild(name) as T;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _isLoaded = true;
        UpdateTimer();
        Refresh();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _isLoaded = false;
        UpdateTimer();
    }

    private void OnIsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        UpdateVisualStates();
    }

    private void OnTimerTick(object? sender, object e)
    {
        UpdateHands();
        ScheduleNextTick();
    }

    private void OnRendering(object? sender, object e)
    {
        UpdateHands();
    }

    private void UpdateVisualStates()
    {
        VisualStateManager.GoToState(this, IsEnabled ? "Normal" : "Disabled", true);
        VisualStateManager.GoToState(this, ShowSecondHand ? "SecondHandVisible" : "SecondHandHidden", false);
        VisualStateManager.GoToState(this, ShowGlare ? "GlareVisible" : "GlareHidden", false);
        VisualStateManager.GoToState(this, string.IsNullOrEmpty(Label) ? "LabelHidden" : "LabelVisible", false);
        VisualStateManager.GoToState(this, LabelPlacement == AnalogClockLabelPlacement.Top ? "LabelTop" : "LabelBottom", false);
        VisualStateManager.GoToState(this, HandStyle == AnalogClockHandStyle.Tapered ? "TaperedHands" : "RoundedHands", false);
        VisualStateManager.GoToState(this, string.IsNullOrEmpty(LeftInfoFormat) ? "LeftInfoHidden" : "LeftInfoVisible", false);
        VisualStateManager.GoToState(this, string.IsNullOrEmpty(RightInfoFormat) ? "RightInfoHidden" : "RightInfoVisible", false);
        VisualStateManager.GoToState(this, string.IsNullOrEmpty(BottomInfoFormat) ? "BottomInfoHidden" : "BottomInfoVisible", false);
        VisualStateManager.GoToState(this, ShowInfoBorders ? "InfoBordersVisible" : "InfoBordersHidden", false);
    }

    private void ResolveZone()
    {
        _zone = null;

        if (!string.IsNullOrWhiteSpace(TimeZoneId))
        {
            try
            {
                _zone = TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId);
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }
        }
    }

    private void UpdateTimer()
    {
        var run = IsRunning && _isLoaded;
        SetRendering(run && IsSmooth);

        if (run && !IsSmooth)
        {
            if (!_timer.IsEnabled)
            {
                ScheduleNextTick();
                _timer.Start();
            }
        }
        else
        {
            _timer.Stop();
        }
    }

    private void ScheduleNextTick()
    {
        _timer.Interval = TimeSpan.FromMilliseconds(1010 - DateTime.Now.Millisecond);
    }

    private void SetRendering(bool on)
    {
        if (on == _rendering)
        {
            return;
        }

        _rendering = on;

        if (on)
        {
            CompositionTarget.Rendering += OnRendering;
        }
        else
        {
            CompositionTarget.Rendering -= OnRendering;
        }
    }

    private DateTime GetNow()
    {
        if (!IsRunning)
        {
            var seconds = ((Time.TotalSeconds % 86400) + 86400) % 86400;
            return DateTime.Today.AddSeconds(seconds);
        }

        if (_zone is not null)
        {
            return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, _zone);
        }

        if (!double.IsNaN(UtcOffsetHours))
        {
            return DateTime.UtcNow.AddHours(UtcOffsetHours);
        }

        return DateTime.Now;
    }

    private void Refresh()
    {
        _lastSecond = -1;
        UpdateHands();
    }

    private void UpdateHands()
    {
        if (_hourRotation is null || _minuteRotation is null || _secondRotation is null)
        {
            return;
        }

        var now = GetNow();
        var total = now.TimeOfDay.TotalSeconds;

        if (!IsSmooth)
        {
            total = Math.Floor(total);
        }

        _secondRotation.Angle = (total % 60) * 6;
        _minuteRotation.Angle = (total % 3600) / 10;
        _hourRotation.Angle = (total % 43200) / 120;

        var second = (int)total;

        if (second == _lastSecond)
        {
            return;
        }

        _lastSecond = second;
        UpdateInfo(now);
    }

    private void UpdateInfo(DateTime now)
    {
        _leftInfoText?.Text = FormatInfo(LeftInfoFormat, now);

        _rightInfoText?.Text = FormatInfo(RightInfoFormat, now);

        _bottomInfoText?.Text = FormatInfo(BottomInfoFormat, now);
    }

    private string FormatInfo(string format, DateTime now)
    {
        if (string.IsNullOrEmpty(format))
        {
            return string.Empty;
        }

        if (format.Length == 1)
        {
            format = "%" + format;
        }

        string text;

        try
        {
            text = now.ToString(format, CultureInfo.CurrentCulture);
        }
        catch (FormatException)
        {
            return string.Empty;
        }

        return InfoUpperCase ? text.ToUpper(CultureInfo.CurrentCulture) : text;
    }

    private void ApplyBezelScale()
    {
        if (_dialScale is null)
        {
            return;
        }

        var bezel = ShowMinuteNumerals ? Math.Max(BezelThickness, 16) : BezelThickness;
        _bezel = Math.Clamp(bezel, 2, 30);

        var scale = (100 - _bezel) / 94;
        _dialScale.ScaleX = scale;
        _dialScale.ScaleY = scale;
    }

    private void InvalidateFace()
    {
        if (_faceQueued || _faceMarks is null)
        {
            return;
        }

        _faceQueued = true;

        if (!DispatcherQueue.TryEnqueue(() =>
        {
            _faceQueued = false;
            BuildFace();
        }))
        {
            _faceQueued = false;
            BuildFace();
        }
    }

    private void BuildFace()
    {
        if (_faceMarks is null)
        {
            return;
        }

        var tick = TickBrush;

        BuildBezel(BezelTextBrush);
        BuildHands();
        _faceMarks.Children.Clear();

        var outside = IsOutside;
        var rEnd = outside ? 64 : 90;
        var hourStart = outside ? 54 : 78;
        var minuteStart = outside ? 59 : 84;

        for (var i = 0; i < 60; i++)
        {
            var hour = i % 5 == 0;

            if (hour ? !ShowHourTicks : !ShowMinuteTicks)
            {
                continue;
            }

            var a = i * 6 * Math.PI / 180;
            var sin = Math.Sin(a);
            var cos = Math.Cos(a);
            var r1 = hour ? hourStart : minuteStart;

            _faceMarks.Children.Add(new Line
            {
                X1 = 100 + r1 * sin,
                Y1 = 100 - r1 * cos,
                X2 = 100 + rEnd * sin,
                Y2 = 100 - rEnd * cos,
                Stroke = tick,
                StrokeThickness = hour ? 3 : 1
            });
        }

        if (NumeralStyle == AnalogClockNumeralStyle.None)
        {
            return;
        }

        var roman = NumeralStyle == AnalogClockNumeralStyle.Roman;
        var radius = outside ? 78 : (ShowHourTicks ? 62 : 72);
        var fontSize = outside ? (roman ? 13 : 18) : (roman ? 15 : 20);

        for (var h = 0; h < 12; h++)
        {
            if (NumeralStyle == AnalogClockNumeralStyle.Quarters && h % 3 != 0)
            {
                continue;
            }

            if (NumeralStyle == AnalogClockNumeralStyle.Even && h % 2 != 0)
            {
                continue;
            }

            var a = h * 30 * Math.PI / 180;
            var x = 100 + radius * Math.Sin(a);
            var y = 100 - radius * Math.Cos(a);

            var text = new TextBlock
            {
                Text = roman ? RomanNumerals[h] : FormatNumeral(h == 0 ? 12 : h),
                Width = 40,
                TextAlignment = TextAlignment.Center,
                FontSize = fontSize,
                FontWeight = NumeralFontWeight,
                Foreground = tick
            };

            text.Measure(new Size(40, double.PositiveInfinity));
            Canvas.SetLeft(text, x - 20);
            Canvas.SetTop(text, y - text.DesiredSize.Height / 2);

            if (RotateNumerals)
            {
                text.RenderTransformOrigin = new Point(0.5, 0.5);
                text.RenderTransform = new RotateTransform { Angle = h * 30 };
            }

            _faceMarks.Children.Add(text);
        }
    }

    private string FormatNumeral(int value)
    {
        var text = value.ToString(CultureInfo.InvariantCulture);

        return NumeralStyle == AnalogClockNumeralStyle.Persian
            ? string.Concat(text.Select(c => PersianDigits[c - '0']))
            : text;
    }

    private void BuildBezel(Brush? textBrush)
    {
        if (_bezelMarks is null)
        {
            return;
        }

        _bezelMarks.Children.Clear();

        if (!ShowMinuteNumerals)
        {
            return;
        }

        var radius = 100 - _bezel / 2;
        var fontSize = Math.Clamp(_bezel * 0.5, 6, 14);

        for (var i = 0; i < 60; i++)
        {
            var a = i * 6 * Math.PI / 180;
            var sin = Math.Sin(a);
            var cos = Math.Cos(a);

            if (i % 5 == 0)
            {
                var text = new TextBlock
                {
                    Text = (i == 0 ? 60 : i).ToString(CultureInfo.InvariantCulture),
                    Width = 24,
                    TextAlignment = TextAlignment.Center,
                    FontSize = fontSize,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = textBrush
                };

                text.Measure(new Size(24, double.PositiveInfinity));
                Canvas.SetLeft(text, 100 + radius * sin - 12);
                Canvas.SetTop(text, 100 - radius * cos - text.DesiredSize.Height / 2);

                if (RotateNumerals)
                {
                    text.RenderTransformOrigin = new Point(0.5, 0.5);
                    text.RenderTransform = new RotateTransform { Angle = i * 6 };
                }

                _bezelMarks.Children.Add(text);
            }
            else
            {
                var half = _bezel * 0.15;

                _bezelMarks.Children.Add(new Line
                {
                    X1 = 100 + (radius + half) * sin,
                    Y1 = 100 - (radius + half) * cos,
                    X2 = 100 + (radius - half) * sin,
                    Y2 = 100 - (radius - half) * cos,
                    Stroke = textBrush,
                    StrokeThickness = 0.8,
                    Opacity = 0.6
                });
            }
        }
    }

    private void BuildHands()
    {
        if (_hourShape is null || _minuteShape is null || _secondShape is null)
        {
            return;
        }

        var outside = IsOutside;
        var tapered = HandStyle == AnalogClockHandStyle.Tapered;

        _hourShape.Points = HandPoints(tapered, outside ? 40 : 50, 8, 7);
        _minuteShape.Points = HandPoints(tapered, outside ? 62 : 86, 10, 5);
        _secondShape.Points = HandPoints(tapered, outside ? 66 : 90, 22, 2.4);
    }

    private static PointCollection HandPoints(bool tapered, double length, double tail, double width)
    {
        var points = new PointCollection();
        var w = width / 2;

        if (tapered)
        {
            points.Add(new Point(100 - w * 0.8, 100 + tail));
            points.Add(new Point(100 + w * 0.8, 100 + tail));
            points.Add(new Point(100 + w, 100));
            points.Add(new Point(100 + w * 0.6, 100 - length * 0.85));
            points.Add(new Point(100, 100 - length));
            points.Add(new Point(100 - w * 0.6, 100 - length * 0.85));
            points.Add(new Point(100 - w, 100));
        }
        else
        {
            var hw = Math.Max(w - 1, 0.2);
            points.Add(new Point(100 - hw, 100 - length + 1));
            points.Add(new Point(100 + hw, 100 - length + 1));
            points.Add(new Point(100 + hw, 100 + tail - 1));
            points.Add(new Point(100 - hw, 100 + tail - 1));
        }

        return points;
    }
}
