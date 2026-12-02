using Microsoft.UI.Xaml.Shapes;

namespace DevWinUI;

[TemplatePart(Name = PartRoot, Type = typeof(Grid))]
[TemplatePart(Name = PartScrollViewer, Type = typeof(ScrollViewer))]
[TemplatePart(Name = PartContent, Type = typeof(ContentPresenter))]
[TemplatePart(Name = PartMapHost, Type = typeof(Grid))]
[TemplatePart(Name = PartMapSurface, Type = typeof(Border))]
[TemplatePart(Name = PartMapImage, Type = typeof(Image))]
[TemplatePart(Name = PartMarkerCanvas, Type = typeof(Canvas))]
[TemplatePart(Name = PartHoverBand, Type = typeof(Rectangle))]
[TemplatePart(Name = PartSlider, Type = typeof(Rectangle))]
[TemplatePart(Name = PartPopup, Type = typeof(Border))]
[TemplatePart(Name = PartPreviewSurface, Type = typeof(Border))]
[TemplatePart(Name = PartBadgeText, Type = typeof(TextBlock))]
[TemplateVisualState(Name = "VisualStudioNormal", GroupName = "SliderStates")]
[TemplateVisualState(Name = "VisualStudioPointerOver", GroupName = "SliderStates")]
[TemplateVisualState(Name = "VisualStudioDragging", GroupName = "SliderStates")]
[TemplateVisualState(Name = "VSCodeNormal", GroupName = "SliderStates")]
[TemplateVisualState(Name = "VSCodePointerOver", GroupName = "SliderStates")]
[TemplateVisualState(Name = "VSCodeDragging", GroupName = "SliderStates")]
[TemplateVisualState(Name = "PreviewHidden", GroupName = "PreviewStates")]
[TemplateVisualState(Name = "PreviewVisible", GroupName = "PreviewStates")]
[TemplateVisualState(Name = "BadgeCollapsed", GroupName = "BadgeStates")]
[TemplateVisualState(Name = "BadgeVisible", GroupName = "BadgeStates")]
[TemplateVisualState(Name = "ComposedMap", GroupName = "MapStates")]
[TemplateVisualState(Name = "RenderedMap", GroupName = "MapStates")]
public sealed partial class MinimapScrollViewer : ContentControl
{
    private const string PartRoot = "PART_Root";
    private const string PartScrollViewer = "PART_ScrollViewer";
    private const string PartContent = "PART_Content";
    private const string PartMapHost = "PART_MapHost";
    private const string PartMapSurface = "PART_MapSurface";
    private const string PartMapImage = "PART_MapImage";
    private const string PartMarkerCanvas = "PART_MarkerCanvas";
    private const string PartHoverBand = "PART_HoverBand";
    private const string PartSlider = "PART_Slider";
    private const string PartPopup = "PART_Popup";
    private const string PartPreviewSurface = "PART_PreviewSurface";
    private const string PartBadgeText = "PART_BadgeText";

    private const double MarkerWidth = 4;
    private const double PopupGap = 10;
    private const double MinSliderHeight = 12;
    private const int MaxBitmapSize = 4096;

    private readonly record struct MarkerEntry(double Offset, double Length, int Line, int LineCount, bool ByLine, Brush? Brush);

    private readonly List<MarkerEntry> _markers = [];
    private readonly List<Rectangle> _markerRectangles = [];

    private Grid? _root;
    private ContentPresenter? _contentHost;
    private Grid? _mapHost;
    private Border? _mapBorder;
    private Image? _mapImage;
    private Canvas? _markerCanvas;
    private Rectangle? _hoverBand;
    private Rectangle? _slider;
    private Border? _popup;
    private Border? _previewHost;
    private TextBlock? _badgeText;

    private Compositor? _compositor;
    private CompositionVisualSurface? _mapSurface;
    private CompositionVisualSurface? _previewSurface;
    private CompositionRoundedRectangleGeometry? _previewClip;
    private CompositionRoundedRectangleGeometry? _mapClipGeometry;
    private SpriteVisual? _mapSprite;
    private SpriteVisual? _previewSprite;

    private WriteableBitmap? _bitmap;
    private byte[] _pixels = Array.Empty<byte>();
    private float[] _coverage = Array.Empty<float>();
    private float[] _colorSum = Array.Empty<float>();

    private TextBlock? _watched;
    private long _textToken;
    private long _foregroundToken;
    private long _wrappingToken;
    private XamlRoot? _subscribedRoot;

    private double _scaleX = 0.1;
    private double _scaleY = 0.1;
    private double _mapOffset;
    private double _lineHeight;
    private double _padTop;
    private bool _dragging;
    private bool _hovering;
    private bool _isTemplateApplied;
    private string? _renderedText;
    private string[] _lines = Array.Empty<string>();
    private int _maxCols;
    private (int, int, int, double, double, double, double, uint, bool) _renderKey;

