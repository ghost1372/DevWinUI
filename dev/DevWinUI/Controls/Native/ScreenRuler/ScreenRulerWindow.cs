using System;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Windows.Graphics;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.WindowsAndMessaging;

namespace DevWinUI;

internal partial class ScreenRulerWindow : Window
{
    public ScreenRulerWindow(ScreenRuler ruler, RectInt32 bounds)
    {
        Title = Strings.ScreenRuler_WindowTitle.GetLocalized();

        Ruler = ruler;
        Content = ruler;

        SystemBackdrop = new TransparentBackdrop();
        ExtendsContentIntoTitleBar = true;
        AppWindow.TitleBar.PreferredHeightOption = TitleBarHeightOption.Collapsed;
        AppWindow.IsShownInSwitchers = false;

        var handle = new HWND(WinRT.Interop.WindowNative.GetWindowHandle(this));
        Ruler.IsCaptureExcluded = PInvoke.SetWindowDisplayAffinity(handle, WINDOW_DISPLAY_AFFINITY.WDA_EXCLUDEFROMCAPTURE);

        AppWindow.Move(new PointInt32(bounds.X, bounds.Y));
        AppWindow.SetPresenter(AppWindowPresenterKind.FullScreen);

        Activated += OnActivated;
    }

    public ScreenRuler Ruler { get; }

    public bool IsActive { get; private set; }

    public event EventHandler? ActivationLost;

    private void OnActivated(object sender, WindowActivatedEventArgs args)
    {
        var isActive = args.WindowActivationState != WindowActivationState.Deactivated;

        if (isActive == IsActive)
        {
            return;
        }

        IsActive = isActive;

        if (isActive)
        {
            Ruler.Focus(FocusState.Programmatic);
        }
        else
        {
            ActivationLost?.Invoke(this, EventArgs.Empty);
        }
    }
}
