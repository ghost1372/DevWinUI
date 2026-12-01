using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Markup;
using Windows.System;

namespace DevWinUI;

[ContentProperty(Name = nameof(MainContent))]
[TemplatePart(Name = MainPresenterPartName, Type = typeof(ContentPresenter))]
[TemplatePart(Name = MainTransformPartName, Type = typeof(CompositeTransform))]
[TemplatePart(Name = ScrimPartName, Type = typeof(Grid))]
[TemplatePart(Name = PanelPartName, Type = typeof(Border))]
[TemplatePart(Name = PanelShadowPartName, Type = typeof(ThemeShadow))]
[TemplatePart(Name = PanelTransformPartName, Type = typeof(TranslateTransform))]
[TemplatePart(Name = DrawerPresenterPartName, Type = typeof(ContentPresenter))]
[TemplatePart(Name = ContentTransformPartName, Type = typeof(TranslateTransform))]
public partial class Drawer : Control
{
    private const string MainPresenterPartName = "PART_MainPresenter";
    private const string MainTransformPartName = "PART_MainTransform";
    private const string ScrimPartName = "PART_Scrim";
    private const string PanelPartName = "PART_Panel";
    private const string PanelShadowPartName = "PART_PanelShadow";
    private const string PanelTransformPartName = "PART_PanelTransform";
    private const string DrawerPresenterPartName = "PART_DrawerPresenter";
    private const string ContentTransformPartName = "PART_ContentTransform";

    private const double ScrimOpacity = 0.4;
    private const double ParallaxScale = 0.96;
    private const double MaxParallaxShift = 32;
    private const double ContentNudgeDistance = 24;

    private readonly record struct AnimTrack(DependencyObject Target, DependencyProperty Property, string Path, double To);

    private readonly record struct DrawerState(
        double PanelX, double PanelY,
        double Scrim,
        double MainScale, double MainX, double MainY,
        double ContentOpacity, double ContentX, double ContentY);

    private ContentPresenter? _mainPresenter;
    private CompositeTransform? _mainTransform;
    private Grid? _scrim;
    private Border? _panel;
    private TranslateTransform? _panelTransform;
    private ContentPresenter? _drawerPresenter;
    private TranslateTransform? _contentTransform;
    private bool _templateReady;
    private Storyboard? _storyboard;
    private List<AnimTrack>? _activeTracks;
    private UIElement? _previousFocus;

    public Drawer()
    {
        DefaultStyleKey = typeof(Drawer);

        var escape = new KeyboardAccelerator { Key = VirtualKey.Escape };
        escape.Invoked += (_, e) =>
        {
            if (IsOpen && LightDismissEnabled)
            {
                IsOpen = false;
                e.Handled = true;
            }
        };
        KeyboardAccelerators.Add(escape);

        RegisterPropertyChangedCallback(FlowDirectionProperty, (_, _) => ApplyLayout());
        SizeChanged += (_, _) => UpdateMaxSize();
        Loaded += (_, _) =>
        {
            ApplyLayout();
            UpdateMaxSize();
        };
    }

    public event TypedEventHandler<Drawer, object?>? Opened;

    public event TypedEventHandler<Drawer, object?>? Closed;

    public bool IsOpen
    {
        get { return (bool)GetValue(IsOpenProperty); }
        set { SetValue(IsOpenProperty, value); }
    }

    public static readonly DependencyProperty IsOpenProperty =
        DependencyProperty.Register(nameof(IsOpen), typeof(bool), typeof(Drawer), new PropertyMetadata(false, OnIsOpenChanged));

    public DrawerPlacement Placement
    {
        get { return (DrawerPlacement)GetValue(PlacementProperty); }
        set { SetValue(PlacementProperty, value); }
    }

    public static readonly DependencyProperty PlacementProperty =
        DependencyProperty.Register(nameof(Placement), typeof(DrawerPlacement), typeof(Drawer), new PropertyMetadata(DrawerPlacement.Left, OnLayoutPropertyChanged));

    public double DrawerSize
    {
        get { return (double)GetValue(DrawerSizeProperty); }
        set { SetValue(DrawerSizeProperty, value); }
    }

    public static readonly DependencyProperty DrawerSizeProperty =
        DependencyProperty.Register(nameof(DrawerSize), typeof(double), typeof(Drawer), new PropertyMetadata(320.0, OnLayoutPropertyChanged));

    public bool IsModal
    {
        get { return (bool)GetValue(IsModalProperty); }
        set { SetValue(IsModalProperty, value); }
    }

