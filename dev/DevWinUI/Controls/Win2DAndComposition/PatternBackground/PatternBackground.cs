using System.Diagnostics;
using Microsoft.UI.Xaml.Input;

namespace DevWinUI;

[TemplatePart(Name = RootGridPartName, Type = typeof(Grid))]
public partial class PatternBackground : Control
{
    private const string RootGridPartName = "PART_RootGrid";
    private const double SpotlightRate = 10;
    private const double PhaseWrap = 1_000_000;

    private readonly Stopwatch _clock = new();
    private readonly BrushWatcher _startBrushWatcher;
    private readonly BrushWatcher _endBrushWatcher;

    private Grid? _rootGrid;
    private CanvasControl? _canvas;
    private XamlRoot? _xamlRoot;
    private UIElement? _pointerTarget;
    private Rect _viewport;
    private TimeSpan _lastTick;
    private bool _isLoaded;
    private bool _isRunning;
    private bool _hasViewport;
    private bool _inViewport = true;
    private bool _hostVisible = true;
    private double _phaseX;
    private double _phaseY;
    private double _pulsePhase;

    private bool _pointerInside;
    private bool _spotMoving;
    private double _spotX = 0.5;
    private double _spotY = 0.5;
    private double _targetX = 0.5;
    private double _targetY = 0.5;

    public PatternBackground()
    {
        DefaultStyleKey = typeof(PatternBackground);

        _startBrushWatcher = new BrushWatcher(Redraw);
        _endBrushWatcher = new BrushWatcher(Redraw);

        RegisterPropertyChangedCallback(FontFamilyProperty, OnFontPropertyChanged);
        RegisterPropertyChangedCallback(FontWeightProperty, OnFontPropertyChanged);

        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        SizeChanged += OnSizeChanged;
        ActualThemeChanged += OnActualThemeChanged;
        EffectiveViewportChanged += OnEffectiveViewportChanged;
    }

    public void Redraw()
    {
        _canvas?.Invalidate();
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        ReleaseCanvas();
        _rootGrid = GetTemplateChild(RootGridPartName) as Grid;
        EnsureCanvas();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _isLoaded = true;
        EnsureCanvas();

        _startBrushWatcher.Watch(PatternBrush);
        _endBrushWatcher.Watch(PatternBrushEnd);
        AttachXamlRoot(XamlRoot);

        _pointerInside = false;
        SyncSpot(true);
        AttachPointer();
        UpdateRunning();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (IsLoaded)
        {
            return;
        }

        _isLoaded = false;
        UpdateRunning();
        DetachPointer();

        _startBrushWatcher.Watch(null);
        _endBrushWatcher.Watch(null);
        AttachXamlRoot(null);
        ReleaseCanvas();
    }

    private void EnsureCanvas()
    {
        if (!_isLoaded || _rootGrid == null || _canvas != null)
        {
            return;
        }

        _canvas = new CanvasControl { IsHitTestVisible = false };
        _canvas.Draw += OnCanvasDraw;
        _rootGrid.Children.Add(_canvas);
    }

    private void ReleaseCanvas()
    {
        if (_canvas == null)
        {
            return;
        }

        _canvas.Draw -= OnCanvasDraw;
        _canvas.RemoveFromVisualTree();
        _rootGrid?.Children.Remove(_canvas);
        _canvas = null;
    }

    private void AttachXamlRoot(XamlRoot? root)
    {
        _xamlRoot?.Changed -= OnXamlRootChanged;

        _xamlRoot = root;
        if (root == null)
        {
            return;
        }

        _hostVisible = root.IsHostVisible;
        root.Changed += OnXamlRootChanged;
    }

    private void OnXamlRootChanged(XamlRoot sender, XamlRootChangedEventArgs args)
    {
        var visible = sender.IsHostVisible;
        if (visible == _hostVisible)
        {
            return;
        }

        _hostVisible = visible;
        UpdateRunning();

        if (visible)
        {
            Redraw();
        }
    }

    private void OnActualThemeChanged(FrameworkElement sender, object args)
    {
        Redraw();
    }

    private void OnFontPropertyChanged(DependencyObject sender, DependencyProperty dp)
    {
        if (Pattern == PatternBackgroundKind.Glyph)
        {
            Redraw();
        }
    }

    private void OnEffectiveViewportChanged(FrameworkElement sender, EffectiveViewportChangedEventArgs args)
    {
        _viewport = args.EffectiveViewport;
        _hasViewport = true;
        UpdateViewportState();
    }

