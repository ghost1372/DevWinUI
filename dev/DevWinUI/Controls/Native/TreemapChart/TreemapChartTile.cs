using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Input;
using System.Globalization;
using System.Runtime.InteropServices;
using Windows.System;
using DispatcherQueueTimer = Microsoft.UI.Dispatching.DispatcherQueueTimer;

namespace DevWinUI;

public partial class TreemapChartTile : Control
{
    internal const int MetricStepCount = 7;
    internal const int PaletteCount = 8;
    internal const int AccentPaletteCount = 6;

    private const double CompactWidth = 96;
    private const double CompactHeight = 48;
    private const double MinimalWidth = 48;
    private const double MinimalHeight = 28;
    private const double FullHeight = 72;
    private const double GroupMinimalHeight = 24;
    private const double GroupPercentWidth = 150;
    private const double GroupColorValueWidth = 210;
    private const double FocusInset = 4;

    private bool _isPointerOver;
    private bool _isPressed;
    private bool _isFocused;
    private bool _isEntering;
    private bool _hasLastClick;
    private long _lastClickTick;
    private Windows.Foundation.Point _lastClickPosition;
    private ToolTip? _toolTip;
    private DispatcherQueueTimer? _entranceTimer;

    public TreemapChartTile()
    {
        DefaultStyleKey = typeof(TreemapChartTile);
        Loaded += OnTileLoaded;
        Unloaded += OnTileUnloaded;
        SizeChanged += OnTileSizeChanged;
        IsEnabledChanged += OnTileIsEnabledChanged;
        RegisterPropertyChangedCallback(CornerRadiusProperty, OnCornerRadiusChanged);
    }

    public event RoutedEventHandler? Click;

    public event RoutedEventHandler? DoubleClick;

    public TreemapChartItem? Item
    {
        get { return (TreemapChartItem?)GetValue(ItemProperty); }
        set { SetValue(ItemProperty, value); }
    }

    public static readonly DependencyProperty ItemProperty =
        DependencyProperty.Register(nameof(Item), typeof(TreemapChartItem), typeof(TreemapChartTile), new PropertyMetadata(null));

    public string? Label
    {
        get { return (string?)GetValue(LabelProperty); }
        set { SetValue(LabelProperty, value); }
    }

    public static readonly DependencyProperty LabelProperty =
        DependencyProperty.Register(nameof(Label), typeof(string), typeof(TreemapChartTile), new PropertyMetadata(null, OnLabelChanged));

    public double Value
    {
        get { return (double)GetValue(ValueProperty); }
        set { SetValue(ValueProperty, value); }
    }

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(nameof(Value), typeof(double), typeof(TreemapChartTile), new PropertyMetadata(0d, OnValueChanged));

    public string? ValueText
    {
        get { return (string?)GetValue(ValueTextProperty); }
        private set { SetValue(ValueTextProperty, value); }
    }

    public static readonly DependencyProperty ValueTextProperty =
        DependencyProperty.Register(nameof(ValueText), typeof(string), typeof(TreemapChartTile), new PropertyMetadata(null, OnValueTextChanged));

    public string ValueFormat
    {
        get { return (string)GetValue(ValueFormatProperty); }
        set { SetValue(ValueFormatProperty, value); }
    }

    public static readonly DependencyProperty ValueFormatProperty =
        DependencyProperty.Register(nameof(ValueFormat), typeof(string), typeof(TreemapChartTile), new PropertyMetadata("N0", OnValueFormatChanged));

    public double ColorValue
    {
        get { return (double)GetValue(ColorValueProperty); }
        set { SetValue(ColorValueProperty, value); }
    }

    public static readonly DependencyProperty ColorValueProperty =
        DependencyProperty.Register(nameof(ColorValue), typeof(double), typeof(TreemapChartTile), new PropertyMetadata(double.NaN, OnColorValueChanged));

    public string? ColorValueText
    {
        get { return (string?)GetValue(ColorValueTextProperty); }
        private set { SetValue(ColorValueTextProperty, value); }
    }

    public static readonly DependencyProperty ColorValueTextProperty =
        DependencyProperty.Register(nameof(ColorValueText), typeof(string), typeof(TreemapChartTile), new PropertyMetadata(null, OnColorValueTextChanged));

    public string ColorValueFormat
    {
        get { return (string)GetValue(ColorValueFormatProperty); }
        set { SetValue(ColorValueFormatProperty, value); }
    }

