using System;
using System.Numerics;
using System.Windows.Input;
using Microsoft.UI.Composition;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Windows.Foundation;
using Windows.System;

namespace DevWinUI;

[TemplatePart(Name = ShadowReceiverPartName, Type = typeof(FrameworkElement))]
[TemplatePart(Name = SelectionIndicatorPartName, Type = typeof(FrameworkElement))]
[TemplatePart(Name = ElasticHostPartName, Type = typeof(FrameworkElement))]
[TemplatePart(Name = SpotlightPartName, Type = typeof(Border))]
[TemplateVisualState(GroupName = "SpotlightStates", Name = "SpotlightHidden")]
[TemplateVisualState(GroupName = "SpotlightStates", Name = "SpotlightVisible")]
[TemplateVisualState(GroupName = "TrackStates", Name = "TrackHidden")]
[TemplateVisualState(GroupName = "TrackStates", Name = "TrackVisible")]
[TemplateVisualState(GroupName = "RailTrackStates", Name = "RailTrackHidden")]
[TemplateVisualState(GroupName = "RailTrackStates", Name = "RailTrackVisible")]
[TemplateVisualState(GroupName = "UnderlineEdgeStates", Name = "UnderlineBottom")]
[TemplateVisualState(GroupName = "UnderlineEdgeStates", Name = "UnderlineTop")]
[TemplateVisualState(GroupName = "UnderlineEdgeStates", Name = "UnderlineLeft")]
[TemplateVisualState(GroupName = "UnderlineEdgeStates", Name = "UnderlineRight")]
[TemplatePart(Name = RaisedIndicatorPartName, Type = typeof(UIElement))]
[TemplateVisualState(GroupName = "CommonStates", Name = "Normal")]
[TemplateVisualState(GroupName = "CommonStates", Name = "Disabled")]
[TemplateVisualState(GroupName = "SelectionStates", Name = "NoSelection")]
[TemplateVisualState(GroupName = "SelectionStates", Name = "HasSelection")]
[TemplateVisualState(GroupName = "IndicatorStates", Name = "FillIndicator")]
[TemplateVisualState(GroupName = "IndicatorStates", Name = "UnderlineIndicator")]
[TemplateVisualState(GroupName = "IndicatorStates", Name = "RaisedIndicator")]
[TemplateVisualState(GroupName = "IndicatorStates", Name = "RailIndicator")]
[TemplateVisualState(GroupName = "DensityStates", Name = "Standard")]
[TemplateVisualState(GroupName = "DensityStates", Name = "Compact")]
public partial class SegmentedToggle : ItemsControl
{
    private const string ShadowReceiverPartName = "ShadowReceiver";
    private const string SelectionIndicatorPartName = "PART_SelectionIndicator";
    private const string ElasticHostPartName = "PART_ElasticHost";
    private const string SpotlightPartName = "PART_Spotlight";
    private const double DragThreshold = 6;
    private const string RaisedIndicatorPartName = "RaisedVisual";
    private const int ElasticMinimumDistance = 2;
    private const float ElasticPeakProgress = 0.45f;

    private static readonly TimeSpan ElasticDuration = TimeSpan.FromMilliseconds(380);

    private bool _isSynchronizing;
    private FrameworkElement? _selectionIndicator;
    private FrameworkElement? _elasticHost;
    private Vector3Transition? _selectionIndicatorTransition;
    private bool _isSelectionIndicatorPositioned;
    private bool _isSelectionIndicatorUpdatePending;
    private int _positionedIndex = -1;
    private double _positionedOffset;
    private double _positionedSize;
    private bool _isElasticRunning;
    private bool _isElasticVertical;
    private bool _isSyncingValue;
    private bool _isResolvingValue;
    private float _elasticBaseOffset;
    private Border? _spotlightHost;
    private RadialGradientBrush? _spotlightBrush;
    private bool _isSpotlightVisible;
    private readonly Vector3Transition _dragTransition = new() { Duration = TimeSpan.FromMilliseconds(70) };
    private Pointer? _dragPointer;
    private uint _dragPointerId;
    private Point _dragStart;
    private bool _isDragPending;
    private bool _isDragging;
    private bool _suppressSelect;
    private int _dragTargetIndex = -1;
    private ThemeShadow? _shadow;
    private FrameworkElement? _shadowReceiver;
    private SelectedValueEvaluator? _valueEvaluator;

    public SegmentedToggle()
    {
        DefaultStyleKey = typeof(SegmentedToggle);
        IsEnabledChanged += OnIsEnabledChanged;
        Unloaded += OnUnloaded;
    }

    public event SelectionChangedEventHandler? SelectionChanged;

    public int SelectedIndex
    {
        get { return (int)GetValue(SelectedIndexProperty); }
        set { SetValue(SelectedIndexProperty, value); }
    }

    public static readonly DependencyProperty SelectedIndexProperty =
        DependencyProperty.Register(nameof(SelectedIndex), typeof(int), typeof(SegmentedToggle), new PropertyMetadata(-1, OnSelectedIndexChanged));

