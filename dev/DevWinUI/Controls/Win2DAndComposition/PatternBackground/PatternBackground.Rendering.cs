namespace DevWinUI;

public partial class PatternBackground
{
    private const string DefaultGlyphFontFamily = "Segoe UI";
    private const string XamlAutoFontFamily = "XamlAutoFontFamily";

    private PatternBackgroundFadeMask _mask;
    private PatternBackgroundFadeCurve _curve;
    private bool _halftone;
    private bool _hasGradient;
    private Color _color;
    private Color _colorEnd;
    private double _w;
    private double _h;
    private double _s;
    private double _ox;
    private double _oy;
    private double _scale;
    private double _pulseOpacity;
    private double _fadeStart;
    private double _fadeEnd;
    private double _centerX;
    private double _centerY;

    private void OnCanvasDraw(CanvasControl sender, CanvasDrawEventArgs args)
    {
        _w = sender.ActualWidth;
        _h = sender.ActualHeight;
        if (_w < 1 || _h < 1)
        {
            return;
        }

        if (!TryGetColor(PatternBrush, out _color))
        {
            return;
        }

        _hasGradient = TryGetColor(PatternBrushEnd, out _colorEnd);
        if (_color.A == 0 && (!_hasGradient || _colorEnd.A == 0))
        {
            return;
        }

        _scale = Math.Max(0.1, sender.Dpi / 96.0);
        _mask = FadeMask;
        _curve = FadeCurve;
        _halftone = Halftone;

        var amount = Math.Clamp(PulseAmount, 0, 1);
        var breath = 0.5 - 0.5 * Math.Cos(2 * Math.PI * _pulsePhase);
        var pulse = PulseMode;
        _pulseOpacity = pulse is PatternBackgroundPulse.Opacity or PatternBackgroundPulse.Both ? 1 - amount * breath : 1;
        var radiusScale = pulse is PatternBackgroundPulse.FadeRadius or PatternBackgroundPulse.Both ? 1 + amount * (breath - 0.5) : 1;

        _fadeStart = FadeStart * radiusScale;
        _fadeEnd = Math.Max(FadeEnd * radiusScale, _fadeStart + 0.0001);

        _centerX = Math.Clamp(FollowPointer ? _spotX : FadeCenterX, 0, 1);
        _centerY = Math.Clamp(FollowPointer ? _spotY : FadeCenterY, 0, 1);

        _s = Math.Max(4, Spacing);
        _ox = OffsetX + _phaseX;
        _oy = OffsetY + _phaseY;

        var ds = args.DrawingSession;
        ds.Antialiasing = CanvasAntialiasing.Antialiased;

        using var style = new CanvasStrokeStyle
        {
            StartCap = CanvasCapStyle.Flat,
            EndCap = CanvasCapStyle.Flat,
            LineJoin = CanvasLineJoin.Round
        };

        switch (Pattern)
        {
            case PatternBackgroundKind.Dots:
                DrawDots(ds);
                break;
            case PatternBackgroundKind.Crosses:
                DrawCrosses(ds, style);
                break;
            case PatternBackgroundKind.StaggeredDots:
                DrawStaggeredDots(ds);
                break;
            case PatternBackgroundKind.Checkerboard:
                DrawCheckerboard(ds);
                break;
            case PatternBackgroundKind.Rings:
                DrawRings(ds);
                break;
            case PatternBackgroundKind.Stipple:
                DrawStipple(ds);
                break;
            case PatternBackgroundKind.Hexagons:
                DrawHexagons(ds, style);
                break;
            case PatternBackgroundKind.Waves:
                DrawWaves(ds, style);
                break;
            case PatternBackgroundKind.Triangles:
                DrawTriangles(ds, style);
                break;
            case PatternBackgroundKind.Bricks:
                DrawBricks(ds, style);
                break;
            case PatternBackgroundKind.DashedLines:
                DrawDashedLines(ds, style);
                break;
            case PatternBackgroundKind.Zigzag:
                DrawZigzag(ds, style);
                break;
            case PatternBackgroundKind.Chevrons:
                DrawChevrons(ds, style);
                break;
            case PatternBackgroundKind.ConcentricSquares:
                DrawConcentricSquares(ds);
                break;
            case PatternBackgroundKind.PlusSigns:
                DrawPlusSigns(ds, style);
                break;
            case PatternBackgroundKind.Glyph:
                DrawGlyph(ds);
                break;
            case PatternBackgroundKind.CustomPath:
                DrawCustomPath(ds, style);
                break;
            default:
                DrawLines(ds, style);
                break;
        }
    }

