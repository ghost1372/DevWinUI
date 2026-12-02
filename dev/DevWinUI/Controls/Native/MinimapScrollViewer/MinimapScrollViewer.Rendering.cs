using System.Runtime.InteropServices.WindowsRuntime;

namespace DevWinUI;

public sealed partial class MinimapScrollViewer
{
    private static Color? ColorOf(Brush? brush)
    {
        return (brush as SolidColorBrush)?.Color;
    }

    private void UpdateMapImage()
    {
        if (_mapImage == null || _mapHost == null)
        {
            return;
        }

        var textBlock = GetMappableText();
        if (textBlock == null)
        {
            _lineHeight = 0;
            VisualStateManager.GoToState(this, "ComposedMap", false);
            return;
        }

        VisualStateManager.GoToState(this, "RenderedMap", false);

        var text = textBlock.Text;
        if (!string.Equals(text, _renderedText, StringComparison.Ordinal))
        {
            _renderedText = text;
            _lines = text.Split('\n');
            _maxCols = 1;

            foreach (var line in _lines)
            {
                var length = line.Length > 0 && line[^1] == '\r' ? line.Length - 1 : line.Length;
                _maxCols = Math.Max(_maxCols, length);
            }

            _renderKey = default;
        }

        var dpi = XamlRoot?.RasterizationScale ?? 1.0;
        var pad = textBlock.Padding;
        var textWidth = Math.Max(textBlock.DesiredSize.Width - pad.Left - pad.Right, 1);
        var lineHeight = Math.Max(textBlock.DesiredSize.Height - pad.Top - pad.Bottom, 1) / _lines.Length;
        var charWidth = textWidth / _maxCols;
        _lineHeight = lineHeight;
        _padTop = pad.Top;

        var sx = _scaleX * dpi;
        var sy = _scaleY * dpi;
        var width = Math.Max((int)Math.Ceiling(MapWidth * dpi), 1);
        var height = Math.Clamp((int)Math.Ceiling(_mapHost.ActualHeight * dpi), 1, MaxBitmapSize);
        var offset = (int)Math.Round(_mapOffset * dpi);
        var foreground = ColorOf(textBlock.Foreground) ?? ColorOf(Foreground) ?? default;
        var foregroundKey = (uint)(foreground.A << 24 | foreground.R << 16 | foreground.G << 8 | foreground.B);

        var key = (width, height, offset, sx, sy, textWidth, lineHeight, foregroundKey, UseSyntaxColors);
        if (key == _renderKey)
        {
            return;
        }

        _renderKey = key;

        var size = width * height;
        if (_coverage.Length != size)
        {
            _coverage = new float[size];
            _colorSum = new float[size * 3];
        }
        else
        {
            Array.Clear(_coverage);
            Array.Clear(_colorSum);
        }

        var palette = MinimapScrollViewerMinimapPalette.Create(
            foreground,
            ColorOf(SyntaxTagBrush) ?? foreground,
            ColorOf(SyntaxAttributeBrush) ?? foreground,
            ColorOf(SyntaxStringBrush) ?? foreground,
            ColorOf(SyntaxPunctuationBrush) ?? foreground,
            ColorOf(SyntaxNumberBrush) ?? foreground,
            ColorOf(SyntaxCommentBrush) ?? foreground);

        var useSyntax = UseSyntaxColors;
        var kinds = new MinimapScrollViewerMinimapPalette.Kind[Math.Max(_maxCols + 1, 1)];
        var pitch = lineHeight * sy;
        var crisp = pitch >= 2;

        var firstLine = Math.Max((int)Math.Floor((offset / sy - pad.Top) / lineHeight) - 1, 0);
        var lastLine = Math.Min((int)Math.Ceiling(((offset + height) / sy - pad.Top) / lineHeight) + 1, _lines.Length - 1);

        for (var i = firstLine; i <= lastLine; i++)
        {
            double y0, y1;
            if (crisp)
            {
                var top = (pad.Top + i * lineHeight) * sy - offset;
                y0 = Math.Round(top + pitch * 0.2);
                y1 = y0 + Math.Max(1, Math.Floor(pitch * 0.55));
            }
            else
            {
                y0 = (pad.Top + i * lineHeight + lineHeight * 0.2) * sy - offset;
                y1 = y0 + lineHeight * 0.6 * sy;
            }

            if (y1 <= 0)
            {
                continue;
            }

            if (y0 >= height)
            {
                break;
            }

            var rowStart = Math.Max((int)Math.Floor(y0), 0);
            var rowEnd = Math.Min((int)Math.Ceiling(y1), height);
            var lineText = _lines[i];

            if (useSyntax)
            {
                MinimapScrollViewerMinimapPalette.Classify(lineText, kinds);
            }

            for (var c = 0; c < lineText.Length; c++)
            {
                var x0 = (pad.Left + c * charWidth) * sx;
                if (x0 >= width)
                {
                    break;
                }

                var weight = MinimapScrollViewerMinimapPalette.GlyphWeight(lineText[c]);
                if (weight <= 0)
                {
                    continue;
                }

                var glyph = useSyntax ? palette.Get(kinds[c]) : foreground;
                var x1 = x0 + charWidth * sx * 0.85;
                var colStart = Math.Max((int)Math.Floor(x0), 0);
                var colEnd = Math.Min((int)Math.Ceiling(x1), width);

                for (var y = rowStart; y < rowEnd; y++)
                {
                    var oy = Math.Min(y1, y + 1) - Math.Max(y0, y);
                    if (oy <= 0)
                    {
                        continue;
                    }

                    for (var x = colStart; x < colEnd; x++)
                    {
                        var ox = Math.Min(x1, x + 1) - Math.Max(x0, x);
                        if (ox <= 0)
                        {
                            continue;
                        }

                        var w = (float)(ox * oy) * weight;
                        var p = y * width + x;
                        _coverage[p] += w;
                        _colorSum[p * 3] += w * glyph.R;
                        _colorSum[p * 3 + 1] += w * glyph.G;
                        _colorSum[p * 3 + 2] += w * glyph.B;
                    }
                }
            }
        }

        if (_pixels.Length != size * 4)
        {
            _pixels = new byte[size * 4];
        }
        else
        {
            Array.Clear(_pixels);
        }

        for (var p = 0; p < size; p++)
        {
            var coverage = _coverage[p];
            if (coverage <= 0)
            {
                continue;
            }

            var alpha = Math.Min(coverage, 1f) * 0.9f;
            var inverse = alpha / coverage;
            var o = p * 4;
            _pixels[o] = (byte)Math.Min(_colorSum[p * 3 + 2] * inverse, 255);
            _pixels[o + 1] = (byte)Math.Min(_colorSum[p * 3 + 1] * inverse, 255);
            _pixels[o + 2] = (byte)Math.Min(_colorSum[p * 3] * inverse, 255);
            _pixels[o + 3] = (byte)(255 * alpha);
        }

        if (_bitmap == null || _bitmap.PixelWidth != width || _bitmap.PixelHeight != height)
        {
            _bitmap = new WriteableBitmap(width, height);
            _mapImage.Source = _bitmap;
        }

        _mapImage.Width = width / dpi;
        _mapImage.Height = height / dpi;

        using (var stream = _bitmap.PixelBuffer.AsStream())
        {
            stream.Write(_pixels, 0, _pixels.Length);
        }

        _bitmap.Invalidate();
    }
}
