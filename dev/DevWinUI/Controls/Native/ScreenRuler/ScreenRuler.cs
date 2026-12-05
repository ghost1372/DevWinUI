using System;
using System.Runtime.InteropServices;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Shapes;
using Windows.ApplicationModel.DataTransfer;
using Windows.Foundation;
using Windows.Graphics;
using Windows.Win32;

namespace DevWinUI;

[TemplatePart(Name = "PART_Surface", Type = typeof(ScreenRulerSurface))]
[TemplatePart(Name = "PART_Image", Type = typeof(Image))]
[TemplatePart(Name = "PART_BoundsBorder", Type = typeof(Border))]
[TemplatePart(Name = "PART_HorizontalLine", Type = typeof(Rectangle))]
[TemplatePart(Name = "PART_HorizontalStartCap", Type = typeof(Rectangle))]
[TemplatePart(Name = "PART_HorizontalEndCap", Type = typeof(Rectangle))]
[TemplatePart(Name = "PART_VerticalLine", Type = typeof(Rectangle))]
[TemplatePart(Name = "PART_VerticalStartCap", Type = typeof(Rectangle))]
[TemplatePart(Name = "PART_VerticalEndCap", Type = typeof(Rectangle))]
[TemplatePart(Name = "PART_Tooltip", Type = typeof(Border))]
[TemplatePart(Name = "PART_PrimaryText", Type = typeof(TextBlock))]
[TemplatePart(Name = "PART_SecondaryText", Type = typeof(TextBlock))]
[TemplatePart(Name = "PART_UnitText", Type = typeof(TextBlock))]
[TemplatePart(Name = "PART_BoundsButton", Type = typeof(ToggleButton))]
[TemplatePart(Name = "PART_SpacingButton", Type = typeof(ToggleButton))]
[TemplatePart(Name = "PART_HorizontalSpacingButton", Type = typeof(ToggleButton))]
[TemplatePart(Name = "PART_VerticalSpacingButton", Type = typeof(ToggleButton))]
[TemplatePart(Name = "PART_CloseButton", Type = typeof(Button))]
[TemplateVisualState(Name = "Idle", GroupName = "MeasureStates")]
[TemplateVisualState(Name = "Hovering", GroupName = "MeasureStates")]
[TemplateVisualState(Name = "Dragging", GroupName = "MeasureStates")]
[TemplateVisualState(Name = "Captured", GroupName = "MeasureStates")]
[TemplateVisualState(Name = "NoneMode", GroupName = "ModeStates")]
[TemplateVisualState(Name = "BoundsMode", GroupName = "ModeStates")]
[TemplateVisualState(Name = "SpacingMode", GroupName = "ModeStates")]
[TemplateVisualState(Name = "HorizontalSpacingMode", GroupName = "ModeStates")]
[TemplateVisualState(Name = "VerticalSpacingMode", GroupName = "ModeStates")]
[TemplateVisualState(Name = "ToolbarVisible", GroupName = "ToolbarStates")]
[TemplateVisualState(Name = "ToolbarHidden", GroupName = "ToolbarStates")]
public partial class ScreenRuler : Control
{
    private const double CapLength = 9d;
    private const double TooltipOffset = 16d;
    private const double TooltipInset = 8d;
    private const int CaptureFlashDuration = 350;

    private readonly ScreenRulerSnapshot? _snapshot;
    private readonly bool _isPrimary = true;

    private ScreenRulerSession? _session;
    private ScreenRulerSurface? _surface;
    private Image? _image;
    private Border? _boundsBorder;
    private Rectangle? _horizontalLine;
    private Rectangle? _horizontalStartCap;
    private Rectangle? _horizontalEndCap;
    private Rectangle? _verticalLine;
    private Rectangle? _verticalStartCap;
    private Rectangle? _verticalEndCap;
    private Border? _tooltip;
    private TextBlock? _primaryText;
    private TextBlock? _secondaryText;
    private TextBlock? _unitText;
    private ToggleButton? _boundsButton;
    private ToggleButton? _spacingButton;
    private ToggleButton? _horizontalSpacingButton;
    private ToggleButton? _verticalSpacingButton;
    private Button? _closeButton;
    private DispatcherQueueTimer? _captureTimer;
    private DispatcherQueueTimer? _liveTimer;
    private PointInt32 _pointer;
    private PointInt32 _dragOrigin;
    private RectInt32 _bounds;
    private bool _hasPointer;
    private bool _isDragging;
    private bool _isCaptured;
    private bool _isClosing;
    private bool _isPointerInitialized;
    private string _measuredSize = string.Empty;

