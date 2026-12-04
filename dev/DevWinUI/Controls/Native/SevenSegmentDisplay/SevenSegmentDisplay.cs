using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;

namespace DevWinUI;

[TemplatePart(Name = DigitPanelPartName, Type = typeof(StackPanel))]
public partial class SevenSegmentDisplay : Control
{
    private const string DigitPanelPartName = "PART_DigitPanel";
    private const double DigitWidth = 50;
    private const double DigitHeight = 90;
    private const double MaxSlant = 30;

    private struct Cell
    {
        public int Mask;
        public bool Dp;
        public bool Colon;
    }

    private readonly List<SevenSegmentDisplayDigit> _digits = [];
    private Cell[] _view = [];
    private StackPanel? _digitPanel;
    private DispatcherTimer? _blinkTimer;
    private bool _colonOn = true;
    private bool _isLoaded;

    public SevenSegmentDisplay()
    {
        DefaultStyleKey = typeof(SevenSegmentDisplay);
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    public bool IsOverflowing { get; private set; }

    public string Text
    {
        get { return (string)GetValue(TextProperty); }
        set { SetValue(TextProperty, value); }
    }

    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(nameof(Text), typeof(string), typeof(SevenSegmentDisplay), new PropertyMetadata(string.Empty, OnTextChanged));

    public int DigitCount
    {
        get { return (int)GetValue(DigitCountProperty); }
        set { SetValue(DigitCountProperty, value); }
    }

    public static readonly DependencyProperty DigitCountProperty =
        DependencyProperty.Register(nameof(DigitCount), typeof(int), typeof(SevenSegmentDisplay), new PropertyMetadata(4, OnDigitCountChanged));

    public double DigitSpacing
    {
        get { return (double)GetValue(DigitSpacingProperty); }
        set { SetValue(DigitSpacingProperty, value); }
    }

    public static readonly DependencyProperty DigitSpacingProperty =
        DependencyProperty.Register(nameof(DigitSpacing), typeof(double), typeof(SevenSegmentDisplay), new PropertyMetadata(8.0));

    public Brush OnBrush
    {
        get { return (Brush)GetValue(OnBrushProperty); }
        set { SetValue(OnBrushProperty, value); }
    }

    public static readonly DependencyProperty OnBrushProperty =
        DependencyProperty.Register(nameof(OnBrush), typeof(Brush), typeof(SevenSegmentDisplay), new PropertyMetadata(null, OnBrushesChanged));

    public Brush OffBrush
    {
        get { return (Brush)GetValue(OffBrushProperty); }
        set { SetValue(OffBrushProperty, value); }
    }

    public static readonly DependencyProperty OffBrushProperty =
        DependencyProperty.Register(nameof(OffBrush), typeof(Brush), typeof(SevenSegmentDisplay), new PropertyMetadata(null, OnBrushesChanged));

    public SevenSegmentDisplayOverflow OverflowMode
    {
        get { return (SevenSegmentDisplayOverflow)GetValue(OverflowModeProperty); }
        set { SetValue(OverflowModeProperty, value); }
    }

    public static readonly DependencyProperty OverflowModeProperty =
        DependencyProperty.Register(nameof(OverflowMode), typeof(SevenSegmentDisplayOverflow), typeof(SevenSegmentDisplay), new PropertyMetadata(SevenSegmentDisplayOverflow.ClipLeft, OnOverflowModeChanged));

    public bool BlinkColons
    {
        get { return (bool)GetValue(BlinkColonsProperty); }
        set { SetValue(BlinkColonsProperty, value); }
    }

    public static readonly DependencyProperty BlinkColonsProperty =
        DependencyProperty.Register(nameof(BlinkColons), typeof(bool), typeof(SevenSegmentDisplay), new PropertyMetadata(false, OnBlinkColonsChanged));

    public double Slant
    {
        get { return (double)GetValue(SlantProperty); }
        set { SetValue(SlantProperty, value); }
    }

    public static readonly DependencyProperty SlantProperty =
        DependencyProperty.Register(nameof(Slant), typeof(double), typeof(SevenSegmentDisplay), new PropertyMetadata(0.0, OnAppearanceChanged));

    public double GlowRadius
    {
        get { return (double)GetValue(GlowRadiusProperty); }
        set { SetValue(GlowRadiusProperty, value); }
    }

    public static readonly DependencyProperty GlowRadiusProperty =
        DependencyProperty.Register(nameof(GlowRadius), typeof(double), typeof(SevenSegmentDisplay), new PropertyMetadata(0.0, OnAppearanceChanged));

    public TimeSpan FadeDuration
    {
        get { return (TimeSpan)GetValue(FadeDurationProperty); }
        set { SetValue(FadeDurationProperty, value); }
    }

    public static readonly DependencyProperty FadeDurationProperty =
        DependencyProperty.Register(nameof(FadeDuration), typeof(TimeSpan), typeof(SevenSegmentDisplay), new PropertyMetadata(TimeSpan.Zero, OnAppearanceChanged));

    private static void OnTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var display = (SevenSegmentDisplay)d;
        display.UpdateDigits();
        display.RaiseNameChanged(e.OldValue as string, e.NewValue as string);
    }

