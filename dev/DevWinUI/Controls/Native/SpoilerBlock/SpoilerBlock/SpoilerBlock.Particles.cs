using Microsoft.UI.Dispatching;

namespace DevWinUI;

public sealed partial class SpoilerBlock
{
    private const float RippleOpacity = 0.35f;

    private static readonly TimeSpan ResizeDebounce = TimeSpan.FromMilliseconds(100);

    private static readonly SpoilerParticleProfile Profile = new(
        PhaseCount: 8,
        MinCount: 0,
        MaxCount: 1600,
        TwinkleMs: 1200,
        TwinkleRangeMs: 1600,
        TwinkleDelayMs: 1500,
        Drift: true,
        DriftMs: 5000,
        DriftRangeMs: 4000);

    private readonly List<SpriteVisual> _sprites = [];
    private readonly List<ContainerVisual> _phases = [];
    private readonly List<CompositionObject> _transient = [];

    private ContainerVisual? _container;
    private CompositionRoundedRectangleGeometry? _clipGeometry;
    private CompositionGeometricClip? _clip;
    private readonly SpoilerBlockEngineDebouncer _debounce;

    private void OnParticleFillChanged(DependencyObject sender, DependencyProperty dp)
    {
        OnParticleColorSourceChanged();
    }

    private void OnParticleColorSourceChanged()
    {
        if (!_loaded || IsRevealed)
        {
            return;
        }

        if (_container is null)
        {
            ScheduleRebuild();
        }
        else
        {
            ApplyParticleColors();
        }
    }

    private void ScheduleRebuild()
    {
        _debounce.Schedule(DispatcherQueue);
    }

    private void OnDebounceElapsed()
    {
        if (_loaded && !IsRevealed)
        {
            RebuildParticles();
        }
    }

    private void RebuildParticles()
    {
        RebuildParticles(false, null);
    }

    private void RebuildParticles(bool converge, Vector2? origin)
    {
        _debounce?.Stop();
        ReleaseParticles();

        if (!_loaded
            || IsRevealed
            || _particleHost is null
            || CoverStyle != SpoilerBlockCoverStyle.Particles
            || !TryGetParticleColor(out _))
        {
            return;
        }

        var width = (float)ActualWidth;
        var height = (float)ActualHeight;

        if (width < 8f || height < 8f)
        {
            return;
        }

        var compositor = ElementCompositionPreview.GetElementVisual(_particleHost).Compositor;

        var options = SpoilerParticleOptions.Create(IsAnimated, ParticleDensity, ParticleMinSize, ParticleMaxSize, AccentParticleRatio);

        _palette.CreateBrushes(compositor);
        ApplyParticleColors();

        _clipGeometry = compositor.CreateRoundedRectangleGeometry();
        _clip = compositor.CreateGeometricClip(_clipGeometry);
        _container = compositor.CreateContainerVisual();
        _container.Clip = _clip;
        UpdateParticleBounds();

        SpoilerBlockEngineParticleField.Populate(_container, new Vector2(width, height), options, Profile, _palette.NormalBrush!, _palette.AccentBrush!, _phases, _sprites);

        ElementCompositionPreview.SetElementChildVisual(_particleHost, _container);

        if (converge && options.Animate)
        {
            PlayConverge(compositor, origin);
        }

        UpdateParticlePlayback();
    }