    public ScreenRuler()
    {
        Root = this;
        DefaultStyleKey = typeof(ScreenRuler);
        AddHandler(KeyDownEvent, new KeyEventHandler(OnRulerKeyDown), true);
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    internal ScreenRuler(ScreenRuler owner, ScreenRulerSnapshot snapshot, bool isPrimary) : this()
    {
        Root = owner;
        _snapshot = snapshot;
        _isPrimary = isPrimary;

        Mode = owner.Mode;
        Unit = owner.Unit;
        Tolerance = owner.Tolerance;
        IsContinuousCapture = owner.IsContinuousCapture;
        CopyToClipboard = owner.CopyToClipboard;
        CopyPosition = owner.CopyPosition;
        IsToolbarVisible = owner.IsToolbarVisible;
        LiveCaptureInterval = owner.LiveCaptureInterval;
        ApplyShared(LineBrushProperty, owner.LineBrush);
        ApplyShared(BoundsFillBrushProperty, owner.BoundsFillBrush);
    }

    public event EventHandler? Started;

    public event EventHandler? Stopped;

    public event EventHandler? MeasurementChanged;

    public event EventHandler? MeasurementCompleted;

    public event EventHandler<string>? Copied;

    public bool IsRunning
    {
        get { return _session != null; }
    }

    internal bool IsCaptureExcluded { get; set; }

    private ScreenRuler Root { get; }

    public void Start()
    {
        if (_session != null)
        {
            return;
        }

        var session = new ScreenRulerSession(this);
        session.Start();
        _session = session;

        Started?.Invoke(this, EventArgs.Empty);
    }

    public void Stop()
    {
        var session = _session;

        if (session == null)
        {
            return;
        }

        _session = null;
        session.Close();

        Stopped?.Invoke(this, EventArgs.Empty);
    }

    internal void ApplyShared(DependencyProperty property, object? value)
    {
        if (value == null)
        {
            ClearValue(property);
        }
        else
        {
            SetValue(property, value);
        }
    }

    protected override void OnApplyTemplate()
    {
        DetachParts();
        base.OnApplyTemplate();

        _surface = GetTemplateChild("PART_Surface") as ScreenRulerSurface;
        _image = GetTemplateChild("PART_Image") as Image;
        _boundsBorder = GetTemplateChild("PART_BoundsBorder") as Border;
        _horizontalLine = GetTemplateChild("PART_HorizontalLine") as Rectangle;
        _horizontalStartCap = GetTemplateChild("PART_HorizontalStartCap") as Rectangle;
        _horizontalEndCap = GetTemplateChild("PART_HorizontalEndCap") as Rectangle;
        _verticalLine = GetTemplateChild("PART_VerticalLine") as Rectangle;
        _verticalStartCap = GetTemplateChild("PART_VerticalStartCap") as Rectangle;
        _verticalEndCap = GetTemplateChild("PART_VerticalEndCap") as Rectangle;
        _tooltip = GetTemplateChild("PART_Tooltip") as Border;
        _primaryText = GetTemplateChild("PART_PrimaryText") as TextBlock;
        _secondaryText = GetTemplateChild("PART_SecondaryText") as TextBlock;
        _unitText = GetTemplateChild("PART_UnitText") as TextBlock;
        _boundsButton = GetTemplateChild("PART_BoundsButton") as ToggleButton;
        _spacingButton = GetTemplateChild("PART_SpacingButton") as ToggleButton;
        _horizontalSpacingButton = GetTemplateChild("PART_HorizontalSpacingButton") as ToggleButton;
        _verticalSpacingButton = GetTemplateChild("PART_VerticalSpacingButton") as ToggleButton;
        _closeButton = GetTemplateChild("PART_CloseButton") as Button;

        AttachParts();
        UpdateSnapshot();
        UpdateModeState();
        UpdateToolbar();
        UpdateToolbarState();
        UpdateCursor();
        Refresh();
    }

    private void AttachParts()
    {
        if (_surface != null)
        {
            _surface.PointerEntered += OnSurfacePointerMoved;
            _surface.PointerMoved += OnSurfacePointerMoved;
            _surface.PointerExited += OnSurfacePointerExited;
            _surface.PointerPressed += OnSurfacePointerPressed;
            _surface.PointerReleased += OnSurfacePointerReleased;
            _surface.PointerCaptureLost += OnSurfacePointerCaptureLost;
            _surface.SizeChanged += OnSurfaceSizeChanged;
        }

        _boundsButton?.Click += OnToolbarButtonClick;
        _spacingButton?.Click += OnToolbarButtonClick;
        _horizontalSpacingButton?.Click += OnToolbarButtonClick;
        _verticalSpacingButton?.Click += OnToolbarButtonClick;
        _closeButton?.Click += OnCloseButtonClick;
    }

    private void DetachParts()
    {
        if (_surface != null)
        {
            _surface.PointerEntered -= OnSurfacePointerMoved;
            _surface.PointerMoved -= OnSurfacePointerMoved;
            _surface.PointerExited -= OnSurfacePointerExited;
            _surface.PointerPressed -= OnSurfacePointerPressed;
            _surface.PointerReleased -= OnSurfacePointerReleased;
            _surface.PointerCaptureLost -= OnSurfacePointerCaptureLost;
            _surface.SizeChanged -= OnSurfaceSizeChanged;
        }

        _boundsButton?.Click -= OnToolbarButtonClick;
        _spacingButton?.Click -= OnToolbarButtonClick;
        _horizontalSpacingButton?.Click -= OnToolbarButtonClick;
        _verticalSpacingButton?.Click -= OnToolbarButtonClick;
        _closeButton?.Click -= OnCloseButtonClick;
    }

    private static void OnSharedPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((ScreenRuler)d).Synchronize(e);
    }

