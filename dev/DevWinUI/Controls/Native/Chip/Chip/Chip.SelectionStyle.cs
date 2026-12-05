using Microsoft.UI.Xaml.Shapes;

namespace DevWinUI;

public partial class Chip
{
    private ContentPresenter? _foregroundHost;
    private FontIcon? _removeGlyph;
    private Ellipse? _statusRing;

    internal ChipSelectionStyle EffectiveSelectionStyle =>
        IsSetLocally(SelectionStyleProperty) || SelectionStyle != ChipSelectionStyle.Accent || _owner is null ? SelectionStyle : _owner.DefaultSelectionStyle;

    private bool HasSelectionBrushes => IsSelected && !ContrastSettings.HighContrast && (SelectedBackground is not null || SelectedBorderBrush is not null);

    // A tint draws its own selected look unless the plain accent style was asked for.
    private bool IsTintSelection => IsSelected && HasTint && EffectiveSelectionStyle != ChipSelectionStyle.Accent;

    private string GetSelectedState()
    {
        var accentState = EffectiveKind == ChipKind.Accent ? "SelectedAccent" : "Selected";

        // High contrast always uses the system highlight.
        if (ContrastSettings.HighContrast)
        {
            return accentState;
        }

        if (SelectedBackground is not null)
        {
            return "SelectedCustom";
        }

        if (IsTintSelection)
        {
            return EffectiveKind == ChipKind.Dashed ? "Dashed" : "Standard";
        }

        return EffectiveSelectionStyle switch
        {
            ChipSelectionStyle.Soft => "SelectedSoft",
            ChipSelectionStyle.Outline => "SelectedRing",
            ChipSelectionStyle.Matching => GetMatchingState(),
            _ => accentState,
        };
    }

    private string GetMatchingState()
    {
        return EffectiveKind switch
        {
            ChipKind.Accent => "SelectedAccentRing",
            ChipKind.Stacked => "SelectedStacked",
            ChipKind.Solid => "SelectedSolid",
            ChipKind.Light => "SelectedLight",
            ChipKind.Fade => FadeBrush is null ? "SelectedFade" : "SelectedFadeCustom",
            ChipKind.Success => "SelectedSuccess",
            ChipKind.Warning => "SelectedWarning",
            ChipKind.Critical => "SelectedCritical",
            ChipKind.Info => "SelectedInfo",
            ChipKind.Outline => "SelectedOutline",
            ChipKind.Dashed => "SelectedDashed",
            _ => EffectiveStatus switch
            {
                ChipStatus.Success => "SelectedStatusSuccess",
                ChipStatus.Warning => "SelectedStatusWarning",
                ChipStatus.Critical => "SelectedStatusCritical",
                ChipStatus.Info => "SelectedStatusInfo",
                _ => "SelectedStandard",
            },
        };
    }

    private static bool IsFilledState(string state) => state is "Accent" or "Solid" or "Selected" or "SelectedAccent" or "SelectedAccentRing"
        or "SelectedSolid" or "SelectedStacked" or "SelectedSuccess" or "SelectedWarning" or "SelectedCritical" or "SelectedInfo";

    private double GetOutlineThickness(string state)
    {
        if (ContrastSettings.HighContrast)
        {
            return BorderThickness.Left;
        }

        return state switch
        {
            "SelectedStandard" or "SelectedSolid" or "SelectedLight" or "SelectedFade" or "SelectedFadeCustom" or "SelectedOutline"
                or "SelectedAccentRing" or "SelectedRing" or "SelectedStatusSuccess" or "SelectedStatusWarning"
                or "SelectedStatusCritical" or "SelectedStatusInfo" => 2,
            "Accent" or "Solid" or "Stacked" or "Fade" or "FadeCustom" or "Selected" or "SelectedAccent" or "SelectedStacked" or "SelectedSoft"
                or "SelectedSuccess" or "SelectedWarning" or "SelectedCritical" or "SelectedInfo" or "SelectedCustom" => 0,
            _ => BorderThickness.Left,
        };
    }

    private void AttachSelectionStyleParts()
    {
        _foregroundHost = GetTemplateChild("ForegroundHost") as ContentPresenter;
        _removeGlyph = GetTemplateChild("RemoveGlyph") as FontIcon;
        _statusRing = GetTemplateChild("StatusRing") as Ellipse;
    }

    // Draws the layer shared by tints and custom selection brushes, then the matching text color.
    private void UpdateTintAndSelection()
    {
        var isDashed = EffectiveKind == ChipKind.Dashed;
        Brush? fill = null;
        Brush? stroke = null;
        Brush? dash = null;
        Brush? foreground = null;
        var thickness = 1d;

        if (HasSelectionBrushes)
        {
            fill = SelectedBackground;
            stroke = SelectedBorderBrush;
            thickness = 2;
        }
        else if (IsTintSelection)
        {
            var style = EffectiveSelectionStyle;
            byte alpha = style switch { ChipSelectionStyle.Matching => 0xFF, ChipSelectionStyle.Soft => 0x66, _ => 0x14 };
            fill = new SolidColorBrush(WithAlpha(TintColor, alpha));
            stroke = style == ChipSelectionStyle.Soft ? null : new SolidColorBrush(WithAlpha(TintColor, 0xFF));
            thickness = 2;

            if (style == ChipSelectionStyle.Matching)
            {
                foreground = new SolidColorBrush(GetContrastColor(TintColor));
            }
        }
        else if (HasTint && !IsSelected)
        {
            fill = new SolidColorBrush(WithAlpha(TintColor, 0x2E));
            stroke = isDashed ? null : new SolidColorBrush(WithAlpha(TintColor, 0xB0));
            dash = isDashed ? new SolidColorBrush(WithAlpha(TintColor, 0xFF)) : null;
        }

        if (_tintLayer is not null)
        {
            _tintLayer.Visibility = fill is null && stroke is null ? Visibility.Collapsed : Visibility.Visible;
            _tintLayer.Fill = fill;
            _tintLayer.Stroke = stroke;
            _tintLayer.StrokeThickness = thickness;
        }

        if (_tintDash is not null)
        {
            _tintDash.Visibility = dash is null ? Visibility.Collapsed : Visibility.Visible;
            _tintDash.Stroke = dash;
        }

        if (IsSelected && SelectedForeground is not null)
        {
            foreground = SelectedForeground;
        }

        SetOrClear(_foregroundHost, ContentPresenter.ForegroundProperty, foreground);
        SetOrClear(_removeGlyph, IconElement.ForegroundProperty, foreground);

        // On a solid status color the dot needs a ring to stay visible.
        var needsRing = GetKindState() is "SelectedSuccess" or "SelectedWarning" or "SelectedCritical" or "SelectedInfo";
        _statusRing?.Visibility = needsRing ? Visibility.Visible : Visibility.Collapsed;
    }

    private static void SetOrClear(DependencyObject? target, DependencyProperty property, object? value)
    {
        if (value is null)
        {
            target?.ClearValue(property);
        }
        else
        {
            target?.SetValue(property, value);
        }
    }

    private static Color GetContrastColor(Color color)
    {
        var luminance = 0.299 * color.R + 0.587 * color.G + 0.114 * color.B;
        return luminance > 150 ? Colors.Black : Colors.White;
    }
}
