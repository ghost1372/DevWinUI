using System.Text.RegularExpressions;
using System.Windows.Input;
using Microsoft.UI.Xaml.Automation.Peers;
using PointerDeviceType = Microsoft.UI.Input.PointerDeviceType;
using Microsoft.UI.Xaml.Documents;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Shapes;
using VirtualKey = Windows.System.VirtualKey;

namespace DevWinUI;

[TemplatePart(Name = TextPartName, Type = typeof(RichTextBlock))]
[TemplatePart(Name = OverlayPartName, Type = typeof(FrameworkElement))]
[TemplatePart(Name = ParticleColorPartName, Type = typeof(Shape))]
[TemplatePart(Name = ParticleAccentColorPartName, Type = typeof(Shape))]
[TemplatePart(Name = CoverColorPartName, Type = typeof(Shape))]
[TemplatePart(Name = TintColorPartName, Type = typeof(Shape))]
[TemplatePart(Name = BorderColorPartName, Type = typeof(Shape))]
[TemplatePart(Name = HoverCoverColorPartName, Type = typeof(Shape))]
[TemplatePart(Name = HoverBorderColorPartName, Type = typeof(Shape))]
public sealed partial class SpoilerTextBlock : Control
{
    private const string TextPartName = "PART_Text";
    private const string OverlayPartName = "PART_Overlay";
    private const string ParticleColorPartName = "PART_ParticleColor";
    private const string ParticleAccentColorPartName = "PART_ParticleAccentColor";
    private const string CoverColorPartName = "PART_CoverColor";
    private const string TintColorPartName = "PART_TintColor";
    private const string BorderColorPartName = "PART_BorderColor";
    private const string HoverCoverColorPartName = "PART_HoverCoverColor";
    private const string HoverBorderColorPartName = "PART_HoverBorderColor";
    private const string Marker = "||";

    [GeneratedRegex(@"\[(?<label>[^\]\r\n]+)\]\((?<uri>[^)\s]+)\)")]
    private static partial Regex LinkPattern();

    private const float PatchInsetTop = 2.5f;
    private const float PatchInsetBottom = 1f;
    private const float BackingOpacity = 0.4f;
    private const double MergeGap = 2d;

    private static readonly TimeSpan RebuildDelay = TimeSpan.FromMilliseconds(60);

    private static readonly SpoilerParticleProfile Profile = new(
        PhaseCount: 4,
        MinCount: 3,
        MaxCount: 300,
        TwinkleMs: 1000,
        TwinkleRangeMs: 1400,
        TwinkleDelayMs: 1200);

    private readonly List<SpoilerSpan> _spans = [];
    private readonly SpoilerBlockEngineCommand _revealCommand;
    private readonly SpoilerBlockEngineCommand _hideCommand;
    private readonly List<(string Text, SpoilerSpan? Span)> _segments = [];

    private RichTextBlock? _textBlock;
    private Paragraph? _paragraph;
    private FrameworkElement? _overlay;
    private readonly SpoilerBlockEngineParticlePalette _palette;
    private readonly SpoilerBlockEngineShapePart _coverPart;
    private readonly SpoilerBlockEngineShapePart _tintPart;
    private readonly SpoilerBlockEngineShapePart _borderPart;
    private readonly SpoilerBlockEngineShapePart _hoverCoverPart;
    private readonly SpoilerBlockEngineShapePart _hoverBorderPart;
    private readonly SpoilerBlockEngineRevealGate _revealGate = new();
    private readonly SpoilerBlockEngineVersion _version = new();
    private readonly SpoilerBlockEngineDebouncer _rebuildTimer;
    private SpoilerSpan? _hoverSpan;

    private ContainerVisual? _root;
    private CompositionColorBrush? _coverBrush;
    private CompositionColorBrush? _borderBrush;
    private CompositionColorBrush? _hoverFillBrush;
    private CompositionColorBrush? _hoverBorderBrush;
    private CompositionLinearGradientBrush? _tintBrush;

    private bool _loaded;
    private bool _textHasRtl;

