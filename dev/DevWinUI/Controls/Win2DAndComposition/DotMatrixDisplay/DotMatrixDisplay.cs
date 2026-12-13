using System.Diagnostics;
using System.Globalization;
using System.Text;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Input;
using Windows.Graphics.Imaging;
using Windows.Storage;

namespace DevWinUI;

public sealed partial class DotMatrixDisplay : Control
{
    private const int Rows = 8;
    private const int MaxColumns = 512;
    private const double DefaultCell = 10;
    private const float DotRatio = 0.8f;

    private static readonly Dictionary<string, int> NamedColors = new()
    {
        ["red"] = Argb(255, 40, 40),
        ["green"] = Argb(60, 255, 60),
        ["blue"] = Argb(70, 120, 255),
        ["cyan"] = Argb(0, 230, 255),
        ["yellow"] = Argb(255, 230, 0),
        ["amber"] = Argb(255, 120, 0),
        ["orange"] = Argb(255, 120, 0),
        ["magenta"] = Argb(255, 60, 255),
        ["white"] = Argb(255, 255, 255),
    };

    private readonly Stopwatch _clock = new();
    private readonly Stopwatch _drawClock = Stopwatch.StartNew();
    private const string HostPartName = "PART_Host";

    private CanvasControl? _canvas;
    private Grid? _host;
    private byte[] _message = [];
    private int[] _colorArgb = [];
    private byte[] _bits = [];
    private int[] _idx = [];
    private float[] _level = [];
    private SolidColorBrush? _trackedOn;
    private SolidColorBrush? _trackedOff;
    private long _onToken;
    private long _offToken;
    private TimeSpan _last;
    private TimeSpan _lastDraw;
    private double _progress;
    private double _dragStartX;
    private double _lastX;
    private int _pos;
    private int _index;
    private (int Start, int End)[] _pages = [];
    private byte[]? _pagesFor;
    private int _pagesCols;
    private bool _isLoaded;
    private bool _isRunning;
    private bool _isHovered;
    private bool _finished;
    private bool _fading;
    private bool _dragging;
    private bool _moved;
    private bool _userPaused;
    private byte[]? _bitmapColumns;
    private int[]? _bitmapPixels;
    private int[]? _pixelArgb;
    private int _dy;
    private int _bitmapVersion;

    private enum TagKind
    {
        Color,
        Reset,
        Icon
    }

    public DotMatrixDisplay()
    {
        DefaultStyleKey = typeof(DotMatrixDisplay);
        IsTabStop = false;

        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        IsEnabledChanged += (s, e) => UpdateVisualState(true);
        PointerEntered += (s, e) => { _isHovered = true; UpdateRunning(); UpdateVisualState(true); };
        PointerExited += (s, e) => { _isHovered = false; UpdateRunning(); UpdateVisualState(true); };
        PointerPressed += OnPointerPressed;
        PointerMoved += OnPointerMoved;
        PointerReleased += OnPointerReleased;
        PointerCaptureLost += OnPointerCaptureLost;
        Messages.CollectionChanged += (s, e) => BuildMessage();

        BuildMessage();
    }

    public event EventHandler? ScrollCompleted;

    public event EventHandler? LoopCompleted;

    public event EventHandler<int>? MessageChanged;

    public ObservableCollection<string> Messages { get; } = [];

    public void Restart()
    {
        _progress = 0;
        _pos = 0;
        _finished = false;
        _userPaused = false;
        UpdateRunning();
        Redraw();
    }

    private int ColumnCount => Math.Clamp(Columns, 1, MaxColumns);

    private static int Argb(int r, int g, int b) => unchecked((int)(0xFF000000u | (uint)((r << 16) | (g << 8) | b)));

    private static Color ToColor(int argb) =>
        Color.FromArgb((byte)(argb >> 24), (byte)(argb >> 16), (byte)(argb >> 8), (byte)argb);

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        DestroyCanvas();
        _host = GetTemplateChild(HostPartName) as Grid;
        if (_isLoaded) EnsureCanvas();

        UpdateVisualState(false);
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new DotMatrixDisplayAutomationPeer(this);

    protected override Size MeasureOverride(Size availableSize)
    {
        var chromeW = Padding.Left + Padding.Right + BorderThickness.Left + BorderThickness.Right;
        var chromeH = Padding.Top + Padding.Bottom + BorderThickness.Top + BorderThickness.Bottom;
        var aspect = Rows / (double)ColumnCount;

        var w = double.IsInfinity(availableSize.Width)
            ? ColumnCount * DefaultCell
            : Math.Max(0, availableSize.Width - chromeW);
        var h = w * aspect;
        var maxH = double.IsInfinity(availableSize.Height)
            ? double.PositiveInfinity
            : Math.Max(0, availableSize.Height - chromeH);

        if (h > maxH)
        {
            h = maxH;
            w = h / aspect;
        }

        var size = new Size(w + chromeW, h + chromeH);
        base.MeasureOverride(size);
        return size;
    }

    internal string PlainText { get; private set; } = string.Empty;

    private void UpdateVisualState(bool useTransitions)
    {
        string state;
        if (!IsEnabled) state = "Disabled";
        else if (_dragging) state = "Pressed";
        else if (_isHovered && (IsInteractive || PauseOnPointerOver)) state = "PointerOver";
        else state = "Normal";

        VisualStateManager.GoToState(this, state, useTransitions);
    }

