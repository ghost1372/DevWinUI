using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Windows.Graphics;
using Windows.Win32;

namespace DevWinUI;

internal sealed partial class ScreenRulerSession(ScreenRuler owner)
{
    private readonly List<ScreenRulerWindow> _windows = [];
    private bool _isClosed;

    public unsafe void Start()
    {
        System.Drawing.Point cursor;
        PInvoke.GetCursorPos(&cursor);
        var primary = DisplayArea.GetFromPoint(new PointInt32(cursor.X, cursor.Y), DisplayAreaFallback.Nearest);

        List<(DisplayArea Display, ScreenRulerSnapshot Snapshot)> captures = [];
        var displays = DisplayArea.FindAll();

        for (var index = 0; index < displays.Count; index++)
        {
            var display = displays[index];
            captures.Add((display, ScreenRulerSnapshot.Capture(display.OuterBounds, Win32Interop.GetMonitorFromDisplayId(display.DisplayId))));
        }

        ScreenRulerWindow? primaryWindow = null;

        foreach (var (display, snapshot) in captures)
        {
            var isPrimary = display.DisplayId.Value == primary.DisplayId.Value;
            var window = new ScreenRulerWindow(new ScreenRuler(owner, snapshot, isPrimary), snapshot.Bounds);
            window.ActivationLost += OnWindowActivationLost;
            _windows.Add(window);

            if (isPrimary)
            {
                primaryWindow = window;
            }
        }

        foreach (var window in _windows)
        {
            if (!ReferenceEquals(window, primaryWindow))
            {
                window.Activate();
            }
        }

        primaryWindow?.Activate();
    }

    public void Apply(DependencyProperty property, object? value)
    {
        foreach (var window in _windows)
        {
            window.Ruler.ApplyShared(property, value);
        }
    }

    public void Close()
    {
        _isClosed = true;

        foreach (var window in _windows)
        {
            window.ActivationLost -= OnWindowActivationLost;
            window.Close();
        }

        _windows.Clear();
    }

    private void OnWindowActivationLost(object? sender, EventArgs e)
    {
        if (sender is not ScreenRulerWindow window)
        {
            return;
        }

        window.DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, () =>
        {
            if (!_isClosed && !_windows.Any(item => item.IsActive))
            {
                owner.Stop();
            }
        });
    }
}