    private static void OnDigitCountChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((SevenSegmentDisplay)d).RebuildDigits();
    }

    private static void OnBrushesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((SevenSegmentDisplay)d).ApplyBrushes();
    }

    private static void OnOverflowModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((SevenSegmentDisplay)d).UpdateDigits();
    }

    private static void OnAppearanceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((SevenSegmentDisplay)d).ApplyAppearance();
    }

    private static void OnBlinkColonsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var display = (SevenSegmentDisplay)d;
        display._colonOn = true;
        display.ApplyColons();
        display.UpdateBlink();
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _digitPanel?.Children.Clear();
        _digitPanel = GetTemplateChild(DigitPanelPartName) as StackPanel;

        RebuildDigits();
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new SevenSegmentDisplayAutomationPeer(this);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _isLoaded = true;
        UpdateBlink();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _isLoaded = false;
        UpdateBlink();
    }

    private void RebuildDigits()
    {
        _digits.Clear();

        if (_digitPanel == null)
        {
            return;
        }

        _digitPanel.Children.Clear();

        var count = Math.Max(1, DigitCount);
        for (var i = 0; i < count; i++)
        {
            var digit = new SevenSegmentDisplayDigit { Width = DigitWidth, Height = DigitHeight };
            AutomationProperties.SetAccessibilityView(digit, AccessibilityView.Raw);

            _digits.Add(digit);
            _digitPanel.Children.Add(digit);
        }

        ApplyBrushes();
        ApplyAppearance();
        UpdateDigits();
    }

    private void ApplyBrushes()
    {
        foreach (var digit in _digits)
        {
            SetOrClear(digit, SevenSegmentDisplayDigit.OnBrushProperty, OnBrush);
            SetOrClear(digit, SevenSegmentDisplayDigit.OffBrushProperty, OffBrush);
        }
    }

    private void ApplyAppearance()
    {
        var slant = Math.Clamp(Slant, 0, MaxSlant);

        foreach (var digit in _digits)
        {
            digit.Slant = slant;
            digit.GlowRadius = GlowRadius;
            digit.FadeDuration = FadeDuration;
        }

        if (_digitPanel != null)
        {
            var pad = Math.Tan(slant * Math.PI / 180) * DigitHeight / 2;
            _digitPanel.Margin = new Thickness(pad, 0, pad, 0);
        }
    }

    private void UpdateDigits()
    {
        if (_digits.Count == 0)
        {
            return;
        }

        var n = _digits.Count;
        var cells = ParseCells(Text ?? string.Empty);

        IsOverflowing = cells.Count > n;
        if (IsOverflowing)
        {
            cells = ApplyOverflow(cells, n);
        }

        var pad = n - cells.Count;
        _view = new Cell[n];
        for (var i = pad; i < n; i++)
        {
            _view[i] = cells[i - pad];
        }

        for (var i = 0; i < n; i++)
        {
            var digit = _digits[i];
            digit.Mask = _view[i].Mask;
            digit.ShowDecimalPoint = _view[i].Dp;
            digit.ShowColon = _view[i].Colon && (!BlinkColons || _colonOn);
        }

        UpdateBlink();
    }

    private static List<Cell> ParseCells(string text)
    {
        var cells = new List<Cell>();

        foreach (var ch in text)
        {
            if (ch == '.' || ch == ':')
            {
                var colon = ch == ':';

                if (cells.Count > 0 && !(colon ? cells[^1].Colon : cells[^1].Dp))
                {
                    var cell = cells[^1];
                    if (colon)
                    {
                        cell.Colon = true;
                    }
                    else
                    {
                        cell.Dp = true;
                    }
                    cells[^1] = cell;
                }
                else
                {
                    cells.Add(new Cell { Mask = 0, Dp = !colon, Colon = colon });
                }
            }
            else
            {
                cells.Add(new Cell { Mask = SevenSegmentDisplayFont.GetMask(ch) });
            }
        }

        return cells;
    }

    private List<Cell> ApplyOverflow(List<Cell> cells, int n)
    {
        var dash = SevenSegmentDisplayFont.GetMask('-');

        switch (OverflowMode)
        {
            case SevenSegmentDisplayOverflow.ClipRight:
                return cells.GetRange(0, n);

            case SevenSegmentDisplayOverflow.Dashes:
                return Repeat(dash, n);

            case SevenSegmentDisplayOverflow.Error:
                if (n < 3)
                {
                    return Repeat(dash, n);
                }
                return
                [
                    new() { Mask = SevenSegmentDisplayFont.GetMask('E') },
                    new() { Mask = SevenSegmentDisplayFont.GetMask('r') },
                    new() { Mask = SevenSegmentDisplayFont.GetMask('r') },
                ];

            default:
                return cells.GetRange(cells.Count - n, n);
        }
    }

    private static List<Cell> Repeat(int mask, int count)
    {
        var list = new List<Cell>(count);
        for (var i = 0; i < count; i++)
        {
            list.Add(new Cell { Mask = mask });
        }
        return list;
    }

    private static void SetOrClear(DependencyObject target, DependencyProperty property, object value)
    {
        if (value == null)
        {
            target.ClearValue(property);
        }
        else
        {
            target.SetValue(property, value);
        }
    }

    private void ApplyColons()
    {
        for (var i = 0; i < _digits.Count && i < _view.Length; i++)
        {
            _digits[i].ShowColon = _view[i].Colon && (!BlinkColons || _colonOn);
        }
    }

    private bool HasColons()
    {
        foreach (var cell in _view)
        {
            if (cell.Colon)
            {
                return true;
            }
        }
        return false;
    }

    private void UpdateBlink()
    {
        if (_isLoaded && BlinkColons && HasColons())
        {
            if (_blinkTimer == null)
            {
                _blinkTimer = new() { Interval = TimeSpan.FromMilliseconds(500) };
                _blinkTimer.Tick += OnBlinkTick;
            }
            _blinkTimer.Start();
        }
        else if (_blinkTimer != null)
        {
            _blinkTimer.Stop();
            if (!_colonOn)
            {
                _colonOn = true;
                ApplyColons();
            }
        }
    }

    private void OnBlinkTick(object? sender, object e)
    {
        _colonOn = !_colonOn;
        ApplyColons();
    }

    private void RaiseNameChanged(string? oldText, string? newText)
    {
        if (!AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged) ||
            !string.IsNullOrEmpty(AutomationProperties.GetName(this)))
        {
            return;
        }

        FrameworkElementAutomationPeer.FromElement(this)?.RaisePropertyChangedEvent(
            AutomationElementIdentifiers.NameProperty, oldText ?? string.Empty, newText ?? string.Empty);
    }
}
