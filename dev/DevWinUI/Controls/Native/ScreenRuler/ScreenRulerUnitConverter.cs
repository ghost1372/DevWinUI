using System.Globalization;

namespace DevWinUI;

internal static partial class ScreenRulerUnitConverter
{
    private const double MillimetersPerInch = 25.4d;

    public static double Convert(double pixels, ScreenRulerUnit unit, double dpi, double scale)
    {
        return unit switch
        {
            ScreenRulerUnit.Dip => pixels / scale,
            ScreenRulerUnit.Inch => pixels / dpi,
            ScreenRulerUnit.Millimeter => pixels / dpi * MillimetersPerInch,
            ScreenRulerUnit.Centimeter => pixels / dpi * MillimetersPerInch / 10d,
            _ => pixels
        };
    }

    public static string Format(double value, ScreenRulerUnit unit)
    {
        var format = unit switch
        {
            ScreenRulerUnit.Pixel => "0",
            ScreenRulerUnit.Inch => "0.###",
            _ => "0.##"
        };

        return value.ToString(format, CultureInfo.CurrentCulture);
    }

    public static string GetSuffix(ScreenRulerUnit unit)
    {
        return unit switch
        {
            ScreenRulerUnit.Dip => "dip",
            ScreenRulerUnit.Inch => "in",
            ScreenRulerUnit.Millimeter => "mm",
            ScreenRulerUnit.Centimeter => "cm",
            _ => "px"
        };
    }
}
