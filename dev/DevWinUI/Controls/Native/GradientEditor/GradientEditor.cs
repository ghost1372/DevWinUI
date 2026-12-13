using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Shapes;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Input;
using Windows.System;
using Path = Microsoft.UI.Xaml.Shapes.Path;

namespace DevWinUI;

[TemplatePart(Name = PartTrack, Type = typeof(FrameworkElement))]
[TemplatePart(Name = PartCheckerHost, Type = typeof(FrameworkElement))]
[TemplatePart(Name = PartChecker, Type = typeof(Path))]
[TemplatePart(Name = PartBar, Type = typeof(Rectangle))]
[TemplatePart(Name = PartHandleCanvas, Type = typeof(Canvas))]
[TemplatePart(Name = PartCaption, Type = typeof(TextBlock))]
public sealed partial class GradientEditor : Control
{
    private const string PartTrack = "PART_Track";
    private const string PartCheckerHost = "PART_CheckerHost";
    private const string PartChecker = "PART_Checker";
    private const string PartBar = "PART_Bar";
    private const string PartHandleCanvas = "PART_HandleCanvas";
    private const string PartCaption = "PART_Caption";
    private const double CheckerCell = 8;
    private const double RemoveDragDistance = 36;
    private const double DragThreshold = 3;
    private const int SmoothSteps = 12;

    private readonly Dictionary<GradientEditorStop, GradientEditorHandle> _handles = [];
    private readonly Dictionary<GradientEditorStop, SolidColorBrush> _handleBrushes = [];
    private readonly HashSet<GradientEditorStop> _tracked = [];
    private readonly LinearGradientBrush _ownBrush = new();
    private readonly LinearGradientBrush _barBrush = new();
    private readonly GradientStopCollection _ownStops = [];

    private FrameworkElement? _track;
    private FrameworkElement? _checkerHost;
    private Path? _checker;
    private Rectangle? _bar;
    private Canvas? _handleCanvas;
    private TextBlock? _caption;
    private Flyout? _flyout;
    private ColorPicker? _picker;
    private GradientEditorStop? _pickerStop;
    private bool _pickerSync;
    private GradientEditorStop? _dragStop;
    private double _pressX;
    private double _pressY;
    private bool _dragMoved;
    private bool _dragIsNew;
    private double _dragStartOffset;
    private bool _removePending;
    private bool _isLoaded;
    private int _batch;

    public GradientEditor()
    {
        DefaultStyleKey = typeof(GradientEditor);

        Stops =
        [
            new(0, Color.FromArgb(255, 255, 95, 109)),
            new(1, Color.FromArgb(255, 255, 195, 113))
        ];

        UpdateBrush(_ownBrush);
        SetValue(GradientProperty, _ownBrush);

        SyncOwnStops();
        SetValue(GradientStopsProperty, _ownStops);

        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        IsEnabledChanged += OnIsEnabledChanged;
    }

    public event EventHandler? GradientChanged;
    public event EventHandler<SelectedStopChangedEventArgs>? SelectedStopChanged;
    public event EventHandler<GradientStopEventArgs>? StopAdded;
    public event EventHandler<GradientStopEventArgs>? StopRemoved;
    public event EventHandler<GradientStopEventArgs>? StopInvoked;
    public event EventHandler<GradientStopEventArgs>? StopDragStarted;
    public event EventHandler<StopDragEventArgs>? StopDragCompleted;

    public ObservableCollection<GradientEditorStop>? Stops
    {
        get { return (ObservableCollection<GradientEditorStop>?)GetValue(StopsProperty); }
        set { SetValue(StopsProperty, value); }
    }

    public static readonly DependencyProperty StopsProperty =
        DependencyProperty.Register(nameof(Stops), typeof(ObservableCollection<GradientEditorStop>), typeof(GradientEditor), new PropertyMetadata(null, OnStopsChanged));

    public GradientEditorStop? SelectedStop
    {
        get { return (GradientEditorStop?)GetValue(SelectedStopProperty); }
        set { SetValue(SelectedStopProperty, value); }
    }

    public static readonly DependencyProperty SelectedStopProperty =
        DependencyProperty.Register(nameof(SelectedStop), typeof(GradientEditorStop), typeof(GradientEditor), new PropertyMetadata(null, OnSelectedStopChanged));

    public double BarHeight
    {
        get { return (double)GetValue(BarHeightProperty); }
        set { SetValue(BarHeightProperty, value); }
    }

    public static readonly DependencyProperty BarHeightProperty =
        DependencyProperty.Register(nameof(BarHeight), typeof(double), typeof(GradientEditor), new PropertyMetadata(28.0, OnLayoutPropertyChanged));

    public double BarCornerRadius
    {
        get { return (double)GetValue(BarCornerRadiusProperty); }
        set { SetValue(BarCornerRadiusProperty, value); }
    }

    public static readonly DependencyProperty BarCornerRadiusProperty =
        DependencyProperty.Register(nameof(BarCornerRadius), typeof(double), typeof(GradientEditor), new PropertyMetadata(4.0, OnLayoutPropertyChanged));

    public double HandleSize
    {
        get { return (double)GetValue(HandleSizeProperty); }
        set { SetValue(HandleSizeProperty, value); }
    }

