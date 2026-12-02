using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Shapes;
using System.Collections.Specialized;

namespace DevWinUI;

[TemplatePart(Name = PartAxisCanvas, Type = typeof(Canvas))]
[TemplatePart(Name = PartLayerCanvas, Type = typeof(Canvas))]
[TemplatePart(Name = PartOverlayCanvas, Type = typeof(Canvas))]
[TemplatePart(Name = PartGuide, Type = typeof(Line))]
[TemplatePart(Name = PartTooltip, Type = typeof(Border))]
[TemplatePart(Name = PartTooltipDot, Type = typeof(Ellipse))]
[TemplatePart(Name = PartTooltipName, Type = typeof(TextBlock))]
[TemplatePart(Name = PartTooltipValue, Type = typeof(TextBlock))]
[TemplatePart(Name = PartTooltipShare, Type = typeof(TextBlock))]
[TemplateVisualState(Name = StateNormal, GroupName = "CommonStates")]
[TemplateVisualState(Name = StateDisabled, GroupName = "CommonStates")]
[TemplateVisualState(Name = StateTooltipHidden, GroupName = "TooltipStates")]
[TemplateVisualState(Name = StateTooltipVisible, GroupName = "TooltipStates")]
public sealed partial class StreamGraph : Control
{
    private const string PartAxisCanvas = "PART_AxisCanvas";
    private const string PartLayerCanvas = "PART_LayerCanvas";
    private const string PartOverlayCanvas = "PART_OverlayCanvas";
    private const string PartGuide = "PART_Guide";
    private const string PartTooltip = "PART_Tooltip";
    private const string PartTooltipDot = "PART_TooltipDot";
    private const string PartTooltipName = "PART_TooltipName";
    private const string PartTooltipValue = "PART_TooltipValue";
    private const string PartTooltipShare = "PART_TooltipShare";

    private const string StateNormal = "Normal";
    private const string StateDisabled = "Disabled";
    private const string StateTooltipHidden = "TooltipHidden";
    private const string StateTooltipVisible = "TooltipVisible";

    private Canvas _axisCanvas = new();
    private Canvas _layerCanvas = new();
    private Canvas _overlayCanvas = new();
    private Line _guide = new();
    private Border _tooltip = new();
    private Ellipse _tooltipDot = new();
    private TextBlock _tooltipName = new();
    private TextBlock _tooltipValue = new();
    private TextBlock _tooltipShare = new();
    private INotifyCollectionChanged? _observed;
    private bool _attached;

    public StreamGraph()
    {
        DefaultStyleKey = typeof(StreamGraph);

        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        IsEnabledChanged += OnIsEnabledChanged;

        RegisterPropertyChangedCallback(FontSizeProperty, OnInheritedPropertyChanged);
        RegisterPropertyChangedCallback(FontFamilyProperty, OnInheritedPropertyChanged);
        RegisterPropertyChangedCallback(ForegroundProperty, OnInheritedPropertyChanged);

        Series = new ObservableCollection<StreamGraphSeries>();
    }

    public event EventHandler<StreamGraphSeries?>? HoveredSeriesChanged;

    public event EventHandler<StreamGraphSeries?>? SelectedSeriesChanged;

    public Func<double, string>? FixedLabelFormatter
    {
        get;
        set
        {
            field = value;
            RenderAxis();
            Render();
        }
    }

    /// <summary>Call after mutating a StreamSeries.Values array in place.</summary>
    public void Refresh()
    {
        Rebuild(animate: true);
    }

    /// <summary>The brush a series is drawn with: its own Fill, otherwise the palette entry for its position.</summary>
    public Brush GetSeriesFill(StreamGraphSeries series)
    {
        if (series.Fill is { } own)
        {
            return own;
        }

        var slot = Series?.IndexOf(series) ?? 0;
        return FillFor(Math.Max(0, slot));
    }

    protected override void OnApplyTemplate()
    {
        DetachParts();
        base.OnApplyTemplate();

        _axisCanvas = GetTemplateChild(PartAxisCanvas) as Canvas ?? new Canvas();
        _layerCanvas = GetTemplateChild(PartLayerCanvas) as Canvas ?? new Canvas();
        _overlayCanvas = GetTemplateChild(PartOverlayCanvas) as Canvas ?? new Canvas();
        _guide = GetTemplateChild(PartGuide) as Line ?? new Line();
        _tooltip = GetTemplateChild(PartTooltip) as Border ?? new Border();
        _tooltipDot = GetTemplateChild(PartTooltipDot) as Ellipse ?? new Ellipse();
        _tooltipName = GetTemplateChild(PartTooltipName) as TextBlock ?? new TextBlock();
        _tooltipValue = GetTemplateChild(PartTooltipValue) as TextBlock ?? new TextBlock();
        _tooltipShare = GetTemplateChild(PartTooltipShare) as TextBlock ?? new TextBlock();

        _gridLines.Clear();
        _tickLabels.Clear();
        AttachParts();

        UpdateCommonState(useTransitions: false);
        SetTooltipState(visible: false, useTransitions: false);
        SyncChildren();
        RenderAxis();
        Render();
    }

    private void AttachParts()
    {
        _overlayCanvas.SizeChanged += OnPlotSizeChanged;
        _overlayCanvas.PointerMoved += OnPointerMoved;
        _overlayCanvas.PointerExited += OnPointerLeft;
        _overlayCanvas.PointerCanceled += OnPointerLeft;
        _overlayCanvas.Tapped += OnTapped;
    }

