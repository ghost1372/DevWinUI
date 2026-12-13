using System.Collections.Specialized;
using System.ComponentModel;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Markup;
using Windows.System;

namespace DevWinUI;

[ContentProperty(Name = nameof(Items))]
[TemplatePart(Name = RootPartName, Type = typeof(Grid))]
[TemplatePart(Name = ItemsCanvasPartName, Type = typeof(Canvas))]
[TemplatePart(Name = MainButtonPartName, Type = typeof(Button))]
[TemplatePart(Name = MainIconPartName, Type = typeof(FontIcon))]
public sealed partial class SpeedDial : Control
{
    private const string RootPartName = "PART_Root";
    private const string ItemsCanvasPartName = "PART_ItemsCanvas";
    private const string MainButtonPartName = "PART_MainButton";
    private const string MainIconPartName = "PART_MainIcon";

    private const double MainMargin = 12;
    private const double EdgePadding = 12;
    private const double LabelGap = 8;
    private const double ClosedScale = 0.4;

    private readonly List<Entry> _entries = [];
    private readonly HashSet<SpeedDialItem> _subscribed = [];
    private readonly List<SpeedDialItem> _path = [];

    private Grid? _root;
    private Canvas? _itemsCanvas;
    private Button? _mainButton;
    private FontIcon? _mainIcon;
    private RotateTransform? _iconRotate;
    private Storyboard? _storyboard;
    private bool _isTemplateApplied;
    private bool _reverting;

    public SpeedDial()
    {
        DefaultStyleKey = typeof(SpeedDial);
        Items.CollectionChanged += OnItemsChanged;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        KeyDown += OnKeyDown;
    }

    public event TypedEventHandler<SpeedDial, SpeedDialItem>? ItemInvoked;

    public event TypedEventHandler<SpeedDial, SpeedDialOpenCloseEventArgs>? Opening;

    public event TypedEventHandler<SpeedDial, SpeedDialOpenCloseEventArgs>? Closing;

    public event TypedEventHandler<SpeedDial, object?>? Opened;

    public event TypedEventHandler<SpeedDial, object?>? Closed;

    public event TypedEventHandler<SpeedDial, SpeedDialNavigationChangedEventArgs>? NavigationChanged;

    public ObservableCollection<SpeedDialItem> Items { get; } = [];

    public bool IsOpen
    {
        get { return (bool)GetValue(IsOpenProperty); }
        set { SetValue(IsOpenProperty, value); }
    }

    public static readonly DependencyProperty IsOpenProperty =
        DependencyProperty.Register(nameof(IsOpen), typeof(bool), typeof(SpeedDial), new PropertyMetadata(false, OnIsOpenChanged));

    public SpeedDialMode Mode
    {
        get { return (SpeedDialMode)GetValue(ModeProperty); }
        set { SetValue(ModeProperty, value); }
    }

    public static readonly DependencyProperty ModeProperty =
        DependencyProperty.Register(nameof(Mode), typeof(SpeedDialMode), typeof(SpeedDial), new PropertyMetadata(SpeedDialMode.Arc, OnLayoutPropertyChanged));

    public double ItemSize
    {
        get { return (double)GetValue(ItemSizeProperty); }
        set { SetValue(ItemSizeProperty, value); }
    }

    public static readonly DependencyProperty ItemSizeProperty =
        DependencyProperty.Register(nameof(ItemSize), typeof(double), typeof(SpeedDial), new PropertyMetadata(44.0, OnLayoutPropertyChanged));

    public double MainButtonSize
    {
        get { return (double)GetValue(MainButtonSizeProperty); }
        set { SetValue(MainButtonSizeProperty, value); }
    }

    public static readonly DependencyProperty MainButtonSizeProperty =
        DependencyProperty.Register(nameof(MainButtonSize), typeof(double), typeof(SpeedDial), new PropertyMetadata(56.0, OnLayoutPropertyChanged));

    public double ItemSpacing
    {
        get { return (double)GetValue(ItemSpacingProperty); }
        set { SetValue(ItemSpacingProperty, value); }
    }

