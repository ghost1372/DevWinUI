namespace DevWinUI;

[TemplatePart(Name = PartTopBackText, Type = typeof(TextBlock))]
[TemplatePart(Name = PartBottomBackText, Type = typeof(TextBlock))]
[TemplatePart(Name = PartTopFlapText, Type = typeof(TextBlock))]
[TemplatePart(Name = PartBottomFlapText, Type = typeof(TextBlock))]
[TemplatePart(Name = PartTopScale, Type = typeof(Microsoft.UI.Xaml.Media.ScaleTransform))]
[TemplatePart(Name = PartBottomScale, Type = typeof(Microsoft.UI.Xaml.Media.ScaleTransform))]
[TemplatePart(Name = PartTopProjection, Type = typeof(Microsoft.UI.Xaml.Media.PlaneProjection))]
[TemplatePart(Name = PartBottomProjection, Type = typeof(Microsoft.UI.Xaml.Media.PlaneProjection))]
[TemplatePart(Name = PartTopShade, Type = typeof(UIElement))]
[TemplatePart(Name = PartBottomShade, Type = typeof(UIElement))]
public partial class SplitFlapDisplayCharacter : Control
{
    public const string CharacterSet = " ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-./:";

    private const string PartTopBackText = "PART_TopBackText";
    private const string PartBottomBackText = "PART_BottomBackText";
    private const string PartTopFlapText = "PART_TopFlapText";
    private const string PartBottomFlapText = "PART_BottomFlapText";
    private const string PartTopScale = "PART_TopScale";
    private const string PartBottomScale = "PART_BottomScale";
    private const string PartTopProjection = "PART_TopProjection";
    private const string PartBottomProjection = "PART_BottomProjection";
    private const string PartTopShade = "PART_TopShade";
    private const string PartBottomShade = "PART_BottomShade";

    private const string Flip2DState = "Flip2D";
    private const string Flip3DState = "Flip3D";

    private const double ShadeMax = 0.55;

    private readonly Storyboard _storyboard = new();
    private readonly DoubleAnimation _fall;
    private readonly DoubleAnimation _land;
    private readonly DoubleAnimation _fallTilt;
    private readonly DoubleAnimation _landTilt;
    private readonly DoubleAnimation _fallShade;
    private readonly DoubleAnimation _landShade;
    private readonly DoubleAnimation[] _fallAnimations;
    private readonly DoubleAnimation[] _landAnimations;

    private TextBlock? _topBackText;
    private TextBlock? _bottomBackText;
    private TextBlock? _topFlapText;
    private TextBlock? _bottomFlapText;

    private int _current;
    private int _target;
    private int _next;
    private bool _animating;
    private bool _isLoaded;

    public SplitFlapDisplayCharacter()
    {
        DefaultStyleKey = typeof(SplitFlapDisplayCharacter);

        _fall = CreateAnimation("ScaleY", 1, 0, EasingMode.EaseIn);
        _land = CreateAnimation("ScaleY", 0, 1, EasingMode.EaseOut);
        _fallTilt = CreateAnimation("RotationX", 0, -90, EasingMode.EaseIn);
        _landTilt = CreateAnimation("RotationX", 90, 0, EasingMode.EaseOut);
        _fallShade = CreateAnimation("Opacity", 0, ShadeMax, EasingMode.EaseIn);
        _landShade = CreateAnimation("Opacity", ShadeMax, 0, EasingMode.EaseOut);

        _fallAnimations = [_fall, _fallTilt, _fallShade];
        _landAnimations = [_land, _landTilt, _landShade];

        ConfigureStoryboard();
        _storyboard.Completed += OnStepCompleted;

        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    public bool IsFlipping
    {
        get { return _animating || _current != _target; }
    }

    internal event EventHandler? Settled;

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _storyboard.Stop();
        _animating = false;

        _topBackText = GetTemplateChild(PartTopBackText) as TextBlock;
        _bottomBackText = GetTemplateChild(PartBottomBackText) as TextBlock;
        _topFlapText = GetTemplateChild(PartTopFlapText) as TextBlock;
        _bottomFlapText = GetTemplateChild(PartBottomFlapText) as TextBlock;

        Storyboard.SetTarget(_fall, GetTemplateChild(PartTopScale));
        Storyboard.SetTarget(_land, GetTemplateChild(PartBottomScale));
        Storyboard.SetTarget(_fallTilt, GetTemplateChild(PartTopProjection));
        Storyboard.SetTarget(_landTilt, GetTemplateChild(PartBottomProjection));
        Storyboard.SetTarget(_fallShade, GetTemplateChild(PartTopShade));
        Storyboard.SetTarget(_landShade, GetTemplateChild(PartBottomShade));

        UpdateFlipModeState();
        ShowGlyph(_current);
        StartStep();
    }

