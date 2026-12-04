using System.Globalization;
using System.Text.RegularExpressions;

namespace DevWinUI;

public partial class PatternBackground
{
    private const int Levels = 64;
    private const double SegmentLength = 6;

    private string? _tileData;
    private List<PathSegment>? _tileSegments;

    [GeneratedRegex(@"[A-Za-z]|[-+]?(?:\d*\.\d+|\d+\.?)(?:[eE][-+]?\d+)?")]
    private static partial Regex PathTokenRegex();

    private static double Mod(double value, double modulus)
    {
        value %= modulus;
        return value < 0 ? value + modulus : value;
    }

    private static byte Lerp(byte a, byte b, double t)
    {
        return (byte)Math.Round(a + (b - a) * t);
    }

    private static double Hash(int x, int y, int salt)
    {
        unchecked
        {
            var h = (uint)(x * 374761393 + y * 668265263 + salt * 1274126177);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return h / 4294967296.0;
        }
    }

    private static bool TryGetColor(Brush? brush, out Color color)
    {
        if (brush is SolidColorBrush solid)
        {
            var c = solid.Color;
            color = Color.FromArgb((byte)Math.Round(c.A * Math.Clamp(solid.Opacity, 0, 1)), c.R, c.G, c.B);
            return true;
        }

        color = default;
        return false;
    }

    private static void Plus(CanvasDrawingSession ds, CanvasStrokeStyle style, float cx, float cy, float arm, float t, Color color)
    {
        var half = t / 2;
        ds.DrawLine(cx - arm, cy, cx + arm, cy, color, t, style);

        if (arm > half)
        {
            ds.DrawLine(cx, cy - arm, cx, cy - half, color, t, style);
            ds.DrawLine(cx, cy + half, cx, cy + arm, color, t, style);
        }
    }

    private void ForGrid(double extent, Action<double, double> body)
    {
        var x0 = Mod(_ox + _s / 2, _s) - _s;
        var y0 = Mod(_oy + _s / 2, _s) - _s;

        for (var j = 0; ; j++)
        {
            var y = y0 + j * _s;
            if (y > _h + extent)
            {
                break;
            }

            if (y < -extent)
            {
                continue;
            }

            for (var i = 0; ; i++)
            {
                var x = x0 + i * _s;
                if (x > _w + extent)
                {
                    break;
                }

                if (x >= -extent)
                {
                    body(x, y);
                }
            }
        }
    }

    private double Snap(double value)
    {
        return Math.Round(value * _scale) / _scale;
    }

    private (double Width, int Pixels) StrokeWidth()
    {
        var px = Math.Max(1, (int)Math.Round(Math.Max(0.5, LineThickness) * _scale));
        return (px / _scale, px);
    }

    private double SnapCenter(double value, int px)
    {
        var p = value * _scale;
        p = px % 2 == 1 ? Math.Floor(p) + 0.5 : Math.Round(p);
        return p / _scale;
    }

    private int KeyAt(double x, double y)
    {
        if (_mask == PatternBackgroundFadeMask.None && !_hasGradient)
        {
            return Levels;
        }

        var p = Progress(x, y);
        var fadeLevel = Levels;

        if (_mask != PatternBackgroundFadeMask.None)
        {
            fadeLevel = (int)Math.Round((1 - p) * Levels);
            if (fadeLevel <= 0)
            {
                return 0;
            }
        }

        var gradientLevel = _hasGradient ? (int)Math.Round(p * Levels) : 0;
        return (gradientLevel << 8) | fadeLevel;
    }

    private int DotAt(double x, double y, out double k)
    {
        k = 1;
        if (!_halftone || _mask == PatternBackgroundFadeMask.None)
        {
            return KeyAt(x, y);
        }

        var p = Progress(x, y);
        k = 1 - p;
        if (k < 0.02)
        {
            return 0;
        }

        var gradientLevel = _hasGradient ? (int)Math.Round(p * Levels) : 0;
        return (gradientLevel << 8) | Levels;
    }

    private Color ColorOf(int key)
    {
        var fadeLevel = key & 0xFF;
        var gradientLevel = key >> 8;

        var c = _color;
        if (_hasGradient && gradientLevel > 0)
        {
            var t = gradientLevel / (double)Levels;
            c = Color.FromArgb(
                Lerp(_color.A, _colorEnd.A, t),
                Lerp(_color.R, _colorEnd.R, t),
                Lerp(_color.G, _colorEnd.G, t),
                Lerp(_color.B, _colorEnd.B, t));
        }

        var alpha = c.A * (fadeLevel / (double)Levels) * _pulseOpacity;
        return Color.FromArgb((byte)Math.Clamp((int)Math.Round(alpha), 0, 255), c.R, c.G, c.B);
    }

    private double RadialDistance(double x, double y)
    {
        var rx = Math.Max(Math.Max(_centerX, 1 - _centerX) * _w, 1);
        var ry = Math.Max(Math.Max(_centerY, 1 - _centerY) * _h, 1);
        var dx = (x - _centerX * _w) / rx;
        var dy = (y - _centerY * _h) / ry;
        return Math.Sqrt(dx * dx + dy * dy);
    }

