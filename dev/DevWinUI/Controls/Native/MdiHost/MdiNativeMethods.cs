using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Graphics.Dwm;
using Windows.Win32.UI.WindowsAndMessaging;
using Point = System.Drawing.Point;

namespace DevWinUI;

internal static partial class MdiNativeMethods
{
    internal static unsafe void SetOwner(HWND window, HWND owner)
    {
        PInvoke.SetWindowLongPtr(window, WINDOW_LONG_PTR_INDEX.GWLP_HWNDPARENT, (nint)owner.Value);
    }

    internal static Point GetPoint(LPARAM lParam)
    {
        var packed = lParam.Value;

        return new Point
        {
            X = (short)(packed & 0xFFFF),
            Y = (short)((packed >> 16) & 0xFFFF),
        };
    }

    internal static unsafe bool TryGetFrameInsets(HWND hWnd, out int left, out int top, out int right, out int bottom)
    {
        left = top = right = bottom = 0;

        RECT frame;

        if (!PInvoke.GetWindowRect(hWnd, out var window)
            || PInvoke.DwmGetWindowAttribute(hWnd, DWMWINDOWATTRIBUTE.DWMWA_EXTENDED_FRAME_BOUNDS, &frame, (uint)sizeof(RECT)).Failed)
        {
            return false;
        }

        left = frame.left - window.left;
        top = frame.top - window.top;
        right = window.right - frame.right;
        bottom = window.bottom - frame.bottom;
        return true;
    }
}
