using System.Globalization;
using Microsoft.UI.Xaml.Input;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace DevWinUI;

[TemplatePart(Name = PartHatch, Type = typeof(Path))]
public sealed partial class HeatmapCell : ContentControl
{
    private const string PartHatch = "PART_Hatch";
    private const double HatchSpacing = 6;

    private enum CellDataState
    {
        HasData,
        NoData,
        NoDataHatched
    }

    private SolidColorBrush? _fillBrush;
    private Storyboard? _storyboard;
    private ColorAnimation? _animation;
    private Path? _hatch;
    private CellDataState _dataState;
    private string? _appliedDataState;
    private string? _appliedContentState;
    private string? _appliedSelectionState;
    private string? _appliedPointerState;
    private bool _hasRendered;
    private bool _isSelected;
    private bool _isPointerOver;
    private bool _isCustomContent;
    private double _hatchWidth;
    private double _hatchHeight;

    public HeatmapCell()
    {
        DefaultStyleKey = typeof(HeatmapCell);
    }

    public string Text
    {
        get { return (string)GetValue(TextProperty); }
        set { SetValue(TextProperty, value); }
    }

    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(nameof(Text), typeof(string), typeof(HeatmapCell), new PropertyMetadata(string.Empty));

    public Brush? SelectionBrush
    {
        get { return (Brush?)GetValue(SelectionBrushProperty); }
        set { SetValue(SelectionBrushProperty, value); }
    }

    public static readonly DependencyProperty SelectionBrushProperty =
        DependencyProperty.Register(nameof(SelectionBrush), typeof(Brush), typeof(HeatmapCell), new PropertyMetadata(null));

    public Brush? NoDataBrush
    {
        get { return (Brush?)GetValue(NoDataBrushProperty); }
        set { SetValue(NoDataBrushProperty, value); }
    }

    public static readonly DependencyProperty NoDataBrushProperty =
        DependencyProperty.Register(nameof(NoDataBrush), typeof(Brush), typeof(HeatmapCell), new PropertyMetadata(null));

    public Brush? HatchBrush
    {
        get { return (Brush?)GetValue(HatchBrushProperty); }
        set { SetValue(HatchBrushProperty, value); }
    }

    public static readonly DependencyProperty HatchBrushProperty =
        DependencyProperty.Register(nameof(HatchBrush), typeof(Brush), typeof(HeatmapCell), new PropertyMetadata(null));

    internal double Value { get; set; } = double.NaN;

    internal double Minimum { get; set; }

    internal double Maximum { get; set; } = 1d;

    internal double Midpoint { get; set; } = double.NaN;

    internal int StepCount { get; set; }

    internal double[]? Thresholds { get; set; }

    internal HeatmapColorScale? ColorScale { get; set; }

    internal Brush? LightForeground { get; set; }

    internal Brush? DarkForeground { get; set; }

    internal string NoDataText { get; set; } = string.Empty;

    internal HeatmapNoDataStyle NoDataStyle { get; set; }

    internal bool ShowValue { get; set; } = true;

    internal string ValueFormat { get; set; } = "0.##";

    internal Func<double, string>? ValueFormatter { get; set; }

    internal bool IsReversed { get; set; }

    internal HeatmapForegroundMode ForegroundMode { get; set; }

    internal TimeSpan ColorTransitionDuration { get; set; }

    internal HeatmapCellContext? CellContext { get; set; }

    internal bool ToolTipAssigned { get; set; }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _hatch = GetTemplateChild(PartHatch) as Path;
        _hatchWidth = 0;
        _hatchHeight = 0;
        _appliedDataState = null;
        _appliedContentState = null;
        _appliedSelectionState = null;
        _appliedPointerState = null;