    private void DrawDots(CanvasDrawingSession ds)
    {
        var baseRadius = (float)Math.Max(0.1, DotRadius);

        ForGrid(baseRadius, (x, y) =>
        {
            var key = DotAt(x, y, out var k);
            if (key == 0)
            {
                return;
            }

            var r = (float)(baseRadius * k);
            if (r >= 0.15f)
            {
                ds.FillCircle((float)x, (float)y, r, ColorOf(key));
            }
        });
    }

    private void DrawCrosses(CanvasDrawingSession ds, CanvasStrokeStyle style)
    {
        var (thickness, px) = StrokeWidth();
        var t = (float)thickness;
        var baseArm = Math.Max(1, DotRadius * 2);

        ForGrid(baseArm, (x, y) =>
        {
            var key = DotAt(x, y, out var k);
            if (key == 0)
            {
                return;
            }

            var arm = (float)(baseArm * k);
            if (arm >= 0.5f)
            {
                Plus(ds, style, (float)SnapCenter(x, px), (float)SnapCenter(y, px), arm, t, ColorOf(key));
            }
        });
    }

    private void DrawStaggeredDots(CanvasDrawingSession ds)
    {
        var baseRadius = (float)Math.Max(0.1, DotRadius);
        var rowHeight = _s * Math.Sqrt(3) / 2;
        var jmin = (int)Math.Floor((-baseRadius - _oy) / rowHeight) - 1;

        for (var j = jmin; ; j++)
        {
            var y = _oy + j * rowHeight + rowHeight / 2;
            if (y > _h + baseRadius)
            {
                break;
            }

            if (y < -baseRadius)
            {
                continue;
            }

            var shift = (j & 1) == 0 ? 0 : _s / 2;
            var x0 = Mod(_ox + _s / 2 + shift, _s) - _s;

            for (var i = 0; ; i++)
            {
                var x = x0 + i * _s;
                if (x > _w + baseRadius)
                {
                    break;
                }

                if (x < -baseRadius)
                {
                    continue;
                }

                var key = DotAt(x, y, out var k);
                if (key == 0)
                {
                    continue;
                }

                var r = (float)(baseRadius * k);
                if (r >= 0.15f)
                {
                    ds.FillCircle((float)x, (float)y, r, ColorOf(key));
                }
            }
        }
    }

    private void DrawCheckerboard(CanvasDrawingSession ds)
    {
        var imin = (int)Math.Floor(-_ox / _s);
        var jmin = (int)Math.Floor(-_oy / _s);

        for (var j = jmin; ; j++)
        {
            var y = _oy + j * _s;
            if (y > _h)
            {
                break;
            }

            for (var i = imin; ; i++)
            {
                var x = _ox + i * _s;
                if (x > _w)
                {
                    break;
                }

                if (((i + j) & 1) != 0)
                {
                    continue;
                }

                var key = KeyAt(x + _s / 2, y + _s / 2);
                if (key == 0)
                {
                    continue;
                }

                var left = Snap(x);
                var top = Snap(y);
                var right = Snap(x + _s);
                var bottom = Snap(y + _s);
                ds.FillRectangle((float)left, (float)top, (float)(right - left), (float)(bottom - top), ColorOf(key));
            }
        }
    }

