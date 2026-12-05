using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Graphics.Gdi;
using Windows.Win32.UI.WindowsAndMessaging;

namespace DevWinUI;

internal sealed unsafe partial class PointerOverlayWindow : IDisposable
{
    private const string ClassName = "Static";

    private readonly bool _isTopmost;

    private HWND _handle;
    private HDC _deviceContext;
    private HBITMAP _bitmap;
    private HGDIOBJ _previousBitmap;
    private int* _bits;
    private int _width;
    private int _height;
    private bool _isDisposed;

    public PointerOverlayWindow(HWND owner)
    {
        _isTopmost = owner.IsNull;

        var exStyle =
            WINDOW_EX_STYLE.WS_EX_LAYERED |
            WINDOW_EX_STYLE.WS_EX_TRANSPARENT |
            WINDOW_EX_STYLE.WS_EX_TOOLWINDOW |
            WINDOW_EX_STYLE.WS_EX_NOACTIVATE;

        if (_isTopmost)
        {
            exStyle |= WINDOW_EX_STYLE.WS_EX_TOPMOST;
        }

        fixed (char* className = ClassName)
        fixed (char* windowName = string.Empty)
        {
            _handle = PInvoke.CreateWindowEx(exStyle, className, windowName, WINDOW_STYLE.WS_POPUP, 0, 0, 0, 0, owner, default, default, null);
        }

        _deviceContext = PInvoke.CreateCompatibleDC(default);
    }

    public bool Resize(int width, int height)
    {
        if (width == _width && height == _height && !_bitmap.IsNull)
        {
            return false;
        }

        ReleaseBitmap();

        BITMAPINFO info = default;
        info.bmiHeader.biSize = (uint)sizeof(BITMAPINFOHEADER);
        info.bmiHeader.biWidth = width;
        info.bmiHeader.biHeight = -height;
        info.bmiHeader.biPlanes = 1;
        info.bmiHeader.biBitCount = 32;

        void* bits;
        _bitmap = PInvoke.CreateDIBSection(_deviceContext, &info, DIB_USAGE.DIB_RGB_COLORS, &bits, default, 0);

        if (_bitmap.IsNull)
        {
            return false;
        }

        _previousBitmap = PInvoke.SelectObject(_deviceContext, _bitmap);
        _bits = (int*)bits;
        _width = width;
        _height = height;
        return true;
    }

    public void Write(int x, int y, int[] pixels, int index, int count)
    {
        if (!_bitmap.IsNull)
        {
            pixels.AsSpan(index, count).CopyTo(new Span<int>(_bits + (y * _width) + x, count));
        }
    }

    public void Present(int x, int y, byte alpha, RECT? dirty)
    {
        if (_bitmap.IsNull)
        {
            return;
        }

        var position = new System.Drawing.Point(x, y);
        System.Drawing.Point source = default;
        var size = new SIZE { cx = _width, cy = _height };
        var dirtyArea = dirty.GetValueOrDefault();
        var blend = new BLENDFUNCTION
        {
            BlendOp = (byte)PInvoke.AC_SRC_OVER,
            SourceConstantAlpha = alpha,
            AlphaFormat = (byte)PInvoke.AC_SRC_ALPHA
        };

        var info = new UPDATELAYEREDWINDOWINFO
        {
            cbSize = (uint)sizeof(UPDATELAYEREDWINDOWINFO),
            pptDst = &position,
            psize = &size,
            hdcSrc = _deviceContext,
            pptSrc = &source,
            pblend = &blend,
            dwFlags = UPDATE_LAYERED_WINDOW_FLAGS.ULW_ALPHA,
            prcDirty = dirty.HasValue ? &dirtyArea : null
        };

        PInvoke.UpdateLayeredWindowIndirect(_handle, &info);
    }

    public void Show()
    {
        PInvoke.ShowWindow(_handle, SHOW_WINDOW_CMD.SW_SHOWNOACTIVATE);

        if (_isTopmost)
        {
            PInvoke.SetWindowPos(
                _handle,
                (HWND)new IntPtr(-1),
                0,
                0,
                0,
                0,
                SET_WINDOW_POS_FLAGS.SWP_NOMOVE | SET_WINDOW_POS_FLAGS.SWP_NOSIZE | SET_WINDOW_POS_FLAGS.SWP_NOACTIVATE);
        }
    }

    public void Hide()
    {
        PInvoke.ShowWindow(_handle, SHOW_WINDOW_CMD.SW_HIDE);
    }

    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        _isDisposed = true;
        PInvoke.DestroyWindow(_handle);
        _handle = default;
        ReleaseBitmap();
        PInvoke.DeleteDC(_deviceContext);
        _deviceContext = default;
    }

    private void ReleaseBitmap()
    {
        if (_bitmap.IsNull)
        {
            return;
        }

        PInvoke.SelectObject(_deviceContext, _previousBitmap);
        PInvoke.DeleteObject(_bitmap);
        _bitmap = default;
        _bits = null;
        _width = 0;
        _height = 0;
    }
}
