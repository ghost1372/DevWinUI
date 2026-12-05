using System.Globalization;
using Microsoft.UI.Xaml.Shapes;
using Windows.UI.ViewManagement;

namespace DevWinUI;

public partial class Chip
{
    private const string TintLayerPartName = "TintLayer";
    private const string TintDashPartName = "TintDash";
    private const string DashedBorderPartName = "DashedBorder";
    private const string ProgressLayerPartName = "ProgressLayer";

    private static readonly AccessibilitySettings ContrastSettings = new();

    private Rectangle? _tintLayer;
    private Rectangle? _fadeLayer;
    private Rectangle? _stackedFill;
    private Rectangle? _tintDash;
    private Rectangle? _dashedBorder;
    private Rectangle? _progressLayer;

    // High contrast colors are the user's choice, so custom paint steps aside.
    private bool HasTint => TintColor.A > 0 && !ContrastSettings.HighContrast;

    internal string AccessibleStatus
    {
        get
        {
            if (double.IsNaN(Progress))
            {
                return StatusDescription;
            }

            var percent = (Math.Clamp(Progress, 0, 100) / 100).ToString("P0", CultureInfo.CurrentCulture);
            return string.IsNullOrEmpty(StatusDescription) ? percent : $"{StatusDescription}, {percent}";
        }
    }

    private void AttachPaintParts()
    {
        _tintLayer = GetTemplateChild(TintLayerPartName) as Rectangle;
        _fadeLayer = GetTemplateChild("FadeLayer") as Rectangle;
        _stackedFill = GetTemplateChild("StackedFill") as Rectangle;
        _tintDash = GetTemplateChild(TintDashPartName) as Rectangle;
        _dashedBorder = GetTemplateChild(DashedBorderPartName) as Rectangle;
        _progressLayer = GetTemplateChild(ProgressLayerPartName) as Rectangle;
    }

    private void UpdatePaint()
    {
        UpdateTintAndSelection();
        _fadeLayer?.Fill = ToFadeBrush(FadeBrush);
        UpdateProgressFill();
    }

    private void UpdateProgressFill()
    {
        if (_progressLayer is null)
        {
            return;
        }

        if (double.IsNaN(Progress) || ContrastSettings.HighContrast)
        {
            _progressLayer.Visibility = Visibility.Collapsed;
            return;
        }

        // Accent on accent would vanish, so filled chips use a light wash instead.
        var isFilled = IsFilledState(GetKindState());
        var color = isFilled ? Colors.White
            : HasTint ? TintColor
            : Application.Current.Resources["SystemAccentColor"] is Color accent ? accent
            : Colors.Gray;

        var offset = Math.Clamp(Progress, 0, 100) / 100;
        var fill = WithAlpha(color, 0x55);
        var empty = WithAlpha(color, 0);

        // Two stops at the same offset give a hard edge that still follows the rounded corners.
        var brush = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
        brush.GradientStops.Add(new GradientStop { Color = fill, Offset = 0 });
        brush.GradientStops.Add(new GradientStop { Color = fill, Offset = offset });
        brush.GradientStops.Add(new GradientStop { Color = empty, Offset = offset });
        brush.GradientStops.Add(new GradientStop { Color = empty, Offset = 1 });

        _progressLayer.Fill = brush;
        _progressLayer.Visibility = Visibility.Visible;
    }

    private void UpdatePaintCorners(CornerRadius radius)
    {
        foreach (var shape in new[] { _tintLayer, _tintDash, _dashedBorder, _progressLayer, _fadeLayer, _stackedFill })
        {
            SetRadius(shape, radius);
        }
    }

    private static Color WithAlpha(Color color, byte alpha) => Color.FromArgb(alpha, color.R, color.G, color.B);

    private static void OnPaintPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // Progress can change often, so this skips the group refresh.
        ((Chip)d).UpdateVisualStates();
    }
}