    public object? SelectedItem
    {
        get { return (object?)GetValue(SelectedItemProperty); }
        set { SetValue(SelectedItemProperty, value); }
    }

    public static readonly DependencyProperty SelectedItemProperty =
        DependencyProperty.Register(nameof(SelectedItem), typeof(object), typeof(SegmentedToggle), new PropertyMetadata(null, OnSelectedItemChanged));

    public Brush? SelectionIndicatorBrush
    {
        get { return (Brush?)GetValue(SelectionIndicatorBrushProperty); }
        set { SetValue(SelectionIndicatorBrushProperty, value); }
    }

    public static readonly DependencyProperty SelectionIndicatorBrushProperty =
        DependencyProperty.Register(nameof(SelectionIndicatorBrush), typeof(Brush), typeof(SegmentedToggle), new PropertyMetadata(null));

    public bool IsSelectionAnimationEnabled
    {
        get { return (bool)GetValue(IsSelectionAnimationEnabledProperty); }
        set { SetValue(IsSelectionAnimationEnabledProperty, value); }
    }

    public static readonly DependencyProperty IsSelectionAnimationEnabledProperty =
        DependencyProperty.Register(nameof(IsSelectionAnimationEnabled), typeof(bool), typeof(SegmentedToggle), new PropertyMetadata(true));

    public bool IsElasticIndicatorEnabled
    {
        get { return (bool)GetValue(IsElasticIndicatorEnabledProperty); }
        set { SetValue(IsElasticIndicatorEnabledProperty, value); }
    }

    public static readonly DependencyProperty IsElasticIndicatorEnabledProperty =
        DependencyProperty.Register(nameof(IsElasticIndicatorEnabled), typeof(bool), typeof(SegmentedToggle), new PropertyMetadata(true));

    public bool IsSpotlightEnabled
    {
        get { return (bool)GetValue(IsSpotlightEnabledProperty); }
        set { SetValue(IsSpotlightEnabledProperty, value); }
    }

    public static readonly DependencyProperty IsSpotlightEnabledProperty =
        DependencyProperty.Register(nameof(IsSpotlightEnabled), typeof(bool), typeof(SegmentedToggle), new PropertyMetadata(true, OnIsSpotlightEnabledChanged));

    public bool IsDragSelectionEnabled
    {
        get { return (bool)GetValue(IsDragSelectionEnabledProperty); }
        set { SetValue(IsDragSelectionEnabledProperty, value); }
    }

    public static readonly DependencyProperty IsDragSelectionEnabledProperty =
        DependencyProperty.Register(nameof(IsDragSelectionEnabled), typeof(bool), typeof(SegmentedToggle), new PropertyMetadata(true));

    public bool IsCompact
    {
        get { return (bool)GetValue(IsCompactProperty); }
        set { SetValue(IsCompactProperty, value); }
    }

    public static readonly DependencyProperty IsCompactProperty =
        DependencyProperty.Register(nameof(IsCompact), typeof(bool), typeof(SegmentedToggle), new PropertyMetadata(false, OnDisplayOptionChanged));

    public SegmentedToggleIndicatorStyle IndicatorStyle
    {
        get { return (SegmentedToggleIndicatorStyle)GetValue(IndicatorStyleProperty); }
        set { SetValue(IndicatorStyleProperty, value); }
    }

    public static readonly DependencyProperty IndicatorStyleProperty =
        DependencyProperty.Register(nameof(IndicatorStyle), typeof(SegmentedToggleIndicatorStyle), typeof(SegmentedToggle), new PropertyMetadata(SegmentedToggleIndicatorStyle.Fill, OnDisplayOptionChanged));

    public SegmentedToggleIconPlacement IconPlacement
    {
        get { return (SegmentedToggleIconPlacement)GetValue(IconPlacementProperty); }
        set { SetValue(IconPlacementProperty, value); }
    }

    public static readonly DependencyProperty IconPlacementProperty =
        DependencyProperty.Register(nameof(IconPlacement), typeof(SegmentedToggleIconPlacement), typeof(SegmentedToggle), new PropertyMetadata(SegmentedToggleIconPlacement.Left, OnDisplayOptionChanged));

    public SegmentedToggleUnderlinePlacement UnderlinePlacement
    {
        get { return (SegmentedToggleUnderlinePlacement)GetValue(UnderlinePlacementProperty); }
        set { SetValue(UnderlinePlacementProperty, value); }
    }

    public static readonly DependencyProperty UnderlinePlacementProperty =
        DependencyProperty.Register(nameof(UnderlinePlacement), typeof(SegmentedToggleUnderlinePlacement), typeof(SegmentedToggle), new PropertyMetadata(SegmentedToggleUnderlinePlacement.Bottom, OnDisplayOptionChanged));

    public bool IsUnderlineTrackVisible
    {
        get { return (bool)GetValue(IsUnderlineTrackVisibleProperty); }
        set { SetValue(IsUnderlineTrackVisibleProperty, value); }
    }

