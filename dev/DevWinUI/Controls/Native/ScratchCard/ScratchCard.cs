using System.Diagnostics;
using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Shapes;
using Windows.Graphics.Imaging;
using Windows.Storage;
using Windows.Storage.Streams;
using Windows.System;

namespace DevWinUI;

[TemplatePart(Name = RootGridPart, Type = typeof(Grid))]
[TemplatePart(Name = CoverImagePart, Type = typeof(Image))]
[TemplatePart(Name = ConfettiCanvasPart, Type = typeof(Canvas))]
[TemplateVisualState(GroupName = "CommonStates", Name = "Normal")]
[TemplateVisualState(GroupName = "CommonStates", Name = "Disabled")]
[TemplateVisualState(GroupName = "RevealStates", Name = "Covered")]
[TemplateVisualState(GroupName = "RevealStates", Name = "Revealed")]
[TemplateVisualState(GroupName = "RevealEffectStates", Name = "NoEffect")]
[TemplateVisualState(GroupName = "RevealEffectStates", Name = "Bounce")]
[TemplateVisualState(GroupName = "HintStates", Name = "HintVisible")]
[TemplateVisualState(GroupName = "HintStates", Name = "HintHidden")]
[TemplateVisualState(GroupName = "HintToneStates", Name = "LightCover")]
[TemplateVisualState(GroupName = "HintToneStates", Name = "DarkCover")]
[ContentProperty(Name = nameof(RevealContent))]
public partial class ScratchCard : Control
{
    private const string RootGridPart = "PART_RootGrid";
    private const string CoverImagePart = "PART_CoverImage";
    private const string ConfettiCanvasPart = "PART_ConfettiCanvas";
    private const double MaxBitmapSide = 2400;

    private Grid? _rootGrid;
    private Image? _coverImage;
    private Canvas? _confettiCanvas;
    private WriteableBitmap? _bitmap;
    private byte[] _cover = [];
    private byte[] _pixels = [];
    private byte[] _mask = [];
    private int _pw, _ph;
    private int _cleared;
    private double _scale = 1;

    private uint? _pointerId;
    private Point _last;
    private bool _started;
    private bool _bounceOnReveal;
    private XamlRoot? _xamlRoot;

    private Color _paintedColor;
    private ScratchCardCoverStyle _paintedStyle;

    private byte[]? _imgPixels;
    private int _imgW, _imgH;
    private Color _imgAvg;
    private int _imageVersion;

    private readonly List<Particle> _particles = [];
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private double _lastTick;
    private bool _renderHooked;

    public ScratchCard()
    {
        DefaultStyleKey = typeof(ScratchCard);

        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        IsEnabledChanged += OnIsEnabledChanged;
        ActualThemeChanged += OnActualThemeChanged;
    }

    public event TypedEventHandler<ScratchCard, object>? ScratchStarted;

    public event TypedEventHandler<ScratchCard, double>? ProgressChanged;

    public event TypedEventHandler<ScratchCard, object>? Revealed;

    public event TypedEventHandler<ScratchCard, object>? CardReset;

    public void Reset()
    {
        EndStroke();
        ClearConfetti();
        _started = false;
        _bounceOnReveal = false;

        IsRevealed = false;

        _bitmap = null;
        _mask = [];
        _cleared = 0;
        _coverImage?.Source = null;
        BuildBitmap();

        UpdateInteraction();
        UpdateVisualStates(false);
        ScratchProgress = 0;
        CardReset?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Reveals now. Pass false to skip the fade and the RevealEffect.</summary>
    public void Reveal(bool animate = true)
    {
        if (IsRevealed) return;

        EndStroke();
        _bounceOnReveal = animate && RevealEffect.HasFlag(ScratchCardRevealEffects.Bounce);
        IsRevealed = true;
        UpdateInteraction();
        UpdateVisualStates(animate);

        if (animate && RevealEffect.HasFlag(ScratchCardRevealEffects.Confetti)) LaunchConfetti();

        ScratchProgress = 1;
        Revealed?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _rootGrid?.SizeChanged -= OnRootGridSizeChanged;
        ClearConfetti();
        _bitmap = null;

        _rootGrid = GetTemplateChild(RootGridPart) as Grid;
        _coverImage = GetTemplateChild(CoverImagePart) as Image;
        _confettiCanvas = GetTemplateChild(ConfettiCanvasPart) as Canvas;

        _rootGrid?.SizeChanged += OnRootGridSizeChanged;

        UpdateInteraction();
        UpdateVisualStates(false);
        EnsureBitmap();
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new ScratchCardAutomationPeer(this);
    }

    protected override void OnPointerPressed(PointerRoutedEventArgs e)
    {
        base.OnPointerPressed(e);

        if (_rootGrid is null || !IsEnabled || IsRevealed || _bitmap is null || _pointerId is not null) return;

        var point = e.GetCurrentPoint(_rootGrid);
        if (e.Pointer.PointerDeviceType == PointerDeviceType.Mouse && !point.Properties.IsLeftButtonPressed) return;
        if (!CapturePointer(e.Pointer)) return;

        _pointerId = e.Pointer.PointerId;
        _last = point.Position;
        e.Handled = true;

        int minY = int.MaxValue, maxY = int.MinValue;
        Erase(_last, _last, ref minY, ref maxY);
        ApplyScratch(minY, maxY);
    }

    protected override void OnPointerMoved(PointerRoutedEventArgs e)
    {
        base.OnPointerMoved(e);

        if (_rootGrid is null || _pointerId != e.Pointer.PointerId) return;
        e.Handled = true;

        int minY = int.MaxValue, maxY = int.MinValue;

        var points = e.GetIntermediatePoints(_rootGrid);
        for (var i = points.Count - 1; i >= 0; i--)
        {
            var position = points[i].Position;
            Erase(_last, position, ref minY, ref maxY);
            _last = position;
        }

        ApplyScratch(minY, maxY);
    }

    protected override void OnPointerReleased(PointerRoutedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_pointerId == e.Pointer.PointerId) EndStroke();
    }

