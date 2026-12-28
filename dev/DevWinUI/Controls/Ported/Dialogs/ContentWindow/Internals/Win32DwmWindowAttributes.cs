using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Graphics.Dwm;

namespace DevWinUI;

internal partial class Win32DwmWindowAttributes
{
    public static void SetBorderColor(nint hwnd, Color? color) => SetDwmColorAttribute(hwnd, DWMWINDOWATTRIBUTE.DWMWA_BORDER_COLOR, color);
    public static void SetCornerRoundness(nint hwnd, WindowCornerRoundness cornerRoundness) => SetDwmIntAttribute(hwnd, DWMWINDOWATTRIBUTE.DWMWA_WINDOW_CORNER_PREFERENCE, (int) cornerRoundness);

    private static void SetDwmColorAttribute(nint hwnd, DWMWINDOWATTRIBUTE attribute, Color? color)
    {
        if (color.HasValue)
        {
            Color value = color.Value;
            PInvoke.DwmSetWindowAttribute(new HWND(hwnd), attribute, [value.R, value.G, value.B, 0]);
        }
        else
        {
            PInvoke.DwmSetWindowAttribute(new HWND(hwnd), attribute, [byte.MaxValue, byte.MaxValue, byte.MaxValue, byte.MaxValue]);
        }
    }

    private static void SetDwmIntAttribute(nint hwnd, DWMWINDOWATTRIBUTE attribute, int value)
    {
        PInvoke.DwmSetWindowAttribute(new HWND(hwnd), attribute, BitConverter.GetBytes(value));
    }
}
