using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Microsoft.UI.Windowing;
using Windows.Win32.Foundation;
using Windows.Win32.UI.WindowsAndMessaging;
using WinRT.Interop;
using static DevWinUI.MdiNativeMethods;
using static Windows.Win32.PInvoke;

namespace DevWinUI;

[TemplatePart(Name = DesktopPartName, Type = typeof(FrameworkElement))]
[TemplatePart(Name = TaskbarPanelPartName, Type = typeof(Panel))]
[TemplatePart(Name = DockedPanelPartName, Type = typeof(Panel))]
[TemplateVisualState(GroupName = EmptyStatesGroup, Name = EmptyState)]
[TemplateVisualState(GroupName = EmptyStatesGroup, Name = NotEmptyState)]
[TemplateVisualState(GroupName = TaskbarStatesGroup, Name = TaskbarVisibleState)]
[TemplateVisualState(GroupName = TaskbarStatesGroup, Name = TaskbarHiddenState)]
public partial class MdiHost : Control
{
    private const string DesktopPartName = "PART_Desktop";
    private const string TaskbarPanelPartName = "PART_TaskbarPanel";
    private const string DockedPanelPartName = "PART_DockedPanel";
    private const string EmptyStatesGroup = "EmptyStates";
    private const string EmptyState = "Empty";
    private const string NotEmptyState = "NotEmpty";
    private const string TaskbarStatesGroup = "TaskbarStates";
    private const string TaskbarVisibleState = "TaskbarVisible";
    private const string TaskbarHiddenState = "TaskbarHidden";

    private const double CascadeStep = 32;
    private const int CascadeCycle = 8;
    private const double DefaultWidth = 480;
    private const double DefaultHeight = 320;
    private const double TileGap = 8;

    private const SET_WINDOW_POS_FLAGS MoveOnlyFlags =
        SET_WINDOW_POS_FLAGS.SWP_NOSIZE | SET_WINDOW_POS_FLAGS.SWP_NOZORDER | SET_WINDOW_POS_FLAGS.SWP_NOACTIVATE;

    private const SET_WINDOW_POS_FLAGS MoveAndSizeFlags =
        SET_WINDOW_POS_FLAGS.SWP_NOZORDER | SET_WINDOW_POS_FLAGS.SWP_NOACTIVATE;

    private static readonly ConcurrentDictionary<nuint, MdiHost> Hosts = new();
    private static long _nextId;

    private readonly nuint _id = (nuint)Interlocked.Increment(ref _nextId);
    private readonly List<MdiChild> _children = [];
    private readonly Dictionary<HWND, MdiChild> _byHandle = [];

    private FrameworkElement? _desktop;
    private Panel? _taskbarPanel;
    private Panel? _dockedPanel;
    private HWND _ownerHandle;
    private AppWindow? _ownerAppWindow;
    private RectInt32 _lastBounds;
    private int _cascadeIndex;

