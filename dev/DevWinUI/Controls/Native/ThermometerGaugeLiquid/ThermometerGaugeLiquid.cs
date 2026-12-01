using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Shapes;
using System.Diagnostics;
using System.Globalization;
using Color = Windows.UI.Color;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace DevWinUI;

[TemplatePart(Name = PartCanvas, Type = typeof(Canvas))]
[TemplatePart(Name = PartTrack, Type = typeof(Path))]
[TemplatePart(Name = PartLiquid, Type = typeof(Path))]
[TemplatePart(Name = PartFrame, Type = typeof(Path))]
[TemplatePart(Name = PartGloss, Type = typeof(Line))]
[TemplatePart(Name = PartShine, Type = typeof(Ellipse))]
[TemplatePart(Name = PartMajorTicks, Type = typeof(Path))]
[TemplatePart(Name = PartMinorTicks, Type = typeof(Path))]
[TemplatePart(Name = PartLabels, Type = typeof(Canvas))]
[TemplatePart(Name = PartMarker, Type = typeof(Line))]
[TemplatePart(Name = PartCalloutArrow, Type = typeof(Polygon))]
[TemplatePart(Name = PartCalloutBody, Type = typeof(Border))]
[TemplatePart(Name = PartCalloutText, Type = typeof(TextBlock))]
[TemplatePart(Name = PartValueText, Type = typeof(TextBlock))]
[TemplatePart(Name = PartLargeHost, Type = typeof(Grid))]
[TemplatePart(Name = PartLargeValueText, Type = typeof(TextBlock))]
[TemplatePart(Name = PartColorScaleProbe, Type = typeof(Rectangle))]
[TemplatePart(Name = PartGradientProbe, Type = typeof(Rectangle))]
[TemplateVisualState(GroupName = "CommonStates", Name = "Normal")]
[TemplateVisualState(GroupName = "CommonStates", Name = "Disabled")]
[TemplateVisualState(GroupName = "LayoutStates", Name = "Ready")]
[TemplateVisualState(GroupName = "LayoutStates", Name = "Unavailable")]
[TemplateVisualState(GroupName = "FrameStates", Name = "FrameVisible")]
[TemplateVisualState(GroupName = "FrameStates", Name = "FrameHidden")]
[TemplateVisualState(GroupName = "ReadoutStates", Name = "NoReadout")]
[TemplateVisualState(GroupName = "ReadoutStates", Name = "TextReadout")]
[TemplateVisualState(GroupName = "ReadoutStates", Name = "CalloutReadout")]
[TemplateVisualState(GroupName = "ReadoutStates", Name = "LargeReadout")]
[TemplateVisualState(GroupName = "MarkerStates", Name = "MarkerVisible")]
[TemplateVisualState(GroupName = "MarkerStates", Name = "MarkerHidden")]
[TemplateVisualState(GroupName = "CaptionStates", Name = "CaptionVisible")]
[TemplateVisualState(GroupName = "CaptionStates", Name = "CaptionHidden")]
[TemplateVisualState(GroupName = "DescriptionStates", Name = "DescriptionVisible")]
[TemplateVisualState(GroupName = "DescriptionStates", Name = "DescriptionHidden")]
[TemplateVisualState(GroupName = "ColorScaleStates", Name = "CustomScale")]
[TemplateVisualState(GroupName = "ColorScaleStates", Name = "BatteryScale")]
[TemplateVisualState(GroupName = "ColorScaleStates", Name = "TrafficScale")]
[TemplateVisualState(GroupName = "ColorScaleStates", Name = "HeatScale")]
[TemplateVisualState(GroupName = "ColorScaleStates", Name = "ColdScale")]
[TemplateVisualState(GroupName = "ColorScaleStates", Name = "RainbowScale")]
public partial class ThermometerGaugeLiquid : Control
{
    private const string PartCanvas = "PART_Canvas";
    private const string PartTrack = "PART_Track";
    private const string PartLiquid = "PART_Liquid";
    private const string PartFrame = "PART_Frame";
    private const string PartGloss = "PART_Gloss";
    private const string PartShine = "PART_Shine";
    private const string PartMajorTicks = "PART_MajorTicks";
    private const string PartMinorTicks = "PART_MinorTicks";
    private const string PartLabels = "PART_Labels";
    private const string PartMarker = "PART_Marker";
    private const string PartCalloutArrow = "PART_CalloutArrow";
    private const string PartCalloutBody = "PART_CalloutBody";
    private const string PartCalloutText = "PART_CalloutText";
    private const string PartValueText = "PART_ValueText";
    private const string PartLargeHost = "PART_LargeHost";
    private const string PartLargeValueText = "PART_LargeValueText";
    private const string PartColorScaleProbe = "PART_ColorScaleProbe";
    private const string PartGradientProbe = "PART_GradientProbe";

