using Microsoft.UI.Windowing;
using Windows.Win32.Foundation;

namespace DevWinUI;

internal sealed partial class MdiChild(Window window, HWND handle, MdiTaskbarItem taskbarItem)
{
    public Window Window { get; } = window;

    public HWND Handle { get; } = handle;

    public AppWindow AppWindow { get; } = window.AppWindow;

    public MdiTaskbarItem TaskbarItem { get; } = taskbarItem;

    public MdiDockedItem? DockedItem { get; set; }

    public RectInt32? RestoreBounds { get; set; }

    public bool IsMaximized => RestoreBounds.HasValue;

    public bool IsMinimized { get; set; }

    public bool IsSuspended { get; set; }

    public bool InSizeMove { get; set; }

    public bool IsOpen { get; set; } = true;

    public void SetTitle(string? title)
    {
        TaskbarItem.Title = title ?? string.Empty;

        DockedItem?.Title = TaskbarItem.Title;
    }
}