    private void OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        UpdateViewportState();
    }

    private void UpdateViewportState()
    {
        if (!_hasViewport)
        {
            return;
        }

        var v = _viewport;
        var inView = v.Width > 0 && v.Height > 0
            && v.X < ActualWidth && v.Y < ActualHeight
            && v.X + v.Width > 0 && v.Y + v.Height > 0;

        if (inView == _inViewport)
        {
            return;
        }

        _inViewport = inView;
        UpdateRunning();

        if (inView)
        {
            Redraw();
        }
    }

    private bool IsAnimating
    {
        get { return DriftX != 0 || DriftY != 0 || PulseMode != PatternBackgroundPulse.None || _spotMoving; }
    }

    private void UpdateRunning()
    {
        var visible = !PauseWhenHidden || (_inViewport && _hostVisible);
        var run = _isLoaded && visible && IsAnimating;
        if (run == _isRunning)
        {
            return;
        }

        _isRunning = run;
        if (run)
        {
            _clock.Start();
            _lastTick = _clock.Elapsed;
            CompositionTarget.Rendering += OnRendering;
        }
        else
        {
            CompositionTarget.Rendering -= OnRendering;
            _clock.Stop();
        }
    }

    private void OnRendering(object? sender, object e)
    {
        var now = _clock.Elapsed;
        var dt = Math.Min((now - _lastTick).TotalSeconds, 0.25);
        _lastTick = now;

        _phaseX = (_phaseX + DriftX * dt) % PhaseWrap;
        _phaseY = (_phaseY + DriftY * dt) % PhaseWrap;

        if (PulseMode != PatternBackgroundPulse.None)
        {
            _pulsePhase = (_pulsePhase + dt / Math.Max(0.2, PulsePeriod)) % 1.0;
        }

        if (_spotMoving)
        {
            var k = 1 - Math.Exp(-SpotlightRate * dt);
            _spotX += (_targetX - _spotX) * k;
            _spotY += (_targetY - _spotY) * k;

            if (Math.Abs(_targetX - _spotX) < 0.0005 && Math.Abs(_targetY - _spotY) < 0.0005)
            {
                _spotX = _targetX;
                _spotY = _targetY;
                _spotMoving = false;
            }
        }

        Redraw();
        UpdateRunning();
    }

    private void SyncSpot(bool snap)
    {
        _targetX = Math.Clamp(FadeCenterX, 0, 1);
        _targetY = Math.Clamp(FadeCenterY, 0, 1);

        if (snap)
        {
            _spotX = _targetX;
            _spotY = _targetY;
            _spotMoving = false;
        }
    }

    private void AttachPointer()
    {
        DetachPointer();
        if (!_isLoaded || !FollowPointer)
        {
            return;
        }

        var target = PointerSource ?? VisualTreeHelper.GetParent(this) as UIElement;
        if (target == null)
        {
            return;
        }

        _pointerTarget = target;
        target.PointerEntered += OnPointerMoved;
        target.PointerMoved += OnPointerMoved;
        target.PointerExited += OnPointerExited;
        target.PointerCanceled += OnPointerExited;
        target.PointerCaptureLost += OnPointerExited;
    }

    private void DetachPointer()
    {
        if (_pointerTarget == null)
        {
            return;
        }

        _pointerTarget.PointerEntered -= OnPointerMoved;
        _pointerTarget.PointerMoved -= OnPointerMoved;
        _pointerTarget.PointerExited -= OnPointerExited;
        _pointerTarget.PointerCanceled -= OnPointerExited;
        _pointerTarget.PointerCaptureLost -= OnPointerExited;
        _pointerTarget = null;
        _pointerInside = false;
    }

    private void OnPointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (!FollowPointer || _canvas == null)
        {
            return;
        }

        var w = _canvas.ActualWidth;
        var h = _canvas.ActualHeight;
        if (w < 1 || h < 1)
        {
            return;
        }

        var p = e.GetCurrentPoint(_canvas).Position;
        _pointerInside = true;
        _targetX = Math.Clamp(p.X / w, 0, 1);
        _targetY = Math.Clamp(p.Y / h, 0, 1);
        _spotMoving = true;
        UpdateRunning();
    }

    private void OnPointerExited(object sender, PointerRoutedEventArgs e)
    {
        if (!FollowPointer)
        {
            return;
        }

        _pointerInside = false;
        SyncSpot(false);
        _spotMoving = true;
        UpdateRunning();
    }
}