    public SpoilerTextBlock()
    {
        DefaultStyleKey = typeof(SpoilerTextBlock);

        _palette = new SpoilerBlockEngineParticlePalette(OnParticleFillChanged);
        _coverPart = new SpoilerBlockEngineShapePart(OnParticleFillChanged);
        _tintPart = new SpoilerBlockEngineShapePart(OnParticleFillChanged);
        _borderPart = new SpoilerBlockEngineShapePart(OnParticleFillChanged);
        _hoverCoverPart = new SpoilerBlockEngineShapePart(OnParticleFillChanged);
        _hoverBorderPart = new SpoilerBlockEngineShapePart(OnParticleFillChanged);
        _rebuildTimer = new SpoilerBlockEngineDebouncer(RebuildDelay, OnRebuildElapsed);

        _revealCommand = new SpoilerBlockEngineCommand(Reveal, () => HasHiddenSpans);
        _hideCommand = new SpoilerBlockEngineCommand(Hide, () => _spans.Exists(span => span.IsRevealed));

        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        DataContextChanged += OnDataContextChanged;

        RegisterPropertyChangedCallback(FontSizeProperty, OnTextMetricsChanged);
        RegisterPropertyChangedCallback(FontFamilyProperty, OnTextMetricsChanged);
        RegisterPropertyChangedCallback(FontWeightProperty, OnTextMetricsChanged);
        RegisterPropertyChangedCallback(FontStyleProperty, OnTextMetricsChanged);
    }

    public event EventHandler<SpoilerBlockRevealingEventArgs>? Revealing;

    public event EventHandler<SpoilerBlockLinkClickedEventArgs>? LinkClicked;

    public ICommand RevealCommand
    {
        get { return _revealCommand; }
    }

    public ICommand HideCommand
    {
        get { return _hideCommand; }
    }

    private bool HasHiddenSpans
    {
        get { return _spans.Exists(span => !span.IsRevealed); }
    }

    public void Reveal()
    {
        RequestReveal(null, SpoilerBlockRevealSource.Programmatic, null);
    }

    public void Hide()
    {
        var changed = false;

        foreach (var span in _spans)
        {
            if (span.IsRevealed)
            {
                span.IsRevealed = false;
                span.AnimateIn = true;
                RenderSpan(span);
                changed = true;
            }
        }

        if (!changed)
        {
            return;
        }

        UpdateState();
        RaiseAutomationChanges();
        RebuildPatches();
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        ReleasePatches();

        _textBlock?.SizeChanged -= OnTextBlockSizeChanged;

        _palette.Attach(GetTemplateChild(ParticleColorPartName) as Shape, GetTemplateChild(ParticleAccentColorPartName) as Shape);
        _coverPart.Attach(GetTemplateChild(CoverColorPartName) as Shape);
        _tintPart.Attach(GetTemplateChild(TintColorPartName) as Shape);
        _borderPart.Attach(GetTemplateChild(BorderColorPartName) as Shape);
        _hoverCoverPart.Attach(GetTemplateChild(HoverCoverColorPartName) as Shape);
        _hoverBorderPart.Attach(GetTemplateChild(HoverBorderColorPartName) as Shape);

        _textBlock = GetTemplateChild(TextPartName) as RichTextBlock;
        _overlay = GetTemplateChild(OverlayPartName) as FrameworkElement;

        _textBlock?.SizeChanged += OnTextBlockSizeChanged;

        BuildInlines();
        UpdateState();

        if (_loaded)
        {
            RebuildPatches();
        }
    }

    protected override void OnPointerMoved(PointerRoutedEventArgs e)
    {
        base.OnPointerMoved(e);

        if (!IsHoverEnabled || _textBlock is null || e.Pointer.PointerDeviceType == PointerDeviceType.Touch)
        {
            return;
        }

        SetHoverSpan(FindSpan(e.GetCurrentPoint(_textBlock).Position));
    }

    protected override void OnPointerExited(PointerRoutedEventArgs e)
    {
        base.OnPointerExited(e);
        SetHoverSpan(null);
    }

    protected override void OnPointerCanceled(PointerRoutedEventArgs e)
    {
        base.OnPointerCanceled(e);
        SetHoverSpan(null);
    }

    private void SetHoverSpan(SpoilerSpan? span)
    {
        if (ReferenceEquals(span, _hoverSpan))
        {
            return;
        }

        var previous = _hoverSpan;
        _hoverSpan = span;

        if (previous != null)
        {
            ApplyHover(previous, false, true);
        }

        if (span != null)
        {
            ApplyHover(span, true, true);
        }
    }

    private static void ApplyHover(SpoilerSpan span, bool hovered, bool animate)
    {
        var target = hovered ? 1f : 0f;

        foreach (var patch in span.Patches)
        {
            foreach (var layer in new Visual[] { patch.HoverFill, patch.HoverBorder })
            {
                if (animate)
                {
                    var fade = layer.Compositor.CreateScalarKeyFrameAnimation();
                    fade.InsertKeyFrame(1f, target);
                    fade.Duration = TimeSpan.FromMilliseconds(150);
                    layer.StartAnimation("Opacity", fade);
                }
                else
                {
                    layer.StopAnimation("Opacity");
                    layer.Opacity = target;
                }
            }
        }
    }