    private void DrawRings(CanvasDrawingSession ds)
    {
        var (thickness, _) = StrokeWidth();
        var t = (float)thickness;
        var baseRadius = (float)Math.Min(Math.Max(DotRadius * 3, 1), _s / 2 - thickness);
        if (baseRadius <= 0)
        {
            return;
        }

        ForGrid(baseRadius, (x, y) =>
        {
            var key = DotAt(x, y, out var k);
            if (key == 0)
            {
                return;
            }

            var r = (float)(baseRadius * k);
            if (r >= 0.3f)
            {
                ds.DrawCircle((float)x, (float)y, r, ColorOf(key), t);
            }
        });
    }

    private void DrawStipple(CanvasDrawingSession ds)
    {
        var maxRadius = Math.Max(0.1, DotRadius);
        var imin = (int)Math.Floor(-_ox / _s) - 1;
        var jmin = (int)Math.Floor(-_oy / _s) - 1;
        var salt = Seed * 131;

        for (var j = jmin; ; j++)
        {
            var cy = _oy + j * _s;
            if (cy > _h + maxRadius)
            {
                break;
            }

            for (var i = imin; ; i++)
            {
                var cx = _ox + i * _s;
                if (cx > _w + maxRadius)
                {
                    break;
                }

                if (Hash(i, j, salt + 1) < 0.2)
                {
                    continue;
                }

                var x = cx + Hash(i, j, salt + 2) * _s;
                var y = cy + Hash(i, j, salt + 3) * _s;
                if (x < -maxRadius || y < -maxRadius || x > _w + maxRadius || y > _h + maxRadius)
                {
                    continue;
                }

                var key = DotAt(x, y, out var k);
                if (key == 0)
                {
                    continue;
                }

                var r = (float)(maxRadius * (0.5 + Hash(i, j, salt + 4)) * k);
                if (r >= 0.15f)
                {
                    ds.FillCircle((float)x, (float)y, r, ColorOf(key));
                }
            }
        }
    }

    private void DrawHexagons(CanvasDrawingSession ds, CanvasStrokeStyle style)
    {
        var (thickness, _) = StrokeWidth();
        var w = _s;
        var a = _s / Math.Sqrt(3);
        var rowHeight = 1.5 * a;
        var set = new PathSet(ds);
        var jmin = (int)Math.Floor((-a - _oy) / rowHeight) - 1;

        for (var j = jmin; ; j++)
        {
            var y = _oy + j * rowHeight;
            if (y - a > _h)
            {
                break;
            }

            if (y + a < 0)
            {
                continue;
            }

            var shift = (j & 1) == 0 ? 0 : w / 2;
            var x0 = Mod(_ox + shift, w) - w;

            for (var i = 0; ; i++)
            {
                var x = x0 + i * w;
                if (x - w / 2 > _w)
                {
                    break;
                }

                if (x + w / 2 < 0)
                {
                    continue;
                }

                var key = KeyAt(x, y);
                if (key == 0)
                {
                    continue;
                }

                var b = set.Builder(key);
                b.BeginFigure((float)(x - w / 2), (float)(y - a / 2));
                b.AddLine((float)x, (float)(y - a));
                b.AddLine((float)(x + w / 2), (float)(y - a / 2));
                b.AddLine((float)(x + w / 2), (float)(y + a / 2));
                b.EndFigure(CanvasFigureLoop.Open);
            }
        }

        set.Draw(ds, ColorOf, (float)thickness, style);
    }