    public static readonly DependencyProperty ColorValueFormatProperty =
        DependencyProperty.Register(nameof(ColorValueFormat), typeof(string), typeof(TreemapChartTile), new PropertyMetadata("+0.##;-0.##;0", OnColorValueFormatChanged));

    public bool ShowColorValue
    {
        get { return (bool)GetValue(ShowColorValueProperty); }
        set { SetValue(ShowColorValueProperty, value); }
    }

    public static readonly DependencyProperty ShowColorValueProperty =
        DependencyProperty.Register(nameof(ShowColorValue), typeof(bool), typeof(TreemapChartTile), new PropertyMetadata(true, OnVisualStateChanged));

    public int MetricStep
    {
        get { return (int)GetValue(MetricStepProperty); }
        set { SetValue(MetricStepProperty, value); }
    }

    public static readonly DependencyProperty MetricStepProperty =
        DependencyProperty.Register(nameof(MetricStep), typeof(int), typeof(TreemapChartTile), new PropertyMetadata(0, OnFillChanged));

    public TreemapChartColorScale ColorScale
    {
        get { return (TreemapChartColorScale)GetValue(ColorScaleProperty); }
        set { SetValue(ColorScaleProperty, value); }
    }

    public static readonly DependencyProperty ColorScaleProperty =
        DependencyProperty.Register(nameof(ColorScale), typeof(TreemapChartColorScale), typeof(TreemapChartTile), new PropertyMetadata(TreemapChartColorScale.Diverging, OnFillChanged));

    public object? Group
    {
        get { return GetValue(GroupProperty); }
        set { SetValue(GroupProperty, value); }
    }

    public static readonly DependencyProperty GroupProperty =
        DependencyProperty.Register(nameof(Group), typeof(object), typeof(TreemapChartTile), new PropertyMetadata(null));

    public Brush? Fill
    {
        get { return (Brush?)GetValue(FillProperty); }
        set { SetValue(FillProperty, value); }
    }

    public static readonly DependencyProperty FillProperty =
        DependencyProperty.Register(nameof(Fill), typeof(Brush), typeof(TreemapChartTile), new PropertyMetadata(null, OnVisualStateChanged));

    public int PaletteIndex
    {
        get { return (int)GetValue(PaletteIndexProperty); }
        set { SetValue(PaletteIndexProperty, value); }
    }

    public static readonly DependencyProperty PaletteIndexProperty =
        DependencyProperty.Register(nameof(PaletteIndex), typeof(int), typeof(TreemapChartTile), new PropertyMetadata(0, OnFillChanged));

    public TreemapChartPaletteMode PaletteMode
    {
        get { return (TreemapChartPaletteMode)GetValue(PaletteModeProperty); }
        set { SetValue(PaletteModeProperty, value); }
    }

    public static readonly DependencyProperty PaletteModeProperty =
        DependencyProperty.Register(nameof(PaletteMode), typeof(TreemapChartPaletteMode), typeof(TreemapChartTile), new PropertyMetadata(TreemapChartPaletteMode.Default, OnFillChanged));

    public DataTemplate? ItemTemplate
    {
        get { return (DataTemplate?)GetValue(ItemTemplateProperty); }
        set { SetValue(ItemTemplateProperty, value); }
    }

    public static readonly DependencyProperty ItemTemplateProperty =
        DependencyProperty.Register(nameof(ItemTemplate), typeof(DataTemplate), typeof(TreemapChartTile), new PropertyMetadata(null, OnVisualStateChanged));

    public bool IsSelected
    {
        get { return (bool)GetValue(IsSelectedProperty); }
        set { SetValue(IsSelectedProperty, value); }
    }

    public static readonly DependencyProperty IsSelectedProperty =
        DependencyProperty.Register(nameof(IsSelected), typeof(bool), typeof(TreemapChartTile), new PropertyMetadata(false, OnVisualStateChanged));

    public bool IsDimmed
    {
        get { return (bool)GetValue(IsDimmedProperty); }
        set { SetValue(IsDimmedProperty, value); }
    }

    public static readonly DependencyProperty IsDimmedProperty =
        DependencyProperty.Register(nameof(IsDimmed), typeof(bool), typeof(TreemapChartTile), new PropertyMetadata(false, OnVisualStateChanged));

    public bool IsGroup
    {
        get { return (bool)GetValue(IsGroupProperty); }
        set { SetValue(IsGroupProperty, value); }
    }

    public static readonly DependencyProperty IsGroupProperty =
        DependencyProperty.Register(nameof(IsGroup), typeof(bool), typeof(TreemapChartTile), new PropertyMetadata(false, OnVisualStateChanged));