    private double Progress(double x, double y)
    {
        double d;
        switch (_mask)
        {
            case PatternBackgroundFadeMask.None:
            case PatternBackgroundFadeMask.Radial:
                d = RadialDistance(x, y);
                break;
            case PatternBackgroundFadeMask.InverseRadial:
                d = 1 - Math.Min(1, RadialDistance(x, y));
                break;
            case PatternBackgroundFadeMask.Edges:
                var edge = Math.Min(Math.Min(x / _w, 1 - x / _w), Math.Min(y / _h, 1 - y / _h)) * 2;
                d = 1 - Math.Clamp(edge, 0, 1);
                break;
            case PatternBackgroundFadeMask.TopToBottom:
                d = y / _h;
                break;
            case PatternBackgroundFadeMask.BottomToTop:
                d = 1 - y / _h;
                break;
            case PatternBackgroundFadeMask.LeftToRight:
                d = x / _w;
                break;
            case PatternBackgroundFadeMask.RightToLeft:
                d = 1 - x / _w;
                break;
            default:
                return 0;
        }

        var t = Math.Clamp((d - _fadeStart) / (_fadeEnd - _fadeStart), 0, 1);
        return Curve(t);
    }

    private double Curve(double t)
    {
        return _curve switch
        {
            PatternBackgroundFadeCurve.Linear => t,
            PatternBackgroundFadeCurve.EaseIn => t * t,
            PatternBackgroundFadeCurve.EaseOut => 1 - (1 - t) * (1 - t),
            PatternBackgroundFadeCurve.EaseInOut => t < 0.5 ? 4 * t * t * t : 1 - Math.Pow(-2 * t + 2, 3) / 2,
            PatternBackgroundFadeCurve.Step => t < 0.5 ? 0 : 1,
            _ => t * t * (3 - 2 * t)
        };
    }

    private List<PathSegment> TileSegments()
    {
        var data = TilePathData;
        if (_tileSegments == null || data != _tileData)
        {
            _tileData = data;
            _tileSegments = ParsePath(data);
        }

        return _tileSegments;
    }

    private static List<PathSegment> ParsePath(string data)
    {
        var segments = new List<PathSegment>();
        if (string.IsNullOrWhiteSpace(data))
        {
            return segments;
        }

        var tokens = PathTokenRegex().Matches(data);
        var v = new float[6];
        var i = 0;
        float cx = 0, cy = 0, sx = 0, sy = 0;

        bool Take(int count)
        {
            if (i + count > tokens.Count)
            {
                return false;
            }

            for (var n = 0; n < count; n++)
            {
                var token = tokens[i + n].Value;
                if (char.IsLetter(token[0]) || !float.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out v[n]))
                {
                    return false;
                }
            }

            i += count;
            return true;
        }

        while (i < tokens.Count)
        {
            var token = tokens[i++].Value;
            if (!char.IsLetter(token[0]))
            {
                continue;
            }

            var command = token[0];
            var relative = char.IsLower(command);

            switch (char.ToUpperInvariant(command))
            {
                case 'Z':
                    segments.Add(new PathSegment(PathOp.Close));
                    cx = sx;
                    cy = sy;
                    break;

                case 'M':
                    var first = true;
                    while (Take(2))
                    {
                        var x = v[0] + (relative ? cx : 0);
                        var y = v[1] + (relative ? cy : 0);
                        segments.Add(new PathSegment(first ? PathOp.Move : PathOp.Line, x, y));
                        if (first)
                        {
                            sx = x;
                            sy = y;
                            first = false;
                        }

                        cx = x;
                        cy = y;
                    }

                    break;

                case 'L':
                    while (Take(2))
                    {
                        cx = v[0] + (relative ? cx : 0);
                        cy = v[1] + (relative ? cy : 0);
                        segments.Add(new PathSegment(PathOp.Line, cx, cy));
                    }

                    break;

                case 'H':
                    while (Take(1))
                    {
                        cx = v[0] + (relative ? cx : 0);
                        segments.Add(new PathSegment(PathOp.Line, cx, cy));
                    }

                    break;

                case 'V':
                    while (Take(1))
                    {
                        cy = v[0] + (relative ? cy : 0);
                        segments.Add(new PathSegment(PathOp.Line, cx, cy));
                    }

                    break;

                case 'C':
                    while (Take(6))
                    {
                        var ox = relative ? cx : 0;
                        var oy = relative ? cy : 0;
                        segments.Add(new PathSegment(PathOp.Cubic, v[0] + ox, v[1] + oy, v[2] + ox, v[3] + oy, v[4] + ox, v[5] + oy));
                        cx = v[4] + ox;
                        cy = v[5] + oy;
                    }

                    break;

                case 'Q':
                    while (Take(4))
                    {
                        var ox = relative ? cx : 0;
                        var oy = relative ? cy : 0;
                        segments.Add(new PathSegment(PathOp.Quad, v[0] + ox, v[1] + oy, v[2] + ox, v[3] + oy));
                        cx = v[2] + ox;
                        cy = v[3] + oy;
                    }

                    break;

                default:
                    while (i < tokens.Count && !char.IsLetter(tokens[i].Value[0]))
                    {
                        i++;
                    }

                    break;
            }
        }