    protected override void OnTapped(TappedRoutedEventArgs e)
    {
        base.OnTapped(e);

        if (_textBlock is null)
        {
            return;
        }

        var position = e.GetPosition(_textBlock);
        var span = FindSpan(position);

        if (span != null)
        {
            Focus(FocusState.Pointer);
            RequestReveal(span, SpoilerBlockRevealSource.Pointer, position);
            e.Handled = true;
        }
    }

    protected override void OnKeyDown(KeyRoutedEventArgs e)
    {
        base.OnKeyDown(e);

        if (e.Handled)
        {
            return;
        }

        if (e.Key == VirtualKey.Enter || e.Key == VirtualKey.Space)
        {
            var next = _spans.Find(span => !span.IsRevealed);

            if (next != null)
            {
                RequestReveal(next, SpoilerBlockRevealSource.Keyboard, null);
                e.Handled = true;
            }
        }
        else if (e.Key == VirtualKey.Escape && _spans.Exists(span => span.IsRevealed))
        {
            Hide();
            e.Handled = true;
        }
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new SpoilerTextBlockAutomationPeer(this);
    }

    private async void RequestReveal(SpoilerSpan? span, SpoilerBlockRevealSource source, Point? origin)
    {
        if (_revealGate.IsPending || !HasHiddenSpans || (span != null && span.IsRevealed))
        {
            return;
        }

        var version = _version.Value;

        if (!await _revealGate.ConfirmAsync(this, Revealing, source) || version != _version.Value || (!_loaded && source != SpoilerBlockRevealSource.Programmatic))
        {
            return;
        }

        Vector2? point = origin.HasValue
            ? new Vector2((float)origin.Value.X, (float)origin.Value.Y)
            : null;

        if (span is null || RevealTogether)
        {
            foreach (var hidden in _spans.ToArray())
            {
                RevealSpan(hidden, point);
            }
        }
        else
        {
            RevealSpan(span, point);
        }

        UpdateState();
        RaiseAutomationChanges();
    }

    private void RevealSpan(SpoilerSpan span, Vector2? point)
    {
        if (span.IsRevealed)
        {
            return;
        }

        span.IsRevealed = true;

        if (ReferenceEquals(span, _hoverSpan))
        {
            _hoverSpan = null;
        }

        RenderSpan(span);
        DismissPatches(span, point);
    }

    private void BuildInlines()
    {
        ReleasePatches();

        _spans.Clear();
        _segments.Clear();
        _hoverSpan = null;

        if (_textBlock is null)
        {
            return;
        }

        _textBlock.Blocks.Clear();
        _paragraph = new Paragraph();
        _textBlock.Blocks.Add(_paragraph);

        var text = Text ?? string.Empty;
        var position = 0;

        _textHasRtl = ContainsRtl(text);

        while (position < text.Length)
        {
            var open = text.IndexOf(Marker, position, StringComparison.Ordinal);
            var close = open < 0 ? -1 : text.IndexOf(Marker, open + Marker.Length, StringComparison.Ordinal);

            if (open < 0 || close < 0)
            {
                AddPlain(text[position..]);
                break;
            }

            if (open > position)
            {
                AddPlain(text[position..open]);
            }

            var secret = text.Substring(open + Marker.Length, close - open - Marker.Length);

            if (secret.Length > 0)
            {
                AddSpoiler(secret);
            }

            position = close + Marker.Length;
        }
    }

    private void AddPlain(string value)
    {
        var parts = ParseParts(value);

        foreach (var (text, uri) in parts)
        {
            _paragraph!.Inlines.Add(CreateInline(text, uri));
        }

        _segments.Add((JoinParts(parts), null));
    }

    private void AddSpoiler(string value)
    {
        var span = new SpoilerSpan(ParseParts(value));

        _spans.Add(span);
        _segments.Add((JoinParts(span.Parts), span));
        RenderSpan(span);
    }

    private static string JoinParts(List<(string Text, Uri? Uri)> parts)
    {
        return string.Concat(parts.ConvertAll(part => part.Text));
    }

    private static List<(string Text, Uri? Uri)> ParseParts(string value)
    {
        var parts = new List<(string Text, Uri? Uri)>();
        var position = 0;

        foreach (Match match in LinkPattern().Matches(value))
        {
            if (!Uri.TryCreate(match.Groups["uri"].Value, UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeMailto))
            {
                continue;
            }

            if (match.Index > position)
            {
                parts.Add((value[position..match.Index], null));
            }

            parts.Add((match.Groups["label"].Value, uri));
            position = match.Index + match.Length;
        }

        if (position < value.Length)
        {
            parts.Add((value[position..], null));
        }

        return parts;
    }