    private void DrawWaves(CanvasDrawingSession ds, CanvasStrokeStyle style)
    {
        var (thickness, _) = StrokeWidth();
        var amplitude = _s * 0.3;
        var wavelength = _s * 2.5;
        var step = Math.Max(1, Math.Min(3, wavelength / 8));
        var baseY = Mod(_oy, _s);
        var phase = Mod(_ox, wavelength);
        var count = (int)Math.Ceiling(_w / step);
        var set = new PathSet(ds);

        for (var k = -1; ; k++)
        {
            var y0 = baseY + k * _s + _s / 2;
            if (y0 - amplitude > _h)
            {
                break;
            }

            if (y0 + amplitude < 0)
            {
                continue;
            }

            double px = 0;
            var py = y0 + amplitude * Math.Sin(2 * Math.PI * -phase / wavelength);
            var runKey = -1;
            CanvasPathBuilder? current = null;

            for (var i = 1; i <= count; i++)
            {
                var x = Math.Min(_w, i * step);
                var y = y0 + amplitude * Math.Sin(2 * Math.PI * (x - phase) / wavelength);
                var key = KeyAt((px + x) / 2, (py + y) / 2);

                if (key != runKey)
                {
                    current?.EndFigure(CanvasFigureLoop.Open);
                    current = null;
                    runKey = key;

                    if (key != 0)
                    {
                        current = set.Builder(key);
                        current.BeginFigure((float)px, (float)py);
                    }
                }

                current?.AddLine((float)x, (float)y);
                px = x;
                py = y;
            }

            current?.EndFigure(CanvasFigureLoop.Open);
        }

        set.Draw(ds, ColorOf, (float)thickness, style);
    }

    private void DrawTriangles(CanvasDrawingSession ds, CanvasStrokeStyle style)
    {
        var (thickness, px) = StrokeWidth();
        var t = (float)thickness;
        var r3 = Math.Sqrt(3);
        var rowHeight = _s * r3 / 2;

        for (var k = (int)Math.Floor(-_oy / rowHeight) - 1; ; k++)
        {
            var y = _oy + k * rowHeight;
            if (y - thickness / 2 > _h)
            {
                break;
            }

            if (y + thickness / 2 < 0)
            {
                continue;
            }

            var cy = SnapCenter(y, px);
            StrokeLine(ds, style, 0, cy, _w, cy, t);
        }

        var cs = Mod(_ox + _oy / r3, _s);
        var kmin = (int)Math.Floor(-cs / _s) - 1;
        var kmax = (int)Math.Ceiling((_w + _h / r3 - cs) / _s) + 1;

        for (var k = kmin; k <= kmax; k++)
        {
            var c = cs + k * _s;
            var ya = Math.Max(0, r3 * (c - _w));
            var yb = Math.Min(_h, r3 * c);
            if (yb - ya >= 1)
            {
                StrokeLine(ds, style, c - ya / r3, ya, c - yb / r3, yb, t);
            }
        }

        var cd = Mod(_ox - _oy / r3, _s);
        kmin = (int)Math.Floor((-_h / r3 - cd) / _s) - 1;
        kmax = (int)Math.Ceiling((_w - cd) / _s) + 1;

        for (var k = kmin; k <= kmax; k++)
        {
            var c = cd + k * _s;
            var ya = Math.Max(0, -r3 * c);
            var yb = Math.Min(_h, r3 * (_w - c));
            if (yb - ya >= 1)
            {
                StrokeLine(ds, style, c + ya / r3, ya, c + yb / r3, yb, t);
            }
        }
    }

    private void DrawBricks(CanvasDrawingSession ds, CanvasStrokeStyle style)
    {
        var (thickness, px) = StrokeWidth();
        var t = (float)thickness;
        var brickHeight = _s / 2;
        var jmin = (int)Math.Floor(-_oy / brickHeight) - 1;

        for (var j = jmin; ; j++)
        {
            var y = _oy + j * brickHeight;
            if (y - thickness / 2 > _h)
            {
                break;
            }

            if (y + brickHeight + thickness / 2 < 0)
            {
                continue;
            }

            var cy = SnapCenter(y, px);
            var cb = SnapCenter(y + brickHeight, px);
            StrokeLine(ds, style, 0, cy, _w, cy, t);

            var shift = (j & 1) == 0 ? 0 : _s / 2;
            var x0 = Mod(_ox + shift, _s) - _s;

            for (var i = 0; ; i++)
            {
                var x = x0 + i * _s;
                if (x - thickness > _w)
                {
                    break;
                }

                if (x + thickness < 0)
                {
                    continue;
                }

                var cx = SnapCenter(x, px);
                StrokeLine(ds, style, cx, cy, cx, cb, t);
            }
        }
    }