    public MinimapScrollViewer()
    {
        DefaultStyleKey = typeof(MinimapScrollViewer);
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    public ScrollViewer? ScrollViewer { get; private set; }

    public void SetMarkers(IEnumerable<MinimapScrollViewerMinimapMarker> markers)
    {
        SetMarkerEntries(markers.Select(m => new MarkerEntry(m.Offset, m.Length, 0, 0, false, m.Brush)));
    }

    public void SetLineMarkers(IEnumerable<MinimapScrollViewerMinimapLineMarker> markers)
    {
        SetMarkerEntries(markers.Select(m => new MarkerEntry(0, 0, Math.Max(m.Line, 0), Math.Max(m.LineCount, 1), true, m.Brush)));
    }

    private void SetMarkerEntries(IEnumerable<MarkerEntry> entries)
    {
        _markers.Clear();
        _markers.AddRange(entries);
        RebuildMarkerVisuals();
    }

    private void RebuildMarkerVisuals()
    {
        _markerRectangles.Clear();

        if (_markerCanvas == null)
        {
            return;
        }

        _markerCanvas.Children.Clear();

        foreach (var marker in _markers)
        {
            var rectangle = new Rectangle
            {
                Width = MarkerWidth,
                RadiusX = 1,
                RadiusY = 1
            };

            if (marker.Brush != null)
            {
                rectangle.Fill = marker.Brush;
            }
            else
            {
                rectangle.SetBinding(Shape.FillProperty, new Binding
                {
                    Source = this,
                    Path = new PropertyPath(nameof(MarkerBrush))
                });
            }

            _markerRectangles.Add(rectangle);
            _markerCanvas.Children.Add(rectangle);
        }

        PositionMarkers();
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        DetachTemplate();

        _root = GetTemplateChild(PartRoot) as Grid;
        ScrollViewer = GetTemplateChild(PartScrollViewer) as ScrollViewer;
        _contentHost = GetTemplateChild(PartContent) as ContentPresenter;
        _mapHost = GetTemplateChild(PartMapHost) as Grid;
        _mapBorder = GetTemplateChild(PartMapSurface) as Border;
        _mapImage = GetTemplateChild(PartMapImage) as Image;
        _markerCanvas = GetTemplateChild(PartMarkerCanvas) as Canvas;
        _hoverBand = GetTemplateChild(PartHoverBand) as Rectangle;
        _slider = GetTemplateChild(PartSlider) as Rectangle;
        _popup = GetTemplateChild(PartPopup) as Border;
        _previewHost = GetTemplateChild(PartPreviewSurface) as Border;
        _badgeText = GetTemplateChild(PartBadgeText) as TextBlock;

        if (ScrollViewer != null)
        {
            ScrollViewer.ViewChanged += OnScrollViewerViewChanged;
            ScrollViewer.SizeChanged += OnLayoutChanged;
        }

        _contentHost?.SizeChanged += OnLayoutChanged;

        if (_mapHost != null)
        {
            _mapHost.SizeChanged += OnLayoutChanged;
            _mapHost.PointerEntered += OnMapPointerEntered;
            _mapHost.PointerExited += OnMapPointerExited;
            _mapHost.PointerPressed += OnMapPointerPressed;
            _mapHost.PointerMoved += OnMapPointerMoved;
            _mapHost.PointerReleased += OnMapPointerReleased;
            _mapHost.PointerCaptureLost += OnMapPointerCaptureLost;
            _mapHost.PointerCanceled += OnMapPointerCanceled;
            _mapHost.PointerWheelChanged += OnMapPointerWheelChanged;
        }

        _isTemplateApplied = true;
        RebuildMarkerVisuals();
        HidePreview();
        ApplyMode();

        if (IsLoaded)
        {
            InitializeComposition();
            RefreshGeometry();
        }
    }

    private void DetachTemplate()
    {
        if (ScrollViewer != null)
        {
            ScrollViewer.ViewChanged -= OnScrollViewerViewChanged;
            ScrollViewer.SizeChanged -= OnLayoutChanged;
        }

        _contentHost?.SizeChanged -= OnLayoutChanged;

        if (_mapHost != null)
        {
            _mapHost.SizeChanged -= OnLayoutChanged;
            _mapHost.PointerEntered -= OnMapPointerEntered;
            _mapHost.PointerExited -= OnMapPointerExited;
            _mapHost.PointerPressed -= OnMapPointerPressed;
            _mapHost.PointerMoved -= OnMapPointerMoved;
            _mapHost.PointerReleased -= OnMapPointerReleased;
            _mapHost.PointerCaptureLost -= OnMapPointerCaptureLost;
            _mapHost.PointerCanceled -= OnMapPointerCanceled;
            _mapHost.PointerWheelChanged -= OnMapPointerWheelChanged;
        }

        _isTemplateApplied = false;
        _root = null;
        ScrollViewer = null;
        _contentHost = null;
        _mapHost = null;
        _mapBorder = null;
        _mapImage = null;
        _markerCanvas = null;
        _hoverBand = null;
        _slider = null;
        _popup = null;
        _previewHost = null;
        _badgeText = null;
        _compositor = null;
        _mapSurface = null;
        _previewSurface = null;
        _previewClip = null;
        _mapClipGeometry = null;
        _mapSprite = null;
        _previewSprite = null;
        _bitmap = null;
        _renderKey = default;
    }

    protected override void OnContentChanged(object oldContent, object newContent)
    {
        base.OnContentChanged(oldContent, newContent);

        Unwatch();

        if (newContent is TextBlock textBlock)
        {
            Watch(textBlock);
        }

        _renderedText = null;
        _renderKey = default;
        RefreshGeometry();
    }

    private void Watch(TextBlock textBlock)
    {
        _watched = textBlock;
        _textToken = textBlock.RegisterPropertyChangedCallback(TextBlock.TextProperty, (_, _) => RefreshGeometry());
        _wrappingToken = textBlock.RegisterPropertyChangedCallback(TextBlock.TextWrappingProperty, (_, _) => RefreshGeometry());
        _foregroundToken = textBlock.RegisterPropertyChangedCallback(TextBlock.ForegroundProperty, (_, _) =>
        {
            _renderKey = default;
            RefreshGeometry();
        });
    }

    private void Unwatch()
    {
        if (_watched == null)
        {
            return;
        }

        _watched.UnregisterPropertyChangedCallback(TextBlock.TextProperty, _textToken);
        _watched.UnregisterPropertyChangedCallback(TextBlock.TextWrappingProperty, _wrappingToken);
        _watched.UnregisterPropertyChangedCallback(TextBlock.ForegroundProperty, _foregroundToken);
        _watched = null;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        ActualThemeChanged += OnActualThemeChanged;

        _subscribedRoot = XamlRoot;
        _subscribedRoot?.Changed += OnXamlRootChanged;

        InitializeComposition();
        RefreshGeometry();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        ActualThemeChanged -= OnActualThemeChanged;
        _subscribedRoot?.Changed -= OnXamlRootChanged;
        _subscribedRoot = null;
        HidePreview();
    }

    private void OnActualThemeChanged(FrameworkElement sender, object args)
    {
        _renderKey = default;
        RefreshGeometry();
    }

    private void OnXamlRootChanged(XamlRoot sender, XamlRootChangedEventArgs args)
    {
        _renderKey = default;
        RefreshGeometry();
    }

    private void InitializeComposition()
    {
        if (_compositor != null || _contentHost == null || _mapBorder == null || _previewHost == null || _mapHost == null)
        {
            return;
        }

        var source = ElementCompositionPreview.GetElementVisual(_contentHost);
        _compositor = source.Compositor;

        _mapSurface = _compositor.CreateVisualSurface();
        _mapSurface.SourceVisual = source;
        _mapSprite = _compositor.CreateSpriteVisual();
        _mapSprite.Brush = CreateBrush(_mapSurface, true);
        ElementCompositionPreview.SetElementChildVisual(_mapBorder, _mapSprite);
        ElementCompositionPreview.GetElementVisual(_mapBorder).Clip = _compositor.CreateInsetClip();

        _previewSurface = _compositor.CreateVisualSurface();
        _previewSurface.SourceVisual = source;
        _previewSprite = _compositor.CreateSpriteVisual();
        _previewSprite.Brush = CreateBrush(_previewSurface);
        ElementCompositionPreview.SetElementChildVisual(_previewHost, _previewSprite);

        _previewClip = _compositor.CreateRoundedRectangleGeometry();
        _previewClip.CornerRadius = new Vector2(11, 11);
        ElementCompositionPreview.GetElementVisual(_previewHost).Clip = _compositor.CreateGeometricClip(_previewClip);

        _mapClipGeometry = _compositor.CreateRoundedRectangleGeometry();
        _mapClipGeometry.CornerRadius = new Vector2((float)_mapHost.CornerRadius.TopLeft, (float)_mapHost.CornerRadius.TopLeft);
        ElementCompositionPreview.GetElementVisual(_mapHost).Clip = _compositor.CreateGeometricClip(_mapClipGeometry);

        if (_popup?.Shadow is ThemeShadow shadow && ScrollViewer != null && !shadow.Receivers.Contains(ScrollViewer))
        {
            shadow.Receivers.Add(ScrollViewer);
        }
    }

    private CompositionSurfaceBrush CreateBrush(ICompositionSurface surface, bool downscale = false)
    {
        var brush = _compositor!.CreateSurfaceBrush(surface);
        brush.Stretch = CompositionStretch.Fill;

        if (downscale)
        {
            brush.BitmapInterpolationMode = CompositionBitmapInterpolationMode.MagLinearMinLinearMipLinear;
        }

        return brush;
    }

    private void ApplyMode()
    {
        if (!_isTemplateApplied)
        {
            return;
        }

        if (Mode != MinimapScrollViewerMinimapMode.VisualStudio)
        {
            _hovering = false;
            HidePreview();
        }

        UpdateSliderState();
        RefreshGeometry();
    }

    private void UpdateSliderState()
    {
        if (!_isTemplateApplied)
        {
            return;
        }

        var prefix = Mode == MinimapScrollViewerMinimapMode.VisualStudio ? "VisualStudio" : "VSCode";
        var suffix = _dragging ? "Dragging" : _hovering ? "PointerOver" : "Normal";
        VisualStateManager.GoToState(this, prefix + suffix, false);
    }

    private void RefreshGeometry()
    {
        if (_compositor == null || _mapSurface == null || _mapSprite == null || _mapClipGeometry == null || _contentHost == null || _mapHost == null)
        {
            return;
        }

        var contentWidth = Math.Max(_contentHost.ActualWidth, 1);
        var contentHeight = Math.Max(_contentHost.ActualHeight, 1);
        var mapWidth = Math.Max(MapWidth, 1);
        var mapHeight = Math.Max(_mapHost.ActualHeight, 1);

        _scaleX = Math.Min(mapWidth / contentWidth, MaxScale);
        _scaleY = Mode == MinimapScrollViewerMinimapMode.VisualStudio ? Math.Min(_scaleX, mapHeight / contentHeight) : _scaleX;

        _mapSurface.SourceSize = new Vector2((float)contentWidth, (float)contentHeight);
        _mapSprite.Size = new Vector2((float)(contentWidth * _scaleX), (float)(contentHeight * _scaleY));
        _mapClipGeometry.Size = new Vector2((float)mapWidth, (float)mapHeight);

        RefreshScroll();
    }

    private TextBlock? GetMappableText()
    {
        return Content is TextBlock { TextWrapping: TextWrapping.NoWrap } textBlock && !string.IsNullOrEmpty(textBlock.Text) ? textBlock : null;
    }

    private void RefreshScroll()
    {
        if (_mapSprite == null || ScrollViewer == null || _contentHost == null || _mapHost == null || _slider == null)
        {
            return;
        }

        var scaledHeight = Math.Max(_contentHost.ActualHeight, 1) * _scaleY;
        var mapHeight = _mapHost.ActualHeight;
        var maxScroll = Math.Max(ScrollViewer.ExtentHeight - ScrollViewer.ViewportHeight, 0);

        _mapOffset = Mode == MinimapScrollViewerMinimapMode.VSCode && scaledHeight > mapHeight && maxScroll > 0
            ? Math.Round(Math.Clamp(ScrollViewer.VerticalOffset / maxScroll, 0, 1) * (scaledHeight - mapHeight))
            : 0;

        _mapSprite.Offset = new Vector3(0, (float)-_mapOffset, 0);
        UpdateMapImage();

        var sliderHeight = Math.Clamp(ScrollViewer.ViewportHeight * _scaleY, Math.Min(MinSliderHeight, mapHeight), Math.Max(mapHeight, 1));
        _slider.Height = sliderHeight;
        Canvas.SetTop(_slider, Math.Clamp(ScrollViewer.VerticalOffset * _scaleY - _mapOffset, 0, Math.Max(mapHeight - sliderHeight, 0)));
        PositionMarkers();
    }

    private void PositionMarkers()
    {
        for (var i = 0; i < _markers.Count && i < _markerRectangles.Count; i++)
        {
            var marker = _markers[i];
            var rectangle = _markerRectangles[i];
            var offset = marker.Offset;
            var length = marker.Length;

            if (marker.ByLine)
            {
                if (_lineHeight <= 0)
                {
                    rectangle.Visibility = Visibility.Collapsed;
                    continue;
                }

                offset = _padTop + marker.Line * _lineHeight;
                length = marker.LineCount * _lineHeight;
            }

            rectangle.Visibility = Visibility.Visible;
            rectangle.Height = Math.Max(2, length * _scaleY);
            Canvas.SetLeft(rectangle, Math.Max(MapWidth - MarkerWidth - 1, 0));
            Canvas.SetTop(rectangle, offset * _scaleY - _mapOffset);
        }
    }

    private void OnScrollViewerViewChanged(object? sender, ScrollViewerViewChangedEventArgs e)
    {
        RefreshScroll();
    }

    private void OnLayoutChanged(object sender, SizeChangedEventArgs e)
    {
        RefreshGeometry();
    }
}
