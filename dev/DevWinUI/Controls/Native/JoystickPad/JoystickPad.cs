using System.Diagnostics;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace DevWinUI;

[TemplatePart(Name = RootPartName, Type = typeof(FrameworkElement))]
[TemplatePart(Name = ContainerPartName, Type = typeof(FrameworkElement))]
[TemplatePart(Name = AxesPartName, Type = typeof(UIElement))]
[TemplatePart(Name = DeadZoneRingPartName, Type = typeof(FrameworkElement))]
[TemplatePart(Name = ThumbPartName, Type = typeof(FrameworkElement))]
[TemplatePart(Name = ThumbTransformPartName, Type = typeof(TranslateTransform))]
[TemplateVisualState(GroupName = CommonStatesGroupName, Name = NormalState)]
[TemplateVisualState(GroupName = CommonStatesGroupName, Name = PointerOverState)]
[TemplateVisualState(GroupName = CommonStatesGroupName, Name = ActiveState)]
[TemplateVisualState(GroupName = CommonStatesGroupName, Name = DisabledState)]
[TemplateVisualState(GroupName = FocusStatesGroupName, Name = UnfocusedState)]
[TemplateVisualState(GroupName = FocusStatesGroupName, Name = FocusedState)]
public partial class JoystickPad : Control
{
    private const string RootPartName = "PART_Root";
    private const string ContainerPartName = "PART_Container";
    private const string AxesPartName = "PART_Axes";
    private const string DeadZoneRingPartName = "PART_DeadZoneRing";
    private const string ThumbPartName = "PART_Thumb";
    private const string ThumbTransformPartName = "PART_ThumbTransform";

    private const string CommonStatesGroupName = "CommonStates";
    private const string FocusStatesGroupName = "FocusStates";
    private const string NormalState = "Normal";
    private const string PointerOverState = "PointerOver";
    private const string ActiveState = "Active";
    private const string DisabledState = "Disabled";
    private const string UnfocusedState = "Unfocused";
    private const string FocusedState = "Focused";

    private const double FallbackSize = 160;
    private const int LeftKeyBit = 1;
    private const int RightKeyBit = 2;
    private const int UpKeyBit = 4;
    private const int DownKeyBit = 8;

    private FrameworkElement? _root;
    private FrameworkElement? _container;
    private UIElement? _axes;
    private FrameworkElement? _deadZoneRing;
    private FrameworkElement? _thumb;
    private TranslateTransform? _thumbTransform;

    private double _px;
    private double _py;
    private double _vx;
    private double _vy;
    private long _lastTick;
    private bool _springing;
    private bool _dragging;
    private bool _isPointerOver;
    private uint _pointerId;
    private int _keys;

    public JoystickPad()
    {
        DefaultStyleKey = typeof(JoystickPad);
        ProtectedCursor = InputSystemCursor.Create(InputSystemCursorShape.Hand);
        AutomationProperties.SetName(this, Strings.JoystickPad_Name.GetLocalized());
        AutomationProperties.SetHelpText(this, Strings.JoystickPad_HelpText.GetLocalized());

        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        IsEnabledChanged += OnIsEnabledChanged;
    }

    public event TypedEventHandler<JoystickPad, Vector2>? ValueChanged;

    public event EventHandler? InteractionStarted;

    public event EventHandler? InteractionEnded;

    private double Diameter
    {
        get { return _root is null ? 0 : Math.Min(_root.ActualWidth, _root.ActualHeight); }
    }

    private double ThumbDiameter
    {
        get { return Diameter * ThumbSizeRatio; }
    }

    private double Travel
    {
        get { return (Diameter - ThumbDiameter) / 2; }
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _root?.SizeChanged -= OnRootSizeChanged;

        _root = GetTemplateChild(RootPartName) as FrameworkElement;
        _container = GetTemplateChild(ContainerPartName) as FrameworkElement;
        _axes = GetTemplateChild(AxesPartName) as UIElement;
        _deadZoneRing = GetTemplateChild(DeadZoneRingPartName) as FrameworkElement;
        _thumb = GetTemplateChild(ThumbPartName) as FrameworkElement;
        _thumbTransform = GetTemplateChild(ThumbTransformPartName) as TranslateTransform;

        _root?.SizeChanged += OnRootSizeChanged;

        UpdateLayoutVisuals();
        UpdateAxesVisibility();
        UpdateDeadZoneRingVisibility();
        UpdateVisualState(false);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var side = Math.Min(availableSize.Width, availableSize.Height);

        if (double.IsInfinity(side))
        {
            side = FallbackSize;
        }

        base.MeasureOverride(new Size(side, side));
        return new Size(side, side);
    }

