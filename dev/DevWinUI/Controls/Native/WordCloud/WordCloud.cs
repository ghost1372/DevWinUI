using Microsoft.UI.Dispatching;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Shapes;
using System.Collections.Specialized;
using Windows.UI.ViewManagement;
using CoreVirtualKeyStates = Windows.UI.Core.CoreVirtualKeyStates;
using VirtualKey = Windows.System.VirtualKey;

namespace DevWinUI;

[TemplatePart(Name = PartCanvas, Type = typeof(Canvas))]
[TemplatePart(Name = PartPalette, Type = typeof(Panel))]
public sealed partial class WordCloud : Control
{
    private const string PartCanvas = "PART_Canvas";
    private const string PartPalette = "PART_Palette";
    private const double MinimumFontSize = 8;
    private const double ReferenceFontSize = 100;
    private const double DimmedOpacity = 0.3;
    private const double LineHeightFactor = 0.85;
    private const double EdgeMargin = 4;
    private const double RadiusPerRadian = 2;
    private const double FocusPadding = 3;
    private const double MinUnderlineThickness = 1.5;
    private const double UnderlineThicknessRatio = 0.07;
    private const double UnderlineGapRatio = 0.06;
    private const double DefaultBaselineRatio = 0.81;
    private const int MaxPlacementSteps = 6000;
    private const int MaxShrinkAttempts = 8;

    private static readonly TimeSpan ResizeDelay = TimeSpan.FromMilliseconds(60);
    private static readonly TimeSpan FadeDuration = TimeSpan.FromMilliseconds(450);

    private static readonly AccessibilitySettings Accessibility = new();

    private readonly List<TextBlock> _blocks = [];
    private readonly List<int> _paletteIndices = [];
    private readonly Dictionary<TextBlock, Rectangle> _underlines = [];
    private readonly List<(Rectangle Swatch, long Token)> _swatchTokens = [];

    private Canvas? _canvas;
    private Panel? _palettePanel;
    private INotifyCollectionChanged? _observedCollection;
    private DispatcherQueueTimer? _resizeTimer;
    private InputSystemCursor? _handCursor;
    private Storyboard? _fadeStoryboard;
    private Rectangle? _focusRect;
    private TextBlock? _hovered;
    private WordCloudItem? _focusedItem;
    private bool _syncingSelection;
    private bool _buildQueued;
    private bool _animateNext = true;

    public WordCloud()
    {
        DefaultStyleKey = typeof(WordCloud);

        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        SelectedItems.CollectionChanged += OnSelectedCollectionChanged;

        RegisterPropertyChangedCallback(FontFamilyProperty, (_, _) => RequestBuild());
        RegisterPropertyChangedCallback(FontWeightProperty, (_, _) => RequestBuild());
    }

    public event EventHandler<WordCloudItem>? ItemInvoked;
    public event EventHandler<WordCloudItem?>? ItemHovered;
    public event EventHandler? SelectionChanged;

    public ObservableCollection<WordCloudItem> SelectedItems { get; } = [];

    public IEnumerable<WordCloudItem>? Items
    {
        get { return (IEnumerable<WordCloudItem>?)GetValue(ItemsProperty); }
        set { SetValue(ItemsProperty, value); }
    }

    public static readonly DependencyProperty ItemsProperty =
        DependencyProperty.Register(nameof(Items), typeof(IEnumerable<WordCloudItem>), typeof(WordCloud), new PropertyMetadata(null, OnItemsChanged));

    public WordCloudItem? SelectedItem
    {
        get { return (WordCloudItem?)GetValue(SelectedItemProperty); }
        set { SetValue(SelectedItemProperty, value); }
    }

    public static readonly DependencyProperty SelectedItemProperty =
        DependencyProperty.Register(nameof(SelectedItem), typeof(WordCloudItem), typeof(WordCloud), new PropertyMetadata(null, OnSelectedItemChanged));

    public WordCloudSelectionMode SelectionMode
    {
        get { return (WordCloudSelectionMode)GetValue(SelectionModeProperty); }
        set { SetValue(SelectionModeProperty, value); }
    }

    public static readonly DependencyProperty SelectionModeProperty =
        DependencyProperty.Register(nameof(SelectionMode), typeof(WordCloudSelectionMode), typeof(WordCloud), new PropertyMetadata(WordCloudSelectionMode.Single, OnSelectionModeChanged));

    public WordCloudSelectionVisual SelectionVisual
    {
        get { return (WordCloudSelectionVisual)GetValue(SelectionVisualProperty); }
        set { SetValue(SelectionVisualProperty, value); }
    }

    public static readonly DependencyProperty SelectionVisualProperty =
        DependencyProperty.Register(nameof(SelectionVisual), typeof(WordCloudSelectionVisual), typeof(WordCloud), new PropertyMetadata(WordCloudSelectionVisual.Underline, OnVisualPropertyChanged));