    public static readonly DependencyProperty HandleSizeProperty =
        DependencyProperty.Register(nameof(HandleSize), typeof(double), typeof(GradientEditor), new PropertyMetadata(16.0, OnLayoutPropertyChanged));

    public Style HandleStyle
    {
        get { return (Style)GetValue(HandleStyleProperty); }
        set { SetValue(HandleStyleProperty, value); }
    }

    public static readonly DependencyProperty HandleStyleProperty =
        DependencyProperty.Register(nameof(HandleStyle), typeof(Style), typeof(GradientEditor), new PropertyMetadata(null, OnHandleStyleChanged));

    public bool ColorizeHandles
    {
        get { return (bool)GetValue(ColorizeHandlesProperty); }
        set { SetValue(ColorizeHandlesProperty, value); }
    }

    public static readonly DependencyProperty ColorizeHandlesProperty =
        DependencyProperty.Register(nameof(ColorizeHandles), typeof(bool), typeof(GradientEditor), new PropertyMetadata(false, OnVisualPropertyChanged));

    public double Angle
    {
        get { return (double)GetValue(AngleProperty); }
        set { SetValue(AngleProperty, value); }
    }

    public static readonly DependencyProperty AngleProperty =
        DependencyProperty.Register(nameof(Angle), typeof(double), typeof(GradientEditor), new PropertyMetadata(90.0, OnAngleChanged));

    public LinearGradientBrush Gradient
    {
        get { return (LinearGradientBrush)GetValue(GradientProperty); }
        set { SetValue(GradientProperty, value); }
    }

    public static readonly DependencyProperty GradientProperty =
        DependencyProperty.Register(nameof(Gradient), typeof(LinearGradientBrush), typeof(GradientEditor), new PropertyMetadata(null, OnGradientPropertyChanged));

    public GradientStopCollection GradientStops
    {
        get { return (GradientStopCollection)GetValue(GradientStopsProperty); }
        set { SetValue(GradientStopsProperty, value); }
    }

    public static readonly DependencyProperty GradientStopsProperty =
        DependencyProperty.Register(nameof(GradientStops), typeof(GradientStopCollection), typeof(GradientEditor), new PropertyMetadata(null, OnGradientStopsPropertyChanged));

    public bool IsAddStopsEnabled
    {
        get { return (bool)GetValue(IsAddStopsEnabledProperty); }
        set { SetValue(IsAddStopsEnabledProperty, value); }
    }

    public static readonly DependencyProperty IsAddStopsEnabledProperty =
        DependencyProperty.Register(nameof(IsAddStopsEnabled), typeof(bool), typeof(GradientEditor), new PropertyMetadata(true));

    public ICommand GradientChangedCommand
    {
        get { return (ICommand)GetValue(GradientChangedCommandProperty); }
        set { SetValue(GradientChangedCommandProperty, value); }
    }

    public static readonly DependencyProperty GradientChangedCommandProperty =
        DependencyProperty.Register(nameof(GradientChangedCommand), typeof(ICommand), typeof(GradientEditor), new PropertyMetadata(null));

    public bool ShowColorPickerOnClick
    {
        get { return (bool)GetValue(ShowColorPickerOnClickProperty); }
        set { SetValue(ShowColorPickerOnClickProperty, value); }
    }

    public static readonly DependencyProperty ShowColorPickerOnClickProperty =
        DependencyProperty.Register(nameof(ShowColorPickerOnClick), typeof(bool), typeof(GradientEditor), new PropertyMetadata(true));

    public bool SmoothInterpolation
    {
        get { return (bool)GetValue(SmoothInterpolationProperty); }
        set { SetValue(SmoothInterpolationProperty, value); }
    }

    public static readonly DependencyProperty SmoothInterpolationProperty =
        DependencyProperty.Register(nameof(SmoothInterpolation), typeof(bool), typeof(GradientEditor), new PropertyMetadata(true, OnSmoothInterpolationChanged));

    public bool ShowCaption
    {
        get { return (bool)GetValue(ShowCaptionProperty); }
        set { SetValue(ShowCaptionProperty, value); }
    }

    public static readonly DependencyProperty ShowCaptionProperty =
        DependencyProperty.Register(nameof(ShowCaption), typeof(bool), typeof(GradientEditor), new PropertyMetadata(true, OnCaptionPropertyChanged));

    public string CaptionFormat
    {
        get { return (string)GetValue(CaptionFormatProperty); }
        set { SetValue(CaptionFormatProperty, value); }
    }

    public static readonly DependencyProperty CaptionFormatProperty =
        DependencyProperty.Register(nameof(CaptionFormat), typeof(string), typeof(GradientEditor), new PropertyMetadata(Strings.GradientEditor_CaptionFormat.GetLocalized(), OnCaptionPropertyChanged));

    public int MinStops
    {
        get { return (int)GetValue(MinStopsProperty); }
        set { SetValue(MinStopsProperty, value); }
    }

    public static readonly DependencyProperty MinStopsProperty =
        DependencyProperty.Register(nameof(MinStops), typeof(int), typeof(GradientEditor), new PropertyMetadata(2));

