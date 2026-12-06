namespace DevWinUIGallery.Views;

public sealed partial class SpoilerTextBlockPage : Page
{
    public SpoilerTextBlockPage()
    {
        InitializeComponent();
    }

    private void Inline_ResetRequested(object? sender, EventArgs e)
    {
        InlineSpoiler.Hide();
        LinkSpoiler.Hide();
        InlineSpoiler.RevealTogether = false;
        InlineSpoiler.IsHoverEnabled = true;
        InlineSpoiler.IsTextSelectionEnabled = false;
        InlineSpoiler.IsAnimated = true;
        InlineSpoiler.ParticleDensity = 1;
        InlineSpoiler.AccentParticleRatio = 0.12;
    }
}