    private const double SettleThreshold = 0.0005;
    private const double EdgePadding = 14;
    private const double TickGap = 8;
    private const double MajorTickLength = 10;
    private const double MinorTickLength = 5;
    private const double LabelGap = 4;
    private const double ArrowWidth = 7;
    private const double ArrowHalfHeight = 6;
    private const double CalloutPaddingX = 8;
    private const double CalloutPaddingY = 3;
    private const double MinLargeReadoutWidth = 150;
    private const double MinScaleHeight = 20;
    private const int MaxMajorTicks = 200;
    private const int MaxMinorTicks = 20;

    private readonly SolidColorBrush _bandBrush = new();
    private readonly GradientStop _liquidTopStop = new() { Offset = 0 };
    private readonly GradientStop _liquidBottomStop = new() { Offset = 1 };
    private readonly LinearGradientBrush _bandLiquidBrush = new() { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };

    private Canvas? _canvas;
    private Path? _track;
    private Path? _liquid;
    private Path? _frame;
    private Line? _gloss;
    private Ellipse? _shine;
    private Path? _majorTicks;
    private Path? _minorTicks;
    private Canvas? _labels;
    private Line? _marker;
    private Polygon? _calloutArrow;
    private Border? _calloutBody;
    private TextBlock? _calloutText;
    private TextBlock? _valueText;
    private Grid? _largeHost;
    private TextBlock? _largeValueText;
    private Rectangle? _colorScaleProbe;
    private Rectangle? _gradientProbe;
    private long _colorScaleToken;
    private long _gradientToken;

    private PathFigure _liquidFigure = new();
    private LineSegment _liquidLeft = new();
    private LineSegment _flatCap = new();
    private ArcSegment _roundCap = new();
    private GradientStop[] _stops = [];
    private int _bandIndex = -1;
    private bool _isLayoutReady;
    private bool _isAnimating;
    private bool _snapNext;
    private long _lastTimestamp;
    private double _shown = double.NaN;
    private double _centerX;
    private double _stemHalfWidth;
    private double _liquidHalfWidth;
    private double _liquidBottom;
    private double _scaleTop;
    private double _scaleBottom;
    private double _anchorX;
    private double _calloutWidth;
    private double _calloutHeight;
    private string? _readoutValue;
    private Size _valueTextSize;

    public ThermometerGaugeLiquid()
    {
        DefaultStyleKey = typeof(ThermometerGaugeLiquid);

        _bandLiquidBrush.GradientStops.Add(_liquidTopStop);
        _bandLiquidBrush.GradientStops.Add(_liquidBottomStop);

        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        IsEnabledChanged += OnIsEnabledChanged;
        ActualThemeChanged += OnActualThemeChanged;

        RegisterPropertyChangedCallback(ForegroundProperty, (s, p) => ApplyBrushes());
        RegisterPropertyChangedCallback(FontFamilyProperty, (s, p) => UpdateLayoutParts());
        RegisterPropertyChangedCallback(FontSizeProperty, (s, p) => UpdateLayoutParts());
        RegisterPropertyChangedCallback(FontWeightProperty, (s, p) => UpdateLayoutParts());
    }

    public event TypedEventHandler<ThermometerGaugeLiquid, ThermometerGaugeValueChangedEventArgs>? ValueChanged;

    public event TypedEventHandler<ThermometerGaugeLiquid, object?>? AnimationCompleted;

    public event TypedEventHandler<ThermometerGaugeLiquid, ThermometerColorBandChangedEventArgs>? ColorBandChanged;

    public Brush CurrentLiquidBrush => IsColorScaleActive ? _bandBrush : LiquidBrush;

    public double DisplayedValue => double.IsNaN(_shown) ? Clamp(Value) : _shown;

    private bool HasValidRange => double.IsFinite(Minimum) && double.IsFinite(Maximum) && double.IsFinite(Maximum - Minimum) && Maximum > Minimum;

    private bool IsColorScaleActive => ColorMode != ThermometerColorMode.Fixed && _stops.Length > 0;

    public void SetLevel(double value, bool animate)
    {
        _snapNext = !animate;

        try
        {
            Value = value;
            ApplyValue();
        }
        finally
        {
            _snapNext = false;
        }
    }

    public void Refresh()
    {
        UpdateLayoutParts();
        RefreshColorScale();
    }