    private void DrawLines(CanvasDrawingSession ds, CanvasStrokeStyle style)
    {
        var (thickness, px) = StrokeWidth();
        var t = (float)thickness;

        var kind = Pattern;
        var horizontal = kind is PatternBackgroundKind.Grid or PatternBackgroundKind.HorizontalLines;
        var vertical = kind is PatternBackgroundKind.Grid or PatternBackgroundKind.VerticalLines;

        if (horizontal)
        {
            var b = Mod(_oy, _s);
            for (var k = -1; ; k++)
            {
                var y = b + k * _s + thickness / 2;
                if (y - thickness / 2 > _h)
                {
                    break;
                }

                if (y + thickness / 2 < 0)
                {
                    continue;
                }

                var cy = SnapCenter(y, px);
                StrokeLine(ds, style, 0, cy, _w, cy, t);
            }
        }

        if (vertical)
        {
            var b = Mod(_ox, _s);
            for (var k = -1; ; k++)
            {
                var x = b + k * _s + thickness / 2;
                if (x - thickness / 2 > _w)
                {
                    break;
                }

                if (x + thickness / 2 < 0)
                {
                    continue;
                }

                var cx = SnapCenter(x, px);
                StrokeLine(ds, style, cx, 0, cx, _h, t);
            }
        }

        if (kind is PatternBackgroundKind.DiagonalLines or PatternBackgroundKind.DiagonalGrid)
        {
            DrawDiagonal(ds, style, t, false);
        }

        if (kind is PatternBackgroundKind.BackDiagonalLines or PatternBackgroundKind.DiagonalGrid)
        {
            DrawDiagonal(ds, style, t, true);
        }
    }

    private void DrawDiagonal(CanvasDrawingSession ds, CanvasStrokeStyle style, float t, bool back)
    {
        var step = _s * Math.Sqrt(2);
        var phase = Mod(back ? _oy - _ox : _ox + _oy, step);

        for (var k = phase; k < _w + _h; k += step)
        {
            var xa = Math.Max(0, k - _h);
            var xb = Math.Min(_w, k);
            if (xb - xa < 1)
            {
                continue;
            }

            var ya = k - xa;
            var yb = k - xb;

            if (back)
            {
                xa = _w - xa;
                xb = _w - xb;
            }

            StrokeLine(ds, style, xa, ya, xb, yb, t);
        }
    }

    private void DrawDashedLines(CanvasDrawingSession ds, CanvasStrokeStyle style)
    {
        var (thickness, px) = StrokeWidth();
        var t = (float)thickness;
        var dash = Math.Max(1, DashLength);
        var period = dash + Math.Max(1, dash * 0.6);
        var b = Mod(_oy, _s);
        var x0 = Mod(_ox, period) - period;

        for (var k = -1; ; k++)
        {
            var y = b + k * _s + thickness / 2;
            if (y - thickness / 2 > _h)
            {
                break;
            }

            if (y + thickness / 2 < 0)
            {
                continue;
            }

            var cy = SnapCenter(y, px);

            for (var i = 0; ; i++)
            {
                var xa = x0 + i * period;
                if (xa > _w)
                {
                    break;
                }

                var xb = xa + dash;
                if (xb < 0)
                {
                    continue;
                }

                xa = Math.Max(0, xa);
                xb = Math.Min(_w, xb);
                if (xb - xa < 0.5)
                {
                    continue;
                }

                var key = KeyAt((xa + xb) / 2, cy);
                if (key != 0)
                {
                    ds.DrawLine((float)xa, (float)cy, (float)xb, (float)cy, ColorOf(key), t, style);
                }
            }
        }
    }

