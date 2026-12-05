using Microsoft.UI.Dispatching;
using Windows.Win32.Foundation;

namespace DevWinUI;

internal sealed partial class PointerOverlayHost : IDisposable
{
    private const double FadeMilliseconds = 250;
    private const double FadeIntervalMilliseconds = 16;

    private readonly PointerOverlayWindow _window;
    private readonly DispatcherQueueTimer _fadeTimer;

    private PointerOverlayRasterizer? _rasterizer;
    private int[] _dimRow = [];
    private RECT _bounds;
    private RECT _spot;
    private System.Drawing.Point _cursor;
    private bool _hasSpot;
    private bool _isInvalid = true;
    private bool _isVisible;
    private bool _targetVisible;
    private double _progress;

    public PointerOverlayHost(DispatcherQueue queue, HWND owner)
    {
        Owner = owner;
        _window = new PointerOverlayWindow(owner);
        _fadeTimer = queue.CreateTimer();
        _fadeTimer.Interval = TimeSpan.FromMilliseconds(FadeIntervalMilliseconds);
        _fadeTimer.Tick += OnFadeTick;
    }

    public HWND Owner { get; }

    public void Configure(Brush? overlayBrush, Brush? outlineBrush, PointerOverlayGeometry geometry)
    {
        _rasterizer = new PointerOverlayRasterizer(overlayBrush, outlineBrush, geometry);
        _isInvalid = true;
        Render();
    }

    public void Update(RECT bounds, System.Drawing.Point cursor, bool hasSpot)
    {
        var isResized = !_bounds.Equals(bounds);

        if (!_isInvalid && !isResized && hasSpot == _hasSpot && cursor.X == _cursor.X && cursor.Y == _cursor.Y)
        {
            return;
        }

        _isInvalid |= isResized;
        _bounds = bounds;
        _cursor = cursor;
        _hasSpot = hasSpot;
        Render();
    }

    public void Show()
    {
        _targetVisible = true;

        if (!_isVisible)
        {
            _isVisible = true;
            _isInvalid = true;
            Render();
            _window.Show();
        }

        _fadeTimer.Start();
    }

    public void Hide()
    {
        _targetVisible = false;

        if (_isVisible)
        {
            _fadeTimer.Start();
        }
    }

    public void Dispose()
    {
        _fadeTimer.Stop();
        _fadeTimer.Tick -= OnFadeTick;
        _window.Dispose();
    }

    private void OnFadeTick(DispatcherQueueTimer sender, object args)
    {
        var step = FadeIntervalMilliseconds / FadeMilliseconds;
        _progress = _targetVisible ? Math.Min(1, _progress + step) : Math.Max(0, _progress - step);

        Present(null);

        if (_progress == (_targetVisible ? 1 : 0))
        {
            _fadeTimer.Stop();

            if (!_targetVisible)
            {
                _isVisible = false;
                _window.Hide();
            }
        }
    }

    private void Render()
    {
        var width = _bounds.right - _bounds.left;
        var height = _bounds.bottom - _bounds.top;

        if (_rasterizer == null || width <= 0 || height <= 0)
        {
            return;
        }

        var isFull = _window.Resize(width, height) || _isInvalid;
        var previous = _spot;

        if (isFull)
        {
            _isInvalid = false;
            _dimRow = new int[width];
            Array.Fill(_dimRow, _rasterizer.DimPixel);
            Clear(new RECT { right = width, bottom = height });
        }
        else
        {
            Clear(previous);
        }

        _spot = _hasSpot ? DrawSpot(_rasterizer, width, height) : default;

        Present(isFull ? null : Union(previous, _spot));
    }

    private void Clear(RECT area)
    {
        var count = area.right - area.left;

        if (count <= 0)
        {
            return;
        }

        for (var y = area.top; y < area.bottom; y++)
        {
            _window.Write(area.left, y, _dimRow, 0, count);
        }
    }

    private RECT DrawSpot(PointerOverlayRasterizer rasterizer, int width, int height)
    {
        var left = _cursor.X - _bounds.left - (rasterizer.Width / 2);
        var top = _cursor.Y - _bounds.top - (rasterizer.Height / 2);

        var area = new RECT
        {
            left = Math.Max(0, left),
            top = Math.Max(0, top),
            right = Math.Min(width, left + rasterizer.Width),
            bottom = Math.Min(height, top + rasterizer.Height)
        };

        if (area.right <= area.left || area.bottom <= area.top)
        {
            return default;
        }

        for (var y = area.top; y < area.bottom; y++)
        {
            var index = ((y - top) * rasterizer.Width) + (area.left - left);
            _window.Write(area.left, y, rasterizer.Pixels, index, area.right - area.left);
        }

        return area;
    }

    private void Present(RECT? dirty)
    {
        _window.Present(_bounds.left, _bounds.top, (byte)Math.Round(255 * _progress), dirty);
    }

    private static RECT Union(RECT first, RECT second)
    {
        if (first.right <= first.left)
        {
            return second;
        }

        if (second.right <= second.left)
        {
            return first;
        }

        return new RECT
        {
            left = Math.Min(first.left, second.left),
            top = Math.Min(first.top, second.top),
            right = Math.Max(first.right, second.right),
            bottom = Math.Max(first.bottom, second.bottom)
        };
    }
}