    protected override void OnPointerCanceled(PointerRoutedEventArgs e)
    {
        base.OnPointerCanceled(e);
        if (_pointerId == e.Pointer.PointerId) EndStroke();
    }

    protected override void OnPointerCaptureLost(PointerRoutedEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        if (_pointerId == e.Pointer.PointerId) EndStroke();
    }

    protected override void OnKeyDown(KeyRoutedEventArgs e)
    {
        base.OnKeyDown(e);

        if (!ReferenceEquals(e.OriginalSource, this) || !AllowKeyboardReveal || IsRevealed || !IsEnabled) return;
        if (e.Key is not (VirtualKey.Enter or VirtualKey.Space)) return;

        e.Handled = true;
        Reveal();
    }

    private static void OnRevealThresholdChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((ScratchCard)d).CheckAutoReveal();
    }

    private static void OnAutoRevealChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((ScratchCard)d).CheckAutoReveal();
    }

    private static void OnAllowKeyboardRevealChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((ScratchCard)d).UpdateInteraction();
    }

    private static void OnCoverBrushChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((ScratchCard)d).RefreshCover();
    }

    private static void OnCoverStyleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((ScratchCard)d).RefreshCover();
    }

    private static void OnCoverImageUriChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        _ = ((ScratchCard)d).LoadCoverImageAsync();
    }

    private static void OnHintTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var card = (ScratchCard)d;
        card.UpdateVisualStates(false);
    }

    private static void OnScratchProgressChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var card = (ScratchCard)d;
        card.ProgressChanged?.Invoke(card, (double)e.NewValue);
    }

    private void OnRootGridSizeChanged(object sender, SizeChangedEventArgs e)
    {
        EnsureBitmap();
    }

    private void OnIsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        EndStroke();
        UpdateInteraction();
        UpdateVisualStates(true);
    }

    private void OnActualThemeChanged(FrameworkElement sender, object args)
    {
        RefreshCover();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _xamlRoot?.Changed -= OnXamlRootChanged;
        _xamlRoot = XamlRoot;
        _xamlRoot?.Changed += OnXamlRootChanged;
        EnsureBitmap();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        // Unloaded can arrive after the new Loaded when an element is moved in the tree.
        if (IsLoaded) return;

        EndStroke();
        ClearConfetti();
        _xamlRoot?.Changed -= OnXamlRootChanged;
        _xamlRoot = null;
    }

    private void OnXamlRootChanged(XamlRoot sender, XamlRootChangedEventArgs args)
    {
        EnsureBitmap();
    }

    private void UpdateVisualStates(bool useTransitions)
    {
        VisualStateManager.GoToState(this, IsEnabled ? "Normal" : "Disabled", useTransitions);
        VisualStateManager.GoToState(this, IsRevealed ? "Revealed" : "Covered", useTransitions);
        VisualStateManager.GoToState(this, _bounceOnReveal ? "Bounce" : "NoEffect", useTransitions);
        VisualStateManager.GoToState(this, !IsRevealed && !_started && !string.IsNullOrEmpty(HintText) ? "HintVisible" : "HintHidden", useTransitions);
        VisualStateManager.GoToState(this, IsDarkCover() ? "DarkCover" : "LightCover", useTransitions);
    }

    private void UpdateInteraction()
    {
        var canScratch = !IsRevealed && IsEnabled;

        _rootGrid?.ManipulationMode = canScratch ? ManipulationModes.All : ManipulationModes.System;

        IsTabStop = canScratch && AllowKeyboardReveal;
        ProtectedCursor = canScratch ? InputSystemCursor.Create(InputSystemCursorShape.Cross) : null;
    }

    internal string GetAutomationName()
    {
        if (IsRevealed) return Strings.ScratchCard_Revealed.GetLocalized();

        var name = string.IsNullOrEmpty(HintText) ? Strings.ScratchCard_Name.GetLocalized() : Strings.ScratchCard_NameWithHintFormat.GetLocalized(HintText);
        return AllowKeyboardReveal ? Strings.ScratchCard_PressEnterFormat.GetLocalized(name) : name;
    }

    private bool IsDarkCover()
    {
        var c = _imgPixels is not null ? _imgAvg : ResolveCoverColor();
        return 0.299 * c.R + 0.587 * c.G + 0.114 * c.B < 140;
    }

    private void RefreshCover()
    {
        if (_rootGrid is null) return;

        if (_bitmap is null || ResolveCoverColor() != _paintedColor || CoverStyle != _paintedStyle)
        {
            BuildBitmap();
        }

        UpdateVisualStates(false);
    }

    private Color ResolveCoverColor()
    {
        var colors = GetColors(CoverBrush);
        if (colors.Count == 0) colors = GetColors(Foreground);
        return colors.Count == 0 ? default : Average(colors);
    }

    private static List<Color> GetColors(Brush? brush)
    {
        var colors = new List<Color>();

        switch (brush)
        {
            case SolidColorBrush solid:
                colors.Add(solid.Color);
                break;
            case GradientBrush gradient:
                foreach (var stop in gradient.GradientStops) colors.Add(stop.Color);
                break;
        }

        return colors;
    }

    private static Color Average(List<Color> colors)
    {
        if (colors.Count == 1) return colors[0];

        return Color.FromArgb(
            255,
            (byte)colors.Average(c => c.R),
            (byte)colors.Average(c => c.G),
            (byte)colors.Average(c => c.B));
    }

    private void EndStroke()
    {
        if (_pointerId is null) return;
        _pointerId = null;
        ReleasePointerCaptures();
    }

    private void Erase(Point a, Point b, ref int minY, ref int maxY)
    {
        var radius = Math.Max(1, BrushSize / 2 * _scale);
        double ax = a.X * _scale, ay = a.Y * _scale;
        double bx = b.X * _scale, by = b.Y * _scale;

        var dist = Math.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay));
        var step = Math.Max(1, radius / 3);
        var n = Math.Max(1, (int)Math.Ceiling(dist / step));

        for (var i = 0; i <= n; i++)
        {
            var t = (double)i / n;
            Stamp(ax + (bx - ax) * t, ay + (by - ay) * t, radius, ref minY, ref maxY);
        }
    }

    private void ApplyScratch(int minY, int maxY)
    {
        if (maxY < minY) return;

        Upload(minY, maxY);

        if (!_started)
        {
            _started = true;
            UpdateVisualStates(false);
            ScratchStarted?.Invoke(this, EventArgs.Empty);
        }

        // A handler may have reset or revealed the card.
        if (!_started || IsRevealed) return;

        ScratchProgress = (double)_cleared / (_pw * _ph);
        CheckAutoReveal();
    }

    private void CheckAutoReveal()
    {
        if (AutoReveal && _started && !IsRevealed && ScratchProgress >= RevealThreshold) Reveal();
    }

    private void Stamp(double cx, double cy, double radius, ref int minY, ref int maxY)
    {
        var x0 = Math.Max(0, (int)Math.Floor(cx - radius));
        var x1 = Math.Min(_pw - 1, (int)Math.Ceiling(cx + radius));
        var y0 = Math.Max(0, (int)Math.Floor(cy - radius));
        var y1 = Math.Min(_ph - 1, (int)Math.Ceiling(cy + radius));
        if (x0 > x1 || y0 > y1) return;

        var inner = radius * 0.6;
        var feather = radius - inner;

        for (var y = y0; y <= y1; y++)
        {
            var dy = y + 0.5 - cy;
            for (var x = x0; x <= x1; x++)
            {
                var dx = x + 0.5 - cx;
                var d = Math.Sqrt(dx * dx + dy * dy);
                if (d >= radius) continue;

                var index = y * _pw + x;
                var keep = d <= inner ? (byte)0 : (byte)((d - inner) / feather * 255);

                // Taking the minimum keeps overlapping stamps from wearing away the soft edge.
                if (keep >= _mask[index]) continue;

                if (_mask[index] >= 128 && keep < 128) _cleared++;
                _mask[index] = keep;
                Compose(index);
            }
        }

        minY = Math.Min(minY, y0);
        maxY = Math.Max(maxY, y1);
    }

    private void LaunchConfetti()
    {
        if (_rootGrid is null || _confettiCanvas is null || ConfettiCount <= 0) return;

        double w = _rootGrid.ActualWidth, h = _rootGrid.ActualHeight;
        if (w < 2 || h < 2) return;

        var palette = GetColors(ConfettiBrush);
        if (palette.Count == 0) return;

        SolidColorBrush[] fills = [.. palette.Select(color => new SolidColorBrush(color))];
        var rnd = Random.Shared;
        double originX = w / 2, originY = h * 0.55;

        for (var i = 0; i < ConfettiCount; i++)
        {
            var size = 6 + rnd.NextDouble() * 6;
            Shape shape = rnd.Next(4) == 0
                ? new Ellipse { Width = size, Height = size }
                : new Rectangle { Width = size, Height = size * 0.5 };

            var transform = new CompositeTransform();
            shape.Fill = fills[rnd.Next(fills.Length)];
            shape.IsHitTestVisible = false;
            shape.RenderTransformOrigin = new Point(0.5, 0.5);
            shape.RenderTransform = transform;
            _confettiCanvas.Children.Add(shape);

            var angle = -Math.PI / 2 + (rnd.NextDouble() - 0.5) * Math.PI * 1.1;
            var speed = Math.Max(200, (0.8 + rnd.NextDouble()) * h * 1.6);

            _particles.Add(new Particle
            {
                Shape = shape,
                Transform = transform,
                X = originX,
                Y = originY,
                Vx = Math.Cos(angle) * speed,
                Vy = Math.Sin(angle) * speed,
                Rotation = rnd.NextDouble() * 360,
                Spin = (rnd.NextDouble() - 0.5) * 720,
                Flip = 4 + rnd.NextDouble() * 8,
                Life = 1.8 + rnd.NextDouble() * 0.9,
            });
        }

        if (!_renderHooked)
        {
            _renderHooked = true;
            _lastTick = _clock.Elapsed.TotalSeconds;
            CompositionTarget.Rendering += OnRendering;
        }
    }

    private void OnRendering(object? sender, object e)
    {
        var now = _clock.Elapsed.TotalSeconds;
        var dt = Math.Min(0.05, now - _lastTick);
        _lastTick = now;

        var height = _rootGrid?.ActualHeight ?? 0;
        var gravity = Math.Max(200, height * 3.5);
        var floor = height * 2;

        for (var i = _particles.Count - 1; i >= 0; i--)
        {
            var p = _particles[i];
            p.Age += dt;

            if (p.Age >= p.Life || p.Y > floor)
            {
                _confettiCanvas?.Children.Remove(p.Shape);
                _particles.RemoveAt(i);
                continue;
            }

            p.Vy += gravity * dt;
            p.Vx *= 1 - 1.5 * dt;
            p.X += p.Vx * dt;
            p.Y += p.Vy * dt;
            p.Rotation += p.Spin * dt;

            p.Transform.TranslateX = p.X;
            p.Transform.TranslateY = p.Y;
            p.Transform.Rotation = p.Rotation;
            p.Transform.ScaleY = Math.Cos(p.Age * p.Flip);
            p.Shape.Opacity = Math.Clamp((p.Life - p.Age) / 0.5, 0, 1);
        }

        if (_particles.Count == 0) UnhookRendering();
    }

    private void UnhookRendering()
    {
        if (!_renderHooked) return;
        _renderHooked = false;
        CompositionTarget.Rendering -= OnRendering;
    }

    private void ClearConfetti()
    {
        UnhookRendering();
        _particles.Clear();
        _confettiCanvas?.Children.Clear();
    }

    private void EnsureBitmap()
    {
        if (!TryGetPixelSize(out var pw, out var ph, out _)) return;
        if (_bitmap is not null && pw == _pw && ph == _ph) return;

        BuildBitmap();
        if (!IsRevealed && _pw * _ph > 0)
        {
            ScratchProgress = (double)_cleared / (_pw * _ph);
            CheckAutoReveal();
        }
    }

    private bool TryGetPixelSize(out int pw, out int ph, out double scale)
    {
        pw = ph = 0;
        scale = XamlRoot?.RasterizationScale ?? 1.0;

        if (_rootGrid is null) return false;

        double w = _rootGrid.ActualWidth, h = _rootGrid.ActualHeight;
        if (w < 2 || h < 2) return false;

        scale *= Math.Min(1.0, MaxBitmapSide / Math.Max(w * scale, h * scale));
        pw = Math.Max(1, (int)Math.Round(w * scale));
        ph = Math.Max(1, (int)Math.Round(h * scale));
        return true;
    }

    private void BuildBitmap()
    {
        if (!TryGetPixelSize(out var pw, out var ph, out var scale)) return;

        var oldMask = _mask;
        int oldW = _pw, oldH = _ph;

        _pw = pw;
        _ph = ph;
        _scale = scale;
        _mask = new byte[pw * ph];

        if (oldMask.Length > 0 && oldMask.Length == oldW * oldH)
        {
            for (var y = 0; y < ph; y++)
            {
                for (var x = 0; x < pw; x++)
                {
                    _mask[y * pw + x] = oldMask[(int)((long)y * oldH / ph) * oldW + (int)((long)x * oldW / pw)];
                }
            }
        }
        else
        {
            Array.Fill(_mask, (byte)255);
        }

        PaintCover();

        _pixels = new byte[pw * ph * 4];
        _cleared = 0;
        for (var i = 0; i < _mask.Length; i++)
        {
            Compose(i);
            if (_mask[i] < 128) _cleared++;
        }

        _bitmap = new WriteableBitmap(pw, ph);
        Upload(0, ph - 1);
        _coverImage?.Source = _bitmap;
    }

    private void PaintCover()
    {
        _cover = new byte[_pw * _ph * 4];
        _paintedColor = ResolveCoverColor();
        _paintedStyle = CoverStyle;

        if (_imgPixels is not null)
        {
            PaintImage();
            return;
        }

        switch (_paintedStyle)
        {
            case ScratchCardCoverStyle.Noise: PaintNoise(); break;
            case ScratchCardCoverStyle.Pattern: PaintPattern(); break;
            default: PaintFoil(); break;
        }
    }

    private void PaintFoil()
    {
        var c = _paintedColor;
        var rnd = new Random(7);

        for (var y = 0; y < _ph; y++)
        {
            for (var x = 0; x < _pw; x++)
            {
                var t = (x / (double)_pw) * 0.65 + (y / (double)_ph) * 0.35;
                var shade = 0.92 + 0.08 * Math.Sin(t * 14);
                var grain = rnd.Next(-12, 13);

                var i = (y * _pw + x) * 4;
                _cover[i] = ClampByte(c.B * shade + grain);
                _cover[i + 1] = ClampByte(c.G * shade + grain);
                _cover[i + 2] = ClampByte(c.R * shade + grain);
                _cover[i + 3] = 255;
            }
        }
    }

    private void PaintNoise()
    {
        var c = _paintedColor;
        var rnd = new Random(11);

        for (var y = 0; y < _ph; y++)
        {
            var vertical = 1.05 - 0.15 * (y / (double)_ph);

            for (var x = 0; x < _pw; x++)
            {
                var grain = (rnd.NextDouble() + rnd.NextDouble() - 1) * 70;
                double speck = rnd.Next(70) == 0 ? 45 : 0;

                var i = (y * _pw + x) * 4;
                _cover[i] = ClampByte(c.B * vertical + grain + rnd.Next(-8, 9) + speck);
                _cover[i + 1] = ClampByte(c.G * vertical + grain + rnd.Next(-8, 9) + speck);
                _cover[i + 2] = ClampByte(c.R * vertical + grain + rnd.Next(-8, 9) + speck);
                _cover[i + 3] = 255;
            }
        }
    }

    private void PaintPattern()
    {
        var c = _paintedColor;
        var grainRandom = new Random(23);
        var layoutRandom = new Random(29);

        var top = Lighten(c, 0.25);
        var bottom = Darken(c, 0.08);

        for (var y = 0; y < _ph; y++)
        {
            var t = _ph > 1 ? y / (double)(_ph - 1) : 0;
            var r = top.R + (bottom.R - top.R) * t;
            var g = top.G + (bottom.G - top.G) * t;
            var b = top.B + (bottom.B - top.B) * t;

            for (var x = 0; x < _pw; x++)
            {
                var grain = grainRandom.Next(-3, 4);
                var i = (y * _pw + x) * 4;
                _cover[i] = ClampByte(b + grain);
                _cover[i + 1] = ClampByte(g + grain);
                _cover[i + 2] = ClampByte(r + grain);
                _cover[i + 3] = 255;
            }
        }

        var dark = Darken(c, 0.5);
        var light = Lighten(c, 1);
        var s = _scale;
        double cx = _pw / 2.0, cy = _ph / 2.0;
        var giftSize = Math.Min(_pw, _ph) * 0.34;

        var cell = 54 * s;
        for (var gy = cell / 2; gy < _ph + cell / 2; gy += cell)
        {
            for (var gx = cell / 2; gx < _pw + cell / 2; gx += cell)
            {
                var x = gx + (layoutRandom.NextDouble() - 0.5) * cell * 0.7;
                var y = gy + (layoutRandom.NextDouble() - 0.5) * cell * 0.7;
                var kind = layoutRandom.NextDouble();
                var rot = layoutRandom.NextDouble() * Math.PI * 2;
                var size = (8 + layoutRandom.NextDouble() * 8) * s;
                var whiteInk = layoutRandom.NextDouble() < 0.3;

                if (Math.Abs(x - cx) < giftSize * 0.7 && Math.Abs(y - cy) < giftSize * 0.7) continue;

                var ink = whiteInk ? light : dark;
                var alpha = whiteInk ? 0.32 : 0.2;
                var width = Math.Max(1.5, 1.8 * s);

                if (kind < 0.28)
                {
                    Stroke(StarPoints(x, y, size, rot), width, ink, alpha, closed: true);
                }
                else if (kind < 0.48)
                {
                    Stroke(EllipsePoints(x, y, size * 0.7, size * 0.7, 0), width, ink, alpha, closed: true);
                }
                else if (kind < 0.66)
                {
                    Stroke(LinePoints(x, y, size * 0.7, rot), width, ink, alpha, closed: false);
                    Stroke(LinePoints(x, y, size * 0.7, rot + Math.PI / 2), width, ink, alpha, closed: false);
                }
                else if (kind < 0.88)
                {
                    Stroke(SquigglePoints(x, y, size * 2.4, rot), width, ink, alpha, closed: false);
                }
                else
                {
                    Stroke([(x, y), (x + 0.01, y)], size * 0.5, ink, alpha, closed: false);
                }
            }
        }

        DrawGift(cx, cy, giftSize, dark);
    }

    private void DrawGift(double cx, double cy, double g, Color ink)
    {
        var width = Math.Max(2, g * 0.05);
        const double alpha = 0.3;

        double lidTop = cy - 0.22 * g, lidBottom = cy - 0.05 * g;
        var bottom = cy + 0.5 * g;
        double lidHalf = 0.46 * g, bodyHalf = 0.4 * g;

        Stroke([(cx - lidHalf, lidTop), (cx + lidHalf, lidTop), (cx + lidHalf, lidBottom), (cx - lidHalf, lidBottom)], width, ink, alpha, closed: true);
        Stroke([(cx - bodyHalf, lidBottom), (cx + bodyHalf, lidBottom), (cx + bodyHalf, bottom), (cx - bodyHalf, bottom)], width, ink, alpha, closed: true);
        Stroke([(cx, lidTop), (cx, bottom)], width, ink, alpha, closed: false);

        var bowY = lidTop - 0.09 * g;
        Stroke(EllipsePoints(cx - 0.15 * g, bowY, 0.15 * g, 0.09 * g, -0.45), width, ink, alpha, closed: true);
        Stroke(EllipsePoints(cx + 0.15 * g, bowY, 0.15 * g, 0.09 * g, 0.45), width, ink, alpha, closed: true);
    }

    private void PaintImage()
    {
        var src = _imgPixels!;
        int iw = _imgW, ih = _imgH;
        var k = Math.Max((double)_pw / iw, (double)_ph / ih);
        double ox = (iw - _pw / k) / 2, oy = (ih - _ph / k) / 2;

        for (var y = 0; y < _ph; y++)
        {
            var sy = Math.Clamp(oy + (y + 0.5) / k - 0.5, 0, ih - 1);
            int y0 = (int)sy, y1 = Math.Min(y0 + 1, ih - 1);
            var fy = sy - y0;

            for (var x = 0; x < _pw; x++)
            {
                var sx = Math.Clamp(ox + (x + 0.5) / k - 0.5, 0, iw - 1);
                int x0 = (int)sx, x1 = Math.Min(x0 + 1, iw - 1);
                var fx = sx - x0;

                var i = (y * _pw + x) * 4;
                int p00 = (y0 * iw + x0) * 4, p10 = (y0 * iw + x1) * 4;
                int p01 = (y1 * iw + x0) * 4, p11 = (y1 * iw + x1) * 4;

                for (var ch = 0; ch < 4; ch++)
                {
                    var top = src[p00 + ch] + (src[p10 + ch] - src[p00 + ch]) * fx;
                    var bot = src[p01 + ch] + (src[p11 + ch] - src[p01 + ch]) * fx;
                    _cover[i + ch] = ClampByte(top + (bot - top) * fy);
                }
            }
        }
    }

    private async Task LoadCoverImageAsync()
    {
        var uri = CoverImageUri;
        var version = ++_imageVersion;

        byte[]? pixels = null;
        int w = 0, h = 0;
        Color avg = default;

        if (uri is not null)
        {
            try
            {
                using var stream = await OpenImageStreamAsync(uri);
                var decoder = await BitmapDecoder.CreateAsync(stream);

                var s = Math.Min(1.0, MaxBitmapSide / Math.Max(decoder.PixelWidth, decoder.PixelHeight));
                var transform = new BitmapTransform
                {
                    ScaledWidth = (uint)Math.Max(1, Math.Round(decoder.PixelWidth * s)),
                    ScaledHeight = (uint)Math.Max(1, Math.Round(decoder.PixelHeight * s)),
                    InterpolationMode = BitmapInterpolationMode.Fant
                };

                var data = await decoder.GetPixelDataAsync(
                    BitmapPixelFormat.Bgra8,
                    BitmapAlphaMode.Premultiplied,
                    transform,
                    ExifOrientationMode.IgnoreExifOrientation,
                    ColorManagementMode.DoNotColorManage);

                pixels = data.DetachPixelData();
                w = (int)transform.ScaledWidth;
                h = (int)transform.ScaledHeight;
                avg = AverageImageColor(pixels);
            }
            catch
            {
                pixels = null;
            }
        }

        if (version != _imageVersion) return;

        _imgPixels = pixels;
        _imgW = w;
        _imgH = h;
        _imgAvg = avg;

        BuildBitmap();
        UpdateVisualStates(false);
    }

    private static async Task<IRandomAccessStream> OpenImageStreamAsync(Uri uri)
    {
        if (uri.Scheme is "http" or "https")
        {
            return await RandomAccessStreamReference.CreateFromUri(uri).OpenReadAsync();
        }

        var file = uri.Scheme is "ms-appx" or "ms-appdata"
            ? await StorageFile.GetFileFromApplicationUriAsync(uri)
            : await StorageFile.GetFileFromPathAsync(uri.LocalPath);
        return await file.OpenReadAsync();
    }

    private static Color AverageImageColor(byte[] bgra)
    {
        var count = bgra.Length / 4;
        if (count == 0) return default;

        var stride = Math.Max(1, count / 4096);
        long b = 0, g = 0, r = 0;
        var n = 0;
        for (var p = 0; p < count; p += stride, n++)
        {
            b += bgra[p * 4];
            g += bgra[p * 4 + 1];
            r += bgra[p * 4 + 2];
        }

        return Color.FromArgb(255, (byte)(r / n), (byte)(g / n), (byte)(b / n));
    }

    private static byte ClampByte(double v)
    {
        return (byte)Math.Clamp((int)Math.Round(v), 0, 255);
    }

    private static Color Lighten(Color c, double t)
    {
        return Color.FromArgb(255, ClampByte(c.R + (255 - c.R) * t), ClampByte(c.G + (255 - c.G) * t), ClampByte(c.B + (255 - c.B) * t));
    }

    private static Color Darken(Color c, double t)
    {
        return Color.FromArgb(255, ClampByte(c.R * (1 - t)), ClampByte(c.G * (1 - t)), ClampByte(c.B * (1 - t)));
    }

    private static List<(double X, double Y)> LinePoints(double cx, double cy, double half, double rot)
    {
        double dx = Math.Cos(rot) * half, dy = Math.Sin(rot) * half;
        return [(cx - dx, cy - dy), (cx + dx, cy + dy)];
    }

    private static List<(double X, double Y)> StarPoints(double cx, double cy, double r, double rot)
    {
        var pts = new List<(double X, double Y)>(10);
        for (var i = 0; i < 10; i++)
        {
            var ang = rot + i * Math.PI / 5 - Math.PI / 2;
            var rr = i % 2 == 0 ? r : r * 0.45;
            pts.Add((cx + Math.Cos(ang) * rr, cy + Math.Sin(ang) * rr));
        }
        return pts;
    }

    private static List<(double X, double Y)> EllipsePoints(double cx, double cy, double rx, double ry, double rot)
    {
        const int n = 24;
        double cos = Math.Cos(rot), sin = Math.Sin(rot);
        var pts = new List<(double X, double Y)>(n);
        for (var i = 0; i < n; i++)
        {
            var a = i * 2 * Math.PI / n;
            double px = Math.Cos(a) * rx, py = Math.Sin(a) * ry;
            pts.Add((cx + px * cos - py * sin, cy + px * sin + py * cos));
        }
        return pts;
    }

    private static List<(double X, double Y)> SquigglePoints(double cx, double cy, double length, double rot)
    {
        const int n = 28;
        double cos = Math.Cos(rot), sin = Math.Sin(rot);
        var pts = new List<(double X, double Y)>(n);
        for (var i = 0; i < n; i++)
        {
            var t = i / (double)(n - 1);
            var px = (t - 0.5) * length;
            var py = Math.Sin(t * 2.5 * 2 * Math.PI) * length * 0.14;
            pts.Add((cx + px * cos - py * sin, cy + px * sin + py * cos));
        }
        return pts;
    }

    private void Stroke(List<(double X, double Y)> pts, double width, Color ink, double alpha, bool closed)
    {
        if (pts.Count < 2) return;

        var half = width / 2;
        var x0 = Math.Max(0, (int)Math.Floor(pts.Min(p => p.X) - half - 1));
        var x1 = Math.Min(_pw - 1, (int)Math.Ceiling(pts.Max(p => p.X) + half + 1));
        var y0 = Math.Max(0, (int)Math.Floor(pts.Min(p => p.Y) - half - 1));
        var y1 = Math.Min(_ph - 1, (int)Math.Ceiling(pts.Max(p => p.Y) + half + 1));
        if (x0 > x1 || y0 > y1) return;

        var bw = x1 - x0 + 1;
        var coverage = new float[bw * (y1 - y0 + 1)];
        var segments = closed ? pts.Count : pts.Count - 1;

        for (var s = 0; s < segments; s++)
        {
            var (ax, ay) = pts[s];
            var (bx, by) = pts[(s + 1) % pts.Count];

            var sx0 = Math.Max(x0, (int)Math.Floor(Math.Min(ax, bx) - half - 1));
            var sx1 = Math.Min(x1, (int)Math.Ceiling(Math.Max(ax, bx) + half + 1));
            var sy0 = Math.Max(y0, (int)Math.Floor(Math.Min(ay, by) - half - 1));
            var sy1 = Math.Min(y1, (int)Math.Ceiling(Math.Max(ay, by) + half + 1));

            for (var y = sy0; y <= sy1; y++)
            {
                for (var x = sx0; x <= sx1; x++)
                {
                    var d = DistanceToSegment(x + 0.5, y + 0.5, ax, ay, bx, by);
                    var c = (float)Math.Clamp(half + 0.5 - d, 0, 1);
                    var ci = (y - y0) * bw + (x - x0);
                    if (c > coverage[ci]) coverage[ci] = c;
                }
            }
        }

        for (var y = y0; y <= y1; y++)
        {
            for (var x = x0; x <= x1; x++)
            {
                var c = coverage[(y - y0) * bw + (x - x0)];
                if (c <= 0) continue;

                var a = c * alpha;
                var i = (y * _pw + x) * 4;
                _cover[i] = ClampByte(_cover[i] * (1 - a) + ink.B * a);
                _cover[i + 1] = ClampByte(_cover[i + 1] * (1 - a) + ink.G * a);
                _cover[i + 2] = ClampByte(_cover[i + 2] * (1 - a) + ink.R * a);
            }
        }
    }

    private static double DistanceToSegment(double px, double py, double ax, double ay, double bx, double by)
    {
        double dx = bx - ax, dy = by - ay;
        var len2 = dx * dx + dy * dy;
        var t = len2 <= 0 ? 0 : Math.Clamp(((px - ax) * dx + (py - ay) * dy) / len2, 0, 1);
        double qx = ax + dx * t - px, qy = ay + dy * t - py;
        return Math.Sqrt(qx * qx + qy * qy);
    }

    private void Compose(int index)
    {
        int keep = _mask[index];
        for (int i = index * 4, end = i + 4; i < end; i++)
        {
            _pixels[i] = (byte)(_cover[i] * keep / 255);
        }
    }

    private void Upload(int y0, int y1)
    {
        if (_bitmap is null || y1 < y0) return;

        var offset = y0 * _pw * 4;
        var count = (y1 - y0 + 1) * _pw * 4;

        _pixels.CopyTo(offset, _bitmap.PixelBuffer, (uint)offset, count);
        _bitmap.Invalidate();
    }

    private sealed partial class Particle
    {
        public required Shape Shape { get; init; }
        public required CompositeTransform Transform { get; init; }
        public double X, Y, Vx, Vy, Rotation, Spin, Flip, Age, Life;
    }
}
