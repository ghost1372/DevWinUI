using System;

namespace DevWinUI;

internal readonly struct ScreenRulerEdges(int left, int top, int right, int bottom)
{
    public int Left { get; } = left;

    public int Top { get; } = top;

    public int Right { get; } = right;

    public int Bottom { get; } = bottom;

    public int Width
    {
        get { return Right - Left; }
    }

    public int Height
    {
        get { return Bottom - Top; }
    }
}

internal static partial class ScreenRulerEdgeDetector
{
    public static ScreenRulerEdges Detect(ScreenRulerSnapshot snapshot, int x, int y, int tolerance)
    {
        var pixels = snapshot.Pixels;
        var width = snapshot.PixelWidth;
        var height = snapshot.PixelHeight;
        var stride = snapshot.Stride;

        var left = x;
        while (left > 0 && PixelsClose(pixels, y * stride + left * 4, y * stride + (left - 1) * 4, tolerance))
        {
            left--;
        }

        var right = x;
        while (right < width - 1 && PixelsClose(pixels, y * stride + right * 4, y * stride + (right + 1) * 4, tolerance))
        {
            right++;
        }

        var top = y;
        while (top > 0 && PixelsClose(pixels, top * stride + x * 4, (top - 1) * stride + x * 4, tolerance))
        {
            top--;
        }

        var bottom = y;
        while (bottom < height - 1 && PixelsClose(pixels, bottom * stride + x * 4, (bottom + 1) * stride + x * 4, tolerance))
        {
            bottom++;
        }

        return new ScreenRulerEdges(left, top, right + 1, bottom + 1);
    }

    private static bool PixelsClose(byte[] pixels, int first, int second, int tolerance)
    {
        return Math.Abs(pixels[first] - pixels[second]) <= tolerance
            && Math.Abs(pixels[first + 1] - pixels[second + 1]) <= tolerance
            && Math.Abs(pixels[first + 2] - pixels[second + 2]) <= tolerance;
    }
}