    public static readonly DependencyProperty IsUnderlineTrackVisibleProperty =
        DependencyProperty.Register(nameof(IsUnderlineTrackVisible), typeof(bool), typeof(SegmentedToggle), new PropertyMetadata(true, OnDisplayOptionChanged));

    public bool IsRailTrackVisible
    {
        get { return (bool)GetValue(IsRailTrackVisibleProperty); }
        set { SetValue(IsRailTrackVisibleProperty, value); }
    }

    public static readonly DependencyProperty IsRailTrackVisibleProperty =
        DependencyProperty.Register(nameof(IsRailTrackVisible), typeof(bool), typeof(SegmentedToggle), new PropertyMetadata(true, OnDisplayOptionChanged));

    public Orientation Orientation
    {
        get { return (Orientation)GetValue(OrientationProperty); }
        set { SetValue(OrientationProperty, value); }
    }

    public static readonly DependencyProperty OrientationProperty =
        DependencyProperty.Register(nameof(Orientation), typeof(Orientation), typeof(SegmentedToggle), new PropertyMetadata(Orientation.Horizontal, OnOrientationChanged));

    public object? SelectedValue
    {
        get { return (object?)GetValue(SelectedValueProperty); }
        set { SetValue(SelectedValueProperty, value); }
    }

    public static readonly DependencyProperty SelectedValueProperty =
        DependencyProperty.Register(nameof(SelectedValue), typeof(object), typeof(SegmentedToggle), new PropertyMetadata(null, OnSelectedValueChanged));

    public string SelectedValuePath
    {
        get { return (string)GetValue(SelectedValuePathProperty); }
        set { SetValue(SelectedValuePathProperty, value); }
    }

    public static readonly DependencyProperty SelectedValuePathProperty =
        DependencyProperty.Register(nameof(SelectedValuePath), typeof(string), typeof(SegmentedToggle), new PropertyMetadata(string.Empty, OnSelectedValuePathChanged));

    public ICommand? Command
    {
        get { return (ICommand?)GetValue(CommandProperty); }
        set { SetValue(CommandProperty, value); }
    }

    public static readonly DependencyProperty CommandProperty =
        DependencyProperty.Register(nameof(Command), typeof(ICommand), typeof(SegmentedToggle), new PropertyMetadata(null));

    public object? CommandParameter
    {
        get { return (object?)GetValue(CommandParameterProperty); }
        set { SetValue(CommandParameterProperty, value); }
    }

    public static readonly DependencyProperty CommandParameterProperty =
        DependencyProperty.Register(nameof(CommandParameter), typeof(object), typeof(SegmentedToggle), new PropertyMetadata(null));

    private bool IsVertical
    {
        get { return Orientation == Orientation.Vertical; }
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _selectionIndicator = GetTemplateChild(SelectionIndicatorPartName) as FrameworkElement;
        _selectionIndicatorTransition = _selectionIndicator?.TranslationTransition;
        _elasticHost = GetTemplateChild(ElasticHostPartName) as FrameworkElement;
        _spotlightHost = GetTemplateChild(SpotlightPartName) as Border;
        _spotlightBrush = _spotlightHost?.Background as RadialGradientBrush;
        _isSpotlightVisible = false;
        _isSelectionIndicatorPositioned = false;
        _isElasticRunning = false;

        DetachShadowReceiver();

        if (GetTemplateChild(RaisedIndicatorPartName) is UIElement raised &&
            raised.Shadow is ThemeShadow shadow &&
            GetTemplateChild(ShadowReceiverPartName) is FrameworkElement receiver)
        {
            _shadow = shadow;
            _shadowReceiver = receiver;

            if (receiver.IsLoaded)
            {
                AttachShadowReceiver();
            }
            else
            {
                receiver.Loaded += OnShadowReceiverLoaded;
            }
        }

        UpdateVisualStates(false);
        VisualStateManager.GoToState(this, "NoSelection", false);
        VisualStateManager.GoToState(this, "SpotlightHidden", false);
        UpdateContainerStates();
        RequestSelectionIndicatorUpdate();
    }

    protected override void OnPointerEntered(PointerRoutedEventArgs e)
    {
        base.OnPointerEntered(e);
        UpdateSpotlight(e);
    }

    protected override void OnPointerExited(PointerRoutedEventArgs e)
    {
        base.OnPointerExited(e);

        if (_isDragging)
        {
            return;
        }

        HideSpotlightIfOutside(e);
    }

    protected override void OnPointerPressed(PointerRoutedEventArgs e)
    {
        base.OnPointerPressed(e);

        _suppressSelect = false;

        if (!IsDragSelectionEnabled || !IsEnabled || SelectedIndex < 0 || _selectionIndicator is null)
        {
            return;
        }

        var point = e.GetCurrentPoint(this);
        if (e.Pointer.PointerDeviceType == PointerDeviceType.Mouse && !point.Properties.IsLeftButtonPressed)
        {
            return;
        }

        _dragPointerId = e.Pointer.PointerId;
        _dragStart = point.Position;
        _isDragPending = true;
    }

