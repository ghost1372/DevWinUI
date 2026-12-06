namespace DevWinUI;

internal readonly record struct SpoilerParticleOptions(bool Animate, float MinSize, float MaxSize, double AccentRatio, double Density)
{
    public static SpoilerParticleOptions Create(bool isAnimated, double density, double minSize, double maxSize, double accentRatio)
    {
        var min = (float)Math.Clamp(minSize, 0.5d, 8d);
        var max = (float)Math.Clamp(maxSize, min, 8d);
        return new SpoilerParticleOptions(isAnimated, min, max, Math.Clamp(accentRatio, 0d, 1d), Math.Clamp(density, 0.1d, 4d));
    }
}

internal readonly record struct SpoilerParticleProfile(
    int PhaseCount,
    int MinCount,
    int MaxCount,
    int TwinkleMs,
    int TwinkleRangeMs,
    int TwinkleDelayMs,
    bool Drift = false,
    int DriftMs = 0,
    int DriftRangeMs = 0);

internal static partial class SpoilerBlockEngineParticleField
{
    private const double ParticleArea = 70d;
    private const float DriftAmplitude = 3f;

    public static void Populate(
        ContainerVisual field,
        Vector2 size,
        in SpoilerParticleOptions options,
        in SpoilerParticleProfile profile,
        CompositionBrush normalBrush,
        CompositionBrush accentBrush,
        List<ContainerVisual>? phases = null,
        List<SpriteVisual>? sprites = null)
    {
        var compositor = field.Compositor;
        var random = Random.Shared;
        var easing = compositor.CreateCubicBezierEasingFunction(new Vector2(0.37f, 0f), new Vector2(0.63f, 1f));
        var created = new List<ContainerVisual>(profile.PhaseCount);

        for (var p = 0; p < profile.PhaseCount; p++)
        {
            var phase = compositor.CreateContainerVisual();

            if (options.Animate)
            {
                var twinkle = compositor.CreateScalarKeyFrameAnimation();
                twinkle.InsertKeyFrame(0f, 0.15f, easing);
                twinkle.InsertKeyFrame(0.5f, 1f, easing);
                twinkle.InsertKeyFrame(1f, 0.15f, easing);
                twinkle.Duration = TimeSpan.FromMilliseconds(profile.TwinkleMs + random.Next(profile.TwinkleRangeMs));
                twinkle.DelayTime = TimeSpan.FromMilliseconds(random.Next(profile.TwinkleDelayMs));
                twinkle.DelayBehavior = AnimationDelayBehavior.SetInitialValueBeforeDelay;
                twinkle.IterationBehavior = AnimationIterationBehavior.Forever;
                phase.StartAnimation("Opacity", twinkle);

                if (profile.Drift)
                {
                    var drift = compositor.CreateVector3KeyFrameAnimation();
                    drift.InsertKeyFrame(0f, Vector3.Zero);
                    drift.InsertKeyFrame(0.33f, RandomDrift(random), easing);
                    drift.InsertKeyFrame(0.66f, RandomDrift(random), easing);
                    drift.InsertKeyFrame(1f, Vector3.Zero, easing);
                    drift.Duration = TimeSpan.FromMilliseconds(profile.DriftMs + random.Next(profile.DriftRangeMs));
                    drift.IterationBehavior = AnimationIterationBehavior.Forever;
                    phase.StartAnimation("Offset", drift);
                }
            }
            else
            {
                phase.Opacity = 0.5f + ((float)random.NextDouble() * 0.5f);
            }

            field.Children.InsertAtTop(phase);
            created.Add(phase);
        }

        phases?.AddRange(created);

        var count = (int)Math.Clamp(size.X * size.Y / ParticleArea * options.Density, profile.MinCount, profile.MaxCount);

        for (var i = 0; i < count; i++)
        {
            var particle = options.MinSize + ((float)random.NextDouble() * (options.MaxSize - options.MinSize));

            var sprite = compositor.CreateSpriteVisual();
            sprite.Size = new Vector2(particle, particle);
            sprite.Offset = new Vector3(
                (float)random.NextDouble() * Math.Max(0f, size.X - particle),
                (float)random.NextDouble() * Math.Max(0f, size.Y - particle),
                0f);
            sprite.Brush = random.NextDouble() < options.AccentRatio ? accentBrush : normalBrush;
            sprite.Opacity = 0.35f + ((float)random.NextDouble() * 0.65f);

            created[random.Next(created.Count)].Children.InsertAtTop(sprite);
            sprites?.Add(sprite);
        }
    }

    private static Vector3 RandomDrift(Random random)
    {
        return new Vector3(
            (((float)random.NextDouble() * 2f) - 1f) * DriftAmplitude,
            (((float)random.NextDouble() * 2f) - 1f) * DriftAmplitude,
            0f);
    }
}