    public MdiHost()
    {
        DefaultStyleKey = typeof(MdiHost);
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    public bool ConfineToHost
    {
        get { return (bool)GetValue(ConfineToHostProperty); }
        set { SetValue(ConfineToHostProperty, value); }
    }

    public static readonly DependencyProperty ConfineToHostProperty =
        DependencyProperty.Register(nameof(ConfineToHost), typeof(bool), typeof(MdiHost), new PropertyMetadata(true, OnConfineToHostChanged));

    public bool ShowTaskbar
    {
        get { return (bool)GetValue(ShowTaskbarProperty); }
        set { SetValue(ShowTaskbarProperty, value); }
    }

    public static readonly DependencyProperty ShowTaskbarProperty =
        DependencyProperty.Register(nameof(ShowTaskbar), typeof(bool), typeof(MdiHost), new PropertyMetadata(true, OnShowTaskbarChanged));

    public MdiMinimizeStyle MinimizeStyle
    {
        get { return (MdiMinimizeStyle)GetValue(MinimizeStyleProperty); }
        set { SetValue(MinimizeStyleProperty, value); }
    }

    public static readonly DependencyProperty MinimizeStyleProperty =
        DependencyProperty.Register(nameof(MinimizeStyle), typeof(MdiMinimizeStyle), typeof(MdiHost), new PropertyMetadata(MdiMinimizeStyle.Taskbar, OnMinimizeStyleChanged));

    public string EmptyText
    {
        get { return (string)GetValue(EmptyTextProperty); }
        set { SetValue(EmptyTextProperty, value); }
    }

    public static readonly DependencyProperty EmptyTextProperty =
        DependencyProperty.Register(nameof(EmptyText), typeof(string), typeof(MdiHost), new PropertyMetadata(Strings.MdiHost_EmptyText.GetLocalized()));

    public bool CloseWindowsOnUnload
    {
        get { return (bool)GetValue(CloseWindowsOnUnloadProperty); }
        set { SetValue(CloseWindowsOnUnloadProperty, value); }
    }

    public static readonly DependencyProperty CloseWindowsOnUnloadProperty =
        DependencyProperty.Register(nameof(CloseWindowsOnUnload), typeof(bool), typeof(MdiHost), new PropertyMetadata(false));

    public Window? ActiveWindow { get; private set; }

    public IReadOnlyList<Window> Windows => _children.Select(child => child.Window).ToList();

    public event TypedEventHandler<MdiHost, Window?>? ActiveWindowChanged;

    public event TypedEventHandler<MdiHost, Window>? WindowOpened;

    public event TypedEventHandler<MdiHost, Window>? WindowClosed;

    private bool UsesDockedMinimize => MinimizeStyle == MdiMinimizeStyle.Docked || !ShowTaskbar;

    protected override void OnApplyTemplate()
    {
        _desktop?.SizeChanged -= OnDesktopSizeChanged;

        _taskbarPanel?.Children.Clear();
        _dockedPanel?.Children.Clear();

        base.OnApplyTemplate();

        _desktop = GetTemplateChild(DesktopPartName) as FrameworkElement;
        _taskbarPanel = GetTemplateChild(TaskbarPanelPartName) as Panel;
        _dockedPanel = GetTemplateChild(DockedPanelPartName) as Panel;

        _desktop?.SizeChanged += OnDesktopSizeChanged;

        foreach (var child in _children)
        {
            _taskbarPanel?.Children.Add(child.TaskbarItem);

            if (child.DockedItem is not null)
            {
                _dockedPanel?.Children.Add(child.DockedItem);
            }
        }

        UpdateEmptyState(false);
        UpdateTaskbarState(false);
    }

    public void Open(Window window, double? width = null, double? height = null)
    {
        ArgumentNullException.ThrowIfNull(window);

        if (FindChild(window) is not null)
        {
            Activate(window);
            return;
        }

        if (window.DispatcherQueue != DispatcherQueue)
        {
            throw new InvalidOperationException("The window must be created on the same thread as the MdiHost.");
        }

        AttachOwner();

        if (_ownerHandle == HWND.Null)
        {
            throw new InvalidOperationException("The MdiHost must be loaded before opening windows.");
        }

        var handle = new HWND(WindowNative.GetWindowHandle(window));
        var item = new MdiTaskbarItem { Title = window.Title ?? string.Empty };
        var child = new MdiChild(window, handle, item);

        item.Click += (_, _) => OnTaskbarItemClick(child);

        SetOwner(handle, _ownerHandle);
        Subclass(handle);

        _children.Add(child);
        _byHandle[handle] = child;
        _taskbarPanel?.Children.Add(item);

        var appWindow = child.AppWindow;
        appWindow.IsShownInSwitchers = false;

        var scale = GetScale();
        var bounds = GetValidHostBounds();
        var step = (int)Math.Round(CascadeStep * scale);
        var offset = step * (_cascadeIndex++ % CascadeCycle);

        appWindow.MoveAndResize(new RectInt32(
            bounds.X + step + offset,
            bounds.Y + step + offset,
            (int)Math.Round((width ?? DefaultWidth) * scale),
            (int)Math.Round((height ?? DefaultHeight) * scale)));

        window.Activated += OnChildActivated;
        window.Closed += OnChildClosed;
        appWindow.Changed += OnChildChanged;

        Confine(child);
        UpdateEmptyState(true);
        window.Activate();
        WindowOpened?.Invoke(this, window);
    }

    public void Close(Window window)
    {
        if (FindChild(window) is { } child)
        {
            child.Window.Close();
        }
    }

    public void CloseAll()
    {
        foreach (var child in _children.ToList())
        {
            child.Window.Close();
        }
    }

    public void Activate(Window window)
    {
        if (FindChild(window) is not { } child)
        {
            return;
        }

        if (child.IsMinimized || child.IsSuspended)
        {
            Restore(window);
            return;
        }

        window.Activate();
    }

    public void Minimize(Window window)
    {
        if (FindChild(window) is not { } child || child.IsMinimized)
        {
            return;
        }

        if (child.IsSuspended)
        {
            child.IsSuspended = false;
        }
        else
        {
            child.AppWindow.Hide();
        }

        child.IsMinimized = true;
        child.TaskbarItem.IsMinimized = true;
        UpdateDockedItem(child);

        if (ReferenceEquals(ActiveWindow, window))
        {
            SetActive(null);
        }
    }

    public void Restore(Window window)
    {
        if (FindChild(window) is not { } child)
        {
            return;
        }

        if (child.IsMinimized || child.IsSuspended)
        {
            child.IsMinimized = false;
            child.IsSuspended = false;
            child.TaskbarItem.IsMinimized = false;
            UpdateDockedItem(child);
            child.AppWindow.Show();
            Confine(child);
        }

        window.Activate();
    }

    public void ToggleMaximize(Window window)
    {
        if (FindChild(window) is not { } child)
        {
            return;
        }

        if (child.IsMaximized)
        {
            RestoreFromMaximized(child);
        }
        else
        {
            Maximize(child);
        }
    }

    public bool IsMaximized(Window window) => FindChild(window)?.IsMaximized ?? false;

    public bool IsMinimized(Window window) => FindChild(window)?.IsMinimized ?? false;

    public void Cascade()
    {
        var bounds = GetHostBounds();
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        var step = (int)Math.Round(CascadeStep * GetScale());
        var index = 0;

        foreach (var child in _children.Where(c => !c.IsMinimized && !c.IsSuspended).ToList())
        {
            RestoreFromMaximized(child);

            var offset = step * (index++ % CascadeCycle);
            SetWindowPos(
                child.Handle,
                HWND.Null,
                bounds.X + step + offset,
                bounds.Y + step + offset,
                0,
                0,
                MoveOnlyFlags);

            Confine(child);
            child.Window.Activate();
        }

        _cascadeIndex = index;
    }

    public void Tile()
    {
        var list = _children.Where(c => !c.IsMinimized && !c.IsSuspended).ToList();
        var bounds = GetHostBounds();

        if (list.Count == 0 || bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        var gap = (int)Math.Round(TileGap * GetScale());
        var columns = (int)Math.Ceiling(Math.Sqrt(list.Count));
        var rows = (int)Math.Ceiling(list.Count / (double)columns);
        var cellWidth = bounds.Width / columns;
        var cellHeight = bounds.Height / rows;

        for (var i = 0; i < list.Count; i++)
        {
            list[i].RestoreBounds = null;

            SetVisibleBounds(list[i].Handle, new RectInt32(
                bounds.X + i % columns * cellWidth + gap / 2,
                bounds.Y + i / columns * cellHeight + gap / 2,
                Math.Max(1, cellWidth - gap),
                Math.Max(1, cellHeight - gap)));
        }
    }

    [UnmanagedCallersOnly(CallConvs = new[] { typeof(CallConvStdcall) })]
    private static LRESULT OnSubclassMessage(HWND hWnd, uint message, WPARAM wParam, LPARAM lParam, nuint subclassId, nuint refData)
    {
        if (Hosts.TryGetValue(subclassId, out var host))
        {
            if (hWnd == host._ownerHandle)
            {
                if (message == WM_CLOSE)
                {
                    return host.OnOwnerClose(hWnd, wParam, lParam);
                }

                host.OnOwnerMessage(message, wParam);
            }
            else if (host._byHandle.TryGetValue(hWnd, out var child)
                && host.OnChildMessage(child, message, wParam, lParam, out var result))
            {
                return result;
            }
        }

        return DefSubclassProc(hWnd, message, wParam, lParam);
    }

    private static void OnConfineToHostChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((MdiHost)d).ConfineAll();
    }

    private static void OnShowTaskbarChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var host = (MdiHost)d;
        host.UpdateTaskbarState(true);
        host.UpdateDockedItems();
    }

