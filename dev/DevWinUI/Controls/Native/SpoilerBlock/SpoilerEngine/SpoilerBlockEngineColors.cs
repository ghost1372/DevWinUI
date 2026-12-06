namespace DevWinUI;

internal static partial class SpoilerBlockEngineColors
{
    public static bool TryGet(Brush? brush, out Color color)
    {
        if (brush is SolidColorBrush solid)
        {
            color = WithOpacity(solid.Color, solid.Opacity);
            return true;
        }

        color = default;
        return false;
    }

    public static Color WithOpacity(Color color, double opacity)
    {
        var alpha = (byte)Math.Round(color.A * Math.Clamp(opacity, 0d, 1d));
        return Microsoft.UI.ColorHelper.FromArgb(alpha, color.R, color.G, color.B);
    }
}