    private static void OnModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ruler = (ScreenRuler)d;
        ruler.Synchronize(e);
        ruler.OnModeChanged();
    }

    private static void OnUnitChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ruler = (ScreenRuler)d;
        ruler.Synchronize(e);
        ruler.Refresh();
    }

    private static void OnLiveCaptureIntervalChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ruler = (ScreenRuler)d;
        ruler.Synchronize(e);
        ruler.UpdateLiveTimer();
    }

    private static void OnIsToolbarVisibleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var ruler = (ScreenRuler)d;
        ruler.Synchronize(e);
        ruler.UpdateToolbarState();
    }

    private void Synchronize(DependencyPropertyChangedEventArgs e)
    {
        _session?.Apply(e.Property, e.NewValue);
    }

    private void OnModeChanged()
    {
        _isDragging = false;
        CancelCapture();
        _surface?.ReleasePointerCaptures();
        UpdateModeState();
        UpdateToolbar();
        UpdateCursor();
        Refresh();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Focus(FocusState.Programmatic);
        TryInitializePointer();
        UpdateLiveTimer();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        CancelCapture();
        _liveTimer?.Stop();
    }

    private void UpdateLiveTimer()
    {
        if (_snapshot == null || !IsCaptureExcluded || !IsLoaded || _isClosing || LiveCaptureInterval <= TimeSpan.Zero)
        {
            _liveTimer?.Stop();
            return;
        }

        if (_liveTimer == null)
        {
            _liveTimer = DispatcherQueue.CreateTimer();
            _liveTimer.IsRepeating = true;
            _liveTimer.Tick += OnLiveTimerTick;
        }

        _liveTimer.Interval = LiveCaptureInterval;
        _liveTimer.Start();
    }

    private void OnLiveTimerTick(DispatcherQueueTimer sender, object args)
    {
        if (_snapshot != null && !_isClosing && _snapshot.Update())
        {
            Refresh();
        }
    }

    private void OnSurfaceSizeChanged(object sender, SizeChangedEventArgs e)
    {
        TryInitializePointer();
        Refresh();
    }

    private unsafe void TryInitializePointer()
    {
        if (_isPointerInitialized || _snapshot == null || _surface == null || _surface.ActualWidth <= 0)
        {
            return;
        }

        _isPointerInitialized = true;

        System.Drawing.Point cursor;

        if (!PInvoke.GetCursorPos(&cursor))
        {
            return;
        }

        var x = cursor.X - _snapshot.Bounds.X;
        var y = cursor.Y - _snapshot.Bounds.Y;

        if (x < 0 || y < 0 || x >= _snapshot.PixelWidth || y >= _snapshot.PixelHeight)
        {
            return;
        }

        _pointer = new PointInt32(x, y);
        _hasPointer = true;
        Refresh();
    }

    private void OnSurfacePointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (_snapshot == null || _surface == null || _surface.ActualWidth <= 0)
        {
            return;
        }

        _hasPointer = true;
        _pointer = ToPixel(_snapshot, _surface, e.GetCurrentPoint(_surface).Position);
        Refresh();
    }

    private void OnSurfacePointerExited(object sender, PointerRoutedEventArgs e)
    {
        if (_isDragging)
        {
            return;
        }

        _hasPointer = false;
        Refresh();
    }

    private void OnSurfacePointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (_snapshot == null || _surface == null || _surface.ActualWidth <= 0)
        {
            return;
        }

        var point = e.GetCurrentPoint(_surface);

        if (point.Properties.IsRightButtonPressed)
        {
            RequestClose();
            e.Handled = true;
            return;
        }

        if (Mode == ScreenRulerMode.None || !point.Properties.IsLeftButtonPressed)
        {
            return;
        }

        _hasPointer = true;
        _pointer = ToPixel(_snapshot, _surface, point.Position);

        if (Mode == ScreenRulerMode.Bounds)
        {
            CancelCapture();
            _isDragging = true;
            _dragOrigin = _pointer;
            _bounds = GetDragBounds();
            _surface.CapturePointer(e.Pointer);
        }
        else
        {
            Complete(_snapshot, Mode, GetSpacingBounds(ScreenRulerEdgeDetector.Detect(_snapshot, _pointer.X, _pointer.Y, Tolerance)));
        }

        Refresh();
        e.Handled = true;
    }

    private void OnSurfacePointerReleased(object sender, PointerRoutedEventArgs e)
    {
        if (!_isDragging || _snapshot == null || _surface == null)
        {
            return;
        }

        _pointer = ToPixel(_snapshot, _surface, e.GetCurrentPoint(_surface).Position);
        _bounds = GetDragBounds();
        _isDragging = false;
        _surface.ReleasePointerCapture(e.Pointer);

        Complete(_snapshot, ScreenRulerMode.Bounds, _bounds);
        Refresh();
        e.Handled = true;
    }

    private void OnSurfacePointerCaptureLost(object sender, PointerRoutedEventArgs e)
    {
        if (!_isDragging)
        {
            return;
        }

        _isDragging = false;
        Refresh();
    }

    private void OnToolbarButtonClick(object sender, RoutedEventArgs e)
    {
        var selected = ScreenRulerMode.None;

        if (ReferenceEquals(sender, _boundsButton))
        {
            selected = ScreenRulerMode.Bounds;
        }
        else if (ReferenceEquals(sender, _spacingButton))
        {
            selected = ScreenRulerMode.Spacing;
        }
        else if (ReferenceEquals(sender, _horizontalSpacingButton))
        {
            selected = ScreenRulerMode.HorizontalSpacing;
        }
        else if (ReferenceEquals(sender, _verticalSpacingButton))
        {
            selected = ScreenRulerMode.VerticalSpacing;
        }

        Root.Mode = Mode == selected ? ScreenRulerMode.None : selected;

        Focus(FocusState.Programmatic);
    }

    private void OnCloseButtonClick(object sender, RoutedEventArgs e)
    {
        RequestClose();
    }

    private void OnRulerKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == Windows.System.VirtualKey.Escape)
        {
            RequestClose();
            e.Handled = true;
        }
        else if (e.Key == Windows.System.VirtualKey.T)
        {
            Root.IsToolbarVisible = !Root.IsToolbarVisible;
            e.Handled = true;
        }
    }

    private void Complete(ScreenRulerSnapshot snapshot, ScreenRulerMode mode, RectInt32 bounds)
    {
        var root = Root;

        Publish(snapshot, mode, bounds);

        if (CopyToClipboard || CopyPosition)
        {
            var text = GetClipboardText();

            if (CopyText(text))
            {
                root.Copied?.Invoke(root, text);
            }
        }

        root.MeasurementCompleted?.Invoke(root, EventArgs.Empty);

        if (IsContinuousCapture)
        {
            StartCaptureFlash();
        }
        else
        {
            RequestClose();
        }
    }

    private void RequestClose()
    {
        _isClosing = true;
        CancelCapture();
        _liveTimer?.Stop();
        Root.Stop();
    }

    private static bool CopyText(string text)
    {
        try
        {
            var package = new DataPackage();
            package.SetText(text);
            Clipboard.SetContent(package);
            Clipboard.Flush();
            return true;
        }
        catch (COMException)
        {
            return false;
        }
    }

    private void StartCaptureFlash()
    {
        _isCaptured = true;

        if (_captureTimer == null)
        {
            _captureTimer = DispatcherQueue.CreateTimer();
            _captureTimer.Interval = TimeSpan.FromMilliseconds(CaptureFlashDuration);
            _captureTimer.IsRepeating = false;
            _captureTimer.Tick += OnCaptureTimerTick;
        }

        _captureTimer.Stop();
        _captureTimer.Start();
    }

    private void OnCaptureTimerTick(DispatcherQueueTimer sender, object args)
    {
        _isCaptured = false;
        Refresh();
    }

    private void CancelCapture()
    {
        _isCaptured = false;
        _captureTimer?.Stop();
    }

    private RectInt32 GetSpacingBounds(ScreenRulerEdges edges)
    {
        return Mode switch
        {
            ScreenRulerMode.HorizontalSpacing => new RectInt32(edges.Left, _pointer.Y, edges.Width, 1),
            ScreenRulerMode.VerticalSpacing => new RectInt32(_pointer.X, edges.Top, 1, edges.Height),
            _ => new RectInt32(edges.Left, edges.Top, edges.Width, edges.Height)
        };
    }

    private void Publish(ScreenRulerSnapshot snapshot, ScreenRulerMode mode, RectInt32 bounds)
    {
        var root = Root;
        var width = ConvertX(snapshot, bounds.Width);
        var height = ConvertY(snapshot, bounds.Height);
        var formattedWidth = ScreenRulerUnitConverter.Format(width, Unit);
        var formattedHeight = ScreenRulerUnitConverter.Format(height, Unit);

        root._measuredSize = mode switch
        {
            ScreenRulerMode.HorizontalSpacing => formattedWidth,
            ScreenRulerMode.VerticalSpacing => formattedHeight,
            _ => $"{formattedWidth} \u00D7 {formattedHeight}"
        };

        root.MeasuredMode = mode;
        root.MeasuredBounds = ToScreen(snapshot, bounds);
        root.MeasuredWidth = width;
        root.MeasuredHeight = height;
        root.MeasuredText = $"{root._measuredSize} {ScreenRulerUnitConverter.GetSuffix(Unit)}";
    }

    private string GetClipboardText()
    {
        var root = Root;
        var size = Unit == ScreenRulerUnit.Pixel ? root._measuredSize : root.MeasuredText;
        var position = $"{root.MeasuredBounds.X}, {root.MeasuredBounds.Y}";

        if (CopyToClipboard && CopyPosition)
        {
            return $"{size} @ {position}";
        }

        return CopyPosition ? position : size;
    }

    private double ConvertX(ScreenRulerSnapshot snapshot, int pixels)
    {
        return ScreenRulerUnitConverter.Convert(pixels, Unit, snapshot.DpiX, snapshot.Scale);
    }

    private double ConvertY(ScreenRulerSnapshot snapshot, int pixels)
    {
        return ScreenRulerUnitConverter.Convert(pixels, Unit, snapshot.DpiY, snapshot.Scale);
    }

    private void UpdateCursor()
    {
        _surface?.SetCrosshair(Mode != ScreenRulerMode.None);
    }

    private static RectInt32 ToScreen(ScreenRulerSnapshot snapshot, RectInt32 bounds)
    {
        return new RectInt32(bounds.X + snapshot.Bounds.X, bounds.Y + snapshot.Bounds.Y, bounds.Width, bounds.Height);
    }

    private RectInt32 GetDragBounds()
    {
        var left = Math.Min(_dragOrigin.X, _pointer.X);
        var top = Math.Min(_dragOrigin.Y, _pointer.Y);
        var width = Math.Abs(_pointer.X - _dragOrigin.X) + 1;
        var height = Math.Abs(_pointer.Y - _dragOrigin.Y) + 1;
        return new RectInt32(left, top, width, height);
    }

    private static PointInt32 ToPixel(ScreenRulerSnapshot snapshot, ScreenRulerSurface surface, Point position)
    {
        var scaleX = snapshot.PixelWidth / surface.ActualWidth;
        var scaleY = snapshot.PixelHeight / surface.ActualHeight;
        var x = Math.Clamp((int)Math.Floor(position.X * scaleX), 0, snapshot.PixelWidth - 1);
        var y = Math.Clamp((int)Math.Floor(position.Y * scaleY), 0, snapshot.PixelHeight - 1);
        return new PointInt32(x, y);
    }

    private void UpdateSnapshot()
    {
        _image?.Source = _snapshot?.Bitmap;
    }

    private void UpdateModeState()
    {
        var state = Mode switch
        {
            ScreenRulerMode.None => "NoneMode",
            ScreenRulerMode.Bounds => "BoundsMode",
            ScreenRulerMode.HorizontalSpacing => "HorizontalSpacingMode",
            ScreenRulerMode.VerticalSpacing => "VerticalSpacingMode",
            _ => "SpacingMode"
        };

        VisualStateManager.GoToState(this, state, false);
    }

    private void UpdateToolbarState()
    {
        VisualStateManager.GoToState(this, IsToolbarVisible && _isPrimary ? "ToolbarVisible" : "ToolbarHidden", false);
    }

    private void UpdateToolbar()
    {
        SetChecked(_boundsButton, Mode == ScreenRulerMode.Bounds);
        SetChecked(_spacingButton, Mode == ScreenRulerMode.Spacing);
        SetChecked(_horizontalSpacingButton, Mode == ScreenRulerMode.HorizontalSpacing);
        SetChecked(_verticalSpacingButton, Mode == ScreenRulerMode.VerticalSpacing);
    }

    private static void SetChecked(ToggleButton? button, bool isChecked)
    {
        button?.IsChecked = isChecked;
    }

    private void UpdateVisualState()
    {
        string state;

        if (Mode == ScreenRulerMode.None)
        {
            state = "Idle";
        }
        else if (_isCaptured)
        {
            state = "Captured";
        }
        else if (_isDragging)
        {
            state = "Dragging";
        }
        else if (_hasPointer && Mode != ScreenRulerMode.Bounds)
        {
            state = "Hovering";
        }
        else
        {
            state = "Idle";
        }

        VisualStateManager.GoToState(this, state, false);
    }

    private void Refresh()
    {
        var snapshot = _snapshot;
        var surface = _surface;

        if (_isClosing || snapshot == null || surface == null || surface.ActualWidth <= 0 || surface.ActualHeight <= 0)
        {
            return;
        }

        UpdateVisualState();

        if (Mode == ScreenRulerMode.None)
        {
            return;
        }

        var unitX = surface.ActualWidth / snapshot.PixelWidth;
        var unitY = surface.ActualHeight / snapshot.PixelHeight;

        if (Mode == ScreenRulerMode.Bounds)
        {
            if (_isDragging || _isCaptured)
            {
                RenderBounds(snapshot, surface, unitX, unitY);
            }
        }
        else if (_hasPointer)
        {
            RenderSpacing(snapshot, surface, unitX, unitY);
        }
    }

    private void RenderBounds(ScreenRulerSnapshot snapshot, ScreenRulerSurface surface, double unitX, double unitY)
    {
        if (_isDragging)
        {
            _bounds = GetDragBounds();
        }

        var left = _bounds.X * unitX;
        var top = _bounds.Y * unitY;
        var width = _bounds.Width * unitX;
        var height = _bounds.Height * unitY;

        Place(_boundsBorder, left, top, width, height);
        SetTooltipValues(ConvertX(snapshot, _bounds.Width), ConvertY(snapshot, _bounds.Height));

        var size = MeasureTooltip();
        PlaceTooltip(surface, left + width - size.Width - TooltipInset, top + height - size.Height - TooltipInset, size);

        if (_isDragging)
        {
            Publish(snapshot, ScreenRulerMode.Bounds, _bounds);
            Root.MeasurementChanged?.Invoke(Root, EventArgs.Empty);
        }
    }

    private void RenderSpacing(ScreenRulerSnapshot snapshot, ScreenRulerSurface surface, double unitX, double unitY)
    {
        var edges = ScreenRulerEdgeDetector.Detect(snapshot, _pointer.X, _pointer.Y, Tolerance);

        var pointerX = _pointer.X * unitX;
        var pointerY = _pointer.Y * unitY;
        var capHorizontalTop = pointerY + unitY / 2d - CapLength / 2d;
        var capVerticalLeft = pointerX + unitX / 2d - CapLength / 2d;

        Place(_horizontalLine, edges.Left * unitX, pointerY, edges.Width * unitX, unitY);
        Place(_horizontalStartCap, edges.Left * unitX, capHorizontalTop, unitX, CapLength);
        Place(_horizontalEndCap, (edges.Right - 1) * unitX, capHorizontalTop, unitX, CapLength);

        Place(_verticalLine, pointerX, edges.Top * unitY, unitX, edges.Height * unitY);
        Place(_verticalStartCap, capVerticalLeft, edges.Top * unitY, CapLength, unitY);
        Place(_verticalEndCap, capVerticalLeft, (edges.Bottom - 1) * unitY, CapLength, unitY);

        switch (Mode)
        {
            case ScreenRulerMode.HorizontalSpacing:
                SetTooltipValues(ConvertX(snapshot, edges.Width), 0);
                break;
            case ScreenRulerMode.VerticalSpacing:
                SetTooltipValues(ConvertY(snapshot, edges.Height), 0);
                break;
            default:
                SetTooltipValues(ConvertX(snapshot, edges.Width), ConvertY(snapshot, edges.Height));
                break;
        }

        var size = MeasureTooltip();
        var anchorX = pointerX + unitX / 2d;
        var anchorY = pointerY + unitY / 2d;
        var tooltipLeft = anchorX + TooltipOffset;
        var tooltipTop = anchorY + TooltipOffset;

        if (tooltipLeft + size.Width > surface.ActualWidth)
        {
            tooltipLeft = anchorX - TooltipOffset - size.Width;
        }

        if (tooltipTop + size.Height > surface.ActualHeight)
        {
            tooltipTop = anchorY - TooltipOffset - size.Height;
        }

        PlaceTooltip(surface, tooltipLeft, tooltipTop, size);

        Publish(snapshot, Mode, GetSpacingBounds(edges));
        Root.MeasurementChanged?.Invoke(Root, EventArgs.Empty);
    }

    private void SetTooltipValues(double primary, double secondary)
    {
        _primaryText?.Text = ScreenRulerUnitConverter.Format(primary, Unit);
        _secondaryText?.Text = ScreenRulerUnitConverter.Format(secondary, Unit);
        _unitText?.Text = ScreenRulerUnitConverter.GetSuffix(Unit);
    }

    private Size MeasureTooltip()
    {
        if (_tooltip == null)
        {
            return new Size(0d, 0d);
        }

        _tooltip.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        return _tooltip.DesiredSize;
    }

    private void PlaceTooltip(ScreenRulerSurface surface, double left, double top, Size size)
    {
        if (_tooltip == null)
        {
            return;
        }

        Canvas.SetLeft(_tooltip, Math.Clamp(left, 0d, Math.Max(0d, surface.ActualWidth - size.Width)));
        Canvas.SetTop(_tooltip, Math.Clamp(top, 0d, Math.Max(0d, surface.ActualHeight - size.Height)));
    }

    private static void Place(FrameworkElement? element, double left, double top, double width, double height)
    {
        if (element == null)
        {
            return;
        }

        Canvas.SetLeft(element, left);
        Canvas.SetTop(element, top);
        element.Width = width;
        element.Height = height;
    }
}
