using Microsoft.UI.Windowing;

namespace DevWinUI;

internal static partial class ContentWindowExtensions
{
    extension(AppWindow appWindow)
    {
        public void BorderColor(Color? color) => Win32DwmWindowAttributes.SetBorderColor(appWindow.Handle(), color);
        public void CornerRoundness(WindowCornerRoundness cornerRoundness) => Win32DwmWindowAttributes.SetCornerRoundness(appWindow.Handle(), cornerRoundness);
        private nint Handle() => Win32Interop.GetWindowFromWindowId(appWindow.Id);
    }
}