    private void DrawZigzag(CanvasDrawingSession ds, CanvasStrokeStyle style)
    {
        var (thickness, _) = StrokeWidth();
        var amplitude = _s * 0.25;
        var half = _s / 2;
        var baseY = Mod(_oy, _s);
        var x0 = Mod(_ox, _s) - _s;
        var set = new PathSet(ds);

        for (var k = -1; ; k++)
        {
            var y0 = baseY + k * _s + _s / 2;
            if (y0 - amplitude > _h)
            {
                break;
            }

            if (y0 + amplitude < 0)
            {
                continue;
            }

            var px = x0;
            var py = y0 - amplitude;
            var runKey = -1;
            CanvasPathBuilder? current = null;

            for (var i = 1; ; i++)
            {
                var x = x0 + i * half;
                var y = y0 + ((i & 1) == 0 ? -amplitude : amplitude);
                var key = KeyAt((px + x) / 2, (py + y) / 2);

                if (key != runKey)
                {
                    current?.EndFigure(CanvasFigureLoop.Open);
                    current = null;
                    runKey = key;

                    if (key != 0)
                    {
                        current = set.Builder(key);
                        current.BeginFigure((float)px, (float)py);
                    }
                }

                current?.AddLine((float)x, (float)y);
                px = x;
                py = y;

                if (px > _w + half)
                {
                    break;
                }
            }

            current?.EndFigure(CanvasFigureLoop.Open);
        }

        set.Draw(ds, ColorOf, (float)thickness, style);
    }

    private void DrawChevrons(CanvasDrawingSession ds, CanvasStrokeStyle style)
    {
        var (thickness, _) = StrokeWidth();
        var halfWidth = _s * 0.3;
        var halfHeight = _s * 0.15;
        var set = new PathSet(ds);

        ForGrid(halfWidth, (x, y) =>
        {
            var key = KeyAt(x, y);
            if (key == 0)
            {
                return;
            }

            var b = set.Builder(key);
            b.BeginFigure((float)(x - halfWidth), (float)(y + halfHeight));
            b.AddLine((float)x, (float)(y - halfHeight));
            b.AddLine((float)(x + halfWidth), (float)(y + halfHeight));
            b.EndFigure(CanvasFigureLoop.Open);
        });

        set.Draw(ds, ColorOf, (float)thickness, style);
    }

    private void DrawConcentricSquares(CanvasDrawingSession ds)
    {
        var (thickness, _) = StrokeWidth();
        var t = (float)thickness;
        var maxHalf = Math.Max(1, _s * 0.4);
        var rings = Math.Clamp((int)(maxHalf / (thickness * 2.5)), 1, 4);

        ForGrid(maxHalf, (x, y) =>
        {
            var key = KeyAt(x, y);
            if (key == 0)
            {
                return;
            }

            var color = ColorOf(key);
            for (var r = 0; r < rings; r++)
            {
                var h = (float)(maxHalf * (1 - r / (double)rings));
                ds.DrawRectangle((float)x - h, (float)y - h, h * 2, h * 2, color, t);
            }
        });
    }

    private void DrawPlusSigns(CanvasDrawingSession ds, CanvasStrokeStyle style)
    {
        var (thickness, px) = StrokeWidth();
        var t = (float)thickness;
        var maxArm = Math.Max(1, DotRadius * 2);
        var salt = Seed * 131;

        ForGrid(maxArm, (x, y) =>
        {
            var key = DotAt(x, y, out var k);
            if (key == 0)
            {
                return;
            }

            var n = (int)Math.Round((x - _ox - _s / 2) / _s);
            var m = (int)Math.Round((y - _oy - _s / 2) / _s);
            var size = 0.35 + 0.65 * Hash(n, m, salt + 7);

            var arm = (float)(maxArm * size * k);
            if (arm >= 0.5f)
            {
                Plus(ds, style, (float)SnapCenter(x, px), (float)SnapCenter(y, px), arm, t, ColorOf(key));
            }
        });
    }