    private static void OnMinimizeStyleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((MdiHost)d).UpdateDockedItems();
    }

    private static int ClampInt(int value, int low, int high) => Math.Max(low, Math.Min(high, value));

    private unsafe void Subclass(HWND handle) => SetWindowSubclass(handle, &OnSubclassMessage, _id, 0);

    private unsafe void Unsubclass(HWND handle) => RemoveWindowSubclass(handle, &OnSubclassMessage, _id);

    private void OnOwnerMessage(uint message, WPARAM wParam)
    {
        switch (message)
        {
            case WM_ACTIVATE when (wParam.Value & 0xFFFF) != WA_INACTIVE:
                SetActive(null);
                break;

            case WM_WINDOWPOSCHANGED:
                SyncToHost();
                break;

            case WM_NCDESTROY:
                CloseAll();
                DetachOwner();
                break;
        }
    }

    private LRESULT OnOwnerClose(HWND owner, WPARAM wParam, LPARAM lParam)
    {
        var children = _children.ToList();

        foreach (var child in children)
        {
            SetOwner(child.Handle, HWND.Null);
        }

        var result = DefSubclassProc(owner, WM_CLOSE, wParam, lParam);

        if (IsWindow(owner))
        {
            foreach (var child in children.Where(c => c.IsOpen))
            {
                SetOwner(child.Handle, owner);
            }
        }
        else
        {
            foreach (var child in children.Where(c => c.IsOpen))
            {
                child.Window.Close();
            }
        }

        return result;
    }

    private bool OnChildMessage(MdiChild child, uint message, WPARAM wParam, LPARAM lParam, out LRESULT result)
    {
        result = default;

        switch (message)
        {
            case WM_SETTEXT:
                result = DefSubclassProc(child.Handle, message, wParam, lParam);
                child.SetTitle(Marshal.PtrToStringUni((IntPtr)lParam.Value));
                return true;

            case WM_ENTERSIZEMOVE:
                child.InSizeMove = true;
                break;

            case WM_EXITSIZEMOVE:
                child.InSizeMove = false;
                Confine(child);
                break;

            case WM_NCLBUTTONDOWN when child.IsMaximized:
                {
                    var hit = (uint)wParam.Value;

                    if (hit is >= HTSIZEFIRST and <= HTSIZELAST)
                    {
                        return true;
                    }

                    if (hit == HTCAPTION)
                    {
                        var point = GetPoint(lParam);

                        if (!DragDetect(child.Handle, point))
                        {
                            return true;
                        }

                        RestoreForDrag(child, point);
                    }

                    break;
                }

            case WM_SYSCOMMAND:
                switch ((uint)(wParam.Value & 0xFFF0))
                {
                    case SC_MINIMIZE:
                        Minimize(child.Window);
                        return true;

                    case SC_MAXIMIZE:
                        ToggleMaximize(child.Window);
                        return true;

                    case SC_RESTORE when child.IsMaximized:
                        RestoreFromMaximized(child);
                        return true;
                }

                break;

            case WM_MOVING or WM_SIZING when ConfineToHost:
                {
                    var rect = Marshal.PtrToStructure<RECT>((IntPtr)lParam.Value);
                    ClampRect(ref rect, child.Handle, message == WM_MOVING, (uint)wParam.Value);
                    Marshal.StructureToPtr(rect, (IntPtr)lParam.Value, false);
                    result = new LRESULT(1);
                    return true;
                }

            case WM_NCDESTROY:
                RemoveChild(child);
                break;
        }

        return false;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        AttachOwner();

        foreach (var child in _children.Where(c => c.IsSuspended))
        {
            child.IsSuspended = false;
            child.AppWindow.Show(false);
        }

        SyncToHost();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (IsLoaded)
        {
            return;
        }

        if (CloseWindowsOnUnload)
        {
            CloseAll();
            return;
        }

        foreach (var child in _children.Where(c => !c.IsMinimized && !c.IsSuspended))
        {
            child.IsSuspended = true;
            child.AppWindow.Hide();
        }

        SetActive(null);
    }

    private void AttachOwner()
    {
        if (XamlRoot?.ContentIslandEnvironment is not { } environment)
        {
            return;
        }

        var windowId = environment.AppWindowId;
        var handle = new HWND(Win32Interop.GetWindowFromWindowId(windowId));

        if (handle == HWND.Null || handle == _ownerHandle)
        {
            return;
        }

        DetachOwner();

        _ownerHandle = handle;
        _ownerAppWindow = AppWindow.GetFromWindowId(windowId);
        _ownerAppWindow.Destroying += OnOwnerDestroying;
        _lastBounds = default;

        Hosts[_id] = this;
        Subclass(handle);

        foreach (var child in _children)
        {
            SetOwner(child.Handle, handle);
        }
    }

    private void DetachOwner()
    {
        if (_ownerHandle == HWND.Null)
        {
            return;
        }

        Unsubclass(_ownerHandle);
        _ownerAppWindow?.Destroying -= OnOwnerDestroying;
        _ownerAppWindow = null;

        _ownerHandle = HWND.Null;
        ReleaseIfIdle();
    }

    private void ReleaseIfIdle()
    {
        if (_ownerHandle == HWND.Null && _children.Count == 0)
        {
            Hosts.TryRemove(_id, out _);
        }
    }

    private void OnOwnerDestroying(AppWindow sender, object args)
    {
        CloseAll();
        DetachOwner();
    }

    private MdiChild? FindChild(Window? window) =>
        window is null ? null : _children.FirstOrDefault(child => ReferenceEquals(child.Window, window));

    private double GetScale() => XamlRoot?.RasterizationScale ?? 1.0;

    private RectInt32 GetHostBounds()
    {
        if (_desktop is null
            || !_desktop.IsLoaded
            || XamlRoot is null
            || _ownerHandle == HWND.Null
            || IsIconic(_ownerHandle))
        {
            return default;
        }

        var scale = XamlRoot.RasterizationScale;
        var origin = _desktop.TransformToVisual(null).TransformPoint(new Point(0, 0));
        var client = new System.Drawing.Point();
        ClientToScreen(_ownerHandle, ref client);

        return new RectInt32(
            client.X + (int)Math.Round(origin.X * scale),
            client.Y + (int)Math.Round(origin.Y * scale),
            (int)Math.Round(_desktop.ActualWidth * scale),
            (int)Math.Round(_desktop.ActualHeight * scale));
    }

    private RectInt32 GetValidHostBounds()
    {
        var bounds = GetHostBounds();
        return bounds.Width > 0 && bounds.Height > 0 ? bounds : _lastBounds;
    }

    private void SyncToHost()
    {
        var bounds = GetHostBounds();
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        var previous = _lastBounds;
        _lastBounds = bounds;

        var dx = bounds.X - previous.X;
        var dy = bounds.Y - previous.Y;
        var moved = previous.Width > 0 && (dx != 0 || dy != 0);

        foreach (var child in _children)
        {
            if (moved)
            {
                if (child.RestoreBounds is { } restore)
                {
                    child.RestoreBounds = new RectInt32(restore.X + dx, restore.Y + dy, restore.Width, restore.Height);
                }
                else if (GetWindowRect(child.Handle, out var rect))
                {
                    SetWindowPos(child.Handle, HWND.Null, rect.left + dx, rect.top + dy, 0, 0, MoveOnlyFlags);
                }
            }

            Confine(child);
        }
    }

    private void ClampRect(ref RECT rect, HWND handle, bool moving, uint edge)
    {
        var bounds = GetHostBounds();
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        TryGetFrameInsets(handle, out var insetLeft, out var insetTop, out var insetRight, out var insetBottom);

        var minX = bounds.X - insetLeft;
        var minY = bounds.Y - insetTop;
        var maxX = bounds.X + bounds.Width + insetRight;
        var maxY = bounds.Y + bounds.Height + insetBottom;

        if (moving)
        {
            var width = rect.right - rect.left;
            var height = rect.bottom - rect.top;
            var left = ClampInt(rect.left, minX, maxX - width);
            var top = ClampInt(rect.top, minY, maxY - height);

            rect.left = left;
            rect.top = top;
            rect.right = left + width;
            rect.bottom = top + height;
            return;
        }

        if (edge is WMSZ_LEFT or WMSZ_TOPLEFT or WMSZ_BOTTOMLEFT)
        {
            rect.left = Math.Max(rect.left, minX);
        }

        if (edge is WMSZ_RIGHT or WMSZ_TOPRIGHT or WMSZ_BOTTOMRIGHT)
        {
            rect.right = Math.Min(rect.right, maxX);
        }

        if (edge is WMSZ_TOP or WMSZ_TOPLEFT or WMSZ_TOPRIGHT)
        {
            rect.top = Math.Max(rect.top, minY);
        }

        if (edge is WMSZ_BOTTOM or WMSZ_BOTTOMLEFT or WMSZ_BOTTOMRIGHT)
        {
            rect.bottom = Math.Min(rect.bottom, maxY);
        }
    }

    private static void SetVisibleBounds(HWND handle, RectInt32 bounds)
    {
        if (!GetWindowRect(handle, out var current))
        {
            return;
        }

        TryGetFrameInsets(handle, out var left, out var top, out var right, out var bottom);

        var x = bounds.X - left;
        var y = bounds.Y - top;
        var width = bounds.Width + left + right;
        var height = bounds.Height + top + bottom;

        if (current.left == x
            && current.top == y
            && current.right - current.left == width
            && current.bottom - current.top == height)
        {
            return;
        }

        SetWindowPos(handle, HWND.Null, x, y, width, height, MoveAndSizeFlags);
    }

    private void FitToHost(MdiChild child)
    {
        var bounds = GetHostBounds();
        if (bounds.Width > 0 && bounds.Height > 0)
        {
            SetVisibleBounds(child.Handle, bounds);
        }
    }

    private void Maximize(MdiChild child)
    {
        if (child.IsMaximized || !GetWindowRect(child.Handle, out var rect))
        {
            return;
        }

        child.RestoreBounds = new RectInt32(rect.left, rect.top, rect.right - rect.left, rect.bottom - rect.top);
        FitToHost(child);
    }

    private void RestoreFromMaximized(MdiChild child)
    {
        if (child.RestoreBounds is not { } previous)
        {
            return;
        }

        child.RestoreBounds = null;
        SetWindowPos(child.Handle, HWND.Null, previous.X, previous.Y, previous.Width, previous.Height, MoveAndSizeFlags);
        Confine(child);
    }

    private void RestoreForDrag(MdiChild child, System.Drawing.Point cursor)
    {
        if (child.RestoreBounds is not { } previous || !GetWindowRect(child.Handle, out var current))
        {
            return;
        }

        child.RestoreBounds = null;

        var width = Math.Max(1, current.right - current.left);
        var ratio = Math.Clamp((cursor.X - current.left) / (double)width, 0, 1);
        var x = cursor.X - (int)Math.Round(ratio * previous.Width);

        SetWindowPos(child.Handle, HWND.Null, x, current.top, previous.Width, previous.Height, MoveAndSizeFlags);
    }

    private void Confine(MdiChild child)
    {
        if (child.IsMaximized)
        {
            FitToHost(child);
            return;
        }

        if (!ConfineToHost || !GetWindowRect(child.Handle, out var original))
        {
            return;
        }

        var rect = original;
        ClampRect(ref rect, child.Handle, true, 0);

        if (rect.left != original.left || rect.top != original.top)
        {
            SetWindowPos(child.Handle, HWND.Null, rect.left, rect.top, 0, 0, MoveOnlyFlags);
        }
    }

    private void ConfineAll()
    {
        foreach (var child in _children)
        {
            Confine(child);
        }
    }

    private void SetActive(Window? window)
    {
        if (ReferenceEquals(ActiveWindow, window))
        {
            return;
        }

        ActiveWindow = window;

        foreach (var child in _children)
        {
            child.TaskbarItem.IsActive = ReferenceEquals(child.Window, window);
        }

        ActiveWindowChanged?.Invoke(this, window);
    }

    private void UpdateDockedItems()
    {
        foreach (var child in _children)
        {
            UpdateDockedItem(child);
        }
    }

    private void UpdateDockedItem(MdiChild child)
    {
        var shouldDock = child.IsOpen && child.IsMinimized && UsesDockedMinimize;

        if (shouldDock && child.DockedItem is null)
        {
            var item = new MdiDockedItem { Title = child.TaskbarItem.Title };
            item.RestoreRequested += (_, _) => Restore(child.Window);
            item.MaximizeRequested += (_, _) =>
            {
                Restore(child.Window);
                Maximize(child);
            };
            item.CloseRequested += (_, _) => child.Window.Close();

            child.DockedItem = item;
            _dockedPanel?.Children.Add(item);
        }
        else if (!shouldDock && child.DockedItem is { } docked)
        {
            _dockedPanel?.Children.Remove(docked);
            child.DockedItem = null;
        }
    }

    private void RemoveChild(MdiChild child)
    {
        if (!child.IsOpen)
        {
            return;
        }

        child.IsOpen = false;
        child.Window.Activated -= OnChildActivated;
        child.Window.Closed -= OnChildClosed;
        child.AppWindow.Changed -= OnChildChanged;

        Unsubclass(child.Handle);

        _children.Remove(child);
        _byHandle.Remove(child.Handle);
        _taskbarPanel?.Children.Remove(child.TaskbarItem);
        UpdateDockedItem(child);

        if (ReferenceEquals(ActiveWindow, child.Window))
        {
            SetActive(null);
        }

        UpdateEmptyState(true);
        ReleaseIfIdle();
        WindowClosed?.Invoke(this, child.Window);
    }

    private void UpdateEmptyState(bool useTransitions) =>
        VisualStateManager.GoToState(this, _children.Count == 0 ? EmptyState : NotEmptyState, useTransitions);

    private void UpdateTaskbarState(bool useTransitions) =>
        VisualStateManager.GoToState(this, ShowTaskbar ? TaskbarVisibleState : TaskbarHiddenState, useTransitions);

    private void OnDesktopSizeChanged(object sender, SizeChangedEventArgs e) => SyncToHost();

    private void OnChildActivated(object sender, WindowActivatedEventArgs args)
    {
        if (args.WindowActivationState != WindowActivationState.Deactivated && FindChild(sender as Window) is { } child)
        {
            SetActive(child.Window);
        }
    }

    private void OnChildClosed(object sender, WindowEventArgs args)
    {
        if (FindChild(sender as Window) is { } child)
        {
            RemoveChild(child);
        }
    }

    private void OnChildChanged(AppWindow sender, AppWindowChangedEventArgs args)
    {
        var child = _children.FirstOrDefault(c => ReferenceEquals(c.AppWindow, sender));
        if (child is null)
        {
            return;
        }

        if (sender.Presenter is OverlappedPresenter { State: not OverlappedPresenterState.Restored } presenter)
        {
            var state = presenter.State;
            DispatcherQueue.TryEnqueue(() => NormalizePresenterState(child, state));
            return;
        }

        if (!child.InSizeMove && (args.DidPositionChange || args.DidSizeChange))
        {
            Confine(child);
        }
    }

    private void NormalizePresenterState(MdiChild child, OverlappedPresenterState state)
    {
        if (!child.IsOpen
            || child.AppWindow.Presenter is not OverlappedPresenter { State: not OverlappedPresenterState.Restored } presenter)
        {
            return;
        }

        presenter.Restore();

        if (state == OverlappedPresenterState.Minimized)
        {
            Minimize(child.Window);
        }
        else
        {
            Maximize(child);
        }
    }

    private void OnTaskbarItemClick(MdiChild child)
    {
        if (child.IsMinimized || child.IsSuspended)
        {
            Restore(child.Window);
        }
        else if (ReferenceEquals(ActiveWindow, child.Window))
        {
            Minimize(child.Window);
        }
        else
        {
            Activate(child.Window);
        }
    }
}