    protected override void OnPointerMoved(PointerRoutedEventArgs e)
    {
        base.OnPointerMoved(e);

        UpdateSpotlight(e);

        if (e.Pointer.PointerId != _dragPointerId)
        {
            return;
        }

        if (_isDragging)
        {
            UpdateDrag(e);
            e.Handled = true;
        }
        else if (_isDragPending && Math.Abs(GetAxisPosition(e.GetCurrentPoint(this).Position) - GetAxisPosition(_dragStart)) >= DragThreshold)
        {
            BeginDrag(e);
        }
    }

    protected override void OnPointerReleased(PointerRoutedEventArgs e)
    {
        base.OnPointerReleased(e);

        if (e.Pointer.PointerId != _dragPointerId)
        {
            return;
        }

        _isDragPending = false;

        if (_isDragging)
        {
            EndDrag(true, true);
        }

        HideSpotlightIfOutside(e);
    }

    protected override void OnPointerCanceled(PointerRoutedEventArgs e)
    {
        base.OnPointerCanceled(e);

        _isDragPending = false;

        if (_isDragging)
        {
            EndDrag(false, true);
        }
    }

    protected override void OnPointerCaptureLost(PointerRoutedEventArgs e)
    {
        base.OnPointerCaptureLost(e);

        _isDragPending = false;

        if (_isDragging)
        {
            EndDrag(false, false);
        }

        HideSpotlightIfOutside(e);
    }