        return segments;
    }

    private static CanvasGeometry? BuildTile(ICanvasResourceCreator creator, List<PathSegment> segments, float size)
    {
        if (segments == null || segments.Count < 2)
        {
            return null;
        }

        using var builder = new CanvasPathBuilder(creator);
        var open = false;
        var last = Vector2.Zero;
        var start = Vector2.Zero;

        foreach (var s in segments)
        {
            if (!open && s.Op is PathOp.Line or PathOp.Cubic or PathOp.Quad)
            {
                builder.BeginFigure(last);
                start = last;
                open = true;
            }

            switch (s.Op)
            {
                case PathOp.Move:
                    if (open)
                    {
                        builder.EndFigure(CanvasFigureLoop.Open);
                    }

                    last = start = new Vector2(s.X1, s.Y1);
                    builder.BeginFigure(last);
                    open = true;
                    break;
                case PathOp.Line:
                    last = new Vector2(s.X1, s.Y1);
                    builder.AddLine(last);
                    break;
                case PathOp.Cubic:
                    last = new Vector2(s.X3, s.Y3);
                    builder.AddCubicBezier(new Vector2(s.X1, s.Y1), new Vector2(s.X2, s.Y2), last);
                    break;
                case PathOp.Quad:
                    last = new Vector2(s.X2, s.Y2);
                    builder.AddQuadraticBezier(new Vector2(s.X1, s.Y1), last);
                    break;
                case PathOp.Close:
                    if (open)
                    {
                        builder.EndFigure(CanvasFigureLoop.Closed);
                        open = false;
                    }

                    last = start;
                    break;
            }
        }

        if (open)
        {
            builder.EndFigure(CanvasFigureLoop.Open);
        }

        using var raw = CanvasGeometry.CreatePath(builder);
        var bounds = raw.ComputeBounds();
        var extent = Math.Max(bounds.Width, bounds.Height);
        if (extent <= 0 || double.IsNaN(extent) || double.IsInfinity(extent))
        {
            return null;
        }

        var k = (float)(size / extent);
        var matrix = Matrix3x2.CreateTranslation((float)-(bounds.X + bounds.Width / 2), (float)-(bounds.Y + bounds.Height / 2))
                     * Matrix3x2.CreateScale(k);
        return raw.Transform(matrix);
    }

    private enum PathOp
    {
        Move,
        Line,
        Cubic,
        Quad,
        Close
    }

    private readonly struct PathSegment(PathOp op, float x1 = 0, float y1 = 0, float x2 = 0, float y2 = 0, float x3 = 0, float y3 = 0)
    {
        public readonly PathOp Op = op;
        public readonly float X1 = x1;
        public readonly float Y1 = y1;
        public readonly float X2 = x2;
        public readonly float Y2 = y2;
        public readonly float X3 = x3;
        public readonly float Y3 = y3;
    }

    private sealed partial class PathSet(ICanvasResourceCreator creator)
    {
        private readonly Dictionary<int, CanvasPathBuilder> _builders = [];

        public CanvasPathBuilder Builder(int key)
        {
            if (!_builders.TryGetValue(key, out var builder))
            {
                builder = new CanvasPathBuilder(creator);
                _builders[key] = builder;
            }

            return builder;
        }

        public void Draw(CanvasDrawingSession ds, Func<int, Color> color, float thickness, CanvasStrokeStyle style)
        {
            foreach (var pair in _builders)
            {
                using var geometry = CanvasGeometry.CreatePath(pair.Value);
                ds.DrawGeometry(geometry, color(pair.Key), thickness, style);
                pair.Value.Dispose();
            }

            _builders.Clear();
        }
    }

    private sealed partial class BrushWatcher(Action changed)
    {
        private SolidColorBrush? _brush;
        private long _colorToken;
        private long _opacityToken;

        public void Watch(Brush? brush)
        {
            if (ReferenceEquals(brush, _brush))
            {
                return;
            }

            if (_brush != null)
            {
                _brush.UnregisterPropertyChangedCallback(SolidColorBrush.ColorProperty, _colorToken);
                _brush.UnregisterPropertyChangedCallback(Brush.OpacityProperty, _opacityToken);
                _brush = null;
            }

            if (brush is SolidColorBrush solid)
            {
                _brush = solid;
                _colorToken = solid.RegisterPropertyChangedCallback(SolidColorBrush.ColorProperty, OnBrushPropertyChanged);
                _opacityToken = solid.RegisterPropertyChangedCallback(Brush.OpacityProperty, OnBrushPropertyChanged);
            }
        }

        private void OnBrushPropertyChanged(DependencyObject sender, DependencyProperty dp)
        {
            changed();
        }
    }
}
