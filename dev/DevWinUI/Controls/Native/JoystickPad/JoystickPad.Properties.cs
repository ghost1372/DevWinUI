namespace DevWinUI;

public partial class JoystickPad
{
    public double X
    {
        get { return (double)GetValue(XProperty); }
        private set { SetValue(XProperty, value); }
    }

    public static readonly DependencyProperty XProperty =
        DependencyProperty.Register(nameof(X), typeof(double), typeof(JoystickPad), new PropertyMetadata(0.0));

    public double Y
    {
        get { return (double)GetValue(YProperty); }
        private set { SetValue(YProperty, value); }
    }

    public static readonly DependencyProperty YProperty =
        DependencyProperty.Register(nameof(Y), typeof(double), typeof(JoystickPad), new PropertyMetadata(0.0));

    public double Magnitude
    {
        get { return (double)GetValue(MagnitudeProperty); }
        private set { SetValue(MagnitudeProperty, value); }
    }

    public static readonly DependencyProperty MagnitudeProperty =
        DependencyProperty.Register(nameof(Magnitude), typeof(double), typeof(JoystickPad), new PropertyMetadata(0.0));

    public double Angle
    {
        get { return (double)GetValue(AngleProperty); }
        private set { SetValue(AngleProperty, value); }
    }

    public static readonly DependencyProperty AngleProperty =
        DependencyProperty.Register(nameof(Angle), typeof(double), typeof(JoystickPad), new PropertyMetadata(0.0));

    public bool IsActive
    {
        get { return (bool)GetValue(IsActiveProperty); }
        private set { SetValue(IsActiveProperty, value); }
    }

    public static readonly DependencyProperty IsActiveProperty =
        DependencyProperty.Register(nameof(IsActive), typeof(bool), typeof(JoystickPad), new PropertyMetadata(false, OnIsActiveChanged));

    public double DeadZone
    {
        get { return (double)GetValue(DeadZoneProperty); }
        set { SetValue(DeadZoneProperty, value); }
    }

    public static readonly DependencyProperty DeadZoneProperty =
        DependencyProperty.Register(nameof(DeadZone), typeof(double), typeof(JoystickPad), new PropertyMetadata(0.1, OnDeadZoneChanged));

    public JoystickPadMode Mode
    {
        get { return (JoystickPadMode)GetValue(ModeProperty); }
        set { SetValue(ModeProperty, value); }
    }

    public static readonly DependencyProperty ModeProperty =
        DependencyProperty.Register(nameof(Mode), typeof(JoystickPadMode), typeof(JoystickPad), new PropertyMetadata(JoystickPadMode.Analog, OnModeChanged));

    public bool ReturnToCenter
    {
        get { return (bool)GetValue(ReturnToCenterProperty); }
        set { SetValue(ReturnToCenterProperty, value); }
    }

    public static readonly DependencyProperty ReturnToCenterProperty =
        DependencyProperty.Register(nameof(ReturnToCenter), typeof(bool), typeof(JoystickPad), new PropertyMetadata(true, OnReturnToCenterChanged));

    public double ThumbSizeRatio
    {
        get { return (double)GetValue(ThumbSizeRatioProperty); }
        set { SetValue(ThumbSizeRatioProperty, value); }
    }

    public static readonly DependencyProperty ThumbSizeRatioProperty =
        DependencyProperty.Register(nameof(ThumbSizeRatio), typeof(double), typeof(JoystickPad), new PropertyMetadata(0.4, OnThumbSizeRatioChanged));

    public Brush? ThumbBrush
    {
        get { return (Brush?)GetValue(ThumbBrushProperty); }
        set { SetValue(ThumbBrushProperty, value); }
    }

    public static readonly DependencyProperty ThumbBrushProperty =
        DependencyProperty.Register(nameof(ThumbBrush), typeof(Brush), typeof(JoystickPad), new PropertyMetadata(null));

    public bool ShowAxes
    {
        get { return (bool)GetValue(ShowAxesProperty); }
        set { SetValue(ShowAxesProperty, value); }
    }

    public static readonly DependencyProperty ShowAxesProperty =
        DependencyProperty.Register(nameof(ShowAxes), typeof(bool), typeof(JoystickPad), new PropertyMetadata(true, OnShowAxesChanged));

    public bool ShowDeadZoneRing
    {
        get { return (bool)GetValue(ShowDeadZoneRingProperty); }
        set { SetValue(ShowDeadZoneRingProperty, value); }
    }

    public static readonly DependencyProperty ShowDeadZoneRingProperty =
        DependencyProperty.Register(nameof(ShowDeadZoneRing), typeof(bool), typeof(JoystickPad), new PropertyMetadata(true, OnShowDeadZoneRingChanged));

    public double SpringStiffness
    {
        get { return (double)GetValue(SpringStiffnessProperty); }
        set { SetValue(SpringStiffnessProperty, value); }
    }

    public static readonly DependencyProperty SpringStiffnessProperty =
        DependencyProperty.Register(nameof(SpringStiffness), typeof(double), typeof(JoystickPad), new PropertyMetadata(200.0));

    public double SpringDamping
    {
        get { return (double)GetValue(SpringDampingProperty); }
        set { SetValue(SpringDampingProperty, value); }
    }

    public static readonly DependencyProperty SpringDampingProperty =
        DependencyProperty.Register(nameof(SpringDamping), typeof(double), typeof(JoystickPad), new PropertyMetadata(12.0));
}