    private void DetachParts()
    {
        _overlayCanvas.SizeChanged -= OnPlotSizeChanged;
        _overlayCanvas.PointerMoved -= OnPointerMoved;
        _overlayCanvas.PointerExited -= OnPointerLeft;
        _overlayCanvas.PointerCanceled -= OnPointerLeft;
        _overlayCanvas.Tapped -= OnTapped;

        _layerCanvas.Children.Clear();
        _axisCanvas.Children.Clear();
    }

    private void OnPlotSizeChanged(object sender, SizeChangedEventArgs e)
    {
        _layerCanvas.Clip = new RectangleGeometry { Rect = new Rect(0, 0, e.NewSize.Width, e.NewSize.Height) };
        RenderAxis();
        Render();
    }

    private void UpdateCommonState(bool useTransitions)
    {
        VisualStateManager.GoToState(this, IsEnabled ? StateNormal : StateDisabled, useTransitions);
    }

    private void SetTooltipState(bool visible, bool useTransitions = true)
    {
        VisualStateManager.GoToState(this, visible ? StateTooltipVisible : StateTooltipHidden, useTransitions);
    }

    private void OnIsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        UpdateCommonState(useTransitions: true);

        if (!IsEnabled)
        {
            _ptr = null;
            ClearHover();
        }
    }

    private void OnInheritedPropertyChanged(DependencyObject sender, DependencyProperty property)
    {
        foreach (var layer in _layers)
        {
            layer.LabelText = null;
        }

        ApplyStyle();
        RenderAxis();
        Render();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Attach();

        var intro = !_introPlayed && AnimateIntro && _layers.Count > 0
            && AnimationDuration > TimeSpan.Zero;

        Rebuild(animate: false);
        if (intro)
        {
            PlayIntro();
        }
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        Detach();
        StopAnimation();
        _phase = 0;
        _ptr = null;

        foreach (var layer in _layers)
        {
            Array.Copy(layer.TgtLo, layer.Lo, layer.Lo.Length);
            Array.Copy(layer.TgtHi, layer.Hi, layer.Hi.Length);
        }

        ClearHover();
    }

    private void Attach()
    {
        if (_observed != null && !_attached)
        {
            _observed.CollectionChanged += OnCollectionChanged;
            _attached = true;
        }
    }

    private void Detach()
    {
        if (_observed != null && _attached)
        {
            _observed.CollectionChanged -= OnCollectionChanged;
            _attached = false;
        }
    }

    private void PlayIntro()
    {
        if (_layers.Count == 0)
        {
            return;
        }

        foreach (var layer in _layers)
        {
            CollapseToCentre(layer);
            layer.FromLo = (double[])layer.Lo.Clone();
            layer.FromHi = (double[])layer.Hi.Clone();
        }

        _introPlayed = true;
        StartAnimation();
        Render();
    }

    private static void CollapseToCentre(Layer layer)
    {
        var n = layer.TgtLo.Length;
        var mid = new double[n];
        for (var t = 0; t < n; t++)
        {
            mid[t] = (layer.TgtLo[t] + layer.TgtHi[t]) / 2;
        }

        layer.Lo = (double[])mid.Clone();
        layer.Hi = mid;
    }

    private static void OnSeriesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (StreamGraph)d;
        control.Detach();
        control._observed = e.NewValue as INotifyCollectionChanged;
        if (control.IsLoaded)
        {
            control.Attach();
        }

        control.RequestRebuild();
    }

    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        RequestRebuild();
    }

    private static void OnDataPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((StreamGraph)d).RequestRebuild();
    }

    private static void OnShapeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((StreamGraph)d).Render();
    }

    private static void OnStyleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((StreamGraph)d).ApplyStyle();
    }

    private static void OnAxisChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (StreamGraph)d;
        control.RenderAxis();
        control.Render();
    }

    private static void OnLabelModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (StreamGraph)d;
        foreach (var layer in control._layers)
        {
            ResetLabel(layer);
        }

        control.Render();
    }

    private static void OnSelectedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (StreamGraph)d;
        control.ApplyEmphasis();
        control.SelectedSeriesChanged?.Invoke(control, e.NewValue as StreamGraphSeries);
    }

    private static void ResetLabel(Layer layer)
    {
        layer.LabelAbs = double.NaN;
        layer.LabelAlpha = 0;
        layer.LabelShown = false;
        layer.LabelDone = false;
    }

    private static void Assign(DependencyObject target, DependencyProperty property, Brush? brush)
    {
        if (brush is null)
        {
            target.ClearValue(property);
        }
        else if (!ReferenceEquals(target.GetValue(property), brush))
        {
            target.SetValue(property, brush);
        }
    }

    private void OnPointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (!IsEnabled)
        {
            return;
        }

        var point = e.GetCurrentPoint(_overlayCanvas).Position;
        _ptr = point;
        var layer = HitTest(point, out var index);
        SetHover(layer);
        UpdateOverlay(layer, index, point);
    }

    private void OnPointerLeft(object sender, PointerRoutedEventArgs e)
    {
        _ptr = null;
        ClearHover();
    }

    private void OnTapped(object sender, TappedRoutedEventArgs e)
    {
        if (!IsEnabled)
        {
            return;
        }

        var series = HitTest(e.GetPosition(_overlayCanvas), out _)?.Series;
        SelectedSeries = ReferenceEquals(series, SelectedSeries) ? null : series;
    }

    private void SetHover(Layer? layer)
    {
        if (ReferenceEquals(layer, _hover))
        {
            return;
        }

        _hover = layer;
        ApplyEmphasis();
        ProtectedCursor = layer != null ? InputSystemCursor.Create(InputSystemCursorShape.Hand) : null;
        HoveredSeriesChanged?.Invoke(this, layer?.Series);
    }

    private void ClearHover()
    {
        SetHover(null);
        HideOverlay();
    }
}