    private void PlayConverge(Compositor compositor, Vector2? origin)
    {
        if (_container is null)
        {
            return;
        }

        var size = _container.Size;
        var center = new Vector3(ClampOrigin(origin ?? (size / 2f), size), 0f);
        var easing = compositor.CreateCubicBezierEasingFunction(new Vector2(0.2f, 0f), new Vector2(0f, 1f));
        var random = Random.Shared;

        var fadeIn = compositor.CreateScalarKeyFrameAnimation();
        fadeIn.InsertKeyFrame(0f, 0f);
        fadeIn.InsertKeyFrame(1f, 1f, easing);
        fadeIn.Duration = TimeSpan.FromMilliseconds(350);
        _container.StartAnimation("Opacity", fadeIn);

        foreach (var phase in _phases)
        {
            var spread = 1.08f + ((float)random.NextDouble() * 0.14f);

            phase.CenterPoint = center;

            var scale = compositor.CreateVector3KeyFrameAnimation();
            scale.InsertKeyFrame(0f, new Vector3(spread, spread, 1f));
            scale.InsertKeyFrame(1f, Vector3.One, easing);
            scale.Duration = TimeSpan.FromMilliseconds(300 + random.Next(150));
            phase.StartAnimation("Scale", scale);
        }
    }

    private void PlayRevealEffects(Vector2? requestedOrigin)
    {
        var width = (float)ActualWidth;
        var height = (float)ActualHeight;

        if (_particleHost is null || width < 8f || height < 8f)
        {
            ReleaseParticles();
            return;
        }

        var compositor = ElementCompositionPreview.GetElementVisual(_particleHost).Compositor;

        if (_container is null)
        {
            _container = compositor.CreateContainerVisual();
            ElementCompositionPreview.SetElementChildVisual(_particleHost, _container);
        }

        var target = _container;
        var size = new Vector2(width, height);
        var origin = ClampOrigin(requestedOrigin ?? (size / 2f), size);

        target.Size = size;
        target.Clip = null;

        var batch = compositor.CreateScopedBatch(CompositionBatchTypes.Animation);

        DispersePhases(compositor, origin);

        AddRipple(compositor, target, size, origin);

        batch.End();
        batch.Completed += (_, _) =>
        {
            DispatcherQueue.TryEnqueue(() =>
            {
                batch.Dispose();

                if (ReferenceEquals(_container, target) && IsRevealed)
                {
                    ReleaseParticles();
                }
            });
        };
    }

    private void DispersePhases(Compositor compositor, Vector2 origin)
    {
        var easing = compositor.CreateCubicBezierEasingFunction(new Vector2(0.2f, 0f), new Vector2(0f, 1f));
        var center = new Vector3(origin, 0f);
        var random = Random.Shared;

        foreach (var phase in _phases)
        {
            var duration = TimeSpan.FromMilliseconds(260 + random.Next(200));
            var spread = 1.06f + ((float)random.NextDouble() * 0.14f);

            phase.CenterPoint = center;

            var scale = compositor.CreateVector3KeyFrameAnimation();
            scale.InsertKeyFrame(1f, new Vector3(spread, spread, 1f), easing);
            scale.Duration = duration;
            phase.StartAnimation("Scale", scale);

            var move = compositor.CreateVector3KeyFrameAnimation();
            move.InsertKeyFrame(1f, new Vector3(
                ((float)random.NextDouble() * 20f) - 10f,
                -8f - ((float)random.NextDouble() * 20f),
                0f), easing);
            move.Duration = duration;
            phase.StartAnimation("Offset", move);

            var fade = compositor.CreateScalarKeyFrameAnimation();
            fade.InsertKeyFrame(1f, 0f, easing);
            fade.Duration = duration;
            phase.StartAnimation("Opacity", fade);
        }
    }