    private void DrawGlyph(CanvasDrawingSession ds)
    {
        var text = Glyph;
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        var size = (float)Math.Max(4, GlyphSize);
        var box = size * 2;

        var family = FontFamily?.Source;
        if (string.IsNullOrWhiteSpace(family) || family == XamlAutoFontFamily)
        {
            family = DefaultGlyphFontFamily;
        }

        using var format = new CanvasTextFormat
        {
            FontFamily = family,
            FontWeight = FontWeight,
            FontSize = size,
            HorizontalAlignment = CanvasHorizontalAlignment.Center,
            VerticalAlignment = CanvasVerticalAlignment.Center,
            WordWrapping = CanvasWordWrapping.NoWrap
        };

        var original = ds.Transform;

        ForGrid(size, (x, y) =>
        {
            var key = DotAt(x, y, out var k);
            if (key == 0 || k < 0.1)
            {
                return;
            }

            ds.Transform = k < 0.999
                ? Matrix3x2.CreateScale((float)k, (float)k, new Vector2((float)x, (float)y)) * original
                : original;

            ds.DrawText(text, (float)x - box / 2, (float)y - box / 2, box, box, ColorOf(key), format);
        });

        ds.Transform = original;
    }

    private void DrawCustomPath(CanvasDrawingSession ds, CanvasStrokeStyle style)
    {
        var size = (float)Math.Max(2, TileSize);
        using var tile = BuildTile(ds, TileSegments(), size);
        if (tile == null)
        {
            return;
        }

        var (thickness, _) = StrokeWidth();
        var t = (float)thickness;
        var fill = TileFilled;
        var original = ds.Transform;

        ForGrid(size, (x, y) =>
        {
            var key = DotAt(x, y, out var k);
            if (key == 0 || k < 0.1)
            {
                return;
            }

            var kf = (float)k;
            ds.Transform = Matrix3x2.CreateScale(kf) * Matrix3x2.CreateTranslation((float)x, (float)y) * original;

            if (fill)
            {
                ds.FillGeometry(tile, ColorOf(key));
            }
            else
            {
                ds.DrawGeometry(tile, ColorOf(key), t / kf, style);
            }
        });

        ds.Transform = original;
    }

    private void StrokeLine(CanvasDrawingSession ds, CanvasStrokeStyle style, double x0, double y0, double x1, double y1, float t)
    {
        var dx = x1 - x0;
        var dy = y1 - y0;
        var length = Math.Sqrt(dx * dx + dy * dy);
        if (length < 0.5)
        {
            return;
        }

        if (_mask == PatternBackgroundFadeMask.None && !_hasGradient)
        {
            ds.DrawLine((float)x0, (float)y0, (float)x1, (float)y1, ColorOf(Levels), t, style);
            return;
        }

        var n = Math.Max(1, (int)Math.Ceiling(length / SegmentLength));
        var runKey = -1;
        var runStart = 0;

        for (var i = 0; i < n; i++)
        {
            var tm = (i + 0.5) / n;
            var key = KeyAt(x0 + dx * tm, y0 + dy * tm);
            if (key != runKey)
            {
                Flush(runKey, runStart, i);
                runKey = key;
                runStart = i;
            }
        }

        Flush(runKey, runStart, n);

        void Flush(int key, int from, int to)
        {
            if (key <= 0 || to <= from)
            {
                return;
            }

            ds.DrawLine(
                (float)(x0 + dx * from / n), (float)(y0 + dy * from / n),
                (float)(x0 + dx * to / n), (float)(y0 + dy * to / n),
                ColorOf(key), t, style);
        }
    }
}