    public static readonly DependencyProperty IsModalProperty =
        DependencyProperty.Register(nameof(IsModal), typeof(bool), typeof(Drawer), new PropertyMetadata(true, OnLayoutPropertyChanged));

    public bool LightDismissEnabled
    {
        get { return (bool)GetValue(LightDismissEnabledProperty); }
        set { SetValue(LightDismissEnabledProperty, value); }
    }

    public static readonly DependencyProperty LightDismissEnabledProperty =
        DependencyProperty.Register(nameof(LightDismissEnabled), typeof(bool), typeof(Drawer), new PropertyMetadata(true));

    public TimeSpan AnimationDuration
    {
        get { return (TimeSpan)GetValue(AnimationDurationProperty); }
        set { SetValue(AnimationDurationProperty, value); }
    }

    public static readonly DependencyProperty AnimationDurationProperty =
        DependencyProperty.Register(nameof(AnimationDuration), typeof(TimeSpan), typeof(Drawer), new PropertyMetadata(TimeSpan.FromMilliseconds(320)));

    public bool IsParallaxEnabled
    {
        get { return (bool)GetValue(IsParallaxEnabledProperty); }
        set { SetValue(IsParallaxEnabledProperty, value); }
    }

    public static readonly DependencyProperty IsParallaxEnabledProperty =
        DependencyProperty.Register(nameof(IsParallaxEnabled), typeof(bool), typeof(Drawer), new PropertyMetadata(true, OnLayoutPropertyChanged));

    public object? MainContent
    {
        get { return GetValue(MainContentProperty); }
        set { SetValue(MainContentProperty, value); }
    }

    public static readonly DependencyProperty MainContentProperty =
        DependencyProperty.Register(nameof(MainContent), typeof(object), typeof(Drawer), new PropertyMetadata(null));

    public object? DrawerContent
    {
        get { return GetValue(DrawerContentProperty); }
        set { SetValue(DrawerContentProperty, value); }
    }

    public static readonly DependencyProperty DrawerContentProperty =
        DependencyProperty.Register(nameof(DrawerContent), typeof(object), typeof(Drawer), new PropertyMetadata(null));

    private ContentPresenter MainPresenter => _mainPresenter!;

    private CompositeTransform MainTransform => _mainTransform!;

    private Grid Scrim => _scrim!;

    private Border Panel => _panel!;

    private TranslateTransform PanelTransform => _panelTransform!;

    private ContentPresenter DrawerPresenter => _drawerPresenter!;

    private TranslateTransform ContentTransform => _contentTransform!;

    private DrawerPlacement EffectivePlacement
    {
        get
        {
            var rtl = FlowDirection == FlowDirection.RightToLeft;
            return Placement switch
            {
                DrawerPlacement.Start => rtl ? DrawerPlacement.Right : DrawerPlacement.Left,
                DrawerPlacement.End => rtl ? DrawerPlacement.Left : DrawerPlacement.Right,
                _ => Placement
            };
        }
    }

    private bool IsHorizontal
    {
        get { return EffectivePlacement is DrawerPlacement.Left or DrawerPlacement.Right; }
    }

    private double EffectiveSize
    {
        get { return double.IsNaN(DrawerSize) || DrawerSize < 0 ? 0 : DrawerSize; }
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _scrim?.Tapped -= OnScrimTapped;

        _storyboard?.Stop();
        _storyboard = null;
        _activeTracks = null;

        _mainPresenter = GetTemplateChild(MainPresenterPartName) as ContentPresenter;
        _mainTransform = GetTemplateChild(MainTransformPartName) as CompositeTransform;
        _scrim = GetTemplateChild(ScrimPartName) as Grid;
        _panel = GetTemplateChild(PanelPartName) as Border;
        _panelTransform = GetTemplateChild(PanelTransformPartName) as TranslateTransform;
        _drawerPresenter = GetTemplateChild(DrawerPresenterPartName) as ContentPresenter;
        _contentTransform = GetTemplateChild(ContentTransformPartName) as TranslateTransform;

        _templateReady = _mainPresenter is not null && _mainTransform is not null && _scrim is not null
            && _panel is not null && _panelTransform is not null && _drawerPresenter is not null
            && _contentTransform is not null;

        _scrim?.Tapped += OnScrimTapped;

        if (_templateReady && GetTemplateChild(PanelShadowPartName) is ThemeShadow shadow)
        {
            shadow.Receivers.Add(MainPresenter);
        }

        ApplyLayout();
        UpdateMaxSize();
    }