    private void AddRipple(Compositor compositor, ContainerVisual target, Vector2 size, Vector2 origin)
    {
        if (!_palette.TryGetAccentColor(ParticleAccentBrush, out var color) && !TryGetParticleColor(out color))
        {
            return;
        }

        var cornerRadius = (float)CornerRadius.TopLeft;

        var brush = compositor.CreateColorBrush(color);

        var bounds = compositor.CreateRoundedRectangleGeometry();
        bounds.Size = size;
        bounds.CornerRadius = new Vector2(cornerRadius, cornerRadius);

        var clip = compositor.CreateGeometricClip(bounds);

        var ellipse = compositor.CreateEllipseGeometry();
        ellipse.Center = origin;
        ellipse.Radius = Vector2.Zero;

        var shape = compositor.CreateSpriteShape(ellipse);
        shape.FillBrush = brush;

        var visual = compositor.CreateShapeVisual();
        visual.Size = size;
        visual.Clip = clip;
        visual.Opacity = RippleOpacity;
        visual.Shapes.Add(shape);

        target.Children.InsertAtBottom(visual);

        _transient.Add(visual);
        _transient.Add(shape);
        _transient.Add(ellipse);
        _transient.Add(clip);
        _transient.Add(bounds);
        _transient.Add(brush);

        var radius = MaxDistanceToCorner(size, origin);
        var easing = compositor.CreateCubicBezierEasingFunction(new Vector2(0.1f, 0.9f), new Vector2(0.2f, 1f));
        var duration = TimeSpan.FromMilliseconds(450);

        var grow = compositor.CreateVector2KeyFrameAnimation();
        grow.InsertKeyFrame(0f, Vector2.Zero);
        grow.InsertKeyFrame(1f, new Vector2(radius, radius), easing);
        grow.Duration = duration;
        ellipse.StartAnimation("Radius", grow);

        var fade = compositor.CreateScalarKeyFrameAnimation();
        fade.InsertKeyFrame(0f, RippleOpacity);
        fade.InsertKeyFrame(1f, 0f, easing);
        fade.Duration = duration;
        visual.StartAnimation("Opacity", fade);
    }

    private static float MaxDistanceToCorner(Vector2 size, Vector2 origin)
    {
        var topLeft = Vector2.Distance(origin, Vector2.Zero);
        var topRight = Vector2.Distance(origin, new Vector2(size.X, 0f));
        var bottomLeft = Vector2.Distance(origin, new Vector2(0f, size.Y));
        var bottomRight = Vector2.Distance(origin, size);

        return Math.Max(Math.Max(topLeft, topRight), Math.Max(bottomLeft, bottomRight));
    }

    private static Vector2 ClampOrigin(Vector2 origin, Vector2 size)
    {
        return Vector2.Clamp(origin, Vector2.Zero, size);
    }

    private bool TryGetParticleColor(out Color color)
    {
        return _palette.TryGetParticleColor(ParticleBrush, null, out color);
    }

    private void ApplyParticleColors()
    {
        _palette.Apply(ParticleBrush, ParticleAccentBrush, null, out _);
    }

    private void UpdateParticleBounds()
    {
        if (_container is null || _clipGeometry is null)
        {
            return;
        }

        var size = new Vector2((float)ActualWidth, (float)ActualHeight);
        var radius = (float)CornerRadius.TopLeft;

        _container.Size = size;
        _clipGeometry.Size = size;
        _clipGeometry.CornerRadius = new Vector2(radius, radius);
    }

    private void UpdateParticlePlayback()
    {
        if (IsRevealed)
        {
            return;
        }

        var play = IsEnabled && _isInViewport;

        foreach (var phase in _phases)
        {
            SetPlayback(phase.TryGetAnimationController("Opacity"), play);
            SetPlayback(phase.TryGetAnimationController("Offset"), play);
        }
    }

    private static void SetPlayback(AnimationController? controller, bool play)
    {
        if (controller is null)
        {
            return;
        }

        if (play)
        {
            controller.Resume();
        }
        else
        {
            controller.Pause();
        }
    }

    private void ReleaseParticles()
    {
        if (_particleHost != null)
        {
            ElementCompositionPreview.SetElementChildVisual(_particleHost, null);
        }

        foreach (var sprite in _sprites)
        {
            sprite.Dispose();
        }

        foreach (var phase in _phases)
        {
            phase.Dispose();
        }

        foreach (var item in _transient)
        {
            item.Dispose();
        }

        _sprites.Clear();
        _phases.Clear();
        _transient.Clear();

        _container?.Dispose();
        _clip?.Dispose();
        _clipGeometry?.Dispose();
        _palette.DisposeBrushes();

        _container = null;
        _clip = null;
        _clipGeometry = null;
    }
}