    public static readonly DependencyProperty ItemSpacingProperty =
        DependencyProperty.Register(nameof(ItemSpacing), typeof(double), typeof(SpeedDial), new PropertyMetadata(8.0, OnLayoutPropertyChanged));

    public double Radius
    {
        get { return (double)GetValue(RadiusProperty); }
        set { SetValue(RadiusProperty, value); }
    }

    public static readonly DependencyProperty RadiusProperty =
        DependencyProperty.Register(nameof(Radius), typeof(double), typeof(SpeedDial), new PropertyMetadata(double.NaN, OnLayoutPropertyChanged));

    public double MainSpacing
    {
        get { return (double)GetValue(MainSpacingProperty); }
        set { SetValue(MainSpacingProperty, value); }
    }

    public static readonly DependencyProperty MainSpacingProperty =
        DependencyProperty.Register(nameof(MainSpacing), typeof(double), typeof(SpeedDial), new PropertyMetadata(double.NaN, OnLayoutPropertyChanged));

    public SpeedDialAnimation AnimationStyle
    {
        get { return (SpeedDialAnimation)GetValue(AnimationStyleProperty); }
        set { SetValue(AnimationStyleProperty, value); }
    }

    public static readonly DependencyProperty AnimationStyleProperty =
        DependencyProperty.Register(nameof(AnimationStyle), typeof(SpeedDialAnimation), typeof(SpeedDial), new PropertyMetadata(SpeedDialAnimation.Fan, OnAnimationStyleChanged));

    public double AnimationDuration
    {
        get { return (double)GetValue(AnimationDurationProperty); }
        set { SetValue(AnimationDurationProperty, value); }
    }

    public static readonly DependencyProperty AnimationDurationProperty =
        DependencyProperty.Register(nameof(AnimationDuration), typeof(double), typeof(SpeedDial), new PropertyMetadata(240.0));

    public double StaggerDelay
    {
        get { return (double)GetValue(StaggerDelayProperty); }
        set { SetValue(StaggerDelayProperty, value); }
    }

    public static readonly DependencyProperty StaggerDelayProperty =
        DependencyProperty.Register(nameof(StaggerDelay), typeof(double), typeof(SpeedDial), new PropertyMetadata(40.0));

    public bool ShowLabels
    {
        get { return (bool)GetValue(ShowLabelsProperty); }
        set { SetValue(ShowLabelsProperty, value); }
    }

    public static readonly DependencyProperty ShowLabelsProperty =
        DependencyProperty.Register(nameof(ShowLabels), typeof(bool), typeof(SpeedDial), new PropertyMetadata(false, OnLayoutPropertyChanged));

    public string Glyph
    {
        get { return (string)GetValue(GlyphProperty); }
        set { SetValue(GlyphProperty, value); }
    }

    public static readonly DependencyProperty GlyphProperty =
        DependencyProperty.Register(nameof(Glyph), typeof(string), typeof(SpeedDial), new PropertyMetadata("\uE710", OnIconPropertyChanged));

    public string? OpenGlyph
    {
        get { return (string?)GetValue(OpenGlyphProperty); }
        set { SetValue(OpenGlyphProperty, value); }
    }

    public static readonly DependencyProperty OpenGlyphProperty =
        DependencyProperty.Register(nameof(OpenGlyph), typeof(string), typeof(SpeedDial), new PropertyMetadata(null, OnIconPropertyChanged));

    public string BackGlyph
    {
        get { return (string)GetValue(BackGlyphProperty); }
        set { SetValue(BackGlyphProperty, value); }
    }

    public static readonly DependencyProperty BackGlyphProperty =
        DependencyProperty.Register(nameof(BackGlyph), typeof(string), typeof(SpeedDial), new PropertyMetadata("\uE72B", OnIconPropertyChanged));

    public double OpenIconRotation
    {
        get { return (double)GetValue(OpenIconRotationProperty); }
        set { SetValue(OpenIconRotationProperty, value); }
    }

    public static readonly DependencyProperty OpenIconRotationProperty =
        DependencyProperty.Register(nameof(OpenIconRotation), typeof(double), typeof(SpeedDial), new PropertyMetadata(45.0, OnIconPropertyChanged));