    private void EnsureCanvas()
    {
        if (_canvas != null || _host == null) return;

        _canvas = new CanvasControl();
        _canvas.Draw += OnDraw;
        _host.Children.Add(_canvas);
    }

    private void DestroyCanvas()
    {
        if (_canvas == null) return;

        _canvas.Draw -= OnDraw;
        _host?.Children.Remove(_canvas);
        _canvas.RemoveFromVisualTree();
        _canvas = null;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _isLoaded = true;
        EnsureCanvas();
        UpdateRunning();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _isLoaded = false;
        _isHovered = false;
        _dragging = false;
        UpdateRunning();
        DestroyCanvas();
        UpdateVisualState(false);
    }

    private void OnPointerPressed(object sender, PointerRoutedEventArgs e)
    {
        if (!IsInteractive) return;

        _dragging = true;
        _moved = false;
        _dragStartX = _lastX = e.GetCurrentPoint(this).Position.X;
        CapturePointer(e.Pointer);
        UpdateRunning();
        UpdateVisualState(true);
        e.Handled = true;
    }

    private void OnPointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (!_dragging) return;

        var x = e.GetCurrentPoint(this).Position.X;
        if (!_moved && Math.Abs(x - _dragStartX) > 4) _moved = true;

        if (_moved && ActualWidth > 0)
        {
            Scrub((x - _lastX) / (ActualWidth / ColumnCount));
        }

