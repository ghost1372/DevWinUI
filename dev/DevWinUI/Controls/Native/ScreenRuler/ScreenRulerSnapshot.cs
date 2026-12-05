using System;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Graphics;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.Graphics.Gdi;
using Windows.Win32.UI.HiDpi;

namespace DevWinUI;

internal partial class ScreenRulerSnapshot
{
    private ScreenRulerSnapshot(RectInt32 bounds, byte[] pixels, WriteableBitmap bitmap, double dpiX, double dpiY, double scale)
    {
        DpiX = dpiX;
        DpiY = dpiY;
        Scale = scale;
        Bounds = bounds;
        Pixels = pixels;
        Bitmap = bitmap;
    }

    public RectInt32 Bounds { get; }

    public byte[] Pixels { get; }

    public WriteableBitmap Bitmap { get; }

    public double DpiX { get; }

    public double DpiY { get; }

    public double Scale { get; }

    public int PixelWidth
    {
        get { return Bounds.Width; }
    }

    public int PixelHeight
    {
        get { return Bounds.Height; }
    }

    public int Stride
    {
        get { return Bounds.Width * 4; }
    }

    public static ScreenRulerSnapshot Capture(RectInt32 bounds, IntPtr monitor)
    {
        var pixels = new byte[bounds.Width * bounds.Height * 4];

        if (!CopyScreen(bounds, pixels))
        {
            throw new InvalidOperationException("Unable to capture the screen.");
        }

        var writeableBitmap = new WriteableBitmap(bounds.Width, bounds.Height);
        pixels.AsBuffer().CopyTo(writeableBitmap.PixelBuffer);

        GetMonitorDpi(monitor, out var dpiX, out var dpiY, out var scale);

        return new ScreenRulerSnapshot(bounds, pixels, writeableBitmap, dpiX, dpiY, scale);
    }

    public bool Update()
    {
        if (!CopyScreen(Bounds, Pixels))
        {
            return false;
        }

        Pixels.AsBuffer().CopyTo(Bitmap.PixelBuffer);
        Bitmap.Invalidate();

        return true;
    }

    private static unsafe bool CopyScreen(RectInt32 bounds, byte[] pixels)
    {
        var width = bounds.Width;
        var height = bounds.Height;

        var screenDc = PInvoke.GetDC(HWND.Null);
        var memoryDc = PInvoke.CreateCompatibleDC(screenDc);
        var bitmap = PInvoke.CreateCompatibleBitmap(screenDc, width, height);
        var previous = PInvoke.SelectObject(memoryDc, bitmap);

        int lines;
        try
        {
            PInvoke.BitBlt(memoryDc, 0, 0, width, height, screenDc, bounds.X, bounds.Y, ROP_CODE.SRCCOPY | ROP_CODE.CAPTUREBLT);

            var info = new BITMAPINFO
            {
                bmiHeader = new BITMAPINFOHEADER
                {
                    biSize = (uint)sizeof(BITMAPINFOHEADER),
                    biWidth = width,
                    biHeight = -height,
                    biPlanes = 1,
                    biBitCount = 32
                }
            };

            fixed (byte* bits = pixels)
            {
                lines = PInvoke.GetDIBits(memoryDc, bitmap, 0, (uint)height, bits, &info, DIB_USAGE.DIB_RGB_COLORS);
            }
        }
        finally
        {
            PInvoke.SelectObject(memoryDc, previous);
            PInvoke.DeleteObject(bitmap);
            PInvoke.DeleteDC(memoryDc);
            _ = PInvoke.ReleaseDC(HWND.Null, screenDc);
        }

        if (lines == 0)
        {
            return false;
        }

        var values = MemoryMarshal.Cast<byte, uint>(pixels.AsSpan());

        for (var index = 0; index < values.Length; index++)
        {
            values[index] |= 0xFF000000u;
        }

        return true;
    }

    private static unsafe void GetMonitorDpi(IntPtr monitor, out double dpiX, out double dpiY, out double scale)
    {
        var handle = new HMONITOR(monitor);
        var effective = 96d;
        uint effectiveX = 0;
        uint effectiveY = 0;

        if (PInvoke.GetDpiForMonitor(handle, MONITOR_DPI_TYPE.MDT_EFFECTIVE_DPI, &effectiveX, &effectiveY).Succeeded && effectiveX > 0)
        {
            effective = effectiveX;
        }

        scale = effective / 96d;
        dpiX = effective;
        dpiY = effective;

        uint rawX = 0;
        uint rawY = 0;

        if (PInvoke.GetDpiForMonitor(handle, MONITOR_DPI_TYPE.MDT_RAW_DPI, &rawX, &rawY).Succeeded && rawX > 0 && rawY > 0)
        {
            dpiX = rawX;
            dpiY = rawY;
        }
    }
}
