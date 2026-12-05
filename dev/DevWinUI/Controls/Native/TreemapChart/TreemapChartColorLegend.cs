using Microsoft.UI.Xaml.Input;
using System.Globalization;

namespace DevWinUI;

public partial class TreemapChartColorLegend : Control
{
    private readonly long[] _callbackTokens = new long[5];
    private TreemapChart? _chart;
    private bool _isAttached;
    private readonly Border?[] _swatches = new Border?[TreemapChartTile.MetricStepCount];
    private bool _isActive = true;
    private bool _isHighlighting;

    public TreemapChartColorLegend()
    {
        DefaultStyleKey = typeof(TreemapChartColorLegend);
        Loaded += OnLegendLoaded;
        Unloaded += OnLegendUnloaded;
    }

    public TreemapChart? Chart
    {
        get { return (TreemapChart?)GetValue(ChartProperty); }
        set { SetValue(ChartProperty, value); }
    }

    public static readonly DependencyProperty ChartProperty =
        DependencyProperty.Register(nameof(Chart), typeof(TreemapChart), typeof(TreemapChartColorLegend), new PropertyMetadata(null, OnChartChanged));

    public bool IsHighlightEnabled
    {
        get { return (bool)GetValue(IsHighlightEnabledProperty); }
        set { SetValue(IsHighlightEnabledProperty, value); }
    }

    public static readonly DependencyProperty IsHighlightEnabledProperty =
        DependencyProperty.Register(nameof(IsHighlightEnabled), typeof(bool), typeof(TreemapChartColorLegend), new PropertyMetadata(true));

    public string? Header
    {
        get { return (string?)GetValue(HeaderProperty); }
        set { SetValue(HeaderProperty, value); }
    }

    public static readonly DependencyProperty HeaderProperty =
        DependencyProperty.Register(nameof(Header), typeof(string), typeof(TreemapChartColorLegend), new PropertyMetadata(null, OnVisualStateChanged));

    public TreemapChartColorScale ColorScale
    {
        get { return (TreemapChartColorScale)GetValue(ColorScaleProperty); }
        set { SetValue(ColorScaleProperty, value); }
    }

    public static readonly DependencyProperty ColorScaleProperty =
        DependencyProperty.Register(nameof(ColorScale), typeof(TreemapChartColorScale), typeof(TreemapChartColorLegend), new PropertyMetadata(TreemapChartColorScale.Diverging, OnVisualStateChanged));

    public double Minimum
    {
        get { return (double)GetValue(MinimumProperty); }
        set { SetValue(MinimumProperty, value); }
    }

    public static readonly DependencyProperty MinimumProperty =
        DependencyProperty.Register(nameof(Minimum), typeof(double), typeof(TreemapChartColorLegend), new PropertyMetadata(0d, OnTextSourceChanged));

    public double Maximum
    {
        get { return (double)GetValue(MaximumProperty); }
        set { SetValue(MaximumProperty, value); }
    }

    public static readonly DependencyProperty MaximumProperty =
        DependencyProperty.Register(nameof(Maximum), typeof(double), typeof(TreemapChartColorLegend), new PropertyMetadata(0d, OnTextSourceChanged));

    public string ValueFormat
    {
        get { return (string)GetValue(ValueFormatProperty); }
        set { SetValue(ValueFormatProperty, value); }
    }

    public static readonly DependencyProperty ValueFormatProperty =
        DependencyProperty.Register(nameof(ValueFormat), typeof(string), typeof(TreemapChartColorLegend), new PropertyMetadata("+0.##;-0.##;0", OnTextSourceChanged));

    public Orientation Orientation
    {
        get { return (Orientation)GetValue(OrientationProperty); }
        set { SetValue(OrientationProperty, value); }
    }

    public static readonly DependencyProperty OrientationProperty =
        DependencyProperty.Register(nameof(Orientation), typeof(Orientation), typeof(TreemapChartColorLegend), new PropertyMetadata(Orientation.Vertical, OnVisualStateChanged));

    public string? MinimumText
    {
        get { return (string?)GetValue(MinimumTextProperty); }
        private set { SetValue(MinimumTextProperty, value); }
    }

    public static readonly DependencyProperty MinimumTextProperty =
        DependencyProperty.Register(nameof(MinimumText), typeof(string), typeof(TreemapChartColorLegend), new PropertyMetadata(null));

    public string? MaximumText
    {
        get { return (string?)GetValue(MaximumTextProperty); }
        private set { SetValue(MaximumTextProperty, value); }
    }