    public IList<Brush>? Palette
    {
        get { return (IList<Brush>?)GetValue(PaletteProperty); }
        set { SetValue(PaletteProperty, value); }
    }

    public static readonly DependencyProperty PaletteProperty =
        DependencyProperty.Register(nameof(Palette), typeof(IList<Brush>), typeof(WordCloud), new PropertyMetadata(null, OnFillPropertyChanged));

    public WordCloudFillMode FillMode
    {
        get { return (WordCloudFillMode)GetValue(FillModeProperty); }
        set { SetValue(FillModeProperty, value); }
    }

    public static readonly DependencyProperty FillModeProperty =
        DependencyProperty.Register(nameof(FillMode), typeof(WordCloudFillMode), typeof(WordCloud), new PropertyMetadata(WordCloudFillMode.Gradient, OnFillPropertyChanged));

    public double FillOpacity
    {
        get { return (double)GetValue(FillOpacityProperty); }
        set { SetValue(FillOpacityProperty, value); }
    }

    public static readonly DependencyProperty FillOpacityProperty =
        DependencyProperty.Register(nameof(FillOpacity), typeof(double), typeof(WordCloud), new PropertyMetadata(0.85, OnFillPropertyChanged));

    public double GradientHueShift
    {
        get { return (double)GetValue(GradientHueShiftProperty); }
        set { SetValue(GradientHueShiftProperty, value); }
    }

    public static readonly DependencyProperty GradientHueShiftProperty =
        DependencyProperty.Register(nameof(GradientHueShift), typeof(double), typeof(WordCloud), new PropertyMetadata(45.0, OnFillPropertyChanged));

