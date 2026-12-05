namespace DevWinUI;

internal readonly record struct PointerOverlayGeometry(PointerOverlayShape Shape, double Width, double Height, double CornerRadius, double OutlineThickness);

internal sealed partial class PointerOverlayRasterizer
{
    private const double StarInnerRatio = 0.45;

    private readonly PointerOverlayGeometry _geometry;
    private readonly Point[] _vertices;

    public PointerOverlayRasterizer(Brush? overlayBrush, Brush? outlineBrush, PointerOverlayGeometry geometry)
    {
        _geometry = geometry;
        _vertices = CreateVertices(geometry);

        var padding = (int)Math.Ceiling(geometry.OutlineThickness / 2) + 2;
        Width = (int)Math.Ceiling(Math.Max(0, geometry.Width)) + (padding * 2);
        Height = (int)Math.Ceiling(Math.Max(0, geometry.Height)) + (padding * 2);

        var dim = Layer.FromBrush(overlayBrush);
        var outline = Layer.FromBrush(outlineBrush);

        DimPixel = Compose(dim, outline, 0, 0);
        Pixels = new int[Width * Height];

        var halfStroke = geometry.OutlineThickness / 2;

        for (var y = 0; y < Height; y++)
        {
            for (var x = 0; x < Width; x++)
            {
                var distance = GetDistance(x + 0.5 - (Width / 2), y + 0.5 - (Height / 2));
                var inside = Math.Clamp(0.5 - distance, 0, 1);
                var stroke = geometry.OutlineThickness > 0 ? Math.Clamp(halfStroke + 0.5 - Math.Abs(distance), 0, 1) : 0;

                Pixels[(y * Width) + x] = Compose(dim, outline, inside, stroke);
            }
        }
    }

    public int Width { get; }

    public int Height { get; }

    public int DimPixel { get; }

    public int[] Pixels { get; }

    private static int Compose(Layer dim, Layer outline, double inside, double stroke)
    {
        var outlineAlpha = outline.Alpha * stroke;
        var dimAlpha = dim.Alpha * (1 - inside) * (1 - outlineAlpha);

        var alpha = (int)Math.Round((outlineAlpha + dimAlpha) * 255);
        var red = (int)Math.Round((outline.Red * outlineAlpha) + (dim.Red * dimAlpha));
        var green = (int)Math.Round((outline.Green * outlineAlpha) + (dim.Green * dimAlpha));
        var blue = (int)Math.Round((outline.Blue * outlineAlpha) + (dim.Blue * dimAlpha));

        return (alpha << 24) | (red << 16) | (green << 8) | blue;
    }

    private double GetDistance(double x, double y)
    {
        var halfWidth = _geometry.Width / 2;
        var halfHeight = _geometry.Height / 2;

        if (halfWidth <= 0 || halfHeight <= 0)
        {
            return double.MaxValue;
        }

        switch (_geometry.Shape)
        {
            case PointerOverlayShape.Rectangle:
                return GetBoxDistance(x, y, halfWidth, halfHeight, 0);
            case PointerOverlayShape.Circle:
                return Length(x, y) - Math.Min(halfWidth, halfHeight);
            case PointerOverlayShape.Ellipse:
                return GetEllipseDistance(x, y, halfWidth, halfHeight);
            case PointerOverlayShape.Diamond:
            case PointerOverlayShape.Hexagon:
            case PointerOverlayShape.Star:
                return GetPolygonDistance(x, y);
            default:
                var radius = Math.Clamp(_geometry.CornerRadius, 0, Math.Min(halfWidth, halfHeight));
                return GetBoxDistance(x, y, halfWidth, halfHeight, radius);
        }
    }

    private double GetPolygonDistance(double x, double y)
    {
        var distance = double.MaxValue;
        var isInside = false;

        for (int i = 0, j = _vertices.Length - 1; i < _vertices.Length; j = i++)
        {
            var start = _vertices[j];
            var end = _vertices[i];
            var edgeX = end.X - start.X;
            var edgeY = end.Y - start.Y;
            var t = Math.Clamp((((x - start.X) * edgeX) + ((y - start.Y) * edgeY)) / ((edgeX * edgeX) + (edgeY * edgeY)), 0, 1);

            distance = Math.Min(distance, Length(x - start.X - (edgeX * t), y - start.Y - (edgeY * t)));

            if ((end.Y > y) != (start.Y > y) && x < end.X + ((y - end.Y) * edgeX / edgeY))
            {
                isInside = !isInside;
            }
        }

        return isInside ? -distance : distance;
    }

    private static double GetBoxDistance(double x, double y, double halfWidth, double halfHeight, double radius)
    {
        var deltaX = Math.Abs(x) - halfWidth + radius;
        var deltaY = Math.Abs(y) - halfHeight + radius;

        return Length(Math.Max(deltaX, 0), Math.Max(deltaY, 0)) + Math.Min(Math.Max(deltaX, deltaY), 0) - radius;
    }

    private static double GetEllipseDistance(double x, double y, double radiusX, double radiusY)
    {
        var normalized = Length(x / radiusX, y / radiusY);
        var gradient = Length(x / (radiusX * radiusX), y / (radiusY * radiusY));

        return gradient == 0 ? -Math.Min(radiusX, radiusY) : normalized * (normalized - 1) / gradient;
    }

    private static Point[] CreateVertices(PointerOverlayGeometry geometry)
    {
        var points = geometry.Shape switch
        {
            PointerOverlayShape.Diamond => 4,
            PointerOverlayShape.Hexagon => 6,
            PointerOverlayShape.Star => 5,
            _ => 0
        };

        var isStar = geometry.Shape == PointerOverlayShape.Star;
        var vertices = new Point[isStar ? points * 2 : points];

        for (var i = 0; i < vertices.Length; i++)
        {
            var angle = (-Math.PI / 2) + (i * 2 * Math.PI / vertices.Length);
            var scale = isStar && i % 2 == 1 ? StarInnerRatio : 1;

            vertices[i] = new Point(geometry.Width / 2 * scale * Math.Cos(angle), geometry.Height / 2 * scale * Math.Sin(angle));
        }

        return vertices;
    }

    private static double Length(double x, double y)
    {
        return Math.Sqrt((x * x) + (y * y));
    }

    private readonly record struct Layer(double Alpha, byte Red, byte Green, byte Blue)
    {
        public static Layer FromBrush(Brush? brush)
        {
            if (brush is SolidColorBrush solid)
            {
                return new Layer(solid.Color.A / 255d * Math.Clamp(solid.Opacity, 0, 1), solid.Color.R, solid.Color.G, solid.Color.B);
            }

            return default;
        }
    }
}