    public bool CanDrillDown
    {
        get { return (bool)GetValue(CanDrillDownProperty); }
        set { SetValue(CanDrillDownProperty, value); }
    }

    public static readonly DependencyProperty CanDrillDownProperty =
        DependencyProperty.Register(nameof(CanDrillDown), typeof(bool), typeof(TreemapChartTile), new PropertyMetadata(false, OnCanDrillDownChanged));

    public bool ShowValue
    {
        get { return (bool)GetValue(ShowValueProperty); }
        set { SetValue(ShowValueProperty, value); }
    }

    public static readonly DependencyProperty ShowValueProperty =
        DependencyProperty.Register(nameof(ShowValue), typeof(bool), typeof(TreemapChartTile), new PropertyMetadata(true, OnVisualStateChanged));

    public bool ShowHeader
    {
        get { return (bool)GetValue(ShowHeaderProperty); }
        set { SetValue(ShowHeaderProperty, value); }
    }

    public static readonly DependencyProperty ShowHeaderProperty =
        DependencyProperty.Register(nameof(ShowHeader), typeof(bool), typeof(TreemapChartTile), new PropertyMetadata(true, OnVisualStateChanged));

    public double Percent
    {
        get { return (double)GetValue(PercentProperty); }
        set { SetValue(PercentProperty, value); }
    }

    public static readonly DependencyProperty PercentProperty =
        DependencyProperty.Register(nameof(Percent), typeof(double), typeof(TreemapChartTile), new PropertyMetadata(double.NaN, OnPercentChanged));

    public string? PercentText
    {
        get { return (string?)GetValue(PercentTextProperty); }
        private set { SetValue(PercentTextProperty, value); }
    }

    public static readonly DependencyProperty PercentTextProperty =
        DependencyProperty.Register(nameof(PercentText), typeof(string), typeof(TreemapChartTile), new PropertyMetadata(null, OnPercentTextChanged));

    public string PercentFormat
    {
        get { return (string)GetValue(PercentFormatProperty); }
        set { SetValue(PercentFormatProperty, value); }
    }

    public static readonly DependencyProperty PercentFormatProperty =
        DependencyProperty.Register(nameof(PercentFormat), typeof(string), typeof(TreemapChartTile), new PropertyMetadata("P1", OnPercentFormatChanged));

    public bool ShowPercent
    {
        get { return (bool)GetValue(ShowPercentProperty); }
        set { SetValue(ShowPercentProperty, value); }
    }

    public static readonly DependencyProperty ShowPercentProperty =
        DependencyProperty.Register(nameof(ShowPercent), typeof(bool), typeof(TreemapChartTile), new PropertyMetadata(false, OnVisualStateChanged));

    public double GroupPercent
    {
        get { return (double)GetValue(GroupPercentProperty); }
        set { SetValue(GroupPercentProperty, value); }
    }

    public static readonly DependencyProperty GroupPercentProperty =
        DependencyProperty.Register(nameof(GroupPercent), typeof(double), typeof(TreemapChartTile), new PropertyMetadata(double.NaN));

    public string? GroupLabel
    {
        get { return (string?)GetValue(GroupLabelProperty); }
        set { SetValue(GroupLabelProperty, value); }
    }

    public static readonly DependencyProperty GroupLabelProperty =
        DependencyProperty.Register(nameof(GroupLabel), typeof(string), typeof(TreemapChartTile), new PropertyMetadata(null));

    public double HeaderHeight
    {
        get { return (double)GetValue(HeaderHeightProperty); }
        set { SetValue(HeaderHeightProperty, value); }
    }

    public static readonly DependencyProperty HeaderHeightProperty =
        DependencyProperty.Register(nameof(HeaderHeight), typeof(double), typeof(TreemapChartTile), new PropertyMetadata(28d));

    public CornerRadius FocusCornerRadius
    {
        get { return (CornerRadius)GetValue(FocusCornerRadiusProperty); }
        private set { SetValue(FocusCornerRadiusProperty, value); }
    }

    public static readonly DependencyProperty FocusCornerRadiusProperty =
        DependencyProperty.Register(nameof(FocusCornerRadius), typeof(CornerRadius), typeof(TreemapChartTile), new PropertyMetadata(new CornerRadius(4)));

    public DataTemplate? ToolTipTemplate
    {
        get { return (DataTemplate?)GetValue(ToolTipTemplateProperty); }
        set { SetValue(ToolTipTemplateProperty, value); }
    }

