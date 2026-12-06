using Microsoft.UI.Xaml.Shapes;

namespace DevWinUI;

internal sealed partial class SpoilerBlockEngineParticlePalette(DependencyPropertyChangedCallback onFillChanged)
{
    private readonly SpoilerBlockEngineShapePart _particle = new SpoilerBlockEngineShapePart(onFillChanged);
    private readonly SpoilerBlockEngineShapePart _accent = new SpoilerBlockEngineShapePart(onFillChanged);

    public CompositionColorBrush? NormalBrush { get; private set; }

    public CompositionColorBrush? AccentBrush { get; private set; }

    public void Attach(Shape? particle, Shape? accent)
    {
        _particle.Attach(particle);
        _accent.Attach(accent);
    }

    public bool TryGetParticleColor(Brush? particleBrush, Brush? fallback, out Color color)
    {
        return SpoilerBlockEngineColors.TryGet(particleBrush ?? _particle.Fill, out color) || SpoilerBlockEngineColors.TryGet(fallback, out color);
    }

    public bool TryGetAccentColor(Brush? accentBrush, out Color color)
    {
        return SpoilerBlockEngineColors.TryGet(accentBrush ?? _accent.Fill, out color);
    }

    public void CreateBrushes(Compositor compositor)
    {
        DisposeBrushes();

        NormalBrush = compositor.CreateColorBrush();
        AccentBrush = compositor.CreateColorBrush();
    }

    public bool Apply(Brush? particleBrush, Brush? accentBrush, Brush? fallback, out Color normal)
    {
        normal = default;

        if (NormalBrush is null || AccentBrush is null || !TryGetParticleColor(particleBrush, fallback, out normal))
        {
            return false;
        }

        NormalBrush.Color = normal;
        AccentBrush.Color = TryGetAccentColor(accentBrush, out var accent) ? accent : normal;

        return true;
    }

    public void DisposeBrushes()
    {
        NormalBrush?.Dispose();
        AccentBrush?.Dispose();

        NormalBrush = null;
        AccentBrush = null;
    }
}