        UpdateVisualStates();
    }

    protected override void OnPointerEntered(PointerRoutedEventArgs e)
    {
        base.OnPointerEntered(e);
        _isPointerOver = true;
        UpdateVisualStates();
    }

    protected override void OnPointerExited(PointerRoutedEventArgs e)
    {
        base.OnPointerExited(e);
        _isPointerOver = false;
        UpdateVisualStates();
    }

    protected override void OnPointerCanceled(PointerRoutedEventArgs e)
    {
        base.OnPointerCanceled(e);
        _isPointerOver = false;
        UpdateVisualStates();
    }

    protected override void OnPointerCaptureLost(PointerRoutedEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _isPointerOver = false;
        UpdateVisualStates();
    }

    internal void ResetTransition()
    {
        _hasRendered = false;
        _storyboard?.Stop();

        if (_isPointerOver)
        {
            _isPointerOver = false;
            UpdateVisualStates();
        }
    }

    internal void SetSelection(Brush? brush)
    {
        SelectionBrush = brush;
        _isSelected = true;
        UpdateVisualStates();
    }

    internal void ClearSelection()
    {
        if (!_isSelected)
        {
            return;
        }

        _isSelected = false;
        UpdateVisualStates();
    }

    internal void Update()
    {
        var value = Value;
        var scale = ColorScale;

        if (!double.IsFinite(value) || !(Maximum > Minimum) || scale is null)
        {
            ApplyNoData();
            return;
        }

        var t = HeatmapMath.Normalize(value, Minimum, Maximum, Midpoint, StepCount, Thresholds);
        var color = scale.GetColor(IsReversed ? 1d - t : t);

        var fillBrush = _fillBrush ??= new SolidColorBrush();
        SetFillColor(fillBrush, color);

        if (!ReferenceEquals(Background, fillBrush))
        {
            Background = fillBrush;
        }

        _hasRendered = true;
        _dataState = CellDataState.HasData;
        ApplyForeground(color);

        var formatter = ValueFormatter;
        var formatted = formatter is null
            ? value.ToString(ValueFormat, CultureInfo.CurrentCulture)
            : formatter(value);

        ApplyContent(ShowValue ? formatted : string.Empty, formatted, true, value, t);
        UpdateVisualStates();
    }

    private void ApplyNoData()
    {
        _storyboard?.Stop();
        _hasRendered = false;

        if (Background is not null)
        {
            Background = null;
        }

        _dataState = NoDataStyle == HeatmapNoDataStyle.Hatched ? CellDataState.NoDataHatched : CellDataState.NoData;
        SetForeground(null);

        var text = NoDataText ?? string.Empty;
        ApplyContent(ShowValue ? text : string.Empty, text, false, double.NaN, 0);
        UpdateVisualStates();
    }

    private void ApplyContent(string displayText, string formatted, bool hasValue, double value, double intensity)
    {
        if (ContentTemplate is null)
        {
            _isCustomContent = false;

            if (Content is not null)
            {
                Content = null;
            }

            Text = displayText;
            return;
        }

        _isCustomContent = true;
        Text = string.Empty;

        var context = CellContext;
        Content = new HeatmapCellInfo
        {
            Row = context?.Row ?? -1,
            Column = context?.Column ?? -1,
            RowHeader = context?.RowHeader ?? string.Empty,
            ColumnHeader = context?.ColumnHeader ?? string.Empty,
            Date = context?.Date,
            Value = value,
            Text = formatted,
            HasValue = hasValue,
            Intensity = intensity,
            Background = Background ?? NoDataBrush
        };
    }

    private void SetFillColor(SolidColorBrush brush, Color color)
    {
        var from = brush.Color;
        _storyboard?.Stop();
        brush.Color = color;

        var duration = ColorTransitionDuration;
        if (!_hasRendered || duration <= TimeSpan.Zero || from == color)
        {
            return;
        }

        if (_storyboard is null || _animation is null)
        {
            _animation = new ColorAnimation { FillBehavior = FillBehavior.Stop };
            Storyboard.SetTarget(_animation, brush);
            Storyboard.SetTargetProperty(_animation, "Color");
            _storyboard = new Storyboard();
            _storyboard.Children.Add(_animation);
        }

        _animation.From = from;
        _animation.To = color;
        _animation.Duration = duration;
        _storyboard.Begin();
    }

    private void ApplyForeground(Color background)
    {
        switch (ForegroundMode)
        {
            case HeatmapForegroundMode.Inherit:
                SetForeground(null);
                break;
            case HeatmapForegroundMode.Light:
                SetForeground(LightForeground);
                break;
            case HeatmapForegroundMode.Dark:
                SetForeground(DarkForeground);
                break;
            default:
                SetForeground(PickContrastBrush(background));
                break;
        }
    }

    private Brush? PickContrastBrush(Color background)
    {
        var light = LightForeground;
        var dark = DarkForeground;

        if (light is null || dark is null)
        {
            return light ?? dark;
        }

        var backgroundLuminance = HeatmapMath.RelativeLuminance(background);
        var lightRatio = GetContrast(backgroundLuminance, light);
        var darkRatio = GetContrast(backgroundLuminance, dark);

        return darkRatio > lightRatio ? dark : light;
    }

    private static double GetContrast(double backgroundLuminance, Brush foreground)
    {
        return HeatmapMath.TryGetColor(foreground, out var color)
            ? HeatmapMath.ContrastRatio(backgroundLuminance, HeatmapMath.RelativeLuminance(color))
            : 0d;
    }

    private void SetForeground(Brush? brush)
    {
        if (brush is null)
        {
            ClearValue(ForegroundProperty);
            return;
        }

        if (!ReferenceEquals(Foreground, brush))
        {
            Foreground = brush;
        }
    }

    private void UpdateVisualStates()
    {
        var dataState = _dataState switch
        {
            CellDataState.NoData => "NoData",
            CellDataState.NoDataHatched => "NoDataHatched",
            _ => "HasData"
        };

        Transition(ref _appliedDataState, dataState);
        Transition(ref _appliedContentState, _isCustomContent ? "TemplatedContent" : "ValueContent");
        Transition(ref _appliedSelectionState, _isSelected ? "Selected" : "Unselected");
        Transition(ref _appliedPointerState, _isPointerOver ? "PointerOver" : "Normal");
        UpdateHatch();
    }

    private void Transition(ref string? current, string next)
    {
        if (current == next)
        {
            return;
        }

        if (VisualStateManager.GoToState(this, next, false))
        {
            current = next;
        }
    }

    private void UpdateHatch()
    {
        if (_hatch is null || _dataState != CellDataState.NoDataHatched)
        {
            return;
        }

        var width = Width;
        var height = Height;
        if (!(width > 0) || !(height > 0))
        {
            return;
        }

        if (width == _hatchWidth && height == _hatchHeight && _hatch.Data is not null)
        {
            return;
        }

        var group = new GeometryGroup();
        for (var x = -height; x < width; x += HatchSpacing)
        {
            group.Children.Add(new LineGeometry
            {
                StartPoint = new Point(x, height),
                EndPoint = new Point(x + height, 0)
            });
        }

        _hatch.Data = group;
        _hatch.Clip = new RectangleGeometry { Rect = new Rect(0, 0, width, height) };
        _hatchWidth = width;
        _hatchHeight = height;
    }
}
