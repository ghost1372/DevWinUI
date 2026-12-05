using Microsoft.UI.Dispatching;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.WindowsAndMessaging;

namespace DevWinUI;

public sealed partial class PointerOverlay : Control
{
    private const double PointerIntervalMilliseconds = 8;

    private DispatcherQueueTimer? _pointerTimer;
    private PointerOverlayHost? _host;
    private HWND _windowHandle;
    private double _scale = 1;

    public PointerOverlay()
    {
        DefaultStyleKey = typeof(PointerOverlay);
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        ActualThemeChanged += OnActualThemeChanged;
    }

    public bool IsOpen
    {
        get { return (bool)GetValue(IsOpenProperty); }
        set { SetValue(IsOpenProperty, value); }
    }

    public static readonly DependencyProperty IsOpenProperty =
        DependencyProperty.Register(nameof(IsOpen), typeof(bool), typeof(PointerOverlay), new PropertyMetadata(false, OnTrackingChanged));

    public PointerOverlayTrackingScope TrackingScope
    {
        get { return (PointerOverlayTrackingScope)GetValue(TrackingScopeProperty); }
        set { SetValue(TrackingScopeProperty, value); }
    }

    public static readonly DependencyProperty TrackingScopeProperty =
        DependencyProperty.Register(nameof(TrackingScope), typeof(PointerOverlayTrackingScope), typeof(PointerOverlay), new PropertyMetadata(PointerOverlayTrackingScope.App, OnTrackingChanged));

    public PointerOverlayShape CutoutShape
    {
        get { return (PointerOverlayShape)GetValue(CutoutShapeProperty); }
        set { SetValue(CutoutShapeProperty, value); }
    }

    public static readonly DependencyProperty CutoutShapeProperty =
        DependencyProperty.Register(nameof(CutoutShape), typeof(PointerOverlayShape), typeof(PointerOverlay), new PropertyMetadata(PointerOverlayShape.Circle, OnCutoutChanged));

    public Size CutoutSize
    {
        get { return (Size)GetValue(CutoutSizeProperty); }
        set { SetValue(CutoutSizeProperty, value); }
    }

    public static readonly DependencyProperty CutoutSizeProperty =
        DependencyProperty.Register(nameof(CutoutSize), typeof(Size), typeof(PointerOverlay), new PropertyMetadata(new Size(200, 200), OnCutoutChanged));

    public double CutoutCornerRadius
    {
        get { return (double)GetValue(CutoutCornerRadiusProperty); }
        set { SetValue(CutoutCornerRadiusProperty, value); }
    }

    public static readonly DependencyProperty CutoutCornerRadiusProperty =
        DependencyProperty.Register(nameof(CutoutCornerRadius), typeof(double), typeof(PointerOverlay), new PropertyMetadata(8d, OnCutoutChanged));

    public Brush? OverlayBrush
    {
        get { return (Brush?)GetValue(OverlayBrushProperty); }
        set { SetValue(OverlayBrushProperty, value); }
    }

    public static readonly DependencyProperty OverlayBrushProperty =
        DependencyProperty.Register(nameof(OverlayBrush), typeof(Brush), typeof(PointerOverlay), new PropertyMetadata(null, OnCutoutChanged));

    public Brush? OutlineBrush
    {
        get { return (Brush?)GetValue(OutlineBrushProperty); }
        set { SetValue(OutlineBrushProperty, value); }
    }

    public static readonly DependencyProperty OutlineBrushProperty =
        DependencyProperty.Register(nameof(OutlineBrush), typeof(Brush), typeof(PointerOverlay), new PropertyMetadata(null, OnCutoutChanged));

    public double OutlineThickness
    {
        get { return (double)GetValue(OutlineThicknessProperty); }
        set { SetValue(OutlineThicknessProperty, value); }
    }

    public static readonly DependencyProperty OutlineThicknessProperty =
        DependencyProperty.Register(nameof(OutlineThickness), typeof(double), typeof(PointerOverlay), new PropertyMetadata(2d, OnCutoutChanged));