    private static void OnFillPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((WordCloud)d).ApplyFills();
    }

    public WordCloudShape Shape
    {
        get { return (WordCloudShape)GetValue(ShapeProperty); }
        set { SetValue(ShapeProperty, value); }
    }

    public static readonly DependencyProperty ShapeProperty =
        DependencyProperty.Register(nameof(Shape), typeof(WordCloudShape), typeof(WordCloud), new PropertyMetadata(WordCloudShape.Rectangle, OnLayoutPropertyChanged));

    public WordCloudOrientation Orientation
    {
        get { return (WordCloudOrientation)GetValue(OrientationProperty); }
        set { SetValue(OrientationProperty, value); }
    }

    public static readonly DependencyProperty OrientationProperty =
        DependencyProperty.Register(nameof(Orientation), typeof(WordCloudOrientation), typeof(WordCloud), new PropertyMetadata(WordCloudOrientation.Mixed, OnLayoutPropertyChanged));

    public WordCloudWeightScale WeightScale
    {
        get { return (WordCloudWeightScale)GetValue(WeightScaleProperty); }
        set { SetValue(WeightScaleProperty, value); }
    }

    public static readonly DependencyProperty WeightScaleProperty =
        DependencyProperty.Register(nameof(WeightScale), typeof(WordCloudWeightScale), typeof(WordCloud), new PropertyMetadata(WordCloudWeightScale.Sqrt, OnLayoutPropertyChanged));

    public double MaxAngle
    {
        get { return (double)GetValue(MaxAngleProperty); }
        set { SetValue(MaxAngleProperty, value); }
    }

    public static readonly DependencyProperty MaxAngleProperty =
        DependencyProperty.Register(nameof(MaxAngle), typeof(double), typeof(WordCloud), new PropertyMetadata(45.0, OnLayoutPropertyChanged));

    public bool AnimateOnBuild
    {
        get { return (bool)GetValue(AnimateOnBuildProperty); }
        set { SetValue(AnimateOnBuildProperty, value); }
    }

    public static readonly DependencyProperty AnimateOnBuildProperty =
        DependencyProperty.Register(nameof(AnimateOnBuild), typeof(bool), typeof(WordCloud), new PropertyMetadata(true));

    public bool DimOnHover
    {
        get { return (bool)GetValue(DimOnHoverProperty); }
        set { SetValue(DimOnHoverProperty, value); }
    }

    public static readonly DependencyProperty DimOnHoverProperty =
        DependencyProperty.Register(nameof(DimOnHover), typeof(bool), typeof(WordCloud), new PropertyMetadata(true, OnVisualPropertyChanged));

    public Brush? FocusBrush
    {
        get { return (Brush?)GetValue(FocusBrushProperty); }
        set { SetValue(FocusBrushProperty, value); }
    }

    public static readonly DependencyProperty FocusBrushProperty =
        DependencyProperty.Register(nameof(FocusBrush), typeof(Brush), typeof(WordCloud), new PropertyMetadata(null, OnFocusBrushChanged));

    public double MinFontSize
    {
        get { return (double)GetValue(MinFontSizeProperty); }
        set { SetValue(MinFontSizeProperty, value); }
    }

    public static readonly DependencyProperty MinFontSizeProperty =
        DependencyProperty.Register(nameof(MinFontSize), typeof(double), typeof(WordCloud), new PropertyMetadata(12.0, OnLayoutPropertyChanged));

    public double MaxFontSize
    {
        get { return (double)GetValue(MaxFontSizeProperty); }
        set { SetValue(MaxFontSizeProperty, value); }
    }

    public static readonly DependencyProperty MaxFontSizeProperty =
        DependencyProperty.Register(nameof(MaxFontSize), typeof(double), typeof(WordCloud), new PropertyMetadata(56.0, OnLayoutPropertyChanged));

    public double VerticalRatio
    {
        get { return (double)GetValue(VerticalRatioProperty); }
        set { SetValue(VerticalRatioProperty, value); }
    }

    public static readonly DependencyProperty VerticalRatioProperty =
        DependencyProperty.Register(nameof(VerticalRatio), typeof(double), typeof(WordCloud), new PropertyMetadata(0.2, OnLayoutPropertyChanged));

    public double WordPadding
    {
        get { return (double)GetValue(WordPaddingProperty); }
        set { SetValue(WordPaddingProperty, value); }
    }

    public static readonly DependencyProperty WordPaddingProperty =
        DependencyProperty.Register(nameof(WordPadding), typeof(double), typeof(WordCloud), new PropertyMetadata(3.0, OnLayoutPropertyChanged));

    public int MaxWords
    {
        get { return (int)GetValue(MaxWordsProperty); }
        set { SetValue(MaxWordsProperty, value); }
    }

    public static readonly DependencyProperty MaxWordsProperty =
        DependencyProperty.Register(nameof(MaxWords), typeof(int), typeof(WordCloud), new PropertyMetadata(300, OnLayoutPropertyChanged));

    public int Seed
    {
        get { return (int)GetValue(SeedProperty); }
        set { SetValue(SeedProperty, value); }
    }

    public static readonly DependencyProperty SeedProperty =
        DependencyProperty.Register(nameof(Seed), typeof(int), typeof(WordCloud), new PropertyMetadata(1, OnLayoutPropertyChanged));

    public void ClearSelection()
    {
        SetSelection([]);
    }

    public void SelectAll()
    {
        if (SelectionMode != WordCloudSelectionMode.Multiple)
        {
            return;
        }

        SetSelection([.. _blocks.Select(b => (WordCloudItem)b.Tag)]);
    }

    public void Refresh()
    {
        Build();
    }

    private static void OnItemsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (WordCloud)d;
        control.Observe(control.IsLoaded ? e.NewValue as INotifyCollectionChanged : null);
        control.RequestBuild(true);
    }

    private static void OnLayoutPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((WordCloud)d).RequestBuild(true);
    }

    private static void OnFocusBrushChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (WordCloud)d;

        control._focusRect?.Stroke = control.FocusBrush;
    }

    private static void OnVisualPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((WordCloud)d).ApplyVisuals();
    }

    private static void OnSelectedItemChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (WordCloud)d;

        if (control._syncingSelection)
        {
            return;
        }

        control.SetSelection(e.NewValue is WordCloudItem item ? [item] : []);
    }

    private static void OnSelectionModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (WordCloud)d;
        control.SetSelection([.. control.SelectedItems]);
    }

    private void SetSelection(IList<WordCloudItem> items)
    {
        List<WordCloudItem> list = [.. items.Where(i => i != null).Distinct()];

        if (SelectionMode == WordCloudSelectionMode.None)
        {
            list.Clear();
        }
        else if (SelectionMode == WordCloudSelectionMode.Single && list.Count > 1)
        {
            list = [.. list.Take(1)];
        }

        var changed = !list.SequenceEqual(SelectedItems);

        if (changed)
        {
            _syncingSelection = true;
            SelectedItems.Clear();
            foreach (var item in list)
            {
                SelectedItems.Add(item);
            }
            _syncingSelection = false;
        }

        SyncSelectedItem();

        if (changed)
        {
            OnSelectionStateChanged();
        }
    }

    private void SyncSelectedItem()
    {
        var value = SelectedItems.Count > 0 ? SelectedItems[^1] : null;

        if (ReferenceEquals(SelectedItem, value))
        {
            return;
        }

        _syncingSelection = true;
        SelectedItem = value;
        _syncingSelection = false;
    }

    private void OnSelectedCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (_syncingSelection)
        {
            return;
        }

        SyncSelectedItem();
        OnSelectionStateChanged();
    }

    private void OnSelectionStateChanged()
    {
        ApplyVisuals();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ToggleSelection(WordCloudItem item)
    {
        switch (SelectionMode)
        {
            case WordCloudSelectionMode.Single:
                if (SelectedItems.Count == 1 && ReferenceEquals(SelectedItems[0], item))
                {
                    SetSelection([]);
                }
                else
                {
                    SetSelection([item]);
                }
                break;
            case WordCloudSelectionMode.Multiple:
                if (!SelectedItems.Remove(item))
                {
                    SelectedItems.Add(item);
                }
                break;
        }
    }

    private void PruneSelection(List<WordCloudItem>? items)
    {
        if (SelectedItems.Count == 0)
        {
            return;
        }

        HashSet<WordCloudItem> set = items == null ? [] : [.. items];
        List<WordCloudItem> keep = [.. SelectedItems.Where(set.Contains)];

        if (keep.Count != SelectedItems.Count)
        {
            SetSelection(keep);
        }
    }

    private void ApplyVisuals()
    {
        var visual = SelectionVisual;
        var underline = visual != WordCloudSelectionVisual.DimOthers;
        var dimMode = visual != WordCloudSelectionVisual.Underline && SelectedItems.Count > 0;
        var hoverDim = DimOnHover && _hovered != null;
        HashSet<WordCloudItem>? selected = SelectedItems.Count > 0 ? [.. SelectedItems] : null;

        foreach (var block in _blocks)
        {
            var isSelected = selected != null && selected.Contains((WordCloudItem)block.Tag);
            var keep = (hoverDim && ReferenceEquals(block, _hovered)) || (dimMode && isSelected);
            var opacity = !hoverDim && !dimMode ? 1 : keep ? 1 : DimmedOpacity;

            if (block.Opacity != opacity)
            {
                block.Opacity = opacity;
            }

            UpdateUnderline(block, underline && isSelected, opacity);
        }
    }

    private void UpdateUnderline(TextBlock block, bool visible, double opacity)
    {
        if (_canvas == null)
        {
            return;
        }

        if (!visible)
        {
            if (_underlines.Remove(block, out var existing))
            {
                _canvas.Children.Remove(existing);
            }

            return;
        }

        if (!_underlines.TryGetValue(block, out var line))
        {
            line = CreateUnderline(block);
            _underlines[block] = line;

            var index = _focusRect != null ? _canvas.Children.Count - 1 : _canvas.Children.Count;
            _canvas.Children.Insert(index, line);
        }

        line.Opacity = opacity;
    }

    private static Rectangle CreateUnderline(TextBlock block)
    {
        var angle = block.RenderTransform is RotateTransform rotate ? rotate.Angle : 0;
        var radians = angle * Math.PI / 180;
        var width = block.DesiredSize.Width;
        var height = block.DesiredSize.Height;
        var thickness = Math.Max(MinUnderlineThickness, block.FontSize * UnderlineThicknessRatio);
        var baseline = block.BaselineOffset > 0 ? block.BaselineOffset : height * DefaultBaselineRatio;
        var offset = baseline + block.FontSize * UnderlineGapRatio + thickness / 2 - height / 2;
        var centerX = Canvas.GetLeft(block) + width / 2 - offset * Math.Sin(radians);
        var centerY = Canvas.GetTop(block) + height / 2 + offset * Math.Cos(radians);

        var line = new Rectangle
        {
            Width = width,
            Height = thickness,
            Fill = block.Foreground,
            IsHitTestVisible = false,
            RenderTransformOrigin = new Point(0.5, 0.5)
        };

        if (angle != 0)
        {
            line.RenderTransform = new RotateTransform { Angle = angle };
        }

        Canvas.SetLeft(line, centerX - width / 2);
        Canvas.SetTop(line, centerY - thickness / 2);

        return line;
    }

    private void Observe(INotifyCollectionChanged? collection)
    {
        if (ReferenceEquals(_observedCollection, collection))
        {
            return;
        }

        _observedCollection?.CollectionChanged -= OnItemsCollectionChanged;

        _observedCollection = collection;

        _observedCollection?.CollectionChanged += OnItemsCollectionChanged;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Observe(Items as INotifyCollectionChanged);
        RequestBuild();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        Observe(null);
        _resizeTimer?.Stop();
        _fadeStoryboard?.Stop();
    }

    private void OnItemsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        RequestBuild(true);
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _canvas?.SizeChanged -= OnCanvasSizeChanged;

        DetachPalette();

        _canvas = GetTemplateChild(PartCanvas) as Canvas;
        _palettePanel = GetTemplateChild(PartPalette) as Panel;

        _canvas?.SizeChanged += OnCanvasSizeChanged;

        AttachPalette();

        RequestBuild();
    }

    private void AttachPalette()
    {
        if (_palettePanel == null)
        {
            return;
        }

        foreach (var swatch in _palettePanel.Children.OfType<Rectangle>())
        {
            var token = swatch.RegisterPropertyChangedCallback(Microsoft.UI.Xaml.Shapes.Shape.FillProperty, OnSwatchFillChanged);
            _swatchTokens.Add((swatch, token));
        }
    }

    private void DetachPalette()
    {
        foreach (var (swatch, token) in _swatchTokens)
        {
            swatch.UnregisterPropertyChangedCallback(Microsoft.UI.Xaml.Shapes.Shape.FillProperty, token);
        }

        _swatchTokens.Clear();
    }

    private void OnSwatchFillChanged(DependencyObject sender, DependencyProperty dp)
    {
        ApplyFills();
    }

    private IList<Brush> GetPalette()
    {
        if (Palette is { Count: > 0 } palette)
        {
            return palette;
        }

        if (_palettePanel == null)
        {
            return [];
        }

        return [.. _palettePanel.Children.OfType<Rectangle>().Select(r => r.Fill).OfType<Brush>()];
    }

    private void OnCanvasSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (e.NewSize == e.PreviousSize)
        {
            return;
        }

        if (_resizeTimer == null)
        {
            _resizeTimer = DispatcherQueue.CreateTimer();
            _resizeTimer.Interval = ResizeDelay;
            _resizeTimer.IsRepeating = false;
            _resizeTimer.Tick += (_, _) => Build();
        }

        _resizeTimer.Stop();
        _resizeTimer.Start();
    }

    protected override void OnGotFocus(RoutedEventArgs e)
    {
        base.OnGotFocus(e);

        if (_focusedItem == null && FocusState == FocusState.Keyboard && _blocks.Count > 0)
        {
            _focusedItem = SelectedItem ?? (WordCloudItem)_blocks[0].Tag;
        }

        UpdateFocusRect();
    }

    protected override void OnLostFocus(RoutedEventArgs e)
    {
        base.OnLostFocus(e);
        UpdateFocusRect();
    }

    protected override void OnKeyDown(KeyRoutedEventArgs e)
    {
        base.OnKeyDown(e);

        if (_blocks.Count == 0)
        {
            return;
        }

        var target = _focusedItem ?? SelectedItem;
        var index = IndexOfBlock(target);

        switch (e.Key)
        {
            case VirtualKey.Right:
            case VirtualKey.Down:
                MoveFocus(index + 1);
                e.Handled = true;
                break;
            case VirtualKey.Left:
            case VirtualKey.Up:
                MoveFocus(index < 0 ? _blocks.Count - 1 : index - 1);
                e.Handled = true;
                break;
            case VirtualKey.Home:
                MoveFocus(0);
                e.Handled = true;
                break;
            case VirtualKey.End:
                MoveFocus(_blocks.Count - 1);
                e.Handled = true;
                break;
            case VirtualKey.Space:
                if (target != null)
                {
                    ToggleSelection(target);
                    e.Handled = true;
                }
                break;
            case VirtualKey.Enter:
                if (target != null)
                {
                    ItemInvoked?.Invoke(this, target);
                    e.Handled = true;
                }
                break;
            case VirtualKey.Escape:
                ClearSelection();
                e.Handled = true;
                break;
            case VirtualKey.A when IsControlDown():
                SelectAll();
                e.Handled = true;
                break;
        }
    }

    private static bool IsControlDown()
    {
        return InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Control).HasFlag(CoreVirtualKeyStates.Down);
    }

    private int IndexOfBlock(WordCloudItem? item)
    {
        return item == null ? -1 : _blocks.FindIndex(b => ReferenceEquals(b.Tag, item));
    }

    private void MoveFocus(int index)
    {
        var item = (WordCloudItem)_blocks[Math.Clamp(index, 0, _blocks.Count - 1)].Tag;
        _focusedItem = item;

        if (SelectionMode == WordCloudSelectionMode.Single)
        {
            SetSelection([item]);
        }

        UpdateFocusRect();
    }

    private void UpdateFocusRect()
    {
        if (_focusRect == null)
        {
            return;
        }

        var index = IndexOfBlock(_focusedItem);

        if (index < 0 || FocusState != FocusState.Keyboard)
        {
            _focusRect.Visibility = Visibility.Collapsed;
            return;
        }

        var block = _blocks[index];
        var angle = block.RenderTransform is RotateTransform rotate ? rotate.Angle : 0;
        var radians = angle * Math.PI / 180;
        var cos = Math.Abs(Math.Cos(radians));
        var sin = Math.Abs(Math.Sin(radians));
        var width = block.DesiredSize.Width;
        var height = block.DesiredSize.Height * LineHeightFactor;
        var boundsWidth = width * cos + height * sin + FocusPadding * 2;
        var boundsHeight = width * sin + height * cos + FocusPadding * 2;
        var centerX = Canvas.GetLeft(block) + block.DesiredSize.Width / 2;
        var centerY = Canvas.GetTop(block) + block.DesiredSize.Height / 2;

        _focusRect.Width = boundsWidth;
        _focusRect.Height = boundsHeight;
        Canvas.SetLeft(_focusRect, centerX - boundsWidth / 2);
        Canvas.SetTop(_focusRect, centerY - boundsHeight / 2);
        _focusRect.Visibility = Visibility.Visible;
    }

    private void ApplyFills()
    {
        var palette = GetPalette();

        for (var i = 0; i < _blocks.Count; i++)
        {
            var block = _blocks[i];
            block.Foreground = CreateFill((WordCloudItem)block.Tag, _paletteIndices[i], palette);

            if (_underlines.TryGetValue(block, out var line))
            {
                line.Fill = block.Foreground;
            }
        }
    }

    private Brush CreateFill(WordCloudItem item, int index, IList<Brush> palette)
    {
        var source = item.Fill ?? (palette.Count > 0 ? palette[index % palette.Count] : Foreground);

        if (source is not SolidColorBrush solid)
        {
            return source;
        }

        var highContrast = Accessibility.HighContrast;
        var opacity = highContrast ? 1 : Math.Clamp(FillOpacity, 0, 1) * solid.Opacity;

        if (FillMode == WordCloudFillMode.Solid || highContrast)
        {
            return new SolidColorBrush(solid.Color) { Opacity = opacity };
        }

        var brush = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0.2),
            EndPoint = new Point(1, 0.8),
            Opacity = opacity
        };

        brush.GradientStops.Add(new GradientStop { Color = solid.Color, Offset = 0 });
        brush.GradientStops.Add(new GradientStop { Color = ShiftHue(solid.Color, GradientHueShift), Offset = 1 });

        return brush;
    }

    private static Color ShiftHue(Color color, double degrees)
    {
        var r = color.R / 255.0;
        var g = color.G / 255.0;
        var b = color.B / 255.0;
        var max = Math.Max(r, Math.Max(g, b));
        var min = Math.Min(r, Math.Min(g, b));
        var delta = max - min;
        var hue = 0d;

        if (delta > 0)
        {
            if (max == r)
            {
                hue = 60 * (((g - b) / delta) % 6);
            }
            else if (max == g)
            {
                hue = 60 * ((b - r) / delta + 2);
            }
            else
            {
                hue = 60 * ((r - g) / delta + 4);
            }
        }

        var saturation = max == 0 ? 0 : delta / max;
        hue = (hue + degrees) % 360;
        if (hue < 0)
        {
            hue += 360;
        }

        var c = max * saturation;
        var x = c * (1 - Math.Abs(hue / 60 % 2 - 1));
        var m = max - c;

        (double R, double G, double B) rgb = hue switch
        {
            < 60 => (c, x, 0),
            < 120 => (x, c, 0),
            < 180 => (0, c, x),
            < 240 => (0, x, c),
            < 300 => (x, 0, c),
            _ => (c, 0, x)
        };

        return Color.FromArgb(
            color.A,
            (byte)Math.Round((rgb.R + m) * 255),
            (byte)Math.Round((rgb.G + m) * 255),
            (byte)Math.Round((rgb.B + m) * 255));
    }

    private void RequestBuild(bool animate = false)
    {
        _animateNext |= animate;

        if (_buildQueued || _canvas == null)
        {
            return;
        }

        _buildQueued = true;

        DispatcherQueue.TryEnqueue(DispatcherQueuePriority.Low, () =>
        {
            _buildQueued = false;
            Build();
        });
    }

    private static double Normalize(double weight, double minWeight, double maxWeight, WordCloudWeightScale scale)
    {
        if (maxWeight == minWeight)
        {
            return 1;
        }

        return scale switch
        {
            WordCloudWeightScale.Linear => (weight - minWeight) / (maxWeight - minWeight),
            WordCloudWeightScale.Log => (Math.Log(weight) - Math.Log(minWeight)) / (Math.Log(maxWeight) - Math.Log(minWeight)),
            _ => Math.Sqrt((weight - minWeight) / (maxWeight - minWeight))
        };
    }

    private void Build()
    {
        if (_canvas == null)
        {
            return;
        }

        _fadeStoryboard?.Stop();
        _fadeStoryboard = null;

        _canvas.Children.Clear();
        _blocks.Clear();
        _paletteIndices.Clear();
        _underlines.Clear();
        _hovered = null;
        _focusRect = null;
        ProtectedCursor = null!;

        var w = _canvas.ActualWidth;
        var h = _canvas.ActualHeight;
        if (w <= 0 || h <= 0)
        {
            return;
        }

        var animate = AnimateOnBuild && _animateNext;
        _animateNext = false;

        var items = Items?
            .Where(i => i != null && !string.IsNullOrWhiteSpace(i.Text) && double.IsFinite(i.Weight) && i.Weight > 0)
            .OrderByDescending(i => i.Weight)
            .Take(Math.Max(MaxWords, 1))
            .ToList();

        PruneSelection(items);

        if (items == null || items.Count == 0)
        {
            _focusedItem = null;
            return;
        }

        var maxWeight = items[0].Weight;
        var minWeight = items[^1].Weight;
        var minSize = Math.Max(MinFontSize, MinimumFontSize);
        var maxSize = Math.Max(MaxFontSize, minSize);
        var padding = Math.Max(WordPadding, 0);
        var aspect = Math.Clamp(w / h, 0.5, 2.5);
        var verticalRatio = Math.Clamp(VerticalRatio, 0, 1);
        var maxAngle = Math.Clamp(MaxAngle, 0, 90);
        var orientation = Orientation;
        var shape = Shape;
        var scale = WeightScale;
        var random = new Random(Seed);
        var grid = new OccupancyGrid();
        var infinite = new Size(double.PositiveInfinity, double.PositiveInfinity);
        var palette = GetPalette();

        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            var t = Normalize(item.Weight, minWeight, maxWeight, scale);
            var size = minSize + (maxSize - minSize) * t;

            var angle = 0d;
            if (i > 0)
            {
                if (orientation == WordCloudOrientation.Mixed && random.NextDouble() < verticalRatio)
                {
                    angle = -90;
                }
                else if (orientation == WordCloudOrientation.Angled)
                {
                    angle = (random.NextDouble() * 2 - 1) * maxAngle;
                }
            }

            var radians = angle * Math.PI / 180;
            var cos = Math.Abs(Math.Cos(radians));
            var sin = Math.Abs(Math.Sin(radians));
            var startAngle = i == 0 ? 0 : random.NextDouble() * 2 * Math.PI;

            var block = new TextBlock
            {
                Text = item.Text,
                FontFamily = FontFamily,
                FontWeight = FontWeight,
                FontSize = ReferenceFontSize,
                IsTextScaleFactorEnabled = false,
                Foreground = CreateFill(item, i, palette),
                Tag = item
            };

            block.Measure(infinite);
            var referenceWidth = block.DesiredSize.Width;
            var referenceHeight = block.DesiredSize.Height * LineHeightFactor;

            var placed = false;
            Point center = default;

            for (var attempt = 0; attempt < MaxShrinkAttempts && size >= MinimumFontSize; attempt++)
            {
                var factor = size / ReferenceFontSize;
                var textWidth = referenceWidth * factor;
                var textHeight = referenceHeight * factor;
                var boxWidth = textWidth * cos + textHeight * sin + padding * 2;
                var boxHeight = textWidth * sin + textHeight * cos + padding * 2;

                if (TryPlace(grid, shape, boxWidth, boxHeight, w, h, startAngle, aspect, out center))
                {
                    grid.Add(new Rect(center.X - boxWidth / 2, center.Y - boxHeight / 2, boxWidth, boxHeight));
                    placed = true;
                    break;
                }

                size *= 0.88;
            }

            if (!placed)
            {
                continue;
            }

            block.FontSize = size;
            block.Measure(infinite);

            Canvas.SetLeft(block, center.X - block.DesiredSize.Width / 2);
            Canvas.SetTop(block, center.Y - block.DesiredSize.Height / 2);

            if (angle != 0)
            {
                block.RenderTransformOrigin = new Point(0.5, 0.5);
                block.RenderTransform = new RotateTransform { Angle = angle };
            }

            var label = $"{item.Text}: {item.Weight:0.##}";
            ToolTipService.SetToolTip(block, label);
            AutomationProperties.SetName(block, label);

            block.PointerEntered += OnWordPointerEntered;
            block.PointerExited += OnWordPointerExited;
            block.Tapped += OnWordTapped;

            _blocks.Add(block);
            _paletteIndices.Add(i);
            _canvas.Children.Add(block);
        }

        if (IndexOfBlock(_focusedItem) < 0)
        {
            _focusedItem = null;
        }

        _focusRect = new Rectangle
        {
            Stroke = FocusBrush,
            StrokeThickness = 2,
            RadiusX = 4,
            RadiusY = 4,
            IsHitTestVisible = false,
            Visibility = Visibility.Collapsed
        };
        _canvas.Children.Add(_focusRect);

        ApplyVisuals();
        UpdateFocusRect();

        if (animate && _blocks.Count > 0)
        {
            var storyboard = new Storyboard();

            for (var i = 0; i < _blocks.Count; i++)
            {
                AddFadeIn(storyboard, _blocks[i], i);

                if (_underlines.TryGetValue(_blocks[i], out var line))
                {
                    AddFadeIn(storyboard, line, i);
                }
            }

            _fadeStoryboard = storyboard;
            storyboard.Begin();
        }
    }

    private static void AddFadeIn(Storyboard storyboard, UIElement element, int index)
    {
        var delay = TimeSpan.FromMilliseconds(Math.Min(index * 12, 900));
        var animation = new DoubleAnimationUsingKeyFrames { FillBehavior = FillBehavior.Stop };

        animation.KeyFrames.Add(new DiscreteDoubleKeyFrame { KeyTime = KeyTime.FromTimeSpan(TimeSpan.Zero), Value = 0 });
        animation.KeyFrames.Add(new DiscreteDoubleKeyFrame { KeyTime = KeyTime.FromTimeSpan(delay), Value = 0 });
        animation.KeyFrames.Add(new LinearDoubleKeyFrame { KeyTime = KeyTime.FromTimeSpan(delay + FadeDuration), Value = element.Opacity });

        Storyboard.SetTarget(animation, element);
        Storyboard.SetTargetProperty(animation, "Opacity");
        storyboard.Children.Add(animation);
    }

    private static bool TryPlace(OccupancyGrid grid, WordCloudShape shape, double boxWidth, double boxHeight, double w, double h, double start, double aspect, out Point center)
    {
        var limit = Math.Sqrt(w * w + h * h);
        var arcStep = Math.Max(3, Math.Min(boxWidth, boxHeight) / 5);
        var theta = 0d;

        for (var step = 0; step < MaxPlacementSteps; step++)
        {
            var r = RadiusPerRadian * theta;
            if (r > limit)
            {
                break;
            }

            var angle = start + theta;
            var px = w / 2 + r * Math.Cos(angle) * aspect;
            var py = h / 2 + r * Math.Sin(angle);

            theta += arcStep / Math.Max(r, arcStep);

            var rect = new Rect(px - boxWidth / 2, py - boxHeight / 2, boxWidth, boxHeight);

            if (rect.Left < EdgeMargin || rect.Top < EdgeMargin || rect.Right > w - EdgeMargin || rect.Bottom > h - EdgeMargin)
            {
                continue;
            }

            if (shape == WordCloudShape.Ellipse && !FitsEllipse(rect, w, h))
            {
                continue;
            }

            if (!grid.Intersects(rect))
            {
                center = new Point(px, py);
                return true;
            }
        }

        center = default;
        return false;
    }

    private static bool FitsEllipse(Rect rect, double w, double h)
    {
        var cx = w / 2;
        var cy = h / 2;
        var rx = cx - EdgeMargin;
        var ry = cy - EdgeMargin;

        return Inside(rect.Left, rect.Top) && Inside(rect.Right, rect.Top) && Inside(rect.Left, rect.Bottom) && Inside(rect.Right, rect.Bottom);

        bool Inside(double x, double y)
        {
            var dx = (x - cx) / rx;
            var dy = (y - cy) / ry;
            return dx * dx + dy * dy <= 1;
        }
    }

    private void OnWordPointerEntered(object sender, PointerRoutedEventArgs e)
    {
        if (!IsEnabled)
        {
            return;
        }

        _handCursor ??= InputSystemCursor.Create(InputSystemCursorShape.Hand);
        ProtectedCursor = _handCursor;

        _hovered = (TextBlock)sender;
        ApplyVisuals();

        ItemHovered?.Invoke(this, (WordCloudItem)_hovered.Tag);
    }

    private void OnWordPointerExited(object sender, PointerRoutedEventArgs e)
    {
        ProtectedCursor = null!;

        _hovered = null;
        ApplyVisuals();

        ItemHovered?.Invoke(this, null);
    }

    private void OnWordTapped(object sender, TappedRoutedEventArgs e)
    {
        if (!IsEnabled)
        {
            return;
        }

        var item = (WordCloudItem)((TextBlock)sender).Tag;

        _focusedItem = item;
        Focus(FocusState.Pointer);
        UpdateFocusRect();

        ToggleSelection(item);
        ItemInvoked?.Invoke(this, item);
    }

    private sealed partial class OccupancyGrid
    {
        private const double CellSize = 48;

        private readonly Dictionary<(int, int), List<Rect>> _cells = [];

        public bool Intersects(Rect rect)
        {
            foreach (var key in Cells(rect))
            {
                if (!_cells.TryGetValue(key, out var list))
                {
                    continue;
                }

                foreach (var other in list)
                {
                    if (other.Left < rect.Right && other.Right > rect.Left && other.Top < rect.Bottom && other.Bottom > rect.Top)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public void Add(Rect rect)
        {
            foreach (var key in Cells(rect))
            {
                if (!_cells.TryGetValue(key, out var list))
                {
                    list = [];
                    _cells[key] = list;
                }

                list.Add(rect);
            }
        }

        private static IEnumerable<(int, int)> Cells(Rect rect)
        {
            var x0 = (int)Math.Floor(rect.Left / CellSize);
            var x1 = (int)Math.Floor(rect.Right / CellSize);
            var y0 = (int)Math.Floor(rect.Top / CellSize);
            var y1 = (int)Math.Floor(rect.Bottom / CellSize);

            for (var x = x0; x <= x1; x++)
            {
                for (var y = y0; y <= y1; y++)
                {
                    yield return (x, y);
                }
            }
        }
    }
}