    private Inline CreateInline(string text, Uri? uri)
    {
        if (uri is null)
        {
            return new Run { Text = text };
        }

        var link = new Hyperlink();
        link.Inlines.Add(new Run { Text = text });
        link.Click += (_, _) => OnLinkClicked(uri);

        return link;
    }

    private void OnLinkClicked(Uri uri)
    {
        var args = new SpoilerBlockLinkClickedEventArgs(uri);
        LinkClicked?.Invoke(this, args);

        if (!args.Handled)
        {
            _ = Windows.System.Launcher.LaunchUriAsync(uri);
        }
    }

    private void RenderSpan(SpoilerSpan span)
    {
        if (_paragraph is null)
        {
            return;
        }

        var inlines = _paragraph.Inlines;
        var index = span.Inlines.Count > 0 ? inlines.IndexOf(span.Inlines[0]) : inlines.Count;

        if (index < 0)
        {
            index = inlines.Count;
        }

        foreach (var old in span.Inlines)
        {
            inlines.Remove(old);
        }

        span.Inlines.Clear();

        foreach (var (text, uri) in span.Parts)
        {
            var inline = span.IsRevealed
                ? CreateInline(text, uri)
                : new Run { Text = text, Foreground = new SolidColorBrush(Microsoft.UI.Colors.Transparent) };

            inlines.Insert(index++, inline);
            span.Inlines.Add(inline);
        }
    }

    private string GetAccessibleText()
    {
        var builder = new System.Text.StringBuilder();

        foreach (var (text, span) in _segments)
        {
            builder.Append(span != null && !span.IsRevealed ? HiddenAutomationName : text);
        }

        return builder.ToString();
    }

    private SpoilerSpan? FindSpan(Point position)
    {
        foreach (var span in _spans)
        {
            if (span.IsRevealed)
            {
                continue;
            }

            foreach (var fragment in span.Fragments)
            {
                var hitArea = new Rect(fragment.X - 2d, fragment.Y - 1d, fragment.Width + 4d, fragment.Height + 2d);

                if (hitArea.Contains(position))
                {
                    return span;
                }
            }
        }

        return null;
    }

    private void MeasureSpan(SpoilerSpan span)
    {
        span.Fragments.Clear();

        var raw = new List<Rect>();
        var exact = _textHasRtl || FlowDirection == FlowDirection.RightToLeft;

        foreach (var inline in span.Inlines)
        {
            if (inline is Run run)
            {
                if (exact)
                {
                    MeasureRunExact(raw, run);
                }
                else
                {
                    MeasureRunByLines(raw, run);
                }
            }
        }

        span.Fragments.AddRange(MergeFragments(raw));

        if (span.Fragments.Count == 0)
        {
            MeasureSpanByEnds(span);
        }
    }

    private static void MeasureRunByLines(List<Rect> fragments, Run run)
    {
        var text = run.Text;
        var start = run.ContentStart;
        var index = 0;

        while (index < text.Length)
        {
            var first = TryGetCharacterRect(start, text, index);

            if (!first.HasValue)
            {
                index++;
                continue;
            }

            var top = first.Value.Top;
            var tolerance = Math.Max(2d, first.Value.Height / 2d);
            var low = index;
            var high = text.Length - 1;

            while (low < high)
            {
                var mid = low + ((high - low + 1) / 2);
                var probe = FindNearbyCharacterRect(start, text, mid);

                if (!probe.HasValue || Math.Abs(probe.Value.Top - top) < tolerance)
                {
                    low = mid;
                }
                else
                {
                    high = mid - 1;
                }
            }

            var extent = first.Value;

            for (var k = low; k > index; k--)
            {
                var tail = TryGetCharacterRect(start, text, k);

                if (tail.HasValue)
                {
                    extent = Union(extent, tail.Value);
                    break;
                }
            }

            fragments.Add(extent);
            index = low + 1;
        }
    }

    private static void MeasureRunExact(List<Rect> fragments, Run run)
    {
        var text = run.Text;
        var pointer = run.ContentStart;

        for (var index = 0; index < text.Length && pointer != null; index++)
        {
            if (!char.IsControl(text[index]))
            {
                var rect = pointer.GetCharacterRect(LogicalDirection.Forward);

                if (rect.Width > 0d && rect.Height > 0d)
                {
                    fragments.Add(rect);
                }
            }

            pointer = pointer.GetPositionAtOffset(1, LogicalDirection.Forward);
        }
    }