    protected override void OnApplyTemplate()
    {
        DetachTemplate();
        base.OnApplyTemplate();

        _canvas = GetTemplateChild(PartCanvas) as Canvas;
        _track = GetTemplateChild(PartTrack) as Path;
        _liquid = GetTemplateChild(PartLiquid) as Path;
        _frame = GetTemplateChild(PartFrame) as Path;
        _gloss = GetTemplateChild(PartGloss) as Line;
        _shine = GetTemplateChild(PartShine) as Ellipse;
        _majorTicks = GetTemplateChild(PartMajorTicks) as Path;
        _minorTicks = GetTemplateChild(PartMinorTicks) as Path;
        _labels = GetTemplateChild(PartLabels) as Canvas;
        _marker = GetTemplateChild(PartMarker) as Line;
        _calloutArrow = GetTemplateChild(PartCalloutArrow) as Polygon;
        _calloutBody = GetTemplateChild(PartCalloutBody) as Border;
        _calloutText = GetTemplateChild(PartCalloutText) as TextBlock;
        _valueText = GetTemplateChild(PartValueText) as TextBlock;
        _largeHost = GetTemplateChild(PartLargeHost) as Grid;
        _largeValueText = GetTemplateChild(PartLargeValueText) as TextBlock;
        _colorScaleProbe = GetTemplateChild(PartColorScaleProbe) as Rectangle;
        _gradientProbe = GetTemplateChild(PartGradientProbe) as Rectangle;

        _canvas?.SizeChanged += OnCanvasSizeChanged;

        if (_colorScaleProbe != null)
        {
            _colorScaleToken = _colorScaleProbe.RegisterPropertyChangedCallback(Shape.FillProperty, OnProbeChanged);
        }

        if (_gradientProbe != null)
        {
            _gradientToken = _gradientProbe.RegisterPropertyChangedCallback(OpacityProperty, OnProbeChanged);
        }

        UpdateStates();
        UpdateLayoutParts();
        RefreshColorScale();
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new ThermometerGaugeLiquidAutomationPeer(this);
    }