    public void Recenter(bool animate = true)
    {
        if (_dragging)
        {
            return;
        }

        if (animate)
        {
            StartSpring();
            return;
        }

        StopSpring();
        _vx = 0;
        _vy = 0;
        SetPosition(0, 0);
    }

    private static void OnIsActiveChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (JoystickPad)d;

        if ((bool)e.NewValue)
        {
            control.InteractionStarted?.Invoke(control, EventArgs.Empty);
        }
        else
        {
            control.InteractionEnded?.Invoke(control, EventArgs.Empty);
        }

        control.UpdateVisualState();
    }

    private static void OnDeadZoneChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (JoystickPad)d;
        var clamped = Math.Clamp(control.DeadZone, 0, 0.9);

        if (clamped != control.DeadZone)
        {
            control.DeadZone = clamped;
            return;
        }

        control.UpdateLayoutVisuals();
        control.UpdateOutput();
    }

    private static void OnThumbSizeRatioChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (JoystickPad)d;
        var clamped = Math.Clamp(control.ThumbSizeRatio, 0.1, 0.8);

        if (clamped != control.ThumbSizeRatio)
        {
            control.ThumbSizeRatio = clamped;
            return;
        }

        control.UpdateLayoutVisuals();
    }

    private static void OnShowAxesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((JoystickPad)d).UpdateAxesVisibility();
    }

    private static void OnShowDeadZoneRingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((JoystickPad)d).UpdateDeadZoneRingVisibility();
    }

    private static void OnModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((JoystickPad)d).UpdateOutput();
    }

    private static void OnReturnToCenterChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (JoystickPad)d;

        if (control.ReturnToCenter)
        {
            if (!control._dragging && control._keys == 0)
            {
                control.StartSpring();
            }
        }
        else
        {
            control.StopSpring();
        }
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (ReturnToCenter && !_dragging && _keys == 0)
        {
            StartSpring();
        }
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        ResetInput();
        StopSpring();
    }

    private void OnIsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (!IsEnabled)
        {
            _isPointerOver = false;
            ResetInput();
        }

        UpdateVisualState();
    }

    private void OnRootSizeChanged(object sender, SizeChangedEventArgs e)
    {
        UpdateLayoutVisuals();
    }

    private void UpdateVisualState(bool useTransitions = true)
    {
        var common = !IsEnabled
            ? DisabledState
            : IsActive
                ? ActiveState
                : _isPointerOver ? PointerOverState : NormalState;

        var focused = IsEnabled && (FocusState == FocusState.Keyboard || FocusState == FocusState.Programmatic);

        VisualStateManager.GoToState(this, common, useTransitions);
        VisualStateManager.GoToState(this, focused ? FocusedState : UnfocusedState, useTransitions);
    }

    private void ResetInput()
    {
        _keys = 0;

        if (_dragging)
        {
            ReleasePointerCaptures();
            EndDrag();
        }
        else
        {
            UpdateActive();

            if (ReturnToCenter)
            {
                StartSpring();
            }
        }
    }

    private void UpdateLayoutVisuals()
    {
        if (_container is null || _thumb is null || _deadZoneRing is null)
        {
            return;
        }

        var diameter = Diameter;
        var deadZoneDiameter = Travel * DeadZone * 2;

        _container.Width = diameter;
        _container.Height = diameter;
        _thumb.Width = ThumbDiameter;
        _thumb.Height = ThumbDiameter;
        _deadZoneRing.Width = deadZoneDiameter;
        _deadZoneRing.Height = deadZoneDiameter;

        UpdateDeadZoneRingVisibility();
        UpdateThumb();
    }

    private void UpdateDeadZoneRingVisibility()
    {
        _deadZoneRing?.Visibility = ShowDeadZoneRing && DeadZone > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void UpdateAxesVisibility()
    {
        _axes?.Visibility = ShowAxes ? Visibility.Visible : Visibility.Collapsed;
    }

    private void UpdateThumb()
    {
        if (_thumbTransform is null)
        {
            return;
        }

        var travel = Travel;
        _thumbTransform.X = _px * travel;
        _thumbTransform.Y = -_py * travel;
    }

    private void UpdateOutput()
    {
        var length = Math.Sqrt(_px * _px + _py * _py);
        double x = 0;
        double y = 0;
        double magnitude = 0;

        if (length > DeadZone)
        {
            magnitude = Math.Min((length - DeadZone) / (1 - DeadZone), 1);
            x = _px / length * magnitude;
            y = _py / length * magnitude;

            if (Mode != JoystickPadMode.Analog)
            {
                var step = Mode == JoystickPadMode.FourWay ? 90.0 : 45.0;
                var snapped = Math.Round(Math.Atan2(y, x) * 180 / Math.PI / step) * step * Math.PI / 180;

                magnitude = 1;
                x = Math.Round(Math.Cos(snapped), 6);
                y = Math.Round(Math.Sin(snapped), 6);
            }
        }

        var angle = magnitude > 0 ? (Math.Atan2(y, x) * 180 / Math.PI + 360) % 360 : 0;
        var changed = x != X || y != Y;

        X = x;
        Y = y;
        Magnitude = magnitude;
        Angle = angle;

        if (changed)
        {
            ValueChanged?.Invoke(this, new Vector2((float)x, (float)y));
        }
    }

    private void SetPosition(double x, double y)
    {
        _px = x;
        _py = y;
        UpdateThumb();
        UpdateOutput();
    }

    private void UpdateActive()
    {
        IsActive = _dragging || _keys != 0;
    }

    private void StartSpring()
    {
        if (_springing || (_px == 0 && _py == 0))
        {
            return;
        }

        _lastTick = Stopwatch.GetTimestamp();
        _springing = true;
        CompositionTarget.Rendering += OnRendering;
    }

    private void StopSpring()
    {
        if (!_springing)
        {
            return;
        }

        _springing = false;
        CompositionTarget.Rendering -= OnRendering;
    }

    private void OnRendering(object? sender, object e)
    {
        var now = Stopwatch.GetTimestamp();
        var dt = Math.Min((now - _lastTick) / (double)Stopwatch.Frequency, 1.0 / 20);
        _lastTick = now;

        var stiffness = Math.Max(SpringStiffness, 1);
        var damping = Math.Max(SpringDamping, 0);
        var rate = Math.Max(240, Math.Max(Math.Sqrt(stiffness), damping) * 10);
        var steps = Math.Clamp((int)Math.Ceiling(dt * rate), 1, 4000);
        var h = dt / steps;

        for (var i = 0; i < steps; i++)
        {
            _vx += (-stiffness * _px - damping * _vx) * h;
            _vy += (-stiffness * _py - damping * _vy) * h;
            _px += _vx * h;
            _py += _vy * h;
        }

        var offset = Math.Sqrt(_px * _px + _py * _py);
        var speed = Math.Sqrt(_vx * _vx + _vy * _vy);

        if (offset < 0.002 && speed < 0.02)
        {
            _px = 0;
            _py = 0;
            _vx = 0;
            _vy = 0;
            StopSpring();
        }

        UpdateThumb();
        UpdateOutput();
    }

    private bool IsInsideBase(Point point)
    {
        if (_root is null)
        {
            return false;
        }

        var dx = point.X - _root.ActualWidth / 2;
        var dy = point.Y - _root.ActualHeight / 2;
        return Math.Sqrt(dx * dx + dy * dy) <= Diameter / 2;
    }

    private void MoveTo(Point point)
    {
        var travel = Travel;

        if (_root is null || travel <= 0)
        {
            return;
        }

        var x = (point.X - _root.ActualWidth / 2) / travel;
        var y = (_root.ActualHeight / 2 - point.Y) / travel;
        var length = Math.Sqrt(x * x + y * y);

        if (length > 1)
        {
            x /= length;
            y /= length;
        }

        SetPosition(x, y);
    }

    private void EndDrag()
    {
        if (!_dragging)
        {
            return;
        }

        _dragging = false;
        UpdateActive();

        if (_keys != 0)
        {
            ApplyKeys();
        }
        else if (ReturnToCenter)
        {
            StartSpring();
        }
    }

    private void UpdatePointerOver(PointerRoutedEventArgs e)
    {
        if (_root is null)
        {
            return;
        }

        var over = IsInsideBase(e.GetCurrentPoint(_root).Position);

        if (over != _isPointerOver)
        {
            _isPointerOver = over;
            UpdateVisualState();
        }
    }

    protected override void OnPointerEntered(PointerRoutedEventArgs e)
    {
        base.OnPointerEntered(e);
        UpdatePointerOver(e);
    }

    protected override void OnPointerExited(PointerRoutedEventArgs e)
    {
        base.OnPointerExited(e);

        if (!_dragging)
        {
            _isPointerOver = false;
            UpdateVisualState();
        }
    }

    protected override void OnPointerPressed(PointerRoutedEventArgs e)
    {
        base.OnPointerPressed(e);

        if (_root is null || _dragging)
        {
            return;
        }

        var point = e.GetCurrentPoint(_root);

        if (!point.Properties.IsLeftButtonPressed || !IsInsideBase(point.Position))
        {
            return;
        }

        Focus(FocusState.Pointer);
        StopSpring();
        _vx = 0;
        _vy = 0;
        _pointerId = e.Pointer.PointerId;
        _dragging = true;
        UpdateActive();
        CapturePointer(e.Pointer);
        MoveTo(point.Position);
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerRoutedEventArgs e)
    {
        base.OnPointerMoved(e);

        if (_root is null)
        {
            return;
        }

        if (_dragging)
        {
            if (e.Pointer.PointerId == _pointerId)
            {
                MoveTo(e.GetCurrentPoint(_root).Position);
            }

            return;
        }

        UpdatePointerOver(e);
    }

    protected override void OnPointerReleased(PointerRoutedEventArgs e)
    {
        base.OnPointerReleased(e);

        if (!_dragging || e.Pointer.PointerId != _pointerId)
        {
            return;
        }

        ReleasePointerCapture(e.Pointer);
        EndDrag();
    }

    protected override void OnPointerCaptureLost(PointerRoutedEventArgs e)
    {
        base.OnPointerCaptureLost(e);

        if (e.Pointer.PointerId == _pointerId)
        {
            EndDrag();
        }
    }

    private static int GetKeyBit(VirtualKey key)
    {
        return key switch
        {
            VirtualKey.Left or VirtualKey.A => LeftKeyBit,
            VirtualKey.Right or VirtualKey.D => RightKeyBit,
            VirtualKey.Up or VirtualKey.W => UpKeyBit,
            VirtualKey.Down or VirtualKey.S => DownKeyBit,
            _ => 0,
        };
    }

    private void ApplyKeys()
    {
        UpdateActive();

        if (_dragging)
        {
            return;
        }

        if (_keys == 0)
        {
            if (ReturnToCenter)
            {
                StartSpring();
            }

            return;
        }

        StopSpring();
        _vx = 0;
        _vy = 0;

        double x = ((_keys & RightKeyBit) != 0 ? 1 : 0) - ((_keys & LeftKeyBit) != 0 ? 1 : 0);
        double y = ((_keys & UpKeyBit) != 0 ? 1 : 0) - ((_keys & DownKeyBit) != 0 ? 1 : 0);
        var length = Math.Sqrt(x * x + y * y);

        if (length > 0)
        {
            x /= length;
            y /= length;
        }

        SetPosition(x, y);
    }

    protected override void OnKeyDown(KeyRoutedEventArgs e)
    {
        base.OnKeyDown(e);

        if (e.Key == VirtualKey.Home)
        {
            _keys = 0;
            UpdateActive();
            Recenter();
            e.Handled = true;
            return;
        }

        var bit = GetKeyBit(e.Key);

        if (bit == 0)
        {
            return;
        }

        e.Handled = true;

        if ((_keys & bit) != 0)
        {
            return;
        }

        _keys |= bit;
        ApplyKeys();
    }

    protected override void OnKeyUp(KeyRoutedEventArgs e)
    {
        base.OnKeyUp(e);

        var bit = GetKeyBit(e.Key);

        if (bit == 0)
        {
            return;
        }

        _keys &= ~bit;
        ApplyKeys();
        e.Handled = true;
    }

    protected override void OnGotFocus(RoutedEventArgs e)
    {
        base.OnGotFocus(e);
        UpdateVisualState();
    }

    protected override void OnLostFocus(RoutedEventArgs e)
    {
        base.OnLostFocus(e);

        if (_keys != 0)
        {
            _keys = 0;
            ApplyKeys();
        }

        UpdateVisualState();
    }
}