    private static Rect? TryGetCharacterRect(TextPointer start, string text, int index)
    {
        if (index < 0 || index >= text.Length || char.IsControl(text[index]))
        {
            return null;
        }

        var pointer = start.GetPositionAtOffset(index, LogicalDirection.Forward);

        if (pointer is null)
        {
            return null;
        }

        var rect = pointer.GetCharacterRect(LogicalDirection.Forward);

        return rect.Width > 0d && rect.Height > 0d ? rect : null;
    }

    private static Rect? FindNearbyCharacterRect(TextPointer start, string text, int index)
    {
        for (var offset = 0; offset < 4; offset++)
        {
            var rect = TryGetCharacterRect(start, text, index + offset);

            if (rect.HasValue)
            {
                return rect;
            }
        }

        for (var offset = 1; offset < 4; offset++)
        {
            var rect = TryGetCharacterRect(start, text, index - offset);

            if (rect.HasValue)
            {
                return rect;
            }
        }

        return null;
    }

    private static List<Rect> MergeFragments(List<Rect> raw)
    {
        var result = new List<Rect>();

        if (raw.Count == 0)
        {
            return result;
        }

        raw.Sort((a, b) => a.Top.CompareTo(b.Top));

        var line = new List<Rect>();
        var top = raw[0].Top;
        var tolerance = Math.Max(2d, raw[0].Height / 2d);

        foreach (var rect in raw)
        {
            if (line.Count > 0 && Math.Abs(rect.Top - top) >= tolerance)
            {
                FlushLine(line, result);
                top = rect.Top;
                tolerance = Math.Max(2d, rect.Height / 2d);
            }

            line.Add(rect);
        }

        FlushLine(line, result);

        return result;
    }

    private static void FlushLine(List<Rect> line, List<Rect> result)
    {
        if (line.Count == 0)
        {
            return;
        }

        line.Sort((a, b) => a.Left.CompareTo(b.Left));

        var current = line[0];

        for (var i = 1; i < line.Count; i++)
        {
            var next = line[i];

            if (next.Left <= current.Right + MergeGap)
            {
                current = Union(current, next);
            }
            else
            {
                result.Add(current);
                current = next;
            }
        }

        result.Add(current);
        line.Clear();
    }

    private static bool ContainsRtl(string text)
    {
        foreach (var c in text)
        {
            if ((c >= '\u0590' && c <= '\u08FF')
                || (c >= '\uFB1D' && c <= '\uFDFF')
                || (c >= '\uFE70' && c <= '\uFEFF')
                || c == '\u200F'
                || (c >= '\u202A' && c <= '\u202E')
                || (c >= '\u2066' && c <= '\u2069'))
            {
                return true;
            }
        }

        return false;
    }

    private void MeasureSpanByEnds(SpoilerSpan span)
    {
        if (_textBlock is null || span.Inlines.Count == 0)
        {
            return;
        }

        var first = span.Inlines[0].ContentStart.GetCharacterRect(LogicalDirection.Forward);
        var end = span.Inlines[^1].ContentEnd.GetCharacterRect(LogicalDirection.Backward);

        if (first.Height <= 0d || end.Height <= 0d)
        {
            return;
        }

        var width = _textBlock.ActualWidth;
        var tolerance = Math.Max(2d, first.Height / 2d);

        if (Math.Abs(first.Top - end.Top) < tolerance)
        {
            span.Fragments.Add(new Rect(first.Left, first.Top, Math.Max(0d, end.Right - first.Left), first.Height));
            return;
        }

        span.Fragments.Add(new Rect(first.Left, first.Top, Math.Max(0d, width - first.Left), first.Height));

        for (var top = first.Bottom; top + tolerance < end.Top; top += first.Height)
        {
            span.Fragments.Add(new Rect(0d, top, width, first.Height));
        }

        span.Fragments.Add(new Rect(0d, end.Top, end.Right, end.Height));
    }

    private static Rect Union(Rect a, Rect b)
    {
        var left = Math.Min(a.Left, b.Left);
        var top = Math.Min(a.Top, b.Top);
        var right = Math.Max(a.Right, b.Right);
        var bottom = Math.Max(a.Bottom, b.Bottom);

        return new Rect(left, top, right - left, bottom - top);
    }

    private void ScheduleRebuild()
    {
        _rebuildTimer.Schedule(DispatcherQueue);
    }

    private void OnRebuildElapsed()
    {
        if (_loaded)
        {
            RebuildPatches();
        }
    }

