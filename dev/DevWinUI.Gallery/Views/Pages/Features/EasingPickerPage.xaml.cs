using System.Globalization;
using Microsoft.UI.Xaml.Media.Animation;

namespace DevWinUIGallery.Views;

public sealed partial class EasingPickerPage : Page
{
    private readonly List<EasingPickerPreset> _customPresets =
    [
        new("Soft Spring", () => new ElasticEase { EasingMode = EasingMode.EaseOut, Oscillations = 2, Springiness = 6 }),
        new("Big Overshoot", () => new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.8 }),
        new("Power 6 · EaseInOut", () => new PowerEase { EasingMode = EasingMode.EaseInOut, Power = 6 }),
        new("Steep Expo · EaseOut", () => new ExponentialEase { EasingMode = EasingMode.EaseOut, Exponent = 10 }),
        new("Lively Bounce", () => new BounceEase { EasingMode = EasingMode.EaseOut, Bounces = 4, Bounciness = 1.5 }),
    ];

    private Storyboard? _storyboard;

    public EasingPickerPage()
    {
        InitializeComponent();
        ShowSelection(Picker.SelectedPreset);
    }

    private string FormatDuration(double seconds) => string.Format(CultureInfo.CurrentCulture, "Duration: {0:0.0} s", seconds);

    private void PresetSourceSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Picker is null)
        {
            return;
        }

        // null falls back to the built-in presets.
        Picker.Presets = PresetSourceSelector.SelectedIndex switch
        {
            1 => _customPresets,
            2 => [.. EasingPickerPreset.All, .. _customPresets],
            _ => null!,
        };
    }

    private void Picker_SelectionChanged(object? sender, EasingPickerPreset e)
    {
        ShowSelection(e);
        ResetBox();
    }

    private void ShowSelection(EasingPickerPreset? preset)
    {
        ResultText.Text = $"Selected: {preset?.Name}";
    }

    private void Pause_Click(object sender, RoutedEventArgs e)
    {
        Picker.Pause();
    }

    private void Play_Click(object sender, RoutedEventArgs e)
    {
        Picker.Play();
    }

    private void CopyXaml_Click(object sender, RoutedEventArgs e)
    {
        ResultText.Text = Picker.CopyXamlToClipboard()
            ? $"Copied: {Picker.SelectedPreset.XamlSnippet}"
            : "Copy failed, try again";
    }

    private void RunTrack_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        ResetBox();
    }

    private void ResetBox()
    {
        _storyboard?.Stop();
        BoxMove.X = BoxPosition(0);
    }

    private double BoxPosition(double value)
    {
        if (Picker.SelectedPreset is not { } preset)
        {
            return 0;
        }

        var (min, max) = preset.GetRange();
        var inner = RunTrack.ActualWidth - RunTrack.BorderThickness.Left - RunTrack.BorderThickness.Right;
        var travel = Math.Max(0, inner - Box.Width - Box.Margin.Left - Box.Margin.Right);

        return (value - min) / (max - min) * travel;
    }

    private void Run_Click(object sender, RoutedEventArgs e)
    {
        ResetBox();

        // Duration and easing come from the picker's current selection.
        var animation = Picker.CreateAnimation(BoxPosition(0), BoxPosition(1));

        Storyboard.SetTarget(animation, BoxMove);
        Storyboard.SetTargetProperty(animation, "X");

        _storyboard = new Storyboard();
        _storyboard.Children.Add(animation);
        _storyboard.Begin();
    }

    private void ControlExample_ResetRequested(object? sender, EventArgs e)
    {
        Picker.IsPresetListVisible = true;
        Picker.IsSearchBoxVisible = true;
        Picker.ShowTicks = false;
        Picker.IsValueTextVisible = true;
        Picker.IsXamlSnippetVisible = false;
        Picker.GraphWidth = double.NaN;
        Picker.GraphHeight = double.NaN;

        Picker.SearchText = string.Empty;
        Picker.SearchPlaceholderText = "Search";
        Picker.NoResultsText = "No matching easings";

        PresetSourceSelector.SelectedIndex = 0;
        Picker.DurationSeconds = 1.2;
        Picker.SelectByName("Cubic · EaseOut");
        Picker.Play();

        ShowSelection(Picker.SelectedPreset);
        ResetBox();
    }
}