    public bool IsAnimated
    {
        get { return (bool)GetValue(IsAnimatedProperty); }
        set { SetValue(IsAnimatedProperty, value); }
    }

    public static readonly DependencyProperty IsAnimatedProperty =
        DependencyProperty.Register(nameof(IsAnimated), typeof(bool), typeof(SpeedDial), new PropertyMetadata(true));

    public bool CloseOnItemInvoked
    {
        get { return (bool)GetValue(CloseOnItemInvokedProperty); }
        set { SetValue(CloseOnItemInvokedProperty, value); }
    }

    public static readonly DependencyProperty CloseOnItemInvokedProperty =
        DependencyProperty.Register(nameof(CloseOnItemInvoked), typeof(bool), typeof(SpeedDial), new PropertyMetadata(true));

    public string MainLabel
    {
        get { return (string)GetValue(MainLabelProperty); }
        set { SetValue(MainLabelProperty, value); }
    }

    public static readonly DependencyProperty MainLabelProperty =
        DependencyProperty.Register(nameof(MainLabel), typeof(string), typeof(SpeedDial), new PropertyMetadata(Strings.SpeedDial_MainLabel.GetLocalized(), OnMainLabelChanged));

    public Brush? LabelBackground
    {
        get { return (Brush?)GetValue(LabelBackgroundProperty); }
        set { SetValue(LabelBackgroundProperty, value); }
    }

    public static readonly DependencyProperty LabelBackgroundProperty =
        DependencyProperty.Register(nameof(LabelBackground), typeof(Brush), typeof(SpeedDial), new PropertyMetadata(null, OnLabelBrushChanged));

    public Brush? LabelBorderBrush
    {
        get { return (Brush?)GetValue(LabelBorderBrushProperty); }
        set { SetValue(LabelBorderBrushProperty, value); }
    }

    public static readonly DependencyProperty LabelBorderBrushProperty =
        DependencyProperty.Register(nameof(LabelBorderBrush), typeof(Brush), typeof(SpeedDial), new PropertyMetadata(null, OnLabelBrushChanged));

    public SpeedDialItem? CurrentGroup => _path.Count > 0 ? _path[^1] : null;

    public int Depth => _path.Count;

    public void Open() => IsOpen = true;

    public void Close() => IsOpen = false;

    public void Toggle() => IsOpen = !IsOpen;

    public bool GoBack()
    {
        if (!IsOpen || _path.Count == 0)
        {
            return false;
        }

        var old = CurrentGroup;
        _path.RemoveAt(_path.Count - 1);
        NavigationChanged?.Invoke(this, new SpeedDialNavigationChangedEventArgs(old, CurrentGroup, _path.Count));
        Animate(raiseOpenClose: false);
        return true;
    }

    private bool IsReady => IsLoaded && _isTemplateApplied;

    private double ItemDiameter => Math.Max(16, ItemSize);

    private double MainDiameter => Math.Max(24, MainButtonSize);

    private double Gap => Math.Max(0, ItemSpacing);

    private double MainGap => double.IsNaN(MainSpacing) ? 12 : Math.Max(0, MainSpacing);

    private bool LabelsVisible => ShowLabels && Mode == SpeedDialMode.Vertical;

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _storyboard?.Stop();

        _mainButton?.Click -= OnMainButtonClick;

        _root = GetTemplateChild(RootPartName) as Grid;
        _itemsCanvas = GetTemplateChild(ItemsCanvasPartName) as Canvas;
        _mainButton = GetTemplateChild(MainButtonPartName) as Button;
        _mainIcon = GetTemplateChild(MainIconPartName) as FontIcon;
        _iconRotate = null;

        if (_mainIcon is not null)
        {
            _iconRotate = new RotateTransform();
            _mainIcon.RenderTransform = _iconRotate;
        }

        _mainButton?.Click += OnMainButtonClick;

        _isTemplateApplied = _root is not null && _itemsCanvas is not null && _mainButton is not null && _mainIcon is not null;