    private void RebuildPatches()
    {
        _rebuildTimer?.Stop();
        ReleasePatches();

        if (!_loaded || _textBlock is null || _overlay is null || !HasHiddenSpans)
        {
            return;
        }

        _textBlock.UpdateLayout();

        if (_textBlock.ActualWidth <= 0d)
        {
            return;
        }

        foreach (var span in _spans)
        {
            if (!span.IsRevealed)
            {
                MeasureSpan(span);
            }
        }

        if (!TryGetParticleColor(out _))
        {
            return;
        }

        var compositor = ElementCompositionPreview.GetElementVisual(_overlay).Compositor;
        var options = SpoilerParticleOptions.Create(IsAnimated, ParticleDensity, ParticleMinSize, ParticleMaxSize, AccentParticleRatio);

        _palette.CreateBrushes(compositor);
        _coverBrush = compositor.CreateColorBrush();
        _borderBrush = compositor.CreateColorBrush();
        _hoverFillBrush = compositor.CreateColorBrush();
        _hoverBorderBrush = compositor.CreateColorBrush();
        _tintBrush = compositor.CreateLinearGradientBrush();
        _tintBrush.StartPoint = Vector2.Zero;
        _tintBrush.EndPoint = Vector2.One;
        _tintBrush.ColorStops.Add(compositor.CreateColorGradientStop(0f, Microsoft.UI.Colors.Transparent));
        _tintBrush.ColorStops.Add(compositor.CreateColorGradientStop(1f, Microsoft.UI.Colors.Transparent));
        ApplyParticleColors();

        _root = compositor.CreateContainerVisual();

        foreach (var span in _spans)
        {
            if (span.IsRevealed)
            {
                continue;
            }

            foreach (var fragment in span.Fragments)
            {
                var patch = CreatePatch(compositor, fragment, options);

                if (span.AnimateIn)
                {
                    PlayConverge(compositor, patch);
                }

                _root.Children.InsertAtTop(patch.Visual);
                span.Patches.Add(patch);
            }

            if (ReferenceEquals(span, _hoverSpan))
            {
                ApplyHover(span, true, false);
            }

            span.AnimateIn = false;
        }

        ElementCompositionPreview.SetElementChildVisual(_overlay, _root);
    }

    private Patch CreatePatch(Compositor compositor, Rect fragment, SpoilerParticleOptions options)
    {
        var padding = PatchPadding;
        var width = Math.Max(4f, (float)(fragment.Width + padding.Left + padding.Right));
        var height = Math.Max(4f, (float)(fragment.Height - PatchInsetTop - PatchInsetBottom + padding.Top + padding.Bottom));
        var size = new Vector2(width, height);

        var visual = compositor.CreateContainerVisual();
        visual.Offset = new Vector3((float)(fragment.X - padding.Left), (float)(fragment.Y + PatchInsetTop - padding.Top), 0f);
        visual.Size = size;

        var radius = Math.Min((float)CornerRadius.TopLeft, height / 2f);
        var geometry = compositor.CreateRoundedRectangleGeometry();
        geometry.Size = size;
        geometry.CornerRadius = new Vector2(radius, radius);
        visual.Clip = compositor.CreateGeometricClip(geometry);

        var cover = compositor.CreateSpriteVisual();
        cover.Size = size;
        cover.Brush = _coverBrush;
        visual.Children.InsertAtTop(cover);

        var hoverFill = compositor.CreateSpriteVisual();
        hoverFill.Size = size;
        hoverFill.Brush = _hoverFillBrush;
        hoverFill.Opacity = 0f;
        visual.Children.InsertAtTop(hoverFill);

        var tint = compositor.CreateSpriteVisual();
        tint.Size = size;
        tint.Brush = _tintBrush;
        visual.Children.InsertAtTop(tint);

        var field = compositor.CreateContainerVisual();
        field.Size = size;
        visual.Children.InsertAtTop(field);

        SpoilerBlockEngineParticleField.Populate(field, size, options, Profile, _palette.NormalBrush!, _palette.AccentBrush!);

        return FinishPatch(compositor, visual, field, hoverFill, size, radius);
    }

    private Patch FinishPatch(Compositor compositor, ContainerVisual visual, ContainerVisual field, SpriteVisual hoverFill, Vector2 size, float radius)
    {
        AddBorder(compositor, visual, size, radius, _borderBrush);

        var hoverBorder = AddBorder(compositor, visual, size, radius, _hoverBorderBrush);
        hoverBorder.Opacity = 0f;

        return new Patch(visual, field, hoverFill, hoverBorder);
    }