    public int MaxStops
    {
        get { return (int)GetValue(MaxStopsProperty); }
        set { SetValue(MaxStopsProperty, value); }
    }

    public static readonly DependencyProperty MaxStopsProperty =
        DependencyProperty.Register(nameof(MaxStops), typeof(int), typeof(GradientEditor), new PropertyMetadata(int.MaxValue));

    public double SnapStep
    {
        get { return (double)GetValue(SnapStepProperty); }
        set { SetValue(SnapStepProperty, value); }
    }

    public static readonly DependencyProperty SnapStepProperty =
        DependencyProperty.Register(nameof(SnapStep), typeof(double), typeof(GradientEditor), new PropertyMetadata(0.0));

    private double TrackWidth
    {
        get { return _track?.ActualWidth ?? 0; }
    }

    private static void OnStopsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (GradientEditor)d;

        control.DetachStops(e.OldValue as ObservableCollection<GradientEditorStop>);
        control._dragStop = null;
        control._removePending = false;

        if (control._isLoaded)
        {
            control.AttachStops();
        }

        control.EnsureSelection();
        control.SyncHandles();
        control.UpdateVisuals();
        control.RaiseGradientChanged();
    }

    private static void OnSelectedStopChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (GradientEditor)d;
        control.UpdateVisuals();
        control.SelectedStopChanged?.Invoke(control, new SelectedStopChangedEventArgs((GradientEditorStop?)e.OldValue, (GradientEditorStop?)e.NewValue));
    }

    private static void OnLayoutPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((GradientEditor)d).RefreshLayout();
    }

    private static void OnVisualPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((GradientEditor)d).UpdateVisuals();
    }

    private static void OnHandleStyleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (GradientEditor)d;
        foreach (var handle in control._handles.Values)
        {
            handle.Style = control.HandleStyle;
        }
    }

    private static void OnGradientPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (GradientEditor)d;
        if (control._ownBrush == null || ReferenceEquals(e.NewValue, control._ownBrush))
        {
            return;
        }

        if (e.NewValue is LinearGradientBrush source)
        {
            control.ImportGradient(source);
        }

        control.SetValue(GradientProperty, control._ownBrush);
    }

    private static void OnGradientStopsPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (GradientEditor)d;
        if (control._ownStops == null || ReferenceEquals(e.NewValue, control._ownStops))
        {
            return;
        }

        if (e.NewValue is GradientStopCollection source)
        {
            control.ImportStops(source, null);
        }

        control.SyncOwnStops();
        control.SetValue(GradientStopsProperty, control._ownStops);
    }

    private static void OnSmoothInterpolationChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (GradientEditor)d;
        control.UpdateBar();
        control.RaiseGradientChanged();
    }

    private static void OnCaptionPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((GradientEditor)d).UpdateCaption();
    }

    private static void OnAngleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (GradientEditor)d;
        var value = (double)e.NewValue;

        if (double.IsNaN(value) || double.IsInfinity(value))
        {
            control.Angle = (double)e.OldValue;
            return;
        }

        var normalized = ((value % 360) + 360) % 360;
        if (normalized != value)
        {
            control.Angle = normalized;
            return;
        }

        control.UpdateCaption();
        control.RaiseGradientChanged();
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        DetachParts();

        _track = GetTemplateChild(PartTrack) as FrameworkElement;
        _checkerHost = GetTemplateChild(PartCheckerHost) as FrameworkElement;
        _checker = GetTemplateChild(PartChecker) as Path;
        _bar = GetTemplateChild(PartBar) as Rectangle;
        _handleCanvas = GetTemplateChild(PartHandleCanvas) as Canvas;
        _caption = GetTemplateChild(PartCaption) as TextBlock;

        _track?.SizeChanged += OnTrackSizeChanged;

        if (_bar != null)
        {
            _bar.Fill = _barBrush;
            _bar.PointerPressed += OnBarPointerPressed;
        }

        ApplyLayout();
        UpdateCaption();
        UpdateVisualState(false);
        SyncHandles();
        UpdateChecker();
        UpdateVisuals();
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new GradientEditorAutomationPeer(this);
    }

    protected override void OnKeyDown(KeyRoutedEventArgs e)
    {
        base.OnKeyDown(e);

        var stop = SelectedStop;
        if (e.Handled || !IsEnabled || stop == null || Stops == null)
        {
            return;
        }

        var ctrl = IsKeyDown(VirtualKey.Control);
        var shift = IsKeyDown(VirtualKey.Shift);

        switch (e.Key)
        {
            case VirtualKey.Delete:
            case VirtualKey.Back:
                RemoveStop(stop);
                e.Handled = true;
                break;
            case VirtualKey.Left:
            case VirtualKey.Right:
                {
                    var direction = e.Key == VirtualKey.Left ? -1 : 1;
                    if (FlowDirection == FlowDirection.RightToLeft)
                    {
                        direction = -direction;
                    }

                    if (ctrl)
                    {
                        SelectNeighbor(direction);
                    }
                    else
                    {
                        var baseStep = SnapStep > 0 ? SnapStep : 0.01;
                        stop.Offset += direction * (shift ? baseStep * 10 : baseStep);
                    }

                    e.Handled = true;
                    break;
                }
            case VirtualKey.Home:
                stop.Offset = 0;
                e.Handled = true;
                break;
            case VirtualKey.End:
                stop.Offset = 1;
                e.Handled = true;
                break;
        }
    }

    public GradientEditorStop? AddStop(double offset)
    {
        return AddStop(offset, SampleColor(offset));
    }

    public GradientEditorStop? AddStop(double offset, Color color)
    {
        var stops = Stops;
        if (stops == null || stops.Count >= MaxStops || double.IsNaN(offset))
        {
            return null;
        }

        var stop = new GradientEditorStop(offset, color);
        stops.Add(stop);
        SelectedStop = stop;
        return stop;
    }

    public bool RemoveStop(GradientEditorStop? stop)
    {
        var stops = Stops;
        if (stop == null || stops == null || stops.Count <= Math.Max(1, MinStops) || !stops.Contains(stop))
        {
            return false;
        }

        return stops.Remove(stop);
    }

    public bool RemoveSelectedStop()
    {
        return RemoveStop(SelectedStop);
    }

    public void Reverse()
    {
        var stops = Stops;
        if (stops == null)
        {
            return;
        }

        ApplyBatch(() =>
        {
            foreach (var stop in stops.ToList())
            {
                stop.Offset = 1 - stop.Offset;
            }
        });
    }

    public void DistributeEvenly()
    {
        var stops = Stops;
        if (stops == null || stops.Count < 2)
        {
            return;
        }

        var sorted = stops.OrderBy(s => s.Offset).ToList();
        ApplyBatch(() =>
        {
            for (var i = 0; i < sorted.Count; i++)
            {
                sorted[i].Offset = (double)i / (sorted.Count - 1);
            }
        });
    }

    public LinearGradientBrush CreateBrush()
    {
        var brush = new LinearGradientBrush();
        UpdateBrush(brush);
        return brush;
    }

    public void UpdateBrush(LinearGradientBrush brush)
    {
        var radians = Angle * Math.PI / 180;
        var dx = Math.Sin(radians);
        var dy = -Math.Cos(radians);
        var half = (Math.Abs(dx) + Math.Abs(dy)) / 2;

        FillBrush(brush, new Point(0.5 - dx * half, 0.5 - dy * half), new Point(0.5 + dx * half, 0.5 + dy * half));
    }

    public Color SampleColor(double offset)
    {
        var sorted = BuildSamples();
        if (sorted.Count == 0)
        {
            return new GradientEditorStop().Color;
        }

        if (offset <= sorted[0].Offset)
        {
            return sorted[0].Color;
        }

        if (offset >= sorted[^1].Offset)
        {
            return sorted[^1].Color;
        }

        for (var i = 0; i < sorted.Count - 1; i++)
        {
            var a = sorted[i];
            var b = sorted[i + 1];
            if (offset >= a.Offset && offset <= b.Offset)
            {
                var span = b.Offset - a.Offset;
                var t = span <= 0 ? 0 : (offset - a.Offset) / span;
                return Color.FromArgb(
                    Lerp(a.Color.A, b.Color.A, t),
                    Lerp(a.Color.R, b.Color.R, t),
                    Lerp(a.Color.G, b.Color.G, t),
                    Lerp(a.Color.B, b.Color.B, t));
            }
        }

        return sorted[^1].Color;
    }

    public void ShowColorPicker(GradientEditorStop? stop)
    {
        if (!IsEnabled || stop == null || !_handles.TryGetValue(stop, out var handle))
        {
            return;
        }

        if (_flyout == null || _picker == null)
        {
            _picker = new ColorPicker
            {
                IsAlphaEnabled = true,
                IsAlphaSliderVisible = true,
                IsAlphaTextInputVisible = true
            };
            _picker.ColorChanged += OnPickerColorChanged;

            _flyout = new Flyout { Content = _picker };
            _flyout.Closed += OnFlyoutClosed;
        }

        SelectedStop = stop;
        _pickerStop = null;
        _pickerSync = true;
        _picker.Color = stop.Color;
        _pickerSync = false;
        _pickerStop = stop;
        _flyout.ShowAt(handle);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _isLoaded = true;
        AttachStops();
        EnsureSelection();
        SyncHandles();
        UpdateBrush(_ownBrush);
        UpdateVisuals();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _isLoaded = false;
        EndDrag(false);
        _flyout?.Hide();
        DetachStops(Stops);
    }

    private void OnIsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (!IsEnabled)
        {
            EndDrag(false);
        }

        UpdateVisualState(true);
    }

    private void OnFlyoutClosed(object? sender, object e)
    {
        _pickerStop = null;
    }

    private void UpdateVisualState(bool useTransitions)
    {
        VisualStateManager.GoToState(this, IsEnabled ? "Normal" : "Disabled", useTransitions);
    }

    private void AttachStops()
    {
        var stops = Stops;
        if (stops == null)
        {
            return;
        }

        stops.CollectionChanged -= OnStopsCollectionChanged;
        stops.CollectionChanged += OnStopsCollectionChanged;

        foreach (var stop in stops)
        {
            if (_tracked.Add(stop))
            {
                stop.PropertyChanged += OnStopPropertyChanged;
            }
        }
    }

    private void DetachStops(ObservableCollection<GradientEditorStop>? stops)
    {
        stops?.CollectionChanged -= OnStopsCollectionChanged;

        foreach (var stop in _tracked)
        {
            stop.PropertyChanged -= OnStopPropertyChanged;
        }

        _tracked.Clear();
    }

    private void DetachParts()
    {
        _track?.SizeChanged -= OnTrackSizeChanged;
        _bar?.PointerPressed -= OnBarPointerPressed;

        foreach (var handle in _handles.Values)
        {
            UnhookHandle(handle);
        }

        _handles.Clear();
        _handleBrushes.Clear();
        _dragStop = null;
        _removePending = false;
    }

    private void ImportGradient(LinearGradientBrush source)
    {
        var dx = source.EndPoint.X - source.StartPoint.X;
        var dy = source.EndPoint.Y - source.StartPoint.Y;

        double? angle = null;
        if (dx != 0 || dy != 0)
        {
            angle = (Math.Atan2(dx, -dy) * 180 / Math.PI + 360) % 360;
        }

        ImportStops(source.GradientStops, angle);
    }

    private void ImportStops(IEnumerable<GradientStop> source, double? angle)
    {
        var imported = source
            .OrderBy(s => s.Offset)
            .Select(s => new GradientEditorStop(s.Offset, s.Color))
            .ToList();

        if (imported.Count == 0)
        {
            return;
        }

        ApplyBatch(() =>
        {
            if (Stops is { } existing)
            {
                existing.Clear();
                foreach (var stop in imported)
                {
                    existing.Add(stop);
                }
            }
            else
            {
                Stops = [.. imported];
            }

            if (angle is { } value)
            {
                Angle = value;
            }
        });
    }

    private void SyncOwnStops()
    {
        var sorted = Stops?.OrderBy(s => s.Offset).ToList() ?? [];

        if (_ownStops.Count != sorted.Count)
        {
            _ownStops.Clear();
            foreach (var stop in sorted)
            {
                _ownStops.Add(new GradientStop { Offset = stop.Offset, Color = stop.Color });
            }

            return;
        }

        for (var i = 0; i < sorted.Count; i++)
        {
            _ownStops[i].Offset = sorted[i].Offset;
            _ownStops[i].Color = sorted[i].Color;
        }
    }

    private void FillBrush(LinearGradientBrush brush, Point start, Point end)
    {
        brush.StartPoint = start;
        brush.EndPoint = end;

        var samples = BuildSamples();
        var target = brush.GradientStops;

        if (target.Count != samples.Count)
        {
            target.Clear();
            foreach (var sample in samples)
            {
                target.Add(new GradientStop { Color = sample.Color, Offset = sample.Offset });
            }

            return;
        }

        for (var i = 0; i < samples.Count; i++)
        {
            var gradientStop = target[i];
            gradientStop.Offset = samples[i].Offset;
            if (gradientStop.Color != samples[i].Color)
            {
                gradientStop.Color = samples[i].Color;
            }
        }
    }

    private List<(double Offset, Color Color)> BuildSamples()
    {
        var result = new List<(double Offset, Color Color)>();
        var stops = Stops;
        if (stops == null || stops.Count == 0)
        {
            return result;
        }

        var sorted = stops.OrderBy(s => s.Offset).ToList();
        if (!SmoothInterpolation || sorted.Count < 2)
        {
            foreach (var stop in sorted)
            {
                result.Add((stop.Offset, stop.Color));
            }

            return result;
        }

        var n = sorted.Count;
        var x = sorted.Select(s => s.Offset).ToArray();
        var channels = new double[4][];
        var tangents = new double[4][];

        for (var c = 0; c < 4; c++)
        {
            var channel = c;
            channels[c] = [.. sorted.Select(s => ChannelOf(s.Color, channel))];
            tangents[c] = ComputeTangents(x, channels[c]);
        }

        for (var i = 0; i < n; i++)
        {
            result.Add((x[i], sorted[i].Color));

            if (i == n - 1)
            {
                break;
            }

            var h = x[i + 1] - x[i];
            for (var k = 1; k < SmoothSteps; k++)
            {
                var t = (double)k / SmoothSteps;
                var t2 = t * t;
                var t3 = t2 * t;
                var h00 = 2 * t3 - 3 * t2 + 1;
                var h10 = t3 - 2 * t2 + t;
                var h01 = -2 * t3 + 3 * t2;
                var h11 = t3 - t2;

                var v = new byte[4];
                for (var c = 0; c < 4; c++)
                {
                    var value = h00 * channels[c][i] + h10 * h * tangents[c][i] + h01 * channels[c][i + 1] + h11 * h * tangents[c][i + 1];
                    v[c] = (byte)Math.Round(Math.Clamp(value, 0, 255));
                }

                result.Add((x[i] + t * h, Color.FromArgb(v[0], v[1], v[2], v[3])));
            }
        }

        return result;
    }

    private static double ChannelOf(Color color, int channel)
    {
        return channel switch
        {
            0 => color.A,
            1 => color.R,
            2 => color.G,
            _ => color.B
        };
    }

    private static double[] ComputeTangents(double[] x, double[] y)
    {
        var n = x.Length;
        var m = new double[n];
        var h = new double[n - 1];
        var d = new double[n - 1];

        for (var i = 0; i < n - 1; i++)
        {
            h[i] = x[i + 1] - x[i];
            d[i] = h[i] > 1e-9 ? (y[i + 1] - y[i]) / h[i] : 0;
        }

        m[0] = x[0] <= 1e-6 ? d[0] : 0;
        m[n - 1] = x[n - 1] >= 1 - 1e-6 ? d[n - 2] : 0;

        for (var i = 1; i < n - 1; i++)
        {
            if (d[i - 1] * d[i] <= 0)
            {
                m[i] = 0;
                continue;
            }

            var w1 = 2 * h[i] + h[i - 1];
            var w2 = h[i] + 2 * h[i - 1];
            m[i] = (w1 + w2) / (w1 / d[i - 1] + w2 / d[i]);
        }

        return m;
    }

    private static byte Lerp(byte from, byte to, double t)
    {
        return (byte)Math.Round(from + (to - from) * t);
    }

    private void OnTrackSizeChanged(object sender, SizeChangedEventArgs e)
    {
        UpdateChecker();
        PositionHandles();
    }

    private void OnStopsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        var stops = Stops;
        if (stops == null)
        {
            return;
        }

        var current = new HashSet<GradientEditorStop>(stops);
        var added = new List<GradientEditorStop>();
        var removed = new List<GradientEditorStop>();

        foreach (var stop in _tracked.Where(s => !current.Contains(s)).ToList())
        {
            stop.PropertyChanged -= OnStopPropertyChanged;
            _tracked.Remove(stop);
            removed.Add(stop);
        }

        foreach (var stop in stops)
        {
            if (_tracked.Add(stop))
            {
                stop.PropertyChanged += OnStopPropertyChanged;
                added.Add(stop);
            }
        }

        if (_pickerStop != null && !current.Contains(_pickerStop))
        {
            _flyout?.Hide();
        }

        EnsureSelection();

        if (_batch == 0)
        {
            SyncHandles();
            UpdateVisuals();
        }

        foreach (var stop in removed)
        {
            StopRemoved?.Invoke(this, new GradientStopEventArgs(stop));
        }

        foreach (var stop in added)
        {
            StopAdded?.Invoke(this, new GradientStopEventArgs(stop));
        }

        RaiseGradientChanged();
    }

    private void OnStopPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_batch > 0)
        {
            return;
        }

        if (sender is GradientEditorStop stop)
        {
            UpdateBar();
            if (_handles.TryGetValue(stop, out var handle))
            {
                if (e.PropertyName == nameof(GradientEditorStop.Offset))
                {
                    PositionHandle(stop, handle);
                }

                UpdateHandle(stop, handle);
            }
        }

        RaiseGradientChanged();
    }

    private void RaiseGradientChanged()
    {
        if (_batch > 0)
        {
            return;
        }

        UpdateBrush(_ownBrush);
        SyncOwnStops();
        GradientChanged?.Invoke(this, EventArgs.Empty);

        var command = GradientChangedCommand;
        if (command != null && command.CanExecute(_ownBrush))
        {
            command.Execute(_ownBrush);
        }
    }

    private void ApplyBatch(Action action)
    {
        _batch++;
        try
        {
            action();
        }
        finally
        {
            _batch--;
        }

        if (_batch == 0)
        {
            EnsureSelection();
            SyncHandles();
            UpdateVisuals();
            RaiseGradientChanged();
        }
    }

    private void EnsureSelection()
    {
        var stops = Stops;
        if (stops == null || stops.Count == 0)
        {
            if (SelectedStop != null)
            {
                SelectedStop = null;
            }

            return;
        }

        var current = SelectedStop;
        if (current != null && stops.Contains(current))
        {
            return;
        }

        var hint = current?.Offset ?? 0;
        SelectedStop = stops.OrderBy(s => Math.Abs(s.Offset - hint)).First();
    }

    private void SelectNeighbor(int direction)
    {
        var stops = Stops;
        var selected = SelectedStop;
        if (stops == null || selected == null)
        {
            return;
        }

        var sorted = stops.OrderBy(s => s.Offset).ToList();
        var index = sorted.IndexOf(selected);
        if (index < 0)
        {
            return;
        }

        SelectedStop = sorted[Math.Clamp(index + direction, 0, sorted.Count - 1)];
    }

    private void UpdateCaption()
    {
        if (_caption == null)
        {
            return;
        }

        _caption.Visibility = ShowCaption ? Visibility.Visible : Visibility.Collapsed;

        try
        {
            _caption.Text = string.Format(CultureInfo.CurrentCulture, CaptionFormat ?? string.Empty, Angle);
        }
        catch (FormatException)
        {
            _caption.Text = Angle.ToString("0.##", CultureInfo.CurrentCulture);
        }
    }

    private void RefreshLayout()
    {
        ApplyLayout();
        UpdateChecker();
        PositionHandles();
    }

    private void ApplyLayout()
    {
        var size = HandleSize;

        _track?.Margin = new Thickness(size / 2, 0, size / 2, 0);
        _handleCanvas?.Height = size;

        foreach (var handle in _handles.Values)
        {
            handle.Width = size;
            handle.Height = size;
        }
    }

    private void UpdateChecker()
    {
        if (_checker == null || _checkerHost == null || _track == null)
        {
            return;
        }

        var width = _track.ActualWidth;
        var height = _track.ActualHeight;

        if (width <= 0 || height <= 0)
        {
            _checker.Data = null;
            return;
        }

        var cells = new GeometryGroup();
        var rows = (int)Math.Ceiling(height / CheckerCell);
        var columns = (int)Math.Ceiling(width / CheckerCell);

        for (var row = 0; row < rows; row++)
        {
            for (var column = (row + 1) % 2; column < columns; column += 2)
            {
                cells.Children.Add(new RectangleGeometry
                {
                    Rect = new Rect(column * CheckerCell, row * CheckerCell, CheckerCell, CheckerCell)
                });
            }
        }

        _checker.Data = cells;

        var visual = ElementCompositionPreview.GetElementVisual(_checkerHost);
        var geometry = visual.Compositor.CreateRoundedRectangleGeometry();
        var radius = (float)Math.Max(0, Math.Min(BarCornerRadius, Math.Min(width, height) / 2));
        geometry.Size = new Vector2((float)width, (float)height);
        geometry.CornerRadius = new Vector2(radius, radius);
        visual.Clip = visual.Compositor.CreateGeometricClip(geometry);
    }

    private void SyncHandles()
    {
        if (_handleCanvas == null)
        {
            return;
        }

        var stops = Stops;

        foreach (var stale in _handles.Keys.Where(s => stops == null || !stops.Contains(s)).ToList())
        {
            var handle = _handles[stale];
            UnhookHandle(handle);
            _handleCanvas.Children.Remove(handle);
            _handles.Remove(stale);
            _handleBrushes.Remove(stale);

            if (ReferenceEquals(_dragStop, stale))
            {
                _dragStop = null;
                _removePending = false;
            }
        }

        if (stops == null)
        {
            return;
        }

        foreach (var stop in stops)
        {
            if (!_handles.ContainsKey(stop))
            {
                var handle = CreateHandle(stop);
                _handles[stop] = handle;
                _handleCanvas.Children.Add(handle);
            }
        }
    }

    private GradientEditorHandle CreateHandle(GradientEditorStop stop)
    {
        var handle = new GradientEditorHandle
        {
            Stop = stop,
            Width = HandleSize,
            Height = HandleSize
        };

        if (HandleStyle != null)
        {
            handle.Style = HandleStyle;
        }

        Canvas.SetTop(handle, 0);

        handle.PointerPressed += OnHandlePointerPressed;
        handle.PointerMoved += OnHandlePointerMoved;
        handle.PointerReleased += OnHandlePointerReleased;
        handle.PointerCaptureLost += OnHandlePointerCaptureLost;
        handle.DoubleTapped += OnHandleDoubleTapped;
        return handle;
    }

    private void UnhookHandle(GradientEditorHandle handle)
    {
        handle.PointerPressed -= OnHandlePointerPressed;
        handle.PointerMoved -= OnHandlePointerMoved;
        handle.PointerReleased -= OnHandlePointerReleased;
        handle.PointerCaptureLost -= OnHandlePointerCaptureLost;
        handle.DoubleTapped -= OnHandleDoubleTapped;
    }

    private void UpdateVisuals()
    {
        UpdateBar();

        foreach (var pair in _handles)
        {
            PositionHandle(pair.Key, pair.Value);
            UpdateHandle(pair.Key, pair.Value);
        }
    }

    private void UpdateBar()
    {
        FillBrush(_barBrush, new Point(0, 0.5), new Point(1, 0.5));
    }

    private void PositionHandles()
    {
        foreach (var pair in _handles)
        {
            PositionHandle(pair.Key, pair.Value);
        }
    }

    private void PositionHandle(GradientEditorStop stop, GradientEditorHandle handle)
    {
        Canvas.SetLeft(handle, stop.Offset * TrackWidth);
    }

    private void RefreshHandle(GradientEditorStop? stop)
    {
        if (stop != null && _handles.TryGetValue(stop, out var handle))
        {
            UpdateHandle(stop, handle);
        }
    }

    private void UpdateHandle(GradientEditorStop stop, GradientEditorHandle handle)
    {
        var selected = ReferenceEquals(stop, SelectedStop);
        var dragging = ReferenceEquals(stop, _dragStop);

        handle.IsSelected = selected;
        handle.IsDragging = dragging;
        handle.IsRemoving = dragging && _removePending;
        Canvas.SetZIndex(handle, selected ? 1 : 0);

        if (ColorizeHandles)
        {
            if (!_handleBrushes.TryGetValue(stop, out var brush))
            {
                brush = new SolidColorBrush(stop.Color);
                _handleBrushes[stop] = brush;
            }
            else if (brush.Color != stop.Color)
            {
                brush.Color = stop.Color;
            }

            handle.Background = brush;
        }
        else
        {
            handle.ClearValue(Control.BackgroundProperty);
        }

        AutomationProperties.SetName(handle, Strings.GradientEditor_StopFormat.GetLocalized(stop.Offset));
    }

    private double OffsetFromX(double x)
    {
        var width = TrackWidth;
        return width <= 0 ? 0 : Math.Clamp(x / width, 0, 1);
    }

    private double ApplySnap(double offset)
    {
        if (SnapStep <= 0 || IsKeyDown(VirtualKey.Shift))
        {
            return offset;
        }

        return Math.Clamp(Math.Round(offset / SnapStep) * SnapStep, 0, 1);
    }

    private static bool IsKeyDown(VirtualKey key)
    {
        return InputKeyboardSource.GetKeyStateForCurrentThread(key).HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down);
    }

    private void BeginDrag(GradientEditorStop stop, PointerRoutedEventArgs e, bool isNew)
    {
        if (_track == null)
        {
            return;
        }

        var position = e.GetCurrentPoint(_track).Position;

        _dragStop = stop;
        _dragStartOffset = stop.Offset;
        _removePending = false;
        _dragMoved = false;
        _dragIsNew = isNew;
        _pressX = position.X;
        _pressY = position.Y;

        if (_handles.TryGetValue(stop, out var handle))
        {
            handle.CapturePointer(e.Pointer);
            UpdateHandle(stop, handle);
        }

        StopDragStarted?.Invoke(this, new GradientStopEventArgs(stop));
    }

    private void EndDrag(bool commit)
    {
        var stop = _dragStop;
        if (stop == null)
        {
            return;
        }

        _dragStop = null;
        var remove = commit && _removePending;
        var click = commit && !_dragMoved && !_dragIsNew && !remove;
        _removePending = false;

        var removed = remove && RemoveStop(stop);
        if (!removed)
        {
            RefreshHandle(stop);
        }

        StopDragCompleted?.Invoke(this, new StopDragEventArgs(stop, _dragStartOffset, stop.Offset, removed));

        if (click && ShowColorPickerOnClick)
        {
            DispatcherQueue.TryEnqueue(() => ShowColorPicker(stop));
        }
    }

    private void OnPickerColorChanged(ColorPicker sender, ColorChangedEventArgs args)
    {
        if (!_pickerSync && _pickerStop != null)
        {
            _pickerStop.Color = args.NewColor;
        }
    }

    private void OnBarPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        Focus(FocusState.Pointer);
        e.Handled = true;

        if (!IsEnabled || !IsAddStopsEnabled || _track == null || !e.GetCurrentPoint(_track).Properties.IsLeftButtonPressed)
        {
            return;
        }

        var offset = OffsetFromX(e.GetCurrentPoint(_track).Position.X);
        var stop = AddStop(ApplySnap(offset));
        if (stop != null)
        {
            BeginDrag(stop, e, true);
        }
    }

    private void OnHandlePointerPressed(object sender, PointerRoutedEventArgs e)
    {
        var handle = (GradientEditorHandle)sender;
        var stop = handle.Stop;
        Focus(FocusState.Pointer);
        e.Handled = true;

        if (!IsEnabled || _track == null || stop == null)
        {
            return;
        }

        var properties = e.GetCurrentPoint(handle).Properties;
        if (properties.IsRightButtonPressed)
        {
            RemoveStop(stop);
            return;
        }

        if (!properties.IsLeftButtonPressed)
        {
            return;
        }

        SelectedStop = stop;
        BeginDrag(stop, e, false);
    }

    private void OnHandlePointerMoved(object sender, PointerRoutedEventArgs e)
    {
        var handle = (GradientEditorHandle)sender;
        var stop = _dragStop;
        if (stop == null || _track == null || _handleCanvas == null || !ReferenceEquals(handle.Stop, stop))
        {
            return;
        }

        var position = e.GetCurrentPoint(_track).Position;

        if (!_dragMoved && (Math.Abs(position.X - _pressX) > DragThreshold || Math.Abs(position.Y - _pressY) > DragThreshold))
        {
            _dragMoved = true;
        }

        var bottom = _track.ActualHeight + _handleCanvas.Margin.Top + _handleCanvas.ActualHeight;
        var canRemove = Stops != null && Stops.Count > Math.Max(1, MinStops);
        var away = canRemove && (position.Y > bottom + RemoveDragDistance || position.Y < -RemoveDragDistance);

        if (away != _removePending)
        {
            _removePending = away;
            RefreshHandle(stop);
        }

        if (!away && _dragMoved)
        {
            stop.Offset = ApplySnap(OffsetFromX(position.X));
        }
    }

    private void OnHandlePointerReleased(object sender, PointerRoutedEventArgs e)
    {
        EndDrag(true);
        ((GradientEditorHandle)sender).ReleasePointerCapture(e.Pointer);
    }

    private void OnHandlePointerCaptureLost(object sender, PointerRoutedEventArgs e)
    {
        EndDrag(false);
    }

    private void OnHandleDoubleTapped(object sender, DoubleTappedRoutedEventArgs e)
    {
        e.Handled = true;

        var stop = ((GradientEditorHandle)sender).Stop;
        if (stop == null)
        {
            return;
        }

        SelectedStop = stop;
        StopInvoked?.Invoke(this, new GradientStopEventArgs(stop));
    }
}