    private static DoubleAnimation CreateAnimation(string property, double from, double to, EasingMode mode)
    {
        var animation = new DoubleAnimation
        {
            From = from,
            To = to,
            EasingFunction = new QuadraticEase { EasingMode = mode }
        };
        Storyboard.SetTargetProperty(animation, property);
        return animation;
    }

    private void ConfigureStoryboard()
    {
        _storyboard.Children.Clear();
        if (Use3DFlip)
        {
            _storyboard.Children.Add(_fallTilt);
            _storyboard.Children.Add(_landTilt);
        }
        else
        {
            _storyboard.Children.Add(_fall);
            _storyboard.Children.Add(_land);
        }
        _storyboard.Children.Add(_fallShade);
        _storyboard.Children.Add(_landShade);
    }

    private void UpdateFlipModeState()
    {
        VisualStateManager.GoToState(this, Use3DFlip ? Flip3DState : Flip2DState, false);
    }

    private void UpdateTarget()
    {
        var value = Character;
        var index = 0;
        if (!string.IsNullOrEmpty(value))
        {
            index = CharacterSet.IndexOf(char.ToUpperInvariant(value[0]));
            if (index < 0)
            {
                index = 0;
            }
        }

        _target = index;
        StartStep();
    }

    private void ApplyFlipMode()
    {
        _storyboard.Stop();
        _animating = false;

        ConfigureStoryboard();
        UpdateFlipModeState();
        ShowGlyph(_current);
        StartStep();
    }

    private void StartStep()
    {
        if (_animating || !_isLoaded || _current == _target)
        {
            return;
        }

        _animating = true;

        _next = (_current + 1) % CharacterSet.Length;
        var oldGlyph = Glyph(_current);
        var newGlyph = Glyph(_next);

        SetFaces(newGlyph, oldGlyph, oldGlyph, newGlyph);

        var half = TimeSpan.FromMilliseconds(Math.Max(5, FlipDuration));
        foreach (var animation in _fallAnimations)
        {
            animation.Duration = half;
        }
        foreach (var animation in _landAnimations)
        {
            animation.BeginTime = half;
            animation.Duration = half;
        }

        _storyboard.Begin();
    }

    private void OnStepCompleted(object? sender, object e)
    {
        _storyboard.Stop();
        _current = _next;
        ShowGlyph(_current);
        _animating = false;

        if (_current == _target)
        {
            Settled?.Invoke(this, EventArgs.Empty);
        }
        else
        {
            StartStep();
        }
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _isLoaded = true;
        StartStep();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _isLoaded = false;
        _storyboard.Stop();
        _animating = false;
        _current = _target;
        ShowGlyph(_current);
    }

    private static string Glyph(int index)
    {
        return CharacterSet[index].ToString();
    }

    private void ShowGlyph(int index)
    {
        var glyph = Glyph(index);
        SetFaces(glyph, glyph, glyph, glyph);
    }

    private void SetFaces(string topBack, string bottomBack, string topFlap, string bottomFlap)
    {
        _topBackText?.Text = topBack;
        _bottomBackText?.Text = bottomBack;
        _topFlapText?.Text = topFlap;
        _bottomFlapText?.Text = bottomFlap;
    }
}