    private static ShapeVisual AddBorder(Compositor compositor, ContainerVisual visual, Vector2 size, float radius, CompositionColorBrush? brush)
    {
        var outline = compositor.CreateRoundedRectangleGeometry();
        outline.Offset = new Vector2(0.5f, 0.5f);
        outline.Size = size - Vector2.One;
        outline.CornerRadius = new Vector2(radius, radius);

        var shape = compositor.CreateSpriteShape(outline);
        shape.StrokeBrush = brush;
        shape.StrokeThickness = 1f;

        var border = compositor.CreateShapeVisual();
        border.Size = size;
        border.Shapes.Add(shape);
        visual.Children.InsertAtTop(border);

        return border;
    }

    private static void PlayConverge(Compositor compositor, Patch patch)
    {
        var easing = compositor.CreateCubicBezierEasingFunction(new Vector2(0.2f, 0f), new Vector2(0f, 1f));
        var size = patch.Visual.Size;

        patch.Field.CenterPoint = new Vector3(size / 2f, 0f);

        var fadeIn = compositor.CreateScalarKeyFrameAnimation();
        fadeIn.InsertKeyFrame(0f, 0f);
        fadeIn.InsertKeyFrame(1f, 1f, easing);
        fadeIn.Duration = TimeSpan.FromMilliseconds(350);
        patch.Visual.StartAnimation("Opacity", fadeIn);

        var scale = compositor.CreateVector3KeyFrameAnimation();
        scale.InsertKeyFrame(0f, new Vector3(1.6f, 1.6f, 1f));
        scale.InsertKeyFrame(1f, Vector3.One, easing);
        scale.Duration = TimeSpan.FromMilliseconds(350);
        patch.Field.StartAnimation("Scale", scale);
    }

    private void DismissPatches(SpoilerSpan span, Vector2? point)
    {
        var root = _root;
        var patches = new List<Patch>(span.Patches);
        span.Patches.Clear();
        span.Fragments.Clear();

        if (root is null || patches.Count == 0)
        {
            return;
        }

        var compositor = root.Compositor;
        var easing = compositor.CreateCubicBezierEasingFunction(new Vector2(0.2f, 0f), new Vector2(0f, 1f));

        foreach (var patch in patches)
        {
            var size = patch.Visual.Size;
            var center = point.HasValue
                ? point.Value - new Vector2(patch.Visual.Offset.X, patch.Visual.Offset.Y)
                : size / 2f;

            patch.Field.CenterPoint = new Vector3(center, 0f);

            var fade = compositor.CreateScalarKeyFrameAnimation();
            fade.InsertKeyFrame(0f, 1f);
            fade.InsertKeyFrame(1f, 0f, easing);
            fade.Duration = TimeSpan.FromMilliseconds(350);

            var scale = compositor.CreateVector3KeyFrameAnimation();
            scale.InsertKeyFrame(0f, Vector3.One);
            scale.InsertKeyFrame(1f, new Vector3(1.6f, 1.6f, 1f), easing);
            scale.Duration = TimeSpan.FromMilliseconds(350);

            var batch = compositor.CreateScopedBatch(CompositionBatchTypes.Animation);
            patch.Visual.StartAnimation("Opacity", fade);
            patch.Field.StartAnimation("Scale", scale);
            batch.End();

            var captured = patch;
            batch.Completed += (_, _) => RemovePatch(ReferenceEquals(root, _root) ? root : null, captured);
        }
    }

    private static void RemovePatch(ContainerVisual? root, Patch patch)
    {
        root?.Children.Remove(patch.Visual);
        patch.Visual.Dispose();
    }

    private void ReleasePatches()
    {
        foreach (var span in _spans)
        {
            span.Patches.Clear();
        }

        if (_overlay != null)
        {
            ElementCompositionPreview.SetElementChildVisual(_overlay, null);
        }

        _root?.Children.RemoveAll();
        _root?.Dispose();
        _root = null;

        _coverBrush?.Dispose();
        _borderBrush?.Dispose();
        _hoverFillBrush?.Dispose();
        _hoverBorderBrush?.Dispose();
        _tintBrush?.Dispose();
        _palette.DisposeBrushes();
        _coverBrush = null;
        _borderBrush = null;
        _hoverFillBrush = null;
        _hoverBorderBrush = null;
        _tintBrush = null;
    }

    private void OnParticleFillChanged(DependencyObject sender, DependencyProperty dp)
    {
        OnParticleColorSourceChanged();
    }

    private void OnParticleColorSourceChanged()
    {
        if (!_loaded)
        {
            return;
        }

        if (_root is null)
        {
            ScheduleRebuild();
        }
        else
        {
            ApplyParticleColors();
        }
    }