    public static readonly DependencyProperty ToolTipTemplateProperty =
        DependencyProperty.Register(nameof(ToolTipTemplate), typeof(DataTemplate), typeof(TreemapChartTile), new PropertyMetadata(null));

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        UpdateValueText();
        UpdateColorValueText();
        UpdatePercentText();
        UpdateVisualStates(false);
    }

    internal void BeginEntrance(TimeSpan delay)
    {
        _isEntering = true;
        UpdateEntranceState(false);

        _entranceTimer ??= DispatcherQueue.CreateTimer();
        _entranceTimer.Stop();
        _entranceTimer.Tick -= OnEntranceTick;
        _entranceTimer.Tick += OnEntranceTick;
        _entranceTimer.IsRepeating = false;
        _entranceTimer.Interval = delay > TimeSpan.FromMilliseconds(16) ? delay : TimeSpan.FromMilliseconds(16);
        _entranceTimer.Start();
    }

    protected override void OnPointerEntered(PointerRoutedEventArgs e)
    {
        base.OnPointerEntered(e);
        RefreshToolTip();
        _isPointerOver = true;
        UpdateVisualStates(true);
    }

    protected override void OnPointerExited(PointerRoutedEventArgs e)
    {
        base.OnPointerExited(e);
        _isPointerOver = false;
        UpdateVisualStates(true);
    }

    protected override void OnPointerPressed(PointerRoutedEventArgs e)
    {
        base.OnPointerPressed(e);

        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            return;
        }

        _isPressed = true;
        CapturePointer(e.Pointer);
        Focus(FocusState.Pointer);
        UpdateVisualStates(true);
        e.Handled = true;
    }

    protected override void OnPointerReleased(PointerRoutedEventArgs e)
    {
        base.OnPointerReleased(e);

        if (!_isPressed)
        {
            return;
        }

        _isPressed = false;
        ReleasePointerCapture(e.Pointer);
        UpdateVisualStates(true);

        var position = e.GetCurrentPoint(this).Position;
        if (position.X >= 0 && position.Y >= 0 && position.X <= ActualWidth && position.Y <= ActualHeight)
        {
            RaiseClick(position);
        }

        e.Handled = true;
    }

    protected override void OnPointerCaptureLost(PointerRoutedEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _isPressed = false;
        UpdateVisualStates(true);
    }

    protected override void OnPointerCanceled(PointerRoutedEventArgs e)
    {
        base.OnPointerCanceled(e);
        _isPressed = false;
        _isPointerOver = false;
        UpdateVisualStates(true);
    }

    protected override void OnKeyUp(KeyRoutedEventArgs e)
    {
        base.OnKeyUp(e);

        if (e.Key == VirtualKey.Enter || e.Key == VirtualKey.Space)
        {
            Click?.Invoke(this, new RoutedEventArgs());
            e.Handled = true;
        }
    }

    protected override void OnGotFocus(RoutedEventArgs e)
    {
        base.OnGotFocus(e);
        RefreshToolTip();
        _isFocused = FocusState == FocusState.Keyboard;
        UpdateVisualStates(true);
    }

    protected override void OnLostFocus(RoutedEventArgs e)
    {
        base.OnLostFocus(e);
        _isFocused = false;
        UpdateVisualStates(true);
    }

    [LibraryImport("user32.dll")]
    private static partial uint GetDoubleClickTime();

    private void OnCornerRadiusChanged(DependencyObject sender, DependencyProperty dp)
    {
        var radius = CornerRadius;

        FocusCornerRadius = new CornerRadius(
            Math.Max(0, radius.TopLeft - FocusInset),
            Math.Max(0, radius.TopRight - FocusInset),
            Math.Max(0, radius.BottomRight - FocusInset),
            Math.Max(0, radius.BottomLeft - FocusInset));
    }

    private static void OnLabelChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((TreemapChartTile)d).UpdateAccessibility();
    }

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((TreemapChartTile)d).UpdateValueText();
    }

    private static void OnValueTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((TreemapChartTile)d).UpdateAccessibility();
    }

    private static void OnValueFormatChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((TreemapChartTile)d).UpdateValueText();
    }

    private static void OnColorValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((TreemapChartTile)d).UpdateColorValueText();
    }

    private static void OnColorValueTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var tile = (TreemapChartTile)d;
        tile.UpdateAccessibility();
        tile.UpdateContentState(true);
    }

    private static void OnPercentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((TreemapChartTile)d).UpdatePercentText();
    }

    private static void OnPercentTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((TreemapChartTile)d).UpdateContentState(true);
    }

    private static void OnPercentFormatChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((TreemapChartTile)d).UpdatePercentText();
    }

    private static void OnColorValueFormatChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((TreemapChartTile)d).UpdateColorValueText();
    }

    private static void OnCanDrillDownChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var tile = (TreemapChartTile)d;

        tile.ProtectedCursor = Microsoft.UI.Input.InputSystemCursor.Create(tile.CanDrillDown
            ? Microsoft.UI.Input.InputSystemCursorShape.Hand
            : Microsoft.UI.Input.InputSystemCursorShape.Arrow);
    }

    private static void OnVisualStateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((TreemapChartTile)d).UpdateVisualStates(true);
    }

    private static void OnFillChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((TreemapChartTile)d).UpdateFillState(false);
    }

    private void RaiseClick(Windows.Foundation.Point position)
    {
        var now = Environment.TickCount64;

        var isDoubleClick = _hasLastClick
            && now - _lastClickTick <= GetDoubleClickTime()
            && Math.Abs(position.X - _lastClickPosition.X) <= 8
            && Math.Abs(position.Y - _lastClickPosition.Y) <= 8;

        if (isDoubleClick)
        {
            _hasLastClick = false;
            DoubleClick?.Invoke(this, new RoutedEventArgs());
            return;
        }

        _hasLastClick = true;
        _lastClickTick = now;
        _lastClickPosition = position;
        Click?.Invoke(this, new RoutedEventArgs());
    }

    private void OnTileLoaded(object sender, RoutedEventArgs e)
    {
        UpdateVisualStates(false);
    }

    private void OnTileUnloaded(object sender, RoutedEventArgs e)
    {
        _entranceTimer?.Stop();
        _isEntering = false;
    }

    private void OnEntranceTick(DispatcherQueueTimer sender, object args)
    {
        sender.Stop();
        _isEntering = false;
        UpdateEntranceState(true);
    }

    private void OnTileSizeChanged(object sender, SizeChangedEventArgs e)
    {
        UpdateContentState(true);
    }

    private void OnTileIsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        UpdateVisualStates(true);
    }

    private void UpdateValueText()
    {
        string text;

        try
        {
            text = Value.ToString(ValueFormat, CultureInfo.CurrentCulture);
        }
        catch (FormatException)
        {
            text = Value.ToString(CultureInfo.CurrentCulture);
        }

        ValueText = text;
    }

    private void UpdateColorValueText()
    {
        if (double.IsNaN(ColorValue))
        {
            ColorValueText = null;
            return;
        }

        string text;

        try
        {
            text = ColorValue.ToString(ColorValueFormat, CultureInfo.CurrentCulture);
        }
        catch (FormatException)
        {
            text = ColorValue.ToString(CultureInfo.CurrentCulture);
        }

        ColorValueText = text;
    }

    private string? FormatPercent(double value)
    {
        if (double.IsNaN(value))
        {
            return null;
        }

        try
        {
            return value.ToString(PercentFormat, CultureInfo.CurrentCulture);
        }
        catch (FormatException)
        {
            return value.ToString("P1", CultureInfo.CurrentCulture);
        }
    }

    private void UpdatePercentText()
    {
        PercentText = FormatPercent(Percent);
    }

    private void RefreshToolTip()
    {
        if (_toolTip is null)
        {
            _toolTip = new ToolTip();
            ToolTipService.SetToolTip(this, _toolTip);
        }

        _toolTip.ContentTemplate = ToolTipTemplate;
        _toolTip.Content = new TreemapChartToolTipInfo
        {
            Item = Item,
            Label = Label,
            Value = Value,
            ValueText = ValueText,
            Percent = Percent,
            PercentText = FormatPercent(Percent),
            GroupLabel = GroupLabel,
            GroupPercent = GroupPercent,
            GroupPercentText = FormatPercent(GroupPercent),
            ColorValue = ColorValue,
            ColorValueText = ColorValueText,
            IsGroup = IsGroup
        };
    }

    private void UpdateAccessibility()
    {
        var name = string.IsNullOrEmpty(Label) ? ValueText ?? string.Empty : $"{Label}: {ValueText}";

        if (!string.IsNullOrEmpty(ColorValueText))
        {
            name = $"{name}, {ColorValueText}";
        }

        if (!string.IsNullOrEmpty(PercentText))
        {
            name = $"{name}, {PercentText}";
        }

        AutomationProperties.SetName(this, name);
    }

    private void UpdateVisualStates(bool useTransitions)
    {
        string commonState;

        if (!IsEnabled)
        {
            commonState = "Disabled";
        }
        else if (_isPressed)
        {
            commonState = IsGroup ? "GroupPressed" : "Pressed";
        }
        else if (_isPointerOver)
        {
            commonState = IsGroup ? "GroupPointerOver" : "PointerOver";
        }
        else
        {
            commonState = "Normal";
        }

        VisualStateManager.GoToState(this, commonState, useTransitions);
        VisualStateManager.GoToState(this, IsSelected ? "Selected" : "Unselected", useTransitions);
        VisualStateManager.GoToState(this, _isFocused ? "Focused" : "Unfocused", useTransitions);
        VisualStateManager.GoToState(this, IsGroup ? "Group" : "Leaf", useTransitions);
        VisualStateManager.GoToState(this, IsDimmed ? "Dimmed" : "Highlighted", useTransitions);
        VisualStateManager.GoToState(this, ItemTemplate is not null && !IsGroup ? "CustomTemplate" : "DefaultTemplate", useTransitions);

        UpdateEntranceState(useTransitions);
        UpdateFillState(useTransitions);
        UpdateContentState(useTransitions);
    }

    private void UpdateEntranceState(bool useTransitions)
    {
        VisualStateManager.GoToState(this, _isEntering ? "Entering" : "Entered", useTransitions);
    }

    private void UpdateFillState(bool useTransitions)
    {
        string state;

        if (Fill is not null)
        {
            state = "CustomFill";
        }
        else if (MetricStep > 0)
        {
            var step = Math.Min(MetricStep, MetricStepCount);
            state = ColorScale == TreemapChartColorScale.Diverging ? $"DivergingMetric{step}" : $"SequentialMetric{step}";
        }
        else
        {
            state = GetPaletteStateName(PaletteIndex, PaletteMode);
        }

        VisualStateManager.GoToState(this, state, useTransitions);
    }

    internal static string GetPaletteStateName(int paletteIndex, TreemapChartPaletteMode paletteMode)
    {
        if (paletteMode == TreemapChartPaletteMode.Accent)
        {
            return $"AccentPalette{Wrap(paletteIndex, AccentPaletteCount) + 1}";
        }

        return $"Palette{Wrap(paletteIndex, PaletteCount) + 1}";
    }

    private static int Wrap(int value, int count)
    {
        return ((value % count) + count) % count;
    }

    private void UpdateContentState(bool useTransitions)
    {
        var width = ActualWidth;
        var height = ActualHeight;
        var wantPercent = ShowPercent && !double.IsNaN(Percent);
        var wantColorValue = ShowColorValue && !double.IsNaN(ColorValue);
        var showValue = false;
        var showPercent = false;
        var showColorValue = false;
        string state;

        if (IsGroup)
        {
            if (!ShowHeader || width < MinimalWidth || height < GroupMinimalHeight)
            {
                state = "Hidden";
            }
            else
            {
                state = "Full";
                showValue = ShowValue && width >= CompactWidth;
                showPercent = wantPercent && width >= GroupPercentWidth;
                showColorValue = wantColorValue && width >= GroupColorValueWidth;
            }
        }
        else if (width < MinimalWidth || height < MinimalHeight)
        {
            state = "Hidden";
        }
        else if (width < CompactWidth || height < CompactHeight)
        {
            state = "Compact";
        }
        else
        {
            var compact = height < FullHeight;
            state = compact ? "Compact" : "Full";

            var capacity = (int)Math.Floor((height - (compact ? 27 : 34)) / (compact ? 15 : 18));

            if (ShowValue && capacity > 0)
            {
                showValue = true;
                capacity--;
            }

            if (wantPercent && capacity > 0)
            {
                showPercent = true;
                capacity--;
            }

            if (wantColorValue && capacity > 0)
            {
                showColorValue = true;
            }
        }

        VisualStateManager.GoToState(this, state, useTransitions);
        VisualStateManager.GoToState(this, showValue ? "ValueVisible" : "ValueHidden", useTransitions);
        VisualStateManager.GoToState(this, showPercent ? "PercentVisible" : "PercentHidden", useTransitions);
        VisualStateManager.GoToState(this, showColorValue ? "ColorValueVisible" : "ColorValueHidden", useTransitions);
    }
}