    public static readonly DependencyProperty MaximumTextProperty =
        DependencyProperty.Register(nameof(MaximumText), typeof(string), typeof(TreemapChartColorLegend), new PropertyMetadata(null));

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        for (var i = 0; i < _swatches.Length; i++)
        {
            var previous = _swatches[i];

            if (previous is not null)
            {
                previous.PointerEntered -= OnSwatchPointerEntered;
                previous.PointerExited -= OnSwatchPointerExited;
            }

            var swatch = GetTemplateChild($"Swatch{i + 1}") as Border;
            _swatches[i] = swatch;

            if (swatch is not null)
            {
                swatch.PointerEntered += OnSwatchPointerEntered;
                swatch.PointerExited += OnSwatchPointerExited;
            }
        }

        UpdateTexts();
        UpdateVisualStates(false);
    }

    private static void OnChartChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var legend = (TreemapChartColorLegend)d;
        legend.DetachChart();
        legend._chart = e.NewValue as TreemapChart;
        legend.AttachChart();
    }

    private static void OnTextSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((TreemapChartColorLegend)d).UpdateTexts();
    }

    private static void OnVisualStateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((TreemapChartColorLegend)d).UpdateVisualStates(true);
    }

    private void OnLegendLoaded(object sender, RoutedEventArgs e)
    {
        AttachChart();
    }

    private void OnLegendUnloaded(object sender, RoutedEventArgs e)
    {
        ClearHighlight();
        DetachChart();
    }

    private void OnSwatchPointerEntered(object sender, PointerRoutedEventArgs e)
    {
        if (!IsHighlightEnabled || _chart is null)
        {
            return;
        }

        var index = Array.IndexOf(_swatches, sender as Border);

        if (index < 0)
        {
            return;
        }

        _chart.HighlightedMetricStep = index + 1;
        _isHighlighting = true;
    }

    private void OnSwatchPointerExited(object sender, PointerRoutedEventArgs e)
    {
        ClearHighlight();
    }

    private void ClearHighlight()
    {
        if (_isHighlighting && _chart is not null)
        {
            _chart.HighlightedMetricStep = 0;
        }

        _isHighlighting = false;
    }

    private void OnChartPropertyChanged(DependencyObject sender, DependencyProperty dp)
    {
        SyncFromChart();
    }

    private static DependencyProperty[] GetChartProperties()
    {
        return
        [
            TreemapChart.ColorScaleProperty,
            TreemapChart.EffectiveColorMinimumProperty,
            TreemapChart.EffectiveColorMaximumProperty,
            TreemapChart.ColorValueFormatProperty,
            TreemapChart.ColorModeProperty
        ];
    }

    private void AttachChart()
    {
        if (_chart is null || _isAttached)
        {
            return;
        }

        var properties = GetChartProperties();

        for (var i = 0; i < properties.Length; i++)
        {
            _callbackTokens[i] = _chart.RegisterPropertyChangedCallback(properties[i], OnChartPropertyChanged);
        }

        _isAttached = true;
        SyncFromChart();
    }

    private void DetachChart()
    {
        ClearHighlight();

        if (_chart is null || !_isAttached)
        {
            return;
        }

        var properties = GetChartProperties();

        for (var i = 0; i < properties.Length; i++)
        {
            _chart.UnregisterPropertyChangedCallback(properties[i], _callbackTokens[i]);
        }

        _isAttached = false;
    }

    private void SyncFromChart()
    {
        if (_chart is null)
        {
            return;
        }

        ColorScale = _chart.ColorScale;
        Minimum = _chart.EffectiveColorMinimum;
        Maximum = _chart.EffectiveColorMaximum;
        ValueFormat = _chart.ColorValueFormat;
        _isActive = _chart.ColorMode == TreemapChartColorMode.Metric;
        UpdateVisualStates(true);
    }

    private void UpdateTexts()
    {
        MinimumText = Format(Minimum);
        MaximumText = Format(Maximum);
    }

    private string Format(double value)
    {
        try
        {
            return value.ToString(ValueFormat, CultureInfo.CurrentCulture);
        }
        catch (FormatException)
        {
            return value.ToString(CultureInfo.CurrentCulture);
        }
    }

    private void UpdateVisualStates(bool useTransitions)
    {
        VisualStateManager.GoToState(this, Orientation == Orientation.Horizontal ? "Horizontal" : "Vertical", useTransitions);
        VisualStateManager.GoToState(this, ColorScale == TreemapChartColorScale.Diverging ? "Diverging" : "Sequential", useTransitions);
        VisualStateManager.GoToState(this, string.IsNullOrEmpty(Header) ? "HeaderHidden" : "HeaderVisible", useTransitions);
        VisualStateManager.GoToState(this, _isActive ? "Active" : "Inactive", useTransitions);
    }
}