    private void ApplyParticleColors()
    {
        if (_coverBrush is null || _borderBrush is null || _hoverFillBrush is null || _hoverBorderBrush is null || _tintBrush is null || !_palette.Apply(ParticleBrush, ParticleAccentBrush, Foreground, out var normal))
        {
            return;
        }

        _coverBrush.Color = SpoilerBlockEngineColors.TryGet(_coverPart.Fill, out var cover)
            ? cover
            : Microsoft.UI.ColorHelper.FromArgb((byte)(normal.A * BackingOpacity), normal.R, normal.G, normal.B);

        _borderBrush.Color = SpoilerBlockEngineColors.TryGet(_borderPart.Fill, out var border) ? border : Microsoft.UI.Colors.Transparent;
        _hoverFillBrush.Color = SpoilerBlockEngineColors.TryGet(_hoverCoverPart.Fill, out var hoverCover) ? hoverCover : _coverBrush.Color;
        _hoverBorderBrush.Color = SpoilerBlockEngineColors.TryGet(_hoverBorderPart.Fill, out var hoverBorder) ? hoverBorder : _borderBrush.Color;

        var tintStart = Microsoft.UI.Colors.Transparent;
        var tintEnd = Microsoft.UI.Colors.Transparent;
        var tint = _tintPart.Fill;

        if (tint is LinearGradientBrush gradient && gradient.GradientStops.Count >= 2)
        {
            tintStart = SpoilerBlockEngineColors.WithOpacity(gradient.GradientStops[0].Color, gradient.Opacity);
            tintEnd = SpoilerBlockEngineColors.WithOpacity(gradient.GradientStops[^1].Color, gradient.Opacity);
        }
        else if (SpoilerBlockEngineColors.TryGet(tint, out var solid))
        {
            tintStart = solid;
            tintEnd = solid;
        }

        _tintBrush.ColorStops[0].Color = tintStart;
        _tintBrush.ColorStops[1].Color = tintEnd;
    }

    private bool TryGetParticleColor(out Color color)
    {
        return _palette.TryGetParticleColor(ParticleBrush, Foreground, out color);
    }

    private void OnTextChanged()
    {
        _version.Bump();
        BuildInlines();
        UpdateState();
        RaiseAutomationChanges();

        if (_loaded)
        {
            ScheduleRebuild();
        }
    }

    private void OnTextMetricsChanged(DependencyObject sender, DependencyProperty dp)
    {
        if (_loaded)
        {
            ScheduleRebuild();
        }
    }

    private void OnTextBlockSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (_loaded)
        {
            ScheduleRebuild();
        }
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _loaded = true;
        RebuildPatches();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _loaded = false;
        _rebuildTimer?.Stop();
        ReleasePatches();
    }

    private void OnDataContextChanged(FrameworkElement sender, DataContextChangedEventArgs args)
    {
        if (_version.TrackDataContext(args.NewValue, out var hadPrevious) && ResetOnDataContextChanged && hadPrevious)
        {
            BuildInlines();
            UpdateState();

            if (_loaded)
            {
                ScheduleRebuild();
            }
        }
    }

    private void UpdateState()
    {
        IsTabStop = HasHiddenSpans;

        if (_textBlock != null)
        {
            var selectable = IsTextSelectionEnabled && !HasHiddenSpans;

            if (!selectable && _textBlock.IsTextSelectionEnabled && !string.IsNullOrEmpty(_textBlock.SelectedText))
            {
                _textBlock.Select(_textBlock.ContentStart, _textBlock.ContentStart);
            }

            _textBlock.IsTextSelectionEnabled = selectable;
        }

        _revealCommand.RaiseCanExecuteChanged();
        _hideCommand.RaiseCanExecuteChanged();
    }

    private void RaiseAutomationChanges()
    {
        if (!AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged))
        {
            return;
        }

        if (FrameworkElementAutomationPeer.FromElement(this) is SpoilerTextBlockAutomationPeer peer)
        {
            peer.RaiseChanges();
        }
    }

    private sealed partial class SpoilerSpan(List<(string Text, Uri? Uri)> parts)
    {
        public List<(string Text, Uri? Uri)> Parts { get; } = parts;

        public List<Inline> Inlines { get; } = [];

        public bool IsRevealed { get; set; }

        public bool AnimateIn { get; set; }

        public List<Rect> Fragments { get; } = [];

        public List<Patch> Patches { get; } = [];
    }

    private sealed partial class Patch(ContainerVisual visual, ContainerVisual field, SpriteVisual hoverFill, ShapeVisual hoverBorder)
    {
        public ContainerVisual Visual { get; } = visual;

        public ContainerVisual Field { get; } = field;

        public SpriteVisual HoverFill { get; } = hoverFill;

        public ShapeVisual HoverBorder { get; } = hoverBorder;
    }
}