    private static void OnLayoutPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var gauge = (ThermometerGaugeLiquid)d;
        gauge.UpdateStates();
        gauge.UpdateLayoutParts();
    }

    private static void OnColorPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var gauge = (ThermometerGaugeLiquid)d;
        gauge.UpdateStates();
        gauge.RefreshColorScale();
    }

    private static void OnBrushPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((ThermometerGaugeLiquid)d).ApplyBrushes();
    }

    private static void OnIsAnimatedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((ThermometerGaugeLiquid)d).ApplyValue();
    }

    private static void OnValuePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var gauge = (ThermometerGaugeLiquid)d;
        var oldValue = (double)e.OldValue;
        var newValue = (double)e.NewValue;

        gauge.ApplyValue();
        gauge.ValueChanged?.Invoke(gauge, new ThermometerGaugeValueChangedEventArgs(oldValue, newValue));

        if (FrameworkElementAutomationPeer.FromElement(gauge) is ThermometerGaugeLiquidAutomationPeer peer)
        {
            peer.RaiseValueChanged(oldValue, newValue);
        }
    }

    private void DetachTemplate()
    {
        StopAnimation();
        _isLayoutReady = false;

        _canvas?.SizeChanged -= OnCanvasSizeChanged;

        _colorScaleProbe?.UnregisterPropertyChangedCallback(Shape.FillProperty, _colorScaleToken);
        _gradientProbe?.UnregisterPropertyChangedCallback(OpacityProperty, _gradientToken);
        _labels?.Children.Clear();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        UpdateStates();
        ApplyValue();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded)
        {
            StopAnimation();
        }
    }

    private void OnIsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        UpdateStates();
    }

    private void OnActualThemeChanged(FrameworkElement sender, object args)
    {
        DispatcherQueue.TryEnqueue(RefreshColorScale);
    }

    private void OnCanvasSizeChanged(object sender, SizeChangedEventArgs e)
    {
        UpdateLayoutParts();
    }

    private void OnProbeChanged(DependencyObject sender, DependencyProperty property)
    {
        RefreshColorScale();
    }

    private void UpdateStates()
    {
        GoToState(IsEnabled ? "Normal" : "Disabled");
        GoToState(ShowFrame ? "FrameVisible" : "FrameHidden");
        GoToState(ShowReadout ? $"{ReadoutStyle}Readout" : "NoReadout");
        GoToState(ShowReadout && ShowMarker && ReadoutStyle != ThermometerReadoutStyle.Large ? "MarkerVisible" : "MarkerHidden");
        GoToState(string.IsNullOrEmpty(Caption) ? "CaptionHidden" : "CaptionVisible");
        GoToState(string.IsNullOrEmpty(Description) ? "DescriptionHidden" : "DescriptionVisible");
        GoToState($"{ColorPreset}Scale");
    }

    private void GoToState(string stateName)
    {
        VisualStateManager.GoToState(this, stateName, false);
    }

    private void RefreshColorScale()
    {
        var scale = ColorPreset == ThermometerColorPreset.Custom ? ColorScaleBrush : _colorScaleProbe?.Fill;

        _stops = scale is GradientBrush gradient
            ? [.. gradient.GradientStops.OrderBy(stop => stop.Offset)]
            : [];
        _bandIndex = -1;

        UpdateColor();
        ApplyBrushes();
    }

    private void ApplyBrushes()
    {
        if (_liquid == null)
        {
            return;
        }

        var scaled = IsColorScaleActive;
        var marker = scaled ? _bandBrush : MarkerBrush;
        var value = ReadoutForeground ?? (scaled && ColorizeReadout ? _bandBrush : Foreground);

        _liquid.Fill = scaled ? _bandLiquidBrush : LiquidBrush;

        _marker?.Stroke = marker;

        _calloutArrow?.Fill = ReadoutBackground ?? marker;

        _calloutBody?.Background = ReadoutBackground ?? marker;

        _calloutText?.Foreground = ReadoutForeground ?? CalloutForeground;

        _valueText?.Foreground = value;

        _largeValueText?.Foreground = value;
    }

    private void UpdateColor()
    {
        if (!IsColorScaleActive || !HasValidRange)
        {
            return;
        }

        var position = (DisplayedValue - Minimum) / (Maximum - Minimum);
        var index = Math.Max(Array.FindLastIndex(_stops, stop => stop.Offset <= position), 0);
        var color = _stops[index].Color;

        if (ColorMode == ThermometerColorMode.Smooth && index < _stops.Length - 1 && position > _stops[index].Offset)
        {
            var span = _stops[index + 1].Offset - _stops[index].Offset;
            color = Blend(color, _stops[index + 1].Color, (position - _stops[index].Offset) / span);
        }

        var top = color;

        if (IsColorGradient && _gradientProbe != null)
        {
            top.A = (byte)Math.Round(color.A * Math.Clamp(_gradientProbe.Opacity, 0, 1));
        }

        _bandBrush.Color = color;
        _liquidTopStop.Color = top;
        _liquidBottomStop.Color = color;

        var bandChanged = _bandIndex >= 0 && _bandIndex != index;
        _bandIndex = index;

        if (bandChanged && ColorMode == ThermometerColorMode.Stepped)
        {
            ColorBandChanged?.Invoke(this, new ThermometerColorBandChangedEventArgs(index, new SolidColorBrush(color)));
        }
    }

    private static Color Blend(Color from, Color to, double amount)
    {
        return Color.FromArgb(
            (byte)Math.Round(from.A + (to.A - from.A) * amount),
            (byte)Math.Round(from.R + (to.R - from.R) * amount),
            (byte)Math.Round(from.G + (to.G - from.G) * amount),
            (byte)Math.Round(from.B + (to.B - from.B) * amount));
    }

    private void ApplyValue()
    {
        if (!_isLayoutReady)
        {
            return;
        }

        if (_snapNext || !IsAnimated || !IsLoaded)
        {
            StopAnimation();
            _shown = Clamp(Value);
            UpdateLevel();
            return;
        }

        if (_shown != Clamp(Value))
        {
            StartAnimation();
        }
    }

    private void StartAnimation()
    {
        if (_isAnimating)
        {
            return;
        }

        _isAnimating = true;
        _lastTimestamp = Stopwatch.GetTimestamp();
        CompositionTarget.Rendering += OnRendering;
    }

    private void StopAnimation()
    {
        if (!_isAnimating)
        {
            return;
        }

        _isAnimating = false;
        CompositionTarget.Rendering -= OnRendering;
    }

    private void OnRendering(object? sender, object e)
    {
        if (!_isAnimating || !_isLayoutReady)
        {
            StopAnimation();
            return;
        }

        var now = Stopwatch.GetTimestamp();
        var elapsed = (now - _lastTimestamp) / (double)Stopwatch.Frequency;
        _lastTimestamp = now;

        var target = Clamp(Value);
        var difference = target - _shown;

        if (Math.Abs(difference) < (Maximum - Minimum) * SettleThreshold)
        {
            _shown = target;
            UpdateLevel();
            StopAnimation();
            AnimationCompleted?.Invoke(this, null);
            return;
        }

        var timeConstant = Math.Max(AnimationDuration.TotalSeconds, 0.001) / 4;
        _shown += difference * (1 - Math.Exp(-elapsed / timeConstant));
        UpdateLevel();
    }

    private void UpdateLayoutParts()
    {
        if (_canvas == null || _track == null || _liquid == null || _frame == null)
        {
            return;
        }

        _isLayoutReady = false;

        var width = _canvas.ActualWidth;
        var height = _canvas.ActualHeight;

        if (width <= 0 || height <= 0 || !HasValidRange)
        {
            SetUnavailable();
            return;
        }

        var (count, interval) = GetTickScale();
        var insideTicks = TickPlacement == ThermometerTickPlacement.Inside;
        var leftTicks = TickPlacement is ThermometerTickPlacement.Left or ThermometerTickPlacement.Both;
        var rightTicks = TickPlacement is ThermometerTickPlacement.Right or ThermometerTickPlacement.Both;
        var labelSize = count > 0 && ShowLabels && !insideTicks ? MeasureLabels(count, interval) : default;

        var tickExtent = count > 0 && !insideTicks
            ? TickGap + MajorTickLength + (labelSize.Width > 0 ? LabelGap + labelSize.Width : 0)
            : 0;
        var leftExtent = leftTicks ? tickExtent : 0;
        var rightExtent = rightTicks ? tickExtent : 0;
        var readoutRight = ReadoutPlacement == ThermometerSide.Right;
        double anchorOffset = 0;
        double largeWidth = 0;
        Size sample = default;

        if (ShowReadout)
        {
            sample = MeasureReadout();
            var sideExtent = readoutRight ? rightExtent : leftExtent;
            double readoutExtent;

            switch (ReadoutStyle)
            {
                case ThermometerReadoutStyle.Callout:
                    _calloutWidth = sample.Width + CalloutPaddingX * 2;
                    _calloutHeight = sample.Height + CalloutPaddingY * 2;
                    anchorOffset = sideExtent > 0 ? sideExtent + 6 : 8;
                    readoutExtent = anchorOffset + ArrowWidth + _calloutWidth;
                    break;
                case ThermometerReadoutStyle.Large:
                    largeWidth = Math.Max(sample.Width, MinLargeReadoutWidth);
                    anchorOffset = sideExtent > 0 ? sideExtent + 10 : 14;
                    readoutExtent = anchorOffset + largeWidth;
                    break;
                default:
                    anchorOffset = sideExtent > 0 ? sideExtent + 6 : 8;
                    readoutExtent = anchorOffset + LabelGap + sample.Width;
                    break;
            }

            if (readoutRight)
            {
                rightExtent = Math.Max(rightExtent, readoutExtent);
            }
            else
            {
                leftExtent = Math.Max(leftExtent, readoutExtent);
            }
        }

        var radius = Math.Min(width * 0.2, height * 0.14);
        radius = Math.Min(radius, Math.Max((width - leftExtent - rightExtent) / 0.8, 12));
        var halfWidth = radius * 0.4;
        var centerY = height - EdgePadding - radius;

        _stemHalfWidth = halfWidth;
        _scaleTop = EdgePadding + halfWidth;
        _scaleBottom = centerY - radius;

        if (_scaleBottom - _scaleTop < MinScaleHeight)
        {
            SetUnavailable();
            return;
        }

        var totalLeft = Math.Max(halfWidth + leftExtent, radius);
        var totalRight = Math.Max(halfWidth + rightExtent, radius);
        _centerX = Math.Max((width - totalLeft - totalRight) / 2, 0) + totalLeft;
        _anchorX = readoutRight ? _centerX + halfWidth + anchorOffset : _centerX - halfWidth - anchorOffset;

        var inset = ShowFrame ? FrameThickness / 2 + 2 : 1;
        _liquidHalfWidth = Math.Max(halfWidth - inset, 1);
        var liquidRadius = Math.Max(radius - inset, _liquidHalfWidth + 1);
        _liquidBottom = centerY - Math.Sqrt(Math.Max(liquidRadius * liquidRadius - _liquidHalfWidth * _liquidHalfWidth, 0));

        _track.Data = CreateOutline(_centerX, centerY, halfWidth, radius, EdgePadding);
        _frame.Data = CreateOutline(_centerX, centerY, halfWidth, radius, EdgePadding);
        _liquid.Data = CreateLiquid(liquidRadius);

        LayoutGloss(centerY, radius, halfWidth);
        LayoutTicks(count, interval, labelSize.Height);
        LayoutReadout(readoutRight, sample, largeWidth);

        _shown = Clamp(double.IsNaN(_shown) ? Value : _shown);
        _readoutValue = null;
        _isLayoutReady = true;

        GoToState("Ready");
        UpdateLevel();
        ApplyValue();
    }

    private void SetUnavailable()
    {
        StopAnimation();
        GoToState("Unavailable");
    }

    private (int Count, double Interval) GetTickScale()
    {
        var interval = MajorTickInterval;

        if (!ShowTicks || !double.IsFinite(interval) || interval <= 0)
        {
            return (0, 0);
        }

        var span = Maximum - Minimum;
        var count = Math.Floor(span / interval + 1e-9);

        if (count > MaxMajorTicks)
        {
            interval *= Math.Ceiling(count / MaxMajorTicks);
            count = Math.Floor(span / interval + 1e-9);
        }

        return ((int)count, interval);
    }

    private TextBlock CreateText(string text, double fontSize)
    {
        return new TextBlock
        {
            Text = text,
            FontFamily = FontFamily,
            FontSize = fontSize,
            FontWeight = FontWeight
        };
    }

    private static Size MeasureElement(UIElement element)
    {
        element.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        return element.DesiredSize;
    }

    private static string Format(double value, string format, string fallback)
    {
        try
        {
            return value.ToString(string.IsNullOrEmpty(format) ? fallback : format, CultureInfo.CurrentCulture);
        }
        catch (FormatException)
        {
            return value.ToString(fallback, CultureInfo.CurrentCulture);
        }
    }

    private string FormatReadout(double value)
    {
        return Format(value, ReadoutFormat, "0.#") + Unit;
    }

    private string FormatTickLabel(double value)
    {
        return Format(value, TickLabelFormat, "0.##");
    }

    private Size MeasureLabels(int count, double interval)
    {
        double width = 0;
        double height = 0;

        for (var i = 0; i <= count; i++)
        {
            var size = MeasureElement(CreateText(FormatTickLabel(Minimum + i * interval), FontSize));
            width = Math.Max(width, size.Width);
            height = Math.Max(height, size.Height);
        }

        return new Size(width, height);
    }

    private Size MeasureReadout()
    {
        var template = ReadoutStyle == ThermometerReadoutStyle.Large ? _largeValueText : _valueText;
        var fontSize = ReadoutStyle == ThermometerReadoutStyle.Large ? LargeReadoutFontSize : ReadoutFontSize;
        double width = 0;
        double height = 0;

        foreach (var value in new[] { Minimum, (Minimum + Maximum) / 2, Maximum })
        {
            var probe = CreateText(FormatReadout(value), fontSize);

            if (template != null)
            {
                probe.FontWeight = template.FontWeight;
            }

            var size = MeasureElement(probe);
            width = Math.Max(width, size.Width);
            height = Math.Max(height, size.Height);
        }

        return new Size(Math.Ceiling(width), Math.Ceiling(height));
    }

    private PathGeometry CreateLiquid(double radius)
    {
        var start = new Point(_centerX - _liquidHalfWidth, _liquidBottom);

        _liquidLeft = new LineSegment { Point = start };
        _flatCap = new LineSegment();
        _roundCap = new ArcSegment
        {
            Size = new Size(_liquidHalfWidth, _liquidHalfWidth),
            SweepDirection = SweepDirection.Clockwise
        };

        _liquidFigure = new PathFigure { StartPoint = start, IsClosed = true };
        _liquidFigure.Segments.Add(_liquidLeft);
        _liquidFigure.Segments.Add(_flatCap);
        _liquidFigure.Segments.Add(new LineSegment { Point = new Point(_centerX + _liquidHalfWidth, _liquidBottom) });
        _liquidFigure.Segments.Add(new ArcSegment
        {
            Point = start,
            Size = new Size(radius, radius),
            SweepDirection = SweepDirection.Clockwise,
            IsLargeArc = true
        });

        var geometry = new PathGeometry();
        geometry.Figures.Add(_liquidFigure);
        return geometry;
    }

    private void LayoutGloss(double centerY, double radius, double halfWidth)
    {
        if (_gloss != null)
        {
            _gloss.X1 = _gloss.X2 = _centerX - halfWidth * 0.45;
            _gloss.Y1 = _scaleTop + 4;
            _gloss.Y2 = _scaleBottom - 4;
        }

        if (_shine != null)
        {
            _shine.Width = _shine.Height = radius * 0.32;
            Canvas.SetLeft(_shine, _centerX - radius * 0.55);
            Canvas.SetTop(_shine, centerY - radius * 0.2);
        }
    }

    private void LayoutTicks(int count, double interval, double labelHeight)
    {
        var major = new GeometryGroup();
        var minor = new GeometryGroup();
        _labels?.Children.Clear();

        if (count > 0)
        {
            var minorCount = ShowMinorTicks ? Math.Clamp(MinorTicksPerInterval, 0, MaxMinorTicks) : 0;
            var spacing = (_scaleBottom - _scaleTop) * interval / (Maximum - Minimum);
            var labelStride = Math.Max((int)Math.Ceiling(labelHeight / spacing), 1);

            for (var i = 0; i <= count; i++)
            {
                var value = Minimum + i * interval;
                AddTick(major, value, true);

                if (i % labelStride == 0)
                {
                    AddLabels(value);
                }

                for (var m = 1; m <= minorCount; m++)
                {
                    var minorValue = value + interval * m / (minorCount + 1);

                    if (minorValue > Maximum)
                    {
                        break;
                    }

                    AddTick(minor, minorValue, false);
                }
            }
        }

        _majorTicks?.Data = major;

        _minorTicks?.Data = minor;
    }

    private void AddTick(GeometryGroup group, double value, bool major)
    {
        var y = MapY(value);

        if (TickPlacement == ThermometerTickPlacement.Inside)
        {
            var start = _centerX - _liquidHalfWidth;
            AddLine(group, start, start + _liquidHalfWidth * (major ? 0.9 : 0.45), y);
            return;
        }

        var length = major ? MajorTickLength : MinorTickLength;
        var offset = _stemHalfWidth + TickGap;

        if (TickPlacement is ThermometerTickPlacement.Left or ThermometerTickPlacement.Both)
        {
            AddLine(group, _centerX - offset, _centerX - offset - length, y);
        }

        if (TickPlacement is ThermometerTickPlacement.Right or ThermometerTickPlacement.Both)
        {
            AddLine(group, _centerX + offset, _centerX + offset + length, y);
        }
    }

    private static void AddLine(GeometryGroup group, double x1, double x2, double y)
    {
        group.Children.Add(new LineGeometry { StartPoint = new Point(x1, y), EndPoint = new Point(x2, y) });
    }

    private void AddLabels(double value)
    {
        if (!ShowLabels || TickPlacement == ThermometerTickPlacement.Inside)
        {
            return;
        }

        var offset = _stemHalfWidth + TickGap + MajorTickLength + LabelGap;

        if (TickPlacement is ThermometerTickPlacement.Left or ThermometerTickPlacement.Both)
        {
            AddLabel(value, _centerX - offset, true);
        }

        if (TickPlacement is ThermometerTickPlacement.Right or ThermometerTickPlacement.Both)
        {
            AddLabel(value, _centerX + offset, false);
        }
    }

    private void AddLabel(double value, double x, bool alignRight)
    {
        if (_labels == null)
        {
            return;
        }

        var label = CreateText(FormatTickLabel(value), FontSize);
        label.SetBinding(TextBlock.ForegroundProperty, new Binding { Source = this, Path = new PropertyPath(nameof(TickBrush)) });
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetAccessibilityView(label, AccessibilityView.Raw);

        var size = MeasureElement(label);
        Canvas.SetLeft(label, alignRight ? x - size.Width : x);
        Canvas.SetTop(label, MapY(value) - size.Height / 2);
        _labels.Children.Add(label);
    }

    private void LayoutReadout(bool readoutRight, Size sample, double largeWidth)
    {
        _valueText?.FontSize = ReadoutFontSize;

        _calloutText?.FontSize = ReadoutFontSize;

        _largeValueText?.FontSize = LargeReadoutFontSize;

        if (_calloutBody != null && ReadoutStyle == ThermometerReadoutStyle.Callout)
        {
            _calloutBody.Width = _calloutWidth;
            _calloutBody.Height = _calloutHeight;
        }

        _calloutArrow?.Points = readoutRight
            ? [new Point(0, ArrowHalfHeight), new Point(ArrowWidth, 0), new Point(ArrowWidth, ArrowHalfHeight * 2)]
            : [new Point(ArrowWidth, ArrowHalfHeight), new Point(0, 0), new Point(0, ArrowHalfHeight * 2)];

        if (_largeHost != null && ReadoutStyle == ThermometerReadoutStyle.Large)
        {
            _largeHost.Width = largeWidth;
            _largeHost.Height = _scaleBottom - _scaleTop;
            Canvas.SetLeft(_largeHost, readoutRight ? _anchorX : _anchorX - largeWidth);
            Canvas.SetTop(_largeHost, _scaleTop);
        }

        _valueTextSize = sample;
    }

    private void UpdateLevel()
    {
        if (!_isLayoutReady)
        {
            return;
        }

        UpdateColor();

        var y = MapY(_shown);
        var rounded = IsLiquidTopRounded && y + _liquidHalfWidth <= _liquidBottom;
        var capY = rounded ? y + _liquidHalfWidth : y;
        var capEnd = new Point(_centerX + _liquidHalfWidth, capY);
        PathSegment cap = rounded ? _roundCap : _flatCap;

        _liquidLeft.Point = new Point(_centerX - _liquidHalfWidth, capY);
        _roundCap.Point = capEnd;
        _flatCap.Point = capEnd;

        if (!ReferenceEquals(_liquidFigure.Segments[1], cap))
        {
            _liquidFigure.Segments[1] = cap;
        }

        if (ShowReadout)
        {
            UpdateReadout(y);
        }
    }

    private void UpdateReadout(double y)
    {
        var readoutRight = ReadoutPlacement == ThermometerSide.Right;
        var text = FormatReadout(_shown);

        if (text != _readoutValue)
        {
            _readoutValue = text;

            if (_valueText != null)
            {
                _valueText.Text = text;

                if (ReadoutStyle == ThermometerReadoutStyle.Text)
                {
                    _valueTextSize = MeasureElement(_valueText);
                }
            }

            _calloutText?.Text = text;

            _largeValueText?.Text = text;
        }

        if (_marker != null)
        {
            _marker.X1 = readoutRight ? _centerX + _stemHalfWidth : _centerX - _stemHalfWidth;
            _marker.X2 = _anchorX;
            _marker.Y1 = _marker.Y2 = y;
        }

        var canvasHeight = _canvas?.ActualHeight ?? 0;

        if (ReadoutStyle == ThermometerReadoutStyle.Callout && _calloutArrow != null && _calloutBody != null)
        {
            Canvas.SetLeft(_calloutArrow, readoutRight ? _anchorX : _anchorX - ArrowWidth);
            Canvas.SetTop(_calloutArrow, y - ArrowHalfHeight);
            Canvas.SetLeft(_calloutBody, readoutRight ? _anchorX + ArrowWidth - 0.5 : _anchorX - ArrowWidth + 0.5 - _calloutWidth);
            Canvas.SetTop(_calloutBody, Math.Clamp(y - _calloutHeight / 2, 0, Math.Max(canvasHeight - _calloutHeight, 0)));
        }
        else if (ReadoutStyle == ThermometerReadoutStyle.Text && _valueText != null)
        {
            Canvas.SetLeft(_valueText, readoutRight ? _anchorX + LabelGap : Math.Max(_anchorX - LabelGap - _valueTextSize.Width, 0));
            Canvas.SetTop(_valueText, Math.Clamp(y - _valueTextSize.Height / 2, 0, Math.Max(canvasHeight - _valueTextSize.Height, 0)));
        }
    }

    private double MapY(double value)
    {
        var position = (value - Minimum) / (Maximum - Minimum);
        return _scaleBottom - position * (_scaleBottom - _scaleTop);
    }

    private double Clamp(double value)
    {
        if (double.IsNaN(value))
        {
            return Minimum;
        }

        return Math.Max(Minimum, Math.Min(Maximum, value));
    }

    private static PathGeometry CreateOutline(double centerX, double centerY, double halfWidth, double radius, double top)
    {
        halfWidth = Math.Max(halfWidth, 1);
        radius = Math.Max(radius, halfWidth + 1);
        var offsetY = Math.Sqrt(radius * radius - halfWidth * halfWidth);
        var start = new Point(centerX - halfWidth, centerY - offsetY);

        var figure = new PathFigure { StartPoint = start, IsClosed = true };
        figure.Segments.Add(new LineSegment { Point = new Point(centerX - halfWidth, top + halfWidth) });
        figure.Segments.Add(new ArcSegment
        {
            Point = new Point(centerX + halfWidth, top + halfWidth),
            Size = new Size(halfWidth, halfWidth),
            SweepDirection = SweepDirection.Clockwise
        });
        figure.Segments.Add(new LineSegment { Point = new Point(centerX + halfWidth, centerY - offsetY) });
        figure.Segments.Add(new ArcSegment
        {
            Point = start,
            Size = new Size(radius, radius),
            SweepDirection = SweepDirection.Clockwise,
            IsLargeArc = true
        });

        var geometry = new PathGeometry();
        geometry.Figures.Add(figure);
        return geometry;
    }
}