        if (IsReady)
        {
            ApplyMainLabel();
            Rebuild();
        }
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new SpeedDialAutomationPeer(this);
    }

    private static void OnIsOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dial = (SpeedDial)d;
        if (dial._reverting)
        {
            return;
        }

        var open = (bool)e.NewValue;

        if (dial.IsReady)
        {
            var args = new SpeedDialOpenCloseEventArgs();
            if (open)
            {
                dial.Opening?.Invoke(dial, args);
            }
            else
            {
                dial.Closing?.Invoke(dial, args);
            }

            if (args.Cancel)
            {
                dial._reverting = true;
                dial.SetValue(IsOpenProperty, e.OldValue);
                dial._reverting = false;
                return;
            }
        }

        if (AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged) &&
            FrameworkElementAutomationPeer.FromElement(dial) is SpeedDialAutomationPeer peer)
        {
            peer.RaiseExpandCollapseChanged((bool)e.OldValue, open);
        }

        if (!open)
        {
            dial.ResetPath();
        }

        if (dial.IsReady)
        {
            dial.Animate(raiseOpenClose: true);
        }
    }

    private static void OnLayoutPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dial = (SpeedDial)d;
        if (dial.IsReady)
        {
            dial.Rebuild();
        }
    }

    private static void OnIconPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dial = (SpeedDial)d;
        if (dial.IsReady)
        {
            dial.UpdateMainIcon(null);
        }
    }

    private static void OnAnimationStyleChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dial = (SpeedDial)d;
        if (dial.IsReady)
        {
            dial.ApplyState();
        }
    }

    private static void OnMainLabelChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dial = (SpeedDial)d;
        if (dial._mainButton is not null)
        {
            dial.ApplyMainLabel();
        }
    }

    private static void OnLabelBrushChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var dial = (SpeedDial)d;
        foreach (var entry in dial._entries)
        {
            if (entry.Label is not null)
            {
                entry.Label.Background = dial.LabelBackground;
                entry.Label.BorderBrush = dial.LabelBorderBrush;
            }
        }
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (_isTemplateApplied)
        {
            ApplyMainLabel();
            Rebuild();
        }
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _storyboard?.Stop();
    }

    private void OnItemsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (IsReady)
        {
            Rebuild();
        }
    }

    private void OnItemPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (!IsReady || sender is not SpeedDialItem item)
        {
            return;
        }

        var entry = _entries.FirstOrDefault(x => ReferenceEquals(x.Item, item));
        if (entry is null)
        {
            return;
        }

        switch (e.PropertyName)
        {
            case nameof(SpeedDialItem.Glyph):
                ((FontIcon)entry.Button.Content).Glyph = item.Glyph;
                break;
            case nameof(SpeedDialItem.Label):
                if (entry.Label is not null)
                {
                    Rebuild();
                }
                else
                {
                    ApplyItemLabel(entry);
                }
                break;
            case nameof(SpeedDialItem.IsEnabled):
                entry.Button.IsEnabled = item.IsEnabled;
                break;
        }
    }

    private void OnMainButtonClick(object sender, RoutedEventArgs e)
    {
        if (!IsOpen)
        {
            IsOpen = true;
        }
        else if (!GoBack())
        {
            IsOpen = false;
        }
    }

    private void OnItemClick(object sender, RoutedEventArgs e)
    {
        var entry = (Entry)((Button)sender).Tag;
        var item = entry.Item;

        if (item.Children.Count > 0)
        {
            _path.Add(item);
            NavigationChanged?.Invoke(this, new SpeedDialNavigationChangedEventArgs(entry.Parent, item, _path.Count));
            Animate(raiseOpenClose: false);
            return;
        }

        if (CloseOnItemInvoked)
        {
            IsOpen = false;
        }

        ItemInvoked?.Invoke(this, item);
    }

    private void OnKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key != VirtualKey.Escape || !IsOpen)
        {
            return;
        }

        e.Handled = true;
        if (!GoBack())
        {
            IsOpen = false;
        }
    }

    private void ResetPath()
    {
        if (_path.Count == 0)
        {
            return;
        }

        var old = CurrentGroup;
        _path.Clear();
        NavigationChanged?.Invoke(this, new SpeedDialNavigationChangedEventArgs(old, null, 0));
    }

    private void ApplyMainLabel()
    {
        if (_mainButton is null)
        {
            return;
        }

        AutomationProperties.SetName(_mainButton, MainLabel);
        ToolTipService.SetToolTip(_mainButton, MainLabel);
    }

    private static void ApplyItemLabel(Entry entry)
    {
        ToolTipService.SetToolTip(entry.Button, entry.Item.Label);
        AutomationProperties.SetName(entry.Button, entry.Item.Label);
    }

    private void Rebuild()
    {
        if (_itemsCanvas is null)
        {
            return;
        }

        _storyboard?.Stop();

        foreach (var item in _subscribed)
        {
            item.PropertyChanged -= OnItemPropertyChanged;
            item.Children.CollectionChanged -= OnItemsChanged;
        }

        _subscribed.Clear();
        _entries.Clear();
        _itemsCanvas.Children.Clear();

        BuildGroup(_itemsCanvas, Items, null);

        if (_path.Any(p => !_subscribed.Contains(p) || p.Children.Count == 0))
        {
            ResetPath();
        }

        ApplyLayout();
        ApplyState();
    }

    private void BuildGroup(Canvas canvas, ObservableCollection<SpeedDialItem> items, SpeedDialItem? parent)
    {
        for (var i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (!_subscribed.Add(item))
            {
                continue;
            }

            item.PropertyChanged += OnItemPropertyChanged;
            item.Children.CollectionChanged += OnItemsChanged;

            var entry = CreateEntry(item, parent, i, items.Count);
            _entries.Add(entry);

            if (entry.Label is not null)
            {
                canvas.Children.Add(entry.Label);
            }

            canvas.Children.Add(entry.Button);

            if (item.Children.Count > 0)
            {
                BuildGroup(canvas, item.Children, item);
            }
        }
    }

    private Entry CreateEntry(SpeedDialItem item, SpeedDialItem? parent, int index, int count)
    {
        var size = ItemDiameter;
        var (x, y) = Offset(index, count);

        var entry = new Entry(item, parent, index, count) { OffsetX = x, OffsetY = y };

        var button = new Button
        {
            Width = size,
            Height = size,
            Padding = new Thickness(0),
            CornerRadius = new CornerRadius(size / 2),
            Content = new FontIcon { Glyph = item.Glyph, FontSize = Math.Max(12, size * 0.4) },
            IsEnabled = item.IsEnabled,
            Tag = entry,
            RenderTransformOrigin = new Point(0.5, 0.5),
            RenderTransform = entry.ButtonTransform,
        };
        button.Click += OnItemClick;
        entry.Button = button;
        ApplyItemLabel(entry);

        if (LabelsVisible)
        {
            var text = new TextBlock
            {
                Text = item.Label,
                TextWrapping = TextWrapping.NoWrap,
                Style = (Style)Application.Current.Resources["CaptionTextBlockStyle"],
            };

            var label = new Border
            {
                Background = LabelBackground,
                BorderBrush = LabelBorderBrush,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(10, 4, 10, 4),
                Child = text,
                Opacity = 0,
                IsHitTestVisible = false,
                RenderTransform = entry.LabelTransform,
            };

            label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            entry.Label = label;
            entry.LabelWidth = label.DesiredSize.Width;
            entry.LabelHeight = label.DesiredSize.Height;
        }

        return entry;
    }

    private void ApplyLayout()
    {
        if (_root is null || _mainButton is null || _mainIcon is null)
        {
            return;
        }

        var main = MainDiameter;
        var size = ItemDiameter;
        double left = 0;
        double up = 0;

        foreach (var entry in _entries)
        {
            left = Math.Max(left, -entry.OffsetX + size / 2);
            up = Math.Max(up, -entry.OffsetY + size / 2);

            if (entry.Label is not null)
            {
                left = Math.Max(left, -entry.OffsetX + size / 2 + LabelGap + entry.LabelWidth);
            }
        }

        var centerX = Math.Max(left + EdgePadding, main / 2 + MainMargin);
        var centerY = Math.Max(up + EdgePadding, main / 2 + MainMargin);
        var width = centerX + main / 2 + MainMargin;
        var height = centerY + main / 2 + MainMargin;

        _root.Width = width;
        _root.Height = height;
        _mainButton.Width = main;
        _mainButton.Height = main;
        _mainButton.CornerRadius = new CornerRadius(main / 2);
        _mainIcon.FontSize = Math.Max(12, main * 0.4);

        foreach (var entry in _entries)
        {
            Canvas.SetLeft(entry.Button, centerX - size / 2);
            Canvas.SetTop(entry.Button, centerY - size / 2);

            if (entry.Label is not null)
            {
                Canvas.SetLeft(entry.Label, centerX - size / 2 - LabelGap - entry.LabelWidth);
                Canvas.SetTop(entry.Label, centerY - entry.LabelHeight / 2);
            }
        }
    }

    private (double X, double Y) Offset(int index, int count)
    {
        var main = MainDiameter;
        var size = ItemDiameter;

        var nearest = main / 2 + MainGap + size / 2;

        if (Mode == SpeedDialMode.Vertical)
        {
            return (0, -(nearest + index * (size + Gap)));
        }

        var radius = double.IsNaN(Radius) ? nearest : Math.Max(Radius, nearest);

        if (count > 1)
        {
            var step = Math.PI / 2 / (count - 1);
            radius = Math.Max(radius, (size + Gap) / (2 * Math.Sin(step / 2)));
        }

        return OnArc(radius, index, count);
    }

    private static (double X, double Y) OnArc(double radius, int index, int count)
    {
        var degrees = count == 1 ? 225 : 180 + 90.0 * index / (count - 1);
        var radians = degrees * Math.PI / 180;
        return (radius * Math.Cos(radians), radius * Math.Sin(radians));
    }

    private bool ShouldShow(Entry entry) => IsOpen && ReferenceEquals(entry.Parent, CurrentGroup);

    private void ApplyState()
    {
        _storyboard?.Stop();

        foreach (var entry in _entries)
        {
            var show = ShouldShow(entry);
            entry.Shown = show;

            var (x, y, scale) = StateOf(entry, show);
            entry.ButtonTransform.TranslateX = x;
            entry.ButtonTransform.TranslateY = y;
            entry.ButtonTransform.ScaleX = scale;
            entry.ButtonTransform.ScaleY = scale;
            entry.Button.Opacity = show ? 1 : 0;
            entry.Button.IsHitTestVisible = show;
            entry.Button.IsTabStop = show;

            if (entry.Label is not null)
            {
                entry.LabelTransform.TranslateY = y;
                entry.Label.Opacity = show ? 1 : 0;
            }
        }

        UpdateMainIcon(null);
    }

    private (double X, double Y, double Scale) StateOf(Entry entry, bool show)
    {
        if (show)
        {
            return (entry.OffsetX, entry.OffsetY, 1.0);
        }

        var fromMain = AnimationStyle is SpeedDialAnimation.Fan or SpeedDialAnimation.Slide;
        var scales = AnimationStyle is SpeedDialAnimation.Fan or SpeedDialAnimation.Pop;
        return (fromMain ? 0 : entry.OffsetX, fromMain ? 0 : entry.OffsetY, scales ? ClosedScale : 1.0);
    }

    private void UpdateMainIcon(Storyboard? storyboard)
    {
        if (_mainIcon is null || _iconRotate is null)
        {
            return;
        }

        string? glyph;
        double angle;

        if (!IsOpen)
        {
            glyph = Glyph;
            angle = 0;
        }
        else if (_path.Count > 0)
        {
            glyph = BackGlyph;
            angle = 0;
        }
        else if (!string.IsNullOrEmpty(OpenGlyph))
        {
            glyph = OpenGlyph;
            angle = 0;
        }
        else
        {
            glyph = Glyph;
            angle = OpenIconRotation;
        }

        _mainIcon.Glyph = glyph ?? string.Empty;

        if (storyboard is null)
        {
            _iconRotate.Angle = angle;
            return;
        }

        AddAnimation(storyboard, _iconRotate, nameof(RotateTransform.Angle), angle, 0, 250, IsOpen);
    }

    private void Animate(bool raiseOpenClose)
    {
        if (!IsAnimated)
        {
            ApplyState();
            if (raiseOpenClose)
            {
                RaiseOpenedOrClosed();
            }
            return;
        }

        var changes = new List<(Entry Entry, bool Show)>();
        foreach (var entry in _entries)
        {
            var show = ShouldShow(entry);
            if (show != entry.Shown)
            {
                changes.Add((entry, show));
            }
        }

        var anyHiding = changes.Any(c => !c.Show);
        var storyboard = new Storyboard();
        UpdateMainIcon(storyboard);

        foreach (var (entry, show) in changes)
        {
            var stagger = (int)Math.Max(0, StaggerDelay);
            var duration = (int)Math.Max(0, AnimationDuration);
            var fade = duration * 2 / 3;

            var delay = show
                ? entry.Index * stagger + (anyHiding ? 100 : 0)
                : (entry.Count - 1 - entry.Index) * stagger * 3 / 4;

            var (dx, dy, scale) = StateOf(entry, show);

            entry.Shown = show;
            entry.Button.IsHitTestVisible = show;
            entry.Button.IsTabStop = show;

            AddAnimation(storyboard, entry.ButtonTransform, nameof(CompositeTransform.TranslateX), dx, delay, duration, show);
            AddAnimation(storyboard, entry.ButtonTransform, nameof(CompositeTransform.TranslateY), dy, delay, duration, show);
            AddAnimation(storyboard, entry.ButtonTransform, nameof(CompositeTransform.ScaleX), scale, delay, duration, show);
            AddAnimation(storyboard, entry.ButtonTransform, nameof(CompositeTransform.ScaleY), scale, delay, duration, show);
            AddAnimation(storyboard, entry.Button, nameof(Opacity), show ? 1 : 0, delay, fade, show);

            if (entry.Label is not null)
            {
                AddAnimation(storyboard, entry.LabelTransform, nameof(CompositeTransform.TranslateY), dy, delay, duration, show);
                AddAnimation(storyboard, entry.Label, nameof(Opacity), show ? 1 : 0, delay, fade, show);
            }
        }

        _storyboard = storyboard;

        if (raiseOpenClose)
        {
            storyboard.Completed += (_, _) =>
            {
                if (ReferenceEquals(_storyboard, storyboard))
                {
                    RaiseOpenedOrClosed();
                }
            };
        }

        storyboard.Begin();
    }

    private void RaiseOpenedOrClosed()
    {
        if (IsOpen)
        {
            Opened?.Invoke(this, null);
        }
        else
        {
            Closed?.Invoke(this, null);
        }
    }

    private void AddAnimation(
        Storyboard storyboard,
        DependencyObject target,
        string property,
        double to,
        int delayMs,
        int durationMs,
        bool opening)
    {
        var overshoot = opening && AnimationStyle is SpeedDialAnimation.Fan or SpeedDialAnimation.Pop;

        EasingFunctionBase easing = overshoot
            ? new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.6 }
            : new CubicEase { EasingMode = opening ? EasingMode.EaseOut : EasingMode.EaseIn };

        var animation = new DoubleAnimation
        {
            To = to,
            BeginTime = TimeSpan.FromMilliseconds(delayMs),
            Duration = TimeSpan.FromMilliseconds(durationMs),
            EasingFunction = easing,
        };

        Storyboard.SetTarget(animation, target);
        Storyboard.SetTargetProperty(animation, property);
        storyboard.Children.Add(animation);
    }

    private sealed partial class Entry(SpeedDialItem item, SpeedDialItem? parent, int index, int count)
    {
        public SpeedDialItem Item { get; } = item;

        public SpeedDialItem? Parent { get; } = parent;

        public int Index { get; } = index;

        public int Count { get; } = count;

        public Button Button { get; set; } = null!;

        public Border? Label { get; set; }

        public CompositeTransform ButtonTransform { get; } = new();

        public CompositeTransform LabelTransform { get; } = new();

        public double OffsetX { get; set; }

        public double OffsetY { get; set; }

        public double LabelWidth { get; set; }

        public double LabelHeight { get; set; }

        public bool Shown { get; set; }
    }
}