    private static void OnLayoutPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((Drawer)d).ApplyLayout();
    }

    private static void OnIsOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var drawer = (Drawer)d;
        if (!drawer.IsLoaded || !drawer._templateReady)
        {
            drawer.ApplyLayout();
            return;
        }

        var open = (bool)e.NewValue;
        if (open)
        {
            drawer.CaptureFocus();
        }

        drawer.Animate(open);

        if (open)
        {
            drawer.MoveFocusIntoDrawer();
        }
    }

    private (double X, double Y) HiddenOffset()
    {
        var size = EffectiveSize;
        return EffectivePlacement switch
        {
            DrawerPlacement.Left => (-size, 0),
            DrawerPlacement.Right => (size, 0),
            DrawerPlacement.Top => (0, -size),
            _ => (0, size)
        };
    }

    private (double X, double Y) ParallaxOffset()
    {
        var shift = Math.Min(EffectiveSize * 0.08, MaxParallaxShift);
        return EffectivePlacement switch
        {
            DrawerPlacement.Left => (shift, 0),
            DrawerPlacement.Right => (-shift, 0),
            DrawerPlacement.Top => (0, shift),
            _ => (0, -shift)
        };
    }

    private (double X, double Y) ContentNudge()
    {
        return EffectivePlacement switch
        {
            DrawerPlacement.Left => (-ContentNudgeDistance, 0),
            DrawerPlacement.Right => (ContentNudgeDistance, 0),
            DrawerPlacement.Top => (0, -ContentNudgeDistance),
            _ => (0, ContentNudgeDistance)
        };
    }

    private DrawerState TargetState(bool open)
    {
        var (hiddenX, hiddenY) = HiddenOffset();
        var (pushX, pushY) = ParallaxOffset();
        var (nudgeX, nudgeY) = ContentNudge();
        var push = open && IsModal && IsParallaxEnabled;

        return new DrawerState(
            open ? 0 : hiddenX, open ? 0 : hiddenY,
            open && IsModal ? ScrimOpacity : 0,
            push ? ParallaxScale : 1, push ? pushX : 0, push ? pushY : 0,
            open ? 1 : 0, open ? 0 : nudgeX, open ? 0 : nudgeY);
    }

    private void ApplyState(DrawerState s)
    {
        PanelTransform.X = s.PanelX;
        PanelTransform.Y = s.PanelY;
        Scrim.Opacity = s.Scrim;
        MainTransform.ScaleX = s.MainScale;
        MainTransform.ScaleY = s.MainScale;
        MainTransform.TranslateX = s.MainX;
        MainTransform.TranslateY = s.MainY;
        DrawerPresenter.Opacity = s.ContentOpacity;
        ContentTransform.X = s.ContentX;
        ContentTransform.Y = s.ContentY;
    }

    private void ApplyLayout()
    {
        if (!_templateReady)
        {
            return;
        }

        _storyboard?.Stop();
        _storyboard = null;
        _activeTracks = null;

        VisualStateManager.GoToState(this, EffectivePlacement.ToString(), false);
        VisualStateManager.GoToState(this, IsModal ? "Modal" : "NonModal", false);

        Panel.Width = IsHorizontal ? EffectiveSize : double.NaN;
        Panel.Height = IsHorizontal ? double.NaN : EffectiveSize;

        ApplyState(TargetState(IsOpen));

        Panel.Visibility = IsOpen ? Visibility.Visible : Visibility.Collapsed;
        Scrim.Visibility = IsOpen && IsModal ? Visibility.Visible : Visibility.Collapsed;
    }

    private void UpdateMaxSize()
    {
        if (!_templateReady)
        {
            return;
        }

        Panel.MaxWidth = ActualWidth > 0 ? ActualWidth : double.PositiveInfinity;
        Panel.MaxHeight = ActualHeight > 0 ? ActualHeight : double.PositiveInfinity;
    }

    private void StopAnimationKeepingValues()
    {
        if (_storyboard is null)
        {
            return;
        }

        var tracks = _activeTracks ?? [];
        var current = new double[tracks.Count];
        for (var i = 0; i < tracks.Count; i++)
        {
            current[i] = (double)tracks[i].Target.GetValue(tracks[i].Property);
        }

        _storyboard.Stop();

        for (var i = 0; i < tracks.Count; i++)
        {
            tracks[i].Target.SetValue(tracks[i].Property, current[i]);
        }

        _storyboard = null;
        _activeTracks = null;
    }

    private void Animate(bool open)
    {
        StopAnimationKeepingValues();

        var total = AnimationDuration;
        if (total <= TimeSpan.Zero)
        {
            ApplyLayout();
            if (open)
            {
                Opened?.Invoke(this, null);
            }
            else
            {
                RestoreFocus();
                Closed?.Invoke(this, null);
            }

            return;
        }

        Panel.Visibility = Visibility.Visible;
        Scrim.Visibility = IsModal ? Visibility.Visible : Visibility.Collapsed;

        var target = TargetState(open);
        var horizontal = IsHorizontal;

        var storyboard = new Storyboard();
        var tracks = new List<AnimTrack>();

        void Add(DependencyObject obj, DependencyProperty prop, string path, double to,
                 TimeSpan duration, TimeSpan delay, EasingFunctionBase ease)
        {
            var animation = new DoubleAnimation
            {
                To = to,
                Duration = new Duration(duration),
                BeginTime = delay,
                EasingFunction = ease
            };
            Storyboard.SetTarget(animation, obj);
            Storyboard.SetTargetProperty(animation, path);
            storyboard.Children.Add(animation);
            tracks.Add(new AnimTrack(obj, prop, path, to));
        }

        EasingFunctionBase panelEase = open
            ? new ExponentialEase { Exponent = 5, EasingMode = EasingMode.EaseOut }
            : new CubicEase { EasingMode = EasingMode.EaseIn };
        EasingFunctionBase softEase = open
            ? new ExponentialEase { Exponent = 5, EasingMode = EasingMode.EaseOut }
            : new CubicEase { EasingMode = EasingMode.EaseInOut };

        var panelDuration = open ? total : total * 0.75;

        if (horizontal)
        {
            Add(PanelTransform, TranslateTransform.XProperty, "X", target.PanelX, panelDuration, TimeSpan.Zero, panelEase);
        }
        else
        {
            Add(PanelTransform, TranslateTransform.YProperty, "Y", target.PanelY, panelDuration, TimeSpan.Zero, panelEase);
        }

        Add(Scrim, UIElement.OpacityProperty, "Opacity", target.Scrim, panelDuration, TimeSpan.Zero, softEase);

        Add(MainTransform, CompositeTransform.ScaleXProperty, "ScaleX", target.MainScale, panelDuration, TimeSpan.Zero, softEase);
        Add(MainTransform, CompositeTransform.ScaleYProperty, "ScaleY", target.MainScale, panelDuration, TimeSpan.Zero, softEase);
        if (horizontal)
        {
            Add(MainTransform, CompositeTransform.TranslateXProperty, "TranslateX", target.MainX, panelDuration, TimeSpan.Zero, softEase);
        }
        else
        {
            Add(MainTransform, CompositeTransform.TranslateYProperty, "TranslateY", target.MainY, panelDuration, TimeSpan.Zero, softEase);
        }

        var contentDelay = open ? total * 0.2 : TimeSpan.Zero;
        var contentDuration = open ? total * 0.8 : total * 0.4;
        Add(DrawerPresenter, UIElement.OpacityProperty, "Opacity", target.ContentOpacity, contentDuration, contentDelay, softEase);
        if (horizontal)
        {
            Add(ContentTransform, TranslateTransform.XProperty, "X", target.ContentX, contentDuration, contentDelay, softEase);
        }
        else
        {
            Add(ContentTransform, TranslateTransform.YProperty, "Y", target.ContentY, contentDuration, contentDelay, softEase);
        }

        storyboard.Completed += (_, _) =>
        {
            foreach (var track in tracks)
            {
                track.Target.SetValue(track.Property, track.To);
            }

            storyboard.Stop();

            if (ReferenceEquals(_storyboard, storyboard))
            {
                _storyboard = null;
                _activeTracks = null;
            }

            if (open)
            {
                Opened?.Invoke(this, null);
                return;
            }

            Panel.Visibility = Visibility.Collapsed;
            Scrim.Visibility = Visibility.Collapsed;
            RestoreFocus();
            Closed?.Invoke(this, null);
        };

        _storyboard = storyboard;
        _activeTracks = tracks;
        storyboard.Begin();
    }

    private void CaptureFocus()
    {
        _previousFocus = XamlRoot is null ? null : FocusManager.GetFocusedElement(XamlRoot) as UIElement;
    }

    private void MoveFocusIntoDrawer()
    {
        if (!IsModal || !_templateReady)
        {
            return;
        }

        var target = FocusManager.FindFirstFocusableElement(Panel) as UIElement;
        target?.Focus(FocusState.Programmatic);
    }

    private void RestoreFocus()
    {
        _previousFocus?.Focus(FocusState.Programmatic);
        _previousFocus = null;
    }

    private void OnScrimTapped(object sender, TappedRoutedEventArgs e)
    {
        if (LightDismissEnabled)
        {
            IsOpen = false;
        }
    }
}
