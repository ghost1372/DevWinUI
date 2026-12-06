namespace DevWinUIGallery.Views;

public sealed partial class PatternBackgroundPage : Page
{
    public PatternBackgroundPage()
    {
        InitializeComponent();
        ActualThemeChanged += OnActualThemeChanged;
    }

    private void OnActualThemeChanged(FrameworkElement sender, object args)
    {
        // Values set by a VisualState setter are resolved once, so re-apply the state
        // to pick up the gradient brushes of the new theme.
        if (GradientSwitch.IsOn)
        {
            VisualStateManager.GoToState(this, "GradientOff", false);
            VisualStateManager.GoToState(this, "GradientOn", false);
        }
    }

    private void GradientSwitch_Toggled(object sender, RoutedEventArgs e)
    {
        VisualStateManager.GoToState(this, GradientSwitch.IsOn ? "GradientOn" : "GradientOff", true);
    }

    private void SeedSlider_ValueChanged(object sender, Microsoft.UI.Xaml.Controls.Primitives.RangeBaseValueChangedEventArgs e)
    {
        if (Demo is not null)
        {
            Demo.Seed = (int)e.NewValue;
        }
    }

    private void ControlExample_ResetRequested(object? sender, EventArgs e)
    {
        Demo.Glyph = "✦";
        Demo.GlyphSize = 14;
        Demo.TilePathData = "M0,-5 L1.5,-1.5 L5,0 L1.5,1.5 L0,5 L-1.5,1.5 L-5,0 L-1.5,-1.5 Z";
        Demo.TileSize = 14;
        Demo.TileFilled = true;

        Demo.Spacing = 24;
        Demo.DotRadius = 1.5;
        Demo.LineThickness = 1;
        Demo.DashLength = 8;
        Demo.OffsetX = 0;
        Demo.OffsetY = 0;
        SeedSlider.Value = 0;

        Demo.FadeStart = 0.3;
        Demo.FadeEnd = 1;
        Demo.FadeCenterX = 0.5;
        Demo.FadeCenterY = 0.5;

        GradientSwitch.IsOn = false;
        Demo.Halftone = false;

        Demo.DriftX = 0;
        Demo.DriftY = 0;
        Demo.PulsePeriod = 4;
        Demo.PulseAmount = 0.3;
        Demo.FollowPointer = false;
    }
}