    private static void OnIsSpotlightEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (!(bool)e.NewValue)
        {
            ((SegmentedToggle)d).SetSpotlightVisible(false, false);
        }
    }

    private void UpdateSpotlight(PointerRoutedEventArgs e)
    {
        if (_spotlightHost is null || _spotlightBrush is null)
        {
            return;
        }

        if (!IsSpotlightEnabled || !IsEnabled || e.Pointer.PointerDeviceType == PointerDeviceType.Touch)
        {
            SetSpotlightVisible(false);
            return;
        }

        var position = e.GetCurrentPoint(_spotlightHost).Position;
        _spotlightBrush.Center = position;
        _spotlightBrush.GradientOrigin = position;
        SetSpotlightVisible(true);
    }

    private void HideSpotlightIfOutside(PointerRoutedEventArgs e)
    {
        var position = e.GetCurrentPoint(this).Position;
        var isInside = position.X >= 0 && position.Y >= 0 && position.X < ActualWidth && position.Y < ActualHeight;

        if (!isInside)
        {
            SetSpotlightVisible(false);
        }
    }

    private void SetSpotlightVisible(bool isVisible, bool useTransitions = true)
    {
        if (_isSpotlightVisible == isVisible)
        {
            return;
        }

        _isSpotlightVisible = isVisible;
        VisualStateManager.GoToState(this, isVisible ? "SpotlightVisible" : "SpotlightHidden", useTransitions);
    }

    private void BeginDrag(PointerRoutedEventArgs e)
    {
        _isDragPending = false;

        if (!CapturePointer(e.Pointer))
        {
            return;
        }

        _dragPointer = e.Pointer;
        _isDragging = true;
        _dragTargetIndex = SelectedIndex;

        Focus(FocusState.Pointer);
        ResetElasticIndicator();

        for (var i = 0; i < Items.Count; i++)
        {
            if (ContainerFromIndex(i) is SegmentedToggleItem container)
            {
                container.ResetPointerState();
            }
        }

        _selectionIndicator?.TranslationTransition = _dragTransition;

        UpdateDrag(e);
    }

    private void UpdateDrag(PointerRoutedEventArgs e)
    {
        if (_selectionIndicator is null ||
            _selectionIndicator.Parent is not UIElement host ||
            ContainerFromIndex(0) is not FrameworkElement first ||
            ContainerFromIndex(Items.Count - 1) is not FrameworkElement last)
        {
            return;
        }

        var size = IsVertical ? _selectionIndicator.Height : _selectionIndicator.Width;
        if (double.IsNaN(size) || size <= 0)
        {
            return;
        }

        var firstStart = GetAxisPosition(first.TransformToVisual(host).TransformPoint(new Point(0, 0)));
        var lastStart = GetAxisPosition(last.TransformToVisual(host).TransformPoint(new Point(0, 0)));
        var min = Math.Min(firstStart, lastStart);
        var max = Math.Max(firstStart + GetAxisExtent(first), lastStart + GetAxisExtent(last)) - size;

        var pointer = GetAxisPosition(e.GetCurrentPoint(host).Position);
        var position = Math.Clamp(pointer - (size / 2), min, Math.Max(min, max));

        var translation = _selectionIndicator.Translation;
        _selectionIndicator.Translation = IsVertical
            ? new Vector3(translation.X, (float)position, translation.Z)
            : new Vector3((float)position, translation.Y, translation.Z);

        var target = FindNearestEnabledIndex(host, position + (size / 2));
        if (target >= 0 && target != _dragTargetIndex)
        {
            _dragTargetIndex = target;

            for (var i = 0; i < Items.Count; i++)
            {
                if (ContainerFromIndex(i) is SegmentedToggleItem container)
                {
                    SetContainerSelection(container, i == target);
                }
            }
        }
    }

    private int FindNearestEnabledIndex(UIElement host, double center)
    {
        var best = -1;
        var bestDistance = double.MaxValue;

        for (var i = 0; i < Items.Count; i++)
        {
            if (ContainerFromIndex(i) is not SegmentedToggleItem container || !container.IsEnabled)
            {
                continue;
            }

            var containerCenter = container.TransformToVisual(host).TransformPoint(new Point(container.ActualWidth / 2, container.ActualHeight / 2));
            var distance = Math.Abs(GetAxisPosition(containerCenter) - center);

            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = i;
            }
        }

        return best;
    }

    private double GetAxisPosition(Point point)
    {
        return IsVertical ? point.Y : point.X;
    }

    private double GetAxisExtent(FrameworkElement element)
    {
        return IsVertical ? element.ActualHeight : element.ActualWidth;
    }

    private void EndDrag(bool commit, bool releaseCapture)
    {
        _isDragging = false;
        _suppressSelect = true;

        if (releaseCapture && _dragPointer is not null)
        {
            ReleasePointerCapture(_dragPointer);
        }

        _dragPointer = null;

        var target = commit ? _dragTargetIndex : SelectedIndex;
        _positionedIndex = target;

        if (target >= 0 && target != SelectedIndex)
        {
            SelectedIndex = target;
        }
        else
        {
            UpdateContainers();
            UpdateSelectionIndicator(true);
        }
    }

    private void OnShadowReceiverLoaded(object sender, RoutedEventArgs e)
    {
        _shadowReceiver?.Loaded -= OnShadowReceiverLoaded;
        AttachShadowReceiver();
    }

    private void AttachShadowReceiver()
    {
        if (_shadow is not null && _shadowReceiver is not null)
        {
            _shadow.Receivers.Add(_shadowReceiver);
        }
    }

    private void DetachShadowReceiver()
    {
        _shadowReceiver?.Loaded -= OnShadowReceiverLoaded;
        _shadowReceiver = null;
        _shadow = null;
    }

    private static void OnSelectedIndexChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((SegmentedToggle)d).OnSelectedIndexChanged((int)e.OldValue, (int)e.NewValue);
    }

    private static void OnSelectedItemChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((SegmentedToggle)d).OnSelectedItemChanged(e.OldValue, e.NewValue);
    }

    private static void OnDisplayOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((SegmentedToggle)d).OnDisplayOptionChanged();
    }

    private static void OnOrientationChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((SegmentedToggle)d).OnOrientationChanged();
    }

    private static void OnSelectedValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var toggle = (SegmentedToggle)d;

        if (!toggle._isSyncingValue)
        {
            toggle.ResolveSelectedValue();
        }
    }

    private static void OnSelectedValuePathChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var toggle = (SegmentedToggle)d;

        if (toggle.SelectedItem is not null)
        {
            toggle.UpdateSelectedValueFromItem();
        }
        else if (toggle.SelectedValue is not null)
        {
            toggle.ResolveSelectedValue();
        }
    }

    private void OnOrientationChanged()
    {
        ResetElasticIndicator();
        _isSelectionIndicatorPositioned = false;
        ItemsPanelRoot?.InvalidateMeasure();
        OnDisplayOptionChanged();
    }

    private void OnDisplayOptionChanged()
    {
        UpdateVisualStates(false);
        UpdateContainerStates();
        RequestSelectionIndicatorUpdate();
    }

    private void ResolveSelectedValue()
    {
        var value = SelectedValue;

        _isResolvingValue = true;
        try
        {
            for (var i = 0; i < Items.Count; i++)
            {
                if (Equals(GetItemValue(Items[i]), value))
                {
                    SelectedIndex = i;
                    return;
                }
            }

            if (SelectedIndex >= 0)
            {
                SelectedIndex = -1;
            }
        }
        finally
        {
            _isResolvingValue = false;
        }
    }

    private void UpdateSelectedValueFromItem()
    {
        if (_isResolvingValue)
        {
            return;
        }

        var value = GetItemValue(SelectedItem);

        _isSyncingValue = true;
        try
        {
            SelectedValue = value;
        }
        finally
        {
            _isSyncingValue = false;
        }
    }

    private object? GetItemValue(object? item)
    {
        if (item is null || string.IsNullOrEmpty(SelectedValuePath))
        {
            return item;
        }

        _valueEvaluator ??= new SelectedValueEvaluator();
        return _valueEvaluator.Evaluate(item, SelectedValuePath);
    }

    private void ExecuteCommand(object? newItem)
    {
        if (newItem is null || Command is not ICommand command)
        {
            return;
        }

        var parameter = CommandParameter ?? SelectedValue;

        if (command.CanExecute(parameter))
        {
            command.Execute(parameter);
        }
    }

    private void OnSelectedIndexChanged(int oldIndex, int newIndex)
    {
        if (_isSynchronizing)
        {
            return;
        }

        var oldItem = SelectedItem;
        var newItem = GetItemAt(newIndex);

        SetSelectedItemSilently(newItem);
        UpdateSelectedValueFromItem();
        UpdateContainers();
        UpdateSelectionIndicator(true);

        if (oldIndex != newIndex && (oldItem is not null || newItem is not null))
        {
            RaiseSelectionChanged(oldItem, newItem);
        }
    }

    private void OnSelectedItemChanged(object? oldItem, object? newItem)
    {
        if (_isSynchronizing)
        {
            return;
        }

        var index = newItem is null ? -1 : Items.IndexOf(newItem);

        _isSynchronizing = true;
        try
        {
            SelectedIndex = index;
            if (index < 0)
            {
                SelectedItem = null;
            }
        }
        finally
        {
            _isSynchronizing = false;
        }

        UpdateSelectedValueFromItem();
        UpdateContainers();
        UpdateSelectionIndicator(true);

        var actualItem = GetItemAt(index);
        if (!Equals(oldItem, actualItem))
        {
            RaiseSelectionChanged(oldItem, actualItem);
        }
    }

    protected override void OnItemsChanged(object e)
    {
        base.OnItemsChanged(e);

        if (SelectedIndex < 0 && SelectedValue is not null)
        {
            ResolveSelectedValue();
        }

        var oldItem = SelectedItem;
        var newItem = GetItemAt(SelectedIndex);

        if (!Equals(oldItem, newItem))
        {
            SetSelectedItemSilently(newItem);
            UpdateSelectedValueFromItem();
            RaiseSelectionChanged(oldItem, newItem);
        }

        UpdateContainers();
        UpdateContainerStates();
        RequestSelectionIndicatorUpdate();
    }

    protected override DependencyObject GetContainerForItemOverride()
    {
        return new SegmentedToggleItem();
    }

    protected override bool IsItemItsOwnContainerOverride(object item)
    {
        return item is SegmentedToggleItem;
    }

    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);

        if (element is not SegmentedToggleItem container)
        {
            return;
        }

        container.SetOwnerState(IsCompact, IndicatorStyle, IconPlacement);

        var index = IndexFromContainer(container);
        if (index < 0)
        {
            index = Items.IndexOf(item);
        }

        if (container.IsSelected && SelectedIndex < 0)
        {
            SelectedIndex = index;
        }
        else
        {
            SetContainerSelection(container, index >= 0 && index == SelectedIndex);
        }

        RequestSelectionIndicatorUpdate();
    }

    protected override void OnKeyDown(KeyRoutedEventArgs e)
    {
        var isRightToLeft = FlowDirection == FlowDirection.RightToLeft;

        switch (e.Key)
        {
            case VirtualKey.Left:
            case VirtualKey.GamepadDPadLeft:
                e.Handled = !IsVertical && MoveSelection(isRightToLeft ? 1 : -1);
                break;
            case VirtualKey.Right:
            case VirtualKey.GamepadDPadRight:
                e.Handled = !IsVertical && MoveSelection(isRightToLeft ? -1 : 1);
                break;
            case VirtualKey.Up:
            case VirtualKey.GamepadDPadUp:
                e.Handled = IsVertical && MoveSelection(-1);
                break;
            case VirtualKey.Down:
            case VirtualKey.GamepadDPadDown:
                e.Handled = IsVertical && MoveSelection(1);
                break;
            case VirtualKey.Home:
                e.Handled = SelectFrom(0, 1);
                break;
            case VirtualKey.End:
                e.Handled = SelectFrom(Items.Count - 1, -1);
                break;
        }

        if (!e.Handled)
        {
            base.OnKeyDown(e);
        }
    }

    internal void SelectContainer(SegmentedToggleItem container)
    {
        if (_suppressSelect)
        {
            _suppressSelect = false;
            return;
        }

        var index = IndexFromContainer(container);
        if (index >= 0)
        {
            SelectedIndex = index;
        }
    }

    internal void OnContainerIsSelectedChanged(SegmentedToggleItem container, bool isSelected)
    {
        if (_isSynchronizing)
        {
            return;
        }

        var index = IndexFromContainer(container);
        if (index < 0)
        {
            return;
        }

        if (isSelected)
        {
            SelectedIndex = index;
        }
        else if (index == SelectedIndex)
        {
            SelectedIndex = -1;
        }
    }

    internal void OnContainerSizeChanged()
    {
        UpdateSelectionIndicator(false);
    }

    private void UpdateVisualStates(bool useTransitions)
    {
        var indicatorState = IndicatorStyle switch
        {
            SegmentedToggleIndicatorStyle.Underline => IsVertical ? "RailIndicator" : "UnderlineIndicator",
            SegmentedToggleIndicatorStyle.Raised => "RaisedIndicator",
            _ => "FillIndicator"
        };

        VisualStateManager.GoToState(this, IsEnabled ? "Normal" : "Disabled", useTransitions);
        VisualStateManager.GoToState(this, IsCompact ? "Compact" : "Standard", useTransitions);
        VisualStateManager.GoToState(this, indicatorState, useTransitions);
        VisualStateManager.GoToState(this, GetUnderlineEdgeState(), useTransitions);

        var isUnderline = IndicatorStyle == SegmentedToggleIndicatorStyle.Underline;
        VisualStateManager.GoToState(this, isUnderline && !IsVertical && IsUnderlineTrackVisible ? "TrackVisible" : "TrackHidden", useTransitions);
        VisualStateManager.GoToState(this, isUnderline && IsVertical && IsRailTrackVisible ? "RailTrackVisible" : "RailTrackHidden", useTransitions);
    }

    private string GetUnderlineEdgeState()
    {
        if (IsVertical)
        {
            return UnderlinePlacement == SegmentedToggleUnderlinePlacement.Right ? "UnderlineRight" : "UnderlineLeft";
        }

        return UnderlinePlacement == SegmentedToggleUnderlinePlacement.Top ? "UnderlineTop" : "UnderlineBottom";
    }

    private void UpdateContainerStates()
    {
        for (var i = 0; i < Items.Count; i++)
        {
            if (ContainerFromIndex(i) is SegmentedToggleItem container)
            {
                container.SetOwnerState(IsCompact, IndicatorStyle, IconPlacement);
            }
        }
    }

    private void UpdateSelectionIndicator(bool animate)
    {
        if (_selectionIndicator is null || _isDragging)
        {
            return;
        }

        if (_selectionIndicator.Parent is not UIElement host ||
            SelectedIndex < 0 ||
            ContainerFromIndex(SelectedIndex) is not FrameworkElement container ||
            container.ActualWidth <= 0 ||
            container.ActualHeight <= 0)
        {
            ResetElasticIndicator();
            _isSelectionIndicatorPositioned = false;
            VisualStateManager.GoToState(this, "NoSelection", animate);

            if (SelectedIndex >= 0 && SelectedIndex < Items.Count)
            {
                RequestSelectionIndicatorUpdate();
            }

            return;
        }

        var origin = container.TransformToVisual(host).TransformPoint(new Point(0, 0));
        var useTransition = animate && IsSelectionAnimationEnabled && _isSelectionIndicatorPositioned;
        var useElastic = useTransition &&
            IsElasticIndicatorEnabled &&
            _elasticHost is not null &&
            Math.Abs(SelectedIndex - _positionedIndex) >= ElasticMinimumDistance;

        var position = GetAxisPosition(origin);
        var size = GetAxisExtent(container);
        var previousPosition = _positionedOffset;
        var previousSize = _positionedSize;

        ResetElasticIndicator();

        _selectionIndicator.TranslationTransition = useTransition && !useElastic ? _selectionIndicatorTransition : null;
        _selectionIndicator.Width = container.ActualWidth;
        _selectionIndicator.Height = container.ActualHeight;
        _selectionIndicator.Translation = new Vector3((float)origin.X, (float)origin.Y, 0f);

        if (useElastic)
        {
            StartElasticAnimation(previousPosition, previousSize, position, size);
        }

        _positionedIndex = SelectedIndex;
        _positionedOffset = position;
        _positionedSize = size;
        _isSelectionIndicatorPositioned = true;

        VisualStateManager.GoToState(this, "HasSelection", animate);
    }

    private void StartElasticAnimation(double fromPosition, double fromSize, double toPosition, double toSize)
    {
        if (_elasticHost is null || toSize <= 0 || fromSize <= 0)
        {
            return;
        }

        var visual = ElementCompositionPreview.GetElementVisual(_elasticHost);
        var compositor = visual.Compositor;

        var isVertical = IsVertical;
        var delta = (float)(fromPosition - toPosition);
        var baseOffset = isVertical ? visual.Offset.Y : visual.Offset.X;
        var movingForward = delta < 0;

        var startScale = (float)(fromSize / toSize);
        var peakSize = movingForward ? (float)(toSize - delta) : (float)(fromSize + delta);
        var peakScale = peakSize / (float)toSize;
        var peakOffset = movingForward ? baseOffset + delta : baseOffset;

        var easing = compositor.CreateCubicBezierEasingFunction(new Vector2(0.2f, 0f), new Vector2(0f, 1f));

        var offsetAnimation = compositor.CreateScalarKeyFrameAnimation();
        offsetAnimation.Duration = ElasticDuration;
        offsetAnimation.InsertKeyFrame(0f, baseOffset + delta);
        offsetAnimation.InsertKeyFrame(ElasticPeakProgress, peakOffset, easing);
        offsetAnimation.InsertKeyFrame(1f, baseOffset, easing);

        var scaleAnimation = compositor.CreateScalarKeyFrameAnimation();
        scaleAnimation.Duration = ElasticDuration;
        scaleAnimation.InsertKeyFrame(0f, startScale);
        scaleAnimation.InsertKeyFrame(ElasticPeakProgress, peakScale, easing);
        scaleAnimation.InsertKeyFrame(1f, 1f, easing);

        _elasticBaseOffset = baseOffset;
        _isElasticVertical = isVertical;
        _isElasticRunning = true;

        var startOffset = baseOffset + delta;
        visual.Offset = isVertical
            ? new Vector3(visual.Offset.X, startOffset, visual.Offset.Z)
            : new Vector3(startOffset, visual.Offset.Y, visual.Offset.Z);
        visual.Scale = isVertical
            ? new Vector3(1f, startScale, 1f)
            : new Vector3(startScale, 1f, 1f);

        visual.StartAnimation(isVertical ? "Offset.Y" : "Offset.X", offsetAnimation);
        visual.StartAnimation(isVertical ? "Scale.Y" : "Scale.X", scaleAnimation);
    }

    private void ResetElasticIndicator()
    {
        if (!_isElasticRunning || _elasticHost is null)
        {
            return;
        }

        _isElasticRunning = false;

        var visual = ElementCompositionPreview.GetElementVisual(_elasticHost);
        visual.StopAnimation(_isElasticVertical ? "Offset.Y" : "Offset.X");
        visual.StopAnimation(_isElasticVertical ? "Scale.Y" : "Scale.X");
        visual.Offset = _isElasticVertical
            ? new Vector3(visual.Offset.X, _elasticBaseOffset, visual.Offset.Z)
            : new Vector3(_elasticBaseOffset, visual.Offset.Y, visual.Offset.Z);
        visual.Scale = Vector3.One;
    }

    private void RequestSelectionIndicatorUpdate()
    {
        if (_isSelectionIndicatorUpdatePending)
        {
            return;
        }

        _isSelectionIndicatorUpdatePending = true;
        LayoutUpdated += OnLayoutUpdatedForSelectionIndicator;
    }

    private void OnLayoutUpdatedForSelectionIndicator(object? sender, object e)
    {
        LayoutUpdated -= OnLayoutUpdatedForSelectionIndicator;
        _isSelectionIndicatorUpdatePending = false;
        UpdateSelectionIndicator(false);
    }

    private void OnIsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (!IsEnabled)
        {
            SetSpotlightVisible(false);
            _isDragPending = false;

            if (_isDragging)
            {
                EndDrag(false, true);
            }
        }

        VisualStateManager.GoToState(this, IsEnabled ? "Normal" : "Disabled", true);
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (_isSelectionIndicatorUpdatePending)
        {
            LayoutUpdated -= OnLayoutUpdatedForSelectionIndicator;
            _isSelectionIndicatorUpdatePending = false;
        }

        ResetElasticIndicator();
        _isSelectionIndicatorPositioned = false;
    }

    private bool MoveSelection(int direction)
    {
        var start = SelectedIndex < 0
            ? (direction > 0 ? 0 : Items.Count - 1)
            : SelectedIndex + direction;

        return SelectFrom(start, direction);
    }

    private bool SelectFrom(int start, int direction)
    {
        for (var i = start; i >= 0 && i < Items.Count; i += direction)
        {
            if (ContainerFromIndex(i) is not SegmentedToggleItem container || container.IsEnabled)
            {
                SelectedIndex = i;
                return true;
            }
        }

        return false;
    }

    private object? GetItemAt(int index)
    {
        return index >= 0 && index < Items.Count ? Items[index] : null;
    }

    private void SetSelectedItemSilently(object? item)
    {
        _isSynchronizing = true;
        try
        {
            SelectedItem = item;
        }
        finally
        {
            _isSynchronizing = false;
        }
    }

    private void SetContainerSelection(SegmentedToggleItem container, bool isSelected)
    {
        _isSynchronizing = true;
        try
        {
            container.IsSelected = isSelected;
        }
        finally
        {
            _isSynchronizing = false;
        }
    }

    private void UpdateContainers()
    {
        for (var i = 0; i < Items.Count; i++)
        {
            if (ContainerFromIndex(i) is SegmentedToggleItem container)
            {
                SetContainerSelection(container, i == SelectedIndex);
            }
        }
    }

    private void RaiseSelectionChanged(object? oldItem, object? newItem)
    {
        SelectionChanged?.Invoke(this, new SelectionChangedEventArgs(
            oldItem is null ? [] : [oldItem],
            newItem is null ? [] : [newItem]));
        ExecuteCommand(newItem);
    }

    private sealed partial class SelectedValueEvaluator : DependencyObject
    {
        public object? Value
        {
            get { return (object?)GetValue(ValueProperty); }
            set { SetValue(ValueProperty, value); }
        }

        public static readonly DependencyProperty ValueProperty =
            DependencyProperty.Register(nameof(Value), typeof(object), typeof(SelectedValueEvaluator), new PropertyMetadata(null));

        public object? Evaluate(object item, string path)
        {
            BindingOperations.SetBinding(this, ValueProperty, new Binding { Source = item, Path = new PropertyPath(path) });
            var value = Value;
            ClearValue(ValueProperty);
            return value;
        }
    }
}
