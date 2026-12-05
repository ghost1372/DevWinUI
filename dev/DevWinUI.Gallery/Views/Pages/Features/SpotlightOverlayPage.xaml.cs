namespace DevWinUIGallery.Views;

public sealed partial class SpotlightOverlayPage : Page
{
    private readonly object? _tourCallout;

    public SpotlightOverlayPage()
    {
        InitializeComponent();

        _tourCallout = Spotlight.CalloutContent;

        Spotlight.Steps.AddRange(new[]
        {
            new SpotlightOverlayStep(SearchBox, "Search", "Find any project, task or teammate in one place."),
            new SpotlightOverlayStep(NewButton, "New project", "Start a fresh project from here."),
            new SpotlightOverlayStep(ShareButton, "Share", "Invite people or copy a link."),
            new SpotlightOverlayStep(Avatar, "Your profile", "Account, settings and sign-out live here.")
            {
                Shape = SpotlightOverlayShape.Circle,
                Padding = new Thickness(6)
            },
            new SpotlightOverlayStep(StatsCard, "Stats", "A quick summary of how the week is going.") { Placement = SpotlightOverlayPlacement.Right },
            new SpotlightOverlayStep(ActivityCard, "Activity", "Everything your team changed recently.") { Placement = SpotlightOverlayPlacement.Top },
            new SpotlightOverlayStep(NotesCard, "Notes", "Pin quick notes here.") { Placement = SpotlightOverlayPlacement.Left }
        });
    }

    private void StartTour_Click(object sender, RoutedEventArgs e)
    {
        Spotlight.CalloutContent = _tourCallout;
        Spotlight.Start();
    }

    private void SpotlightSearch_Click(object sender, RoutedEventArgs e)
    {
        Spotlight.CalloutContent = null;
        Spotlight.Show(SearchBox);
    }

    private void Spotlight_StepChanged(object? sender, EventArgs e)
    {
        if (Spotlight.CurrentStep is not { } step)
        {
            return;
        }

        StepTitle.Text = step.Title;
        StepText.Text = step.Message;
        StepCounter.Text = $"{Spotlight.StepIndex + 1} / {Spotlight.StepCount}";
        BackButton.IsEnabled = Spotlight.CanGoBack;
        SkipButton.Visibility = Spotlight.IsLastStep ? Visibility.Collapsed : Visibility.Visible;
        NextButton.Content = Spotlight.IsLastStep ? "Done" : "Next";
    }

    private void Next_Click(object sender, RoutedEventArgs e) => Spotlight.Next();

    private void Back_Click(object sender, RoutedEventArgs e) => Spotlight.Previous();

    private void Skip_Click(object sender, RoutedEventArgs e) => Spotlight.Close();

    private void Spotlight_DimmedClicked(object? sender, EventArgs e) => Spotlight.Close();
}