    private static void OnTrackingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((PointerOverlay)d).Attach();
    }

    private static void OnCutoutChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (PointerOverlay)d;
        control.UpdateHost();
        control.TrackPointer();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Attach();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        Detach();
        DisposeHost();
    }

    private void OnActualThemeChanged(FrameworkElement sender, object args)
    {
        DispatcherQueue.TryEnqueue(UpdateHost);
    }

    private void OnPointerTimerTick(DispatcherQueueTimer sender, object args)
    {
        TrackPointer();
    }

    private void Attach()
    {
        Detach();

        if (!IsOpen || !IsLoaded)
        {
            return;
        }

        var appWindow = GetWindowHandle();
        var owner = TrackingScope == PointerOverlayTrackingScope.App ? appWindow : default;

        if (TrackingScope == PointerOverlayTrackingScope.App && appWindow.IsNull)
        {
            return;
        }

        if (_host != null && _host.Owner != owner)
        {
            DisposeHost();
        }

        _host ??= new PointerOverlayHost(DispatcherQueue, owner);

        UpdateHost();
        TrackPointer();
        _host.Show();

        _pointerTimer = DispatcherQueue.CreateTimer();
        _pointerTimer.Interval = TimeSpan.FromMilliseconds(PointerIntervalMilliseconds);
        _pointerTimer.Tick += OnPointerTimerTick;
        _pointerTimer.Start();
    }

    private void Detach()
    {
        if (_pointerTimer != null)
        {
            _pointerTimer.Stop();
            _pointerTimer.Tick -= OnPointerTimerTick;
            _pointerTimer = null;
        }

        _host?.Hide();
    }

    private void DisposeHost()
    {
        _host?.Dispose();
        _host = null;
    }

    private unsafe void TrackPointer()
    {
        if (_host == null || !IsOpen || XamlRoot == null)
        {
            return;
        }

        if (XamlRoot.RasterizationScale != _scale)
        {
            UpdateHost();
        }

        System.Drawing.Point cursor;

        if (!PInvoke.GetCursorPos(&cursor) || !TryGetBounds(out var bounds))
        {
            return;
        }

        var isInside = cursor.X >= bounds.left && cursor.X < bounds.right && cursor.Y >= bounds.top && cursor.Y < bounds.bottom;

        _host.Update(bounds, cursor, TrackingScope == PointerOverlayTrackingScope.Screen || isInside);
    }

    private unsafe bool TryGetBounds(out RECT bounds)
    {
        bounds = default;

        if (TrackingScope == PointerOverlayTrackingScope.Screen)
        {
            bounds.left = PInvoke.GetSystemMetrics(SYSTEM_METRICS_INDEX.SM_XVIRTUALSCREEN);
            bounds.top = PInvoke.GetSystemMetrics(SYSTEM_METRICS_INDEX.SM_YVIRTUALSCREEN);
            bounds.right = bounds.left + PInvoke.GetSystemMetrics(SYSTEM_METRICS_INDEX.SM_CXVIRTUALSCREEN);
            bounds.bottom = bounds.top + PInvoke.GetSystemMetrics(SYSTEM_METRICS_INDEX.SM_CYVIRTUALSCREEN);
            return true;
        }

        var handle = GetWindowHandle();
        System.Drawing.Point origin = default;
        RECT client;

        if (handle.IsNull || !PInvoke.GetClientRect(handle, &client) || !PInvoke.ClientToScreen(handle, &origin))
        {
            return false;
        }

        Rect element;

        try
        {
            element = TransformToVisual(null).TransformBounds(new Rect(0, 0, ActualWidth, ActualHeight));
        }
        catch (ArgumentException)
        {
            return false;
        }

        var scale = XamlRoot.RasterizationScale;

        bounds.left = origin.X + Math.Max(0, (int)Math.Round(element.Left * scale));
        bounds.top = origin.Y + Math.Max(0, (int)Math.Round(element.Top * scale));
        bounds.right = origin.X + Math.Min(client.right, (int)Math.Round(element.Right * scale));
        bounds.bottom = origin.Y + Math.Min(client.bottom, (int)Math.Round(element.Bottom * scale));

        return bounds.right > bounds.left && bounds.bottom > bounds.top;
    }

    private HWND GetWindowHandle()
    {
        var environment = XamlRoot?.ContentIslandEnvironment;

        if (environment != null)
        {
            _windowHandle = (HWND)Win32Interop.GetWindowFromWindowId(environment.AppWindowId);
        }

        return _windowHandle;
    }

    private void UpdateHost()
    {
        if (_host == null)
        {
            return;
        }

        _scale = XamlRoot?.RasterizationScale ?? 1;

        _host.Configure(
            OverlayBrush,
            OutlineBrush,
            new PointerOverlayGeometry(
                CutoutShape,
                CutoutSize.Width * _scale,
                CutoutSize.Height * _scale,
                CutoutCornerRadius * _scale,
                OutlineThickness * _scale));
    }
}
