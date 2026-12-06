namespace DevWinUIGallery.Views;

public sealed partial class SpoilerBlockPage : Page
{
    public SpoilerBlockPage()
    {
        InitializeComponent();
    }

    private void Main_IsRevealedChanged(object? sender, bool e)
    {
        StatusText.Text = e ? "Revealed" : "Hidden";
    }

    private async void WarningSpoiler_Revealing(object? sender, SpoilerBlockRevealingEventArgs e)
    {
        var deferral = e.GetDeferral();

        try
        {
            var dialog = new ContentDialog
            {
                XamlRoot = XamlRoot,
                Title = "Content warning",
                Content = "This spoiler describes intense scenes. Show it anyway?",
                PrimaryButtonText = "Show",
                CloseButtonText = "Cancel",
                DefaultButton = ContentDialogButton.Close
            };

            e.Cancel = await dialog.ShowAsync() != ContentDialogResult.Primary;
        }
        finally
        {
            deferral.Complete();
        }
    }

    private void SpoilerBlock_ResetRequested(object? sender, EventArgs e)
    {
        Main.Hide();
        Main.CanUserHide = true;
        Main.HideWhenWindowDeactivated = false;
        Main.IsEnabled = true;
        Main.HintText = "Reveal spoiler";
        Main.IsAnimated = true;
        Main.ParticleDensity = 1;
        Main.ParticleMinSize = 1;
        Main.ParticleMaxSize = 2.4;
        Main.AccentParticleRatio = 0.12;
    }

    private void Groups_ResetRequested(object? sender, EventArgs e)
    {
        foreach (var spoiler in new[] { Episode1, Episode2, Answer1, Answer2, Answer3 })
        {
            spoiler.Hide();
        }
    }
}