        _lastX = x;
    }

    private void OnPointerReleased(object sender, PointerRoutedEventArgs e)
    {
        if (!_dragging) return;

        _dragging = false;
        ReleasePointerCapture(e.Pointer);
        if (!_moved) _userPaused = !_userPaused;
        UpdateRunning();
        UpdateVisualState(true);
    }

    private void OnPointerCaptureLost(object sender, PointerRoutedEventArgs e)
    {
        if (!_dragging) return;

        _dragging = false;
        UpdateRunning();
        UpdateVisualState(true);
    }

    private void Scrub(double columns)
    {
        if (!IsScrolling || _message.Length == 0) return;

        var total = TotalSteps();
        var rtl = Direction == DotMatrixDisplayScrollDirection.RightToLeft;

        _progress += rtl ? -columns : columns;
        _progress = ((_progress % total) + total) % total;
        _pos = (int)_progress;
        Redraw();
    }

    private void Track(Brush? brush, ref SolidColorBrush? tracked, ref long token)
    {
        tracked?.UnregisterPropertyChangedCallback(SolidColorBrush.ColorProperty, token);
        tracked = brush as SolidColorBrush;
        token = tracked?.RegisterPropertyChangedCallback(SolidColorBrush.ColorProperty, (s, p) => Redraw()) ?? 0;
    }

    private void Redraw() => _canvas?.Invalidate();

    private string CurrentText =>
        Messages.Count > 0 ? Messages[Math.Min(_index, Messages.Count - 1)] ?? string.Empty : Text ?? string.Empty;

    /// <summary>Shows raw columns instead of text. One byte per column, bit 0 is the top row.</summary>
    public void SetBitmap(byte[] columns)
    {
        _bitmapVersion++;
        _bitmapColumns = (byte[])columns.Clone();
        _bitmapPixels = null;
        BuildMessage();
    }

    /// <summary>Removes any bitmap and goes back to text.</summary>
    public void ClearBitmap()
    {
        if (BitmapSource != null)
        {
            BitmapSource = null;
            return;
        }

        _bitmapVersion++;
        _bitmapColumns = null;
        _bitmapPixels = null;
        BuildMessage();
    }

    /// <summary>Registers an icon for {icon:name}. Each row is a string where '#' is a lit LED; at most 8 rows.</summary>
    public static void RegisterIcon(string name, params string[] rows) =>
        Icons[name.Trim().ToLowerInvariant()] = FromArt(rows);

    private void ReloadBitmap()
    {
        if (BitmapSource != null) LoadBitmap(BitmapSource);
    }

    private async void LoadBitmap(Uri? uri)
    {
        var version = ++_bitmapVersion;

        if (uri == null)
        {
            _bitmapColumns = null;
            _bitmapPixels = null;
            BuildMessage();
            return;
        }

        try
        {
            var file = uri.IsFile
                ? await StorageFile.GetFileFromPathAsync(uri.LocalPath)
                : await StorageFile.GetFileFromApplicationUriAsync(uri);

            using var stream = await file.OpenReadAsync();
            var decoder = await BitmapDecoder.CreateAsync(stream);

            var width = Math.Clamp((uint)Math.Round(decoder.PixelWidth * (double)Rows / decoder.PixelHeight), 1u, 4096u);
            var transform = new BitmapTransform
            {
                ScaledWidth = width,
                ScaledHeight = Rows,
                InterpolationMode = BitmapInterpolationMode.Fant
            };

            var data = await decoder.GetPixelDataAsync(
                BitmapPixelFormat.Bgra8,
                BitmapAlphaMode.Straight,
                transform,
                ExifOrientationMode.IgnoreExifOrientation,
                ColorManagementMode.DoNotColorManage);
            var px = data.DetachPixelData();

            if (version != _bitmapVersion) return;

            var threshold = Math.Clamp(BitmapThreshold, 0, 1);
            var w = (int)width;
            var columns = new byte[w];
            var pixels = UseBitmapColors ? new int[w * Rows] : null;

            for (var x = 0; x < w; x++)
            {
                byte bits = 0;

                for (var y = 0; y < Rows; y++)
                {
                    var i = (y * w + x) * 4;
                    byte b = px[i], g = px[i + 1], r = px[i + 2], a = px[i + 3];
                    var strength = (0.299 * r + 0.587 * g + 0.114 * b) / 255.0 * (a / 255.0);

                    if (strength < threshold) continue;

                    bits |= (byte)(1 << y);
                    pixels?[x * Rows + y] = Argb(r, g, b);
                }

                columns[x] = bits;
            }

            _bitmapColumns = columns;
            _bitmapPixels = pixels;
        }
        catch (Exception)
        {
            if (version != _bitmapVersion) return;
            _bitmapColumns = null;
            _bitmapPixels = null;
        }

        BuildMessage();
    }

    private void BuildMessage()
    {
        _index = 0;
        LoadMessage();
        Restart();
    }

    private void LoadMessage()
    {
        if (_bitmapColumns != null)
        {
            _message = _bitmapColumns;
            _colorArgb = new int[_bitmapColumns.Length];
            _pixelArgb = _bitmapPixels;
            PlainText = Strings.DotMatrixDisplay_Bitmap.GetLocalized();
            return;
        }

        _pixelArgb = null;

        var text = CurrentText;
        var cols = new List<byte>(text.Length * 6);
        var colors = new List<int>(text.Length * 6);
        var plain = new StringBuilder(text.Length);
        var color = 0;

        for (var i = 0; i < text.Length; i++)
        {
            var ch = text[i];

            if (ch == '{' && IsMarkupEnabled &&
                TryReadTag(text, i, out var end, out var kind, out var tagColor, out var icon))
            {
                switch (kind)
                {
                    case TagKind.Color:
                        color = tagColor;
                        break;
                    case TagKind.Reset:
                        color = 0;
                        break;
                    case TagKind.Icon:
                        AppendColumns(cols, colors, icon!, color);
                        break;
                }

                i = end;
                continue;
            }

            if (Expansions.TryGetValue(ch, out var expansion))
            {
                foreach (var x in expansion) AppendColumns(cols, colors, GlyphFor(x), color);
                plain.Append(expansion);
            }
            else
            {
                AppendColumns(cols, colors, GlyphFor(ch), color);
                plain.Append(ch);
            }
        }

        _message = [.. cols];
        _colorArgb = [.. colors];
        PlainText = plain.ToString();
    }

    private static byte[] GlyphFor(char ch)
    {
        var i = ch - 32;
        if (i >= 0 && i < Glyphs.Length) return Glyphs[i];
        return Extended.TryGetValue(ch, out var g) ? g : Glyphs['?' - 32];
    }

    private static void AppendColumns(List<byte> cols, List<int> colors, byte[] glyph, int color)
    {
        cols.AddRange(glyph);
        for (var k = 0; k < glyph.Length; k++) colors.Add(color);
    }

    private static bool TryReadTag(string text, int start, out int end, out TagKind kind, out int color, out byte[]? icon)
    {
        end = text.IndexOf('}', start + 1);
        kind = TagKind.Color;
        color = 0;
        icon = null;
        if (end < 0) return false;

        var tag = text[(start + 1)..end].Trim();

        if (tag.StartsWith('/'))
        {
            kind = TagKind.Reset;
            return true;
        }

        if (tag.StartsWith("icon:", StringComparison.OrdinalIgnoreCase))
        {
            kind = TagKind.Icon;
            return Icons.TryGetValue(tag[5..].Trim().ToLowerInvariant(), out icon);
        }

        if (tag.Length == 7 && tag[0] == '#' &&
            int.TryParse(tag.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var rgb))
        {
            color = unchecked((int)(0xFF000000u | (uint)rgb));
            return true;
        }

        return NamedColors.TryGetValue(tag.ToLowerInvariant(), out color);
    }

    private int HoldSteps() => (int)Math.Round(Math.Max(0, HoldTime) * Math.Max(0, Speed));

    private int AlignmentOffset(int cols, int len) => StaticAlignment switch
    {
        HorizontalAlignment.Center => (cols - len) / 2,
        HorizontalAlignment.Right => cols - len,
        _ => 0,
    };

    private (int Start, int End)[] Pages(int cols)
    {
        if (ReferenceEquals(_pagesFor, _message) && _pagesCols == cols) return _pages;

        _pagesFor = _message;
        _pagesCols = cols;

        var len = _message.Length;
        var pages = new List<(int Start, int End)>();

        if (_bitmapColumns != null)
        {
            pages.Add((0, len));
            return _pages = [.. pages];
        }

        var space = Glyphs[0].Length;
        var words = new List<(int Start, int End)>();
        var i = 0;

        while (i < len)
        {
            while (i < len && _message[i] == 0) i++;
            if (i >= len) break;

            var start = i;
            var lastInk = i;
            var blank = 0;

            while (i < len && blank < space)
            {
                if (_message[i] == 0)
                {
                    blank++;
                }
                else
                {
                    blank = 0;
                    lastInk = i;
                }
                i++;
            }

            words.Add((start, lastInk + 1));
        }

        if (words.Count == 0)
        {
            pages.Add((0, len));
        }
        else
        {
            var current = words[0];
            for (var k = 1; k < words.Count; k++)
            {
                if (words[k].End - current.Start <= cols)
                {
                    current = (current.Start, words[k].End);
                }
                else
                {
                    pages.Add(current);
                    current = words[k];
                }
            }
            pages.Add(current);
        }

        return _pages = [.. pages];
    }

    private int TotalSteps()
    {
        var len = _message.Length;
        var cols = ColumnCount;
        var gap = Math.Max(0, Gap);
        var hold = HoldSteps();

        var total = Animation switch
        {
            DotMatrixDisplayAnimation.Typewriter => len + hold + gap,
            DotMatrixDisplayAnimation.Blink => Pages(cols).Length * 2 * Math.Max(1, hold),
            DotMatrixDisplayAnimation.VerticalSlide => Pages(cols).Length * (Rows + hold + Rows) + gap,
            DotMatrixDisplayAnimation.PingPong => 2 * Math.Abs(len - cols) + 2 * hold,
            _ => len + cols + gap,
        };

        return Math.Max(1, total);
    }

    private void UpdateRunning()
    {
        var run = IsScrolling && _isLoaded && !_finished && _message.Length > 0
                   && !_userPaused && !_dragging
                   && !(PauseOnPointerOver && _isHovered);
        if (run == _isRunning) return;

        _isRunning = run;
        if (run)
        {
            _clock.Start();
            _last = _clock.Elapsed;
            CompositionTarget.Rendering += OnRendering;
        }
        else
        {
            CompositionTarget.Rendering -= OnRendering;
        }
    }

    private void OnRendering(object? sender, object e)
    {
        var now = _clock.Elapsed;
        var dt = Math.Min((now - _last).TotalSeconds, 0.25);
        _last = now;

        Advance(dt * Math.Max(0, Speed));
    }

    private void Advance(double columns)
    {
        var total = TotalSteps();
        _progress += columns;

        if (_progress >= total)
        {
            var wrapped = true;

            if (Messages.Count > 0)
            {
                var next = _index + 1;
                wrapped = next >= Messages.Count;

                if (!wrapped || Loop)
                {
                    _index = wrapped ? 0 : next;
                    LoadMessage();
                    MessageChanged?.Invoke(this, _index);
                }
            }

            if (wrapped) LoopCompleted?.Invoke(this, EventArgs.Empty);

            if (wrapped && !Loop)
            {
                _progress = total;
                _finished = true;
                UpdateRunning();
            }
            else
            {
                _progress = 0;
            }
        }

        var pos = (int)_progress;
        if (pos != _pos)
        {
            _pos = pos;
            Redraw();
        }

        if (_finished) ScrollCompleted?.Invoke(this, EventArgs.Empty);
    }

    private void FillBits(int cols)
    {
        if (_bits.Length != cols)
        {
            _bits = new byte[cols];
            _idx = new int[cols];
        }

        var len = _message.Length;
        var start = 0;
        var limit = len;
        var dy = 0;
        var low = 0;
        var hidden = _finished;
        var fit = len < cols ? AlignmentOffset(cols, len) : 0;

        if (!IsScrolling)
        {
            start = -fit;
            hidden = false;
        }
        else
        {
            var rtl = Direction == DotMatrixDisplayScrollDirection.RightToLeft;
            var pos = _pos;
            var hold = HoldSteps();

            switch (Animation)
            {
                case DotMatrixDisplayAnimation.Typewriter:
                    {
                        if (pos >= len + hold)
                        {
                            hidden = true;
                            break;
                        }

                        var reveal = Math.Min(len, pos);
                        start = len <= cols ? -fit : Math.Max(0, reveal - cols);
                        limit = reveal;
                        break;
                    }
                case DotMatrixDisplayAnimation.Blink:
                    {
                        var pages = Pages(cols);
                        var on = Math.Max(1, hold);
                        var cycle = 2 * on;
                        var p = Math.Min(pos / cycle, pages.Length - 1);
                        var local = pos - p * cycle;
                        var pageLen = pages[p].End - pages[p].Start;

                        low = pages[p].Start;
                        limit = pages[p].End;
                        start = low - (pageLen < cols ? AlignmentOffset(cols, pageLen) : 0);
                        if (local >= on) hidden = true;
                        break;
                    }
                case DotMatrixDisplayAnimation.VerticalSlide:
                    {
                        var pages = Pages(cols);
                        var holdEnd = Rows + hold;
                        var cycle = holdEnd + Rows;
                        var p = Math.Min(pos / cycle, pages.Length - 1);
                        var local = pos - p * cycle;
                        var pageLen = pages[p].End - pages[p].Start;
                        var sign = rtl ? 1 : -1;

                        low = pages[p].Start;
                        limit = pages[p].End;
                        start = low - (pageLen < cols ? AlignmentOffset(cols, pageLen) : 0);

                        if (local < Rows) dy = -sign * (Rows - local);
                        else if (local < holdEnd) dy = 0;
                        else if (local < cycle) dy = sign * (local - holdEnd);
                        else hidden = true;
                        break;
                    }
                case DotMatrixDisplayAnimation.PingPong:
                    {
                        var range = Math.Abs(len - cols);
                        int off;

                        if (pos < range) off = pos;
                        else if (pos < range + hold) off = range;
                        else if (pos < 2 * range + hold) off = range - (pos - range - hold);
                        else off = 0;

                        if (!rtl) off = range - off;
                        start = len > cols ? off : -off;
                        break;
                    }
                default:
                    start = rtl ? pos - cols : len - pos;
                    break;
            }
        }

        for (var c = 0; c < cols; c++)
        {
            var idx = start + c;
            var inside = !hidden && idx >= low && idx < len && idx < limit;
            _idx[c] = inside ? idx : -1;

            var bits = inside ? _message[idx] : (byte)0;
            if (dy > 0) bits = dy >= Rows ? (byte)0 : (byte)(bits >> dy);
            else if (dy < 0) bits = -dy >= Rows ? (byte)0 : (byte)(bits << -dy);
            _bits[c] = bits;
        }

        _dy = dy;
    }

    private void UpdateLevels(int cols)
    {
        if (_level.Length != cols * Rows) _level = new float[cols * Rows];

        var now = _drawClock.Elapsed;
        var dt = Math.Min((now - _lastDraw).TotalSeconds, 0.1);
        _lastDraw = now;

        var glow = Math.Max(0, Afterglow);
        var inverted = IsInverted;
        var fading = false;

        for (var c = 0; c < cols; c++)
        {
            var bits = _bits[c];

            for (var r = 0; r < Rows; r++)
            {
                var lit = (((bits >> r) & 1) != 0) ^ inverted;
                var i = c * Rows + r;

                if (lit)
                {
                    _level[i] = 1f;
                }
                else if (glow <= 0)
                {
                    _level[i] = 0f;
                }
                else
                {
                    var v = _level[i] - (float)(dt / glow);
                    if (v <= 0f) v = 0f;
                    else fading = true;
                    _level[i] = v;
                }
            }
        }

        _fading = fading;
    }

    private void OnDraw(CanvasControl sender, CanvasDrawEventArgs args)
    {
        var cols = ColumnCount;
        var cell = (float)Math.Min(sender.ActualWidth / cols, sender.ActualHeight / Rows);
        if (cell <= 0) return;

        var ox = (float)((sender.ActualWidth - cell * cols) / 2);
        var oy = (float)((sender.ActualHeight - cell * Rows) / 2);
        var dot = cell * DotRatio;

        var on = (OnBrush as SolidColorBrush)?.Color ?? default;
        var off = (OffBrush as SolidColorBrush)?.Color ?? default;

        FillBits(cols);
        UpdateLevels(cols);

        var ds = args.DrawingSession;
        ds.Antialiasing = CanvasAntialiasing.Antialiased;

        if (off.A > 0) DrawOff(ds, cols, ox, oy, cell, dot, off);

        if (IsGlowEnabled)
        {
            using var list = new CanvasCommandList(sender);
            using (var lds = list.CreateDrawingSession())
            {
                DrawOn(lds, cols, ox, oy, cell, dot, on);
            }

            using var blur = new GaussianBlurEffect
            {
                Source = list,
                BlurAmount = cell * 0.6f,
                BorderMode = EffectBorderMode.Soft
            };
            ds.DrawImage(blur);
        }

        DrawOn(ds, cols, ox, oy, cell, dot, on);

        if (_fading) sender.Invalidate();
    }

    private void DrawOff(CanvasDrawingSession ds, int cols, float ox, float oy, float cell, float dot, Color color)
    {
        for (var c = 0; c < cols; c++)
        {
            var cx = ox + c * cell + cell / 2;
            for (var r = 0; r < Rows; r++)
            {
                FillLed(ds, cx, oy + r * cell + cell / 2, dot, color);
            }
        }
    }

    private void DrawOn(CanvasDrawingSession ds, int cols, float ox, float oy, float cell, float dot, Color defaultColor)
    {
        var bright = (float)Math.Clamp(Brightness, 0, 1);
        var fade = Math.Max(0, EdgeFade);
        var pixels = _pixelArgb;

        for (var c = 0; c < cols; c++)
        {
            var edge = fade > 0 ? Math.Min(1f, Math.Min(c + 1, cols - c) / (float)(fade + 1)) : 1f;

            var idx = _idx[c];
            var columnColor = idx >= 0 && idx < _colorArgb.Length && _colorArgb[idx] != 0
                ? ToColor(_colorArgb[idx])
                : defaultColor;

            var cx = ox + c * cell + cell / 2;

            for (var r = 0; r < Rows; r++)
            {
                var level = _level[c * Rows + r] * edge * bright;
                if (level <= 0.01f) continue;

                var color = columnColor;

                if (pixels != null && idx >= 0)
                {
                    var row = r + _dy;
                    if (row >= 0 && row < Rows && pixels[idx * Rows + row] != 0)
                    {
                        color = ToColor(pixels[idx * Rows + row]);
                    }
                }

                if (color.A == 0) continue;

                color.A = (byte)(color.A * level);
                FillLed(ds, cx, oy + r * cell + cell / 2, dot, color);
            }
        }
    }

    private void FillLed(CanvasDrawingSession ds, float cx, float cy, float dot, Color color)
    {
        var r = dot / 2;

        switch (LedShape)
        {
            case DotMatrixDisplayLedShape.Square:
                ds.FillRectangle(cx - r, cy - r, dot, dot, color);
                break;
            case DotMatrixDisplayLedShape.RoundedSquare:
                ds.FillRoundedRectangle(cx - r, cy - r, dot, dot, dot * 0.25f, dot * 0.25f, color);
                break;
            default:
                ds.FillCircle(cx, cy, r, color);
                break;
        }
    }

    // ASCII 32..126, 5 column bytes per char, bit0 = top row
    private static readonly byte[] Font =
    [
        0x00,0x00,0x00,0x00,0x00, // space
        0x00,0x00,0x5F,0x00,0x00, // !
        0x00,0x07,0x00,0x07,0x00, // "
        0x14,0x7F,0x14,0x7F,0x14, // #
        0x24,0x2A,0x7F,0x2A,0x12, // $
        0x23,0x13,0x08,0x64,0x62, // %
        0x36,0x49,0x56,0x20,0x50, // &
        0x00,0x05,0x03,0x00,0x00, // '
        0x00,0x1C,0x22,0x41,0x00, // (
        0x00,0x41,0x22,0x1C,0x00, // )
        0x14,0x08,0x3E,0x08,0x14, // *
        0x08,0x08,0x3E,0x08,0x08, // +
        0x00,0xA0,0x60,0x00,0x00, // ,
        0x08,0x08,0x08,0x08,0x08, // -
        0x00,0x60,0x60,0x00,0x00, // .
        0x20,0x10,0x08,0x04,0x02, // /
        0x3E,0x51,0x49,0x45,0x3E, // 0
        0x00,0x42,0x7F,0x40,0x00, // 1
        0x72,0x49,0x49,0x49,0x46, // 2
        0x21,0x41,0x49,0x4D,0x33, // 3
        0x18,0x14,0x12,0x7F,0x10, // 4
        0x27,0x45,0x45,0x45,0x39, // 5
        0x3C,0x4A,0x49,0x49,0x31, // 6
        0x41,0x21,0x11,0x09,0x07, // 7
        0x36,0x49,0x49,0x49,0x36, // 8
        0x46,0x49,0x49,0x29,0x1E, // 9
        0x00,0x36,0x36,0x00,0x00, // :
        0x00,0xA4,0x64,0x00,0x00, // ;
        0x08,0x14,0x22,0x41,0x00, // <
        0x14,0x14,0x14,0x14,0x14, // =
        0x00,0x41,0x22,0x14,0x08, // >
        0x02,0x01,0x59,0x09,0x06, // ?
        0x3E,0x41,0x5D,0x59,0x4E, // @
        0x7C,0x12,0x11,0x12,0x7C, // A
        0x7F,0x49,0x49,0x49,0x36, // B
        0x3E,0x41,0x41,0x41,0x22, // C
        0x7F,0x41,0x41,0x41,0x3E, // D
        0x7F,0x49,0x49,0x49,0x41, // E
        0x7F,0x09,0x09,0x09,0x01, // F
        0x3E,0x41,0x41,0x51,0x73, // G
        0x7F,0x08,0x08,0x08,0x7F, // H
        0x00,0x41,0x7F,0x41,0x00, // I
        0x20,0x40,0x41,0x3F,0x01, // J
        0x7F,0x08,0x14,0x22,0x41, // K
        0x7F,0x40,0x40,0x40,0x40, // L
        0x7F,0x02,0x1C,0x02,0x7F, // M
        0x7F,0x04,0x08,0x10,0x7F, // N
        0x3E,0x41,0x41,0x41,0x3E, // O
        0x7F,0x09,0x09,0x09,0x06, // P
        0x3E,0x41,0x51,0x21,0x5E, // Q
        0x7F,0x09,0x19,0x29,0x46, // R
        0x26,0x49,0x49,0x49,0x32, // S
        0x03,0x01,0x7F,0x01,0x03, // T
        0x3F,0x40,0x40,0x40,0x3F, // U
        0x1F,0x20,0x40,0x20,0x1F, // V
        0x3F,0x40,0x38,0x40,0x3F, // W
        0x63,0x14,0x08,0x14,0x63, // X
        0x03,0x04,0x78,0x04,0x03, // Y
        0x61,0x59,0x49,0x4D,0x43, // Z
        0x00,0x7F,0x41,0x41,0x00, // [
        0x02,0x04,0x08,0x10,0x20, // backslash
        0x00,0x41,0x41,0x7F,0x00, // ]
        0x04,0x02,0x01,0x02,0x04, // ^
        0x40,0x40,0x40,0x40,0x40, // _
        0x00,0x01,0x02,0x00,0x00, // `
        0x20,0x54,0x54,0x78,0x40, // a
        0x7F,0x28,0x44,0x44,0x38, // b
        0x38,0x44,0x44,0x44,0x28, // c
        0x38,0x44,0x44,0x28,0x7F, // d
        0x38,0x54,0x54,0x54,0x18, // e
        0x00,0x08,0x7E,0x09,0x02, // f
        0x18,0xA4,0xA4,0x9C,0x78, // g
        0x7F,0x08,0x04,0x04,0x78, // h
        0x00,0x44,0x7D,0x40,0x00, // i
        0x20,0x40,0x40,0x3D,0x00, // j
        0x7F,0x10,0x28,0x44,0x00, // k
        0x00,0x41,0x7F,0x40,0x00, // l
        0x7C,0x04,0x78,0x04,0x78, // m
        0x7C,0x08,0x04,0x04,0x78, // n
        0x38,0x44,0x44,0x44,0x38, // o
        0xFC,0x18,0x24,0x24,0x18, // p
        0x18,0x24,0x24,0x18,0xFC, // q
        0x7C,0x08,0x04,0x04,0x08, // r
        0x48,0x54,0x54,0x54,0x24, // s
        0x04,0x04,0x3F,0x44,0x24, // t
        0x3C,0x40,0x40,0x20,0x7C, // u
        0x1C,0x20,0x40,0x20,0x1C, // v
        0x3C,0x40,0x30,0x40,0x3C, // w
        0x44,0x28,0x10,0x28,0x44, // x
        0x4C,0x90,0x90,0x90,0x7C, // y
        0x44,0x64,0x54,0x4C,0x44, // z
        0x00,0x08,0x36,0x41,0x00, // {
        0x00,0x00,0x7F,0x00,0x00, // |
        0x00,0x41,0x36,0x08,0x00, // }
        0x08,0x04,0x08,0x10,0x08, // ~
    ];

    private static readonly byte[][] Glyphs = BuildGlyphs();

    private static readonly Dictionary<char, byte[]> Extended = BuildExtended();

    private static readonly Dictionary<char, string> Expansions = new()
    {
        ['\u00A0'] = " ",
        ['©'] = "(c)",
        ['®'] = "(r)",
        ['™'] = "TM",
        ['…'] = "...",
        ['‘'] = "'",
        ['’'] = "'",
        ['´'] = "'",
        ['“'] = "\"",
        ['”'] = "\"",
        ['–'] = "-",
        ['—'] = "-",
        ['æ'] = "ae",
        ['Æ'] = "AE",
        ['œ'] = "oe",
        ['Œ'] = "OE",
        ['½'] = "1/2",
        ['¼'] = "1/4",
        ['¾'] = "3/4",
        ['¦'] = "|",
        ['ª'] = "a",
        ['º'] = "o",
        ['¹'] = "1",
        ['²'] = "2",
        ['³'] = "3",
        ['ð'] = "d",
        ['Þ'] = "P",
        ['þ'] = "p",
    };

    private static readonly Dictionary<string, byte[]> Icons = BuildIcons();

    private static byte[][] BuildGlyphs()
    {
        var glyphs = new byte[Font.Length / 5][];
        for (var i = 0; i < glyphs.Length; i++)
        {
            var g = new byte[6];
            Array.Copy(Font, i * 5, g, 0, 5);
            glyphs[i] = g;
        }
        return glyphs;
    }

    private static byte[] FromArt(params string[] rows)
    {
        var width = 0;
        foreach (var row in rows) width = Math.Max(width, row.Length);

        var cols = new byte[width + 1];
        for (var y = 0; y < rows.Length && y < Rows; y++)
        {
            for (var x = 0; x < rows[y].Length; x++)
            {
                if (rows[y][x] == '#') cols[x] |= (byte)(1 << y);
            }
        }
        return cols;
    }

    private static string[] Mirror(string[] rows)
    {
        var result = new string[rows.Length];
        for (var i = 0; i < rows.Length; i++)
        {
            var chars = rows[i].ToCharArray();
            Array.Reverse(chars);
            result[i] = new string(chars);
        }
        return result;
    }

    private static byte[] Compose(char baseChar, string[] mark, bool upper)
    {
        var glyph = Glyphs[baseChar - 32];
        var result = new byte[6];

        for (var c = 0; c < 5; c++)
        {
            var b = glyph[c];
            if (upper) b = (byte)(b << 1);
            result[c] = b;
        }

        if (baseChar == 'i') result[2] &= 0xFE;

        var art = FromArt(mark);
        for (var c = 0; c < 5; c++) result[c] |= art[c];

        return result;
    }

    private static byte[] WithBits(char baseChar, params byte[] bits)
    {
        var result = (byte[])Glyphs[baseChar - 32].Clone();
        for (var i = 0; i < bits.Length; i++) result[i] |= bits[i];
        return result;
    }

    private static Dictionary<char, byte[]> BuildExtended()
    {
        var map = new Dictionary<char, byte[]>();

        void Accent(string pairs, string[] mark, bool upper)
        {
            foreach (var pair in pairs.Split(' '))
            {
                map[pair[0]] = Compose(pair[1], mark, upper);
            }
        }

        string[] graveU = [".#..."];
        string[] acuteU = ["...#."];
        string[] circU = ["..#.."];
        string[] tildeU = [".##.#"];
        string[] diaerU = [".#.#."];
        string[] ringU = [".###."];

        string[] graveL = [".#...", "..#.."];
        string[] acuteL = ["...#.", "..#.."];
        string[] circL = ["..#..", ".#.#."];
        string[] tildeL = [".##.#", "#..#."];
        string[] diaerL = [".#.#."];
        string[] ringL = [".##..", ".##.."];

        Accent("ÀA ÈE ÌI ÒO ÙU", graveU, true);
        Accent("ÁA ÉE ÍI ÓO ÚU ÝY", acuteU, true);
        Accent("ÂA ÊE ÎI ÔO ÛU", circU, true);
        Accent("ÃA ÑN ÕO", tildeU, true);
        Accent("ÄA ËE ÏI ÖO ÜU ŸY", diaerU, true);
        Accent("ÅA", ringU, true);

        Accent("àa èe ìi òo ùu", graveL, false);
        Accent("áa ée íi óo úu ýy", acuteL, false);
        Accent("âa êe îi ôo ûu", circL, false);
        Accent("ãa ñn õo", tildeL, false);
        Accent("äa ëe ïi öo üu ÿy", diaerL, false);
        Accent("åa", ringL, false);

        map['Ç'] = WithBits('C', 0, 0, 0x80);
        map['ç'] = WithBits('c', 0, 0, 0x80);
        map['ø'] = WithBits('o', 0x40, 0x20, 0x10, 0x08, 0x04);
        map['Ø'] = WithBits('O', 0x40, 0x20, 0x08, 0x04, 0x02);

        map['¡'] = FromArt("..#..", ".....", "..#..", "..#..", "..#..", "..#..", "..#..", ".....");
        map['¿'] = FromArt("..#..", ".....", "..#..", ".#...", "#....", "#...#", ".###.", ".....");
        map['¢'] = FromArt("..#..", ".###.", "#.#..", "#.#..", "#.#..", ".###.", "..#..", ".....");
        map['£'] = FromArt("..##.", ".#...", ".#...", "###..", ".#...", ".#...", "#####", ".....");
        map['¥'] = FromArt("#...#", ".#.#.", "..#..", ".###.", "..#..", ".###.", "..#..", ".....");
        map['€'] = FromArt("..###", ".#...", "###..", ".#...", "###..", ".#...", "..###", ".....");
        map['§'] = FromArt(".###.", "#....", ".###.", "#...#", ".###.", "....#", ".###.", ".....");
        map['°'] = FromArt(".##..", "#..#.", ".##..");
        map['±'] = FromArt(".....", "..#..", "..#..", "#####", "..#..", "..#..", ".....", "#####");
        map['×'] = FromArt(".....", ".....", "#...#", ".#.#.", "..#..", ".#.#.", "#...#", ".....");
        map['÷'] = FromArt(".....", ".....", "..#..", ".....", "#####", ".....", "..#..", ".....");
        map['µ'] = FromArt(".....", ".....", "#...#", "#...#", "#...#", "#..##", "####.", "#....");
        map['·'] = FromArt(".....", ".....", ".....", ".....", "..#..", ".....", ".....", ".....");
        map['«'] = FromArt(".....", ".....", "..#.#", ".#.#.", "#.#..", ".#.#.", "..#.#", ".....");
        map['»'] = FromArt(".....", ".....", "#.#..", ".#.#.", "..#.#", ".#.#.", "#.#..", ".....");
        map['ß'] = FromArt(".##..", "#..#.", "#..#.", "#.##.", "#..#.", "#..#.", "#.##.", "#....");
        map['•'] = FromArt(".....", ".....", "..#..", ".###.", ".###.", "..#..", ".....", ".....");

        return map;
    }

    private static Dictionary<string, byte[]> BuildIcons()
    {
        string[] right =
        [
            "...#....",
            "....#...",
            "#######.",
            "########",
            "#######.",
            "....#...",
            "...#....",
            "........",
        ];

        return new Dictionary<string, byte[]>
        {
            ["heart"] = FromArt("........", ".##..##.", "########", "########", ".######.", "..####..", "...##...", "........"),
            ["star"] = FromArt("...##...", "...##...", "########", ".######.", "..####..", "..####..", ".##..##.", ".#....#."),
            ["smile"] = FromArt("..####..", ".#....#.", "#.#..#.#", "#......#", "#.#..#.#", "#..##..#", ".#....#.", "..####.."),
            ["sad"] = FromArt("..####..", ".#....#.", "#.#..#.#", "#......#", "#..##..#", "#.#..#.#", ".#....#.", "..####.."),
            ["up"] = FromArt("...##...", "..####..", ".######.", "...##...", "...##...", "...##...", "...##...", "........"),
            ["down"] = FromArt("........", "...##...", "...##...", "...##...", "...##...", ".######.", "..####..", "...##..."),
            ["right"] = FromArt(right),
            ["left"] = FromArt(Mirror(right)),
            ["check"] = FromArt("........", "......#.", ".....##.", "#...##..", "##.##...", ".###....", "..#.....", "........"),
            ["cross"] = FromArt("........", ".#....#.", "..#..#..", "...##...", "...##...", "..#..#..", ".#....#.", "........"),
            ["bell"] = FromArt("...##...", "..####..", "..####..", ".######.", ".######.", "########", "........", "...##..."),
            ["bolt"] = FromArt("....###.", "...###..", "..###...", ".######.", "...###..", "..##....", ".##.....", ".#......"),
        };
    }
}
