using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Shapes;
using System.Diagnostics;

namespace DevWinUI;

[ContentProperty(Name = nameof(SheetContent))]
[TemplatePart(Name = PartRoot, Type = typeof(Grid))]
[TemplatePart(Name = PartScrim, Type = typeof(Rectangle))]
[TemplatePart(Name = PartSheet, Type = typeof(Border))]
[TemplatePart(Name = PartHandle, Type = typeof(BottomSheetHandle))]
[TemplatePart(Name = PartHeader, Type = typeof(ContentPresenter))]
[TemplatePart(Name = PartBody, Type = typeof(ContentPresenter))]
[TemplateVisualState(GroupName = "EdgeStates", Name = "BottomEdge")]
[TemplateVisualState(GroupName = "EdgeStates", Name = "TopEdge")]
[TemplateVisualState(GroupName = "EdgeStates", Name = "LeftEdge")]
[TemplateVisualState(GroupName = "EdgeStates", Name = "RightEdge")]
[TemplateVisualState(GroupName = "SheetStates", Name = "SheetHidden")]
[TemplateVisualState(GroupName = "SheetStates", Name = "SheetVisible")]
[TemplateVisualState(GroupName = "ScrimStates", Name = "ScrimHidden")]
[TemplateVisualState(GroupName = "ScrimStates", Name = "ScrimVisible")]
public partial class BottomSheet : Control
{
    private const string PartRoot = "PART_Root";
    private const string PartScrim = "PART_Scrim";
    private const string PartSheet = "PART_Sheet";
    private const string PartHandle = "PART_Handle";
    private const string PartHeader = "PART_Header";
    private const string PartBody = "PART_Body";

    private const double Overscroll = 48;
    private const double MaxStiffness = 10000;
    private const double MaxDamping = 1.5;
    private const double SpringStep = 1.0 / 240;

    private readonly TranslateTransform _translate = new();
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly List<TaskCompletionSource<bool>> _waiters = new();

    private Grid? _root;
    private Rectangle? _scrim;
    private Border? _sheet;
    private BottomSheetHandle? _handle;
    private ContentPresenter? _header;
    private ContentPresenter? _body;

    private List<double> _snapPoints = new();
    private double _maxSize;
    private double _size;
    private double _velocity;
    private double _target;
    private double _progress;
    private double _reportedSize = double.NaN;
    private double _lastFrame;
    private bool _isAnimating;
    private bool _isOpenNotified;
    private int _lastVisibleIndex;

    public BottomSheet()
    {
        DefaultStyleKey = typeof(BottomSheet);
        SnapPoints = new DoubleCollection { 0.25, 0.5, 0.9 };
        InitializeInteraction();

        SizeChanged += OnSizeChanged;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    public event EventHandler<int>? SnapIndexChanged;

    public event EventHandler<int>? SnapSettled;

    public event EventHandler<double>? SheetHeightChanged;

    public event EventHandler? Opened;

    public event EventHandler? Dismissed;

    public event EventHandler? DragStarted;

    public event EventHandler? DragCompleted;

    public event EventHandler? ScrimTapped;

    public event EventHandler<SheetClosingEventArgs>? Closing;

    /// <summary>Visible size of the sheet along its axis: height for Bottom and Top, width for Left and Right.</summary>
    public double CurrentHeight => _size;

    public double CurrentRatio => AxisLength > 0 ? _size / AxisLength : 0;

    public double ExpansionProgress => _progress;

    public bool IsOpen => SnapIndex >= 0;

    public bool IsDragging => _isDragging;

    public bool IsExpanded => _snapPoints.Count > 0 && SnapIndex == _snapPoints.Count - 1;

    public int SnapCount => _snapPoints.Count;

    private bool IsSide => Edge is BottomSheetEdge.Left or BottomSheetEdge.Right;

    private double AxisLength => IsSide ? ActualWidth : ActualHeight;

    private int LastIndex => (_snapPoints.Count > 0 ? _snapPoints.Count : SnapPoints?.Count ?? 0) - 1;

    public void SnapTo(int index)
    {
        index = Math.Clamp(index, -1, Math.Max(LastIndex, -1));

        if (SnapIndex == index)
        {
            StartSpring(SizeOf(index));
        }
        else
        {
            SnapIndex = index;
        }
    }

    public Task SnapToAsync(int index)
    {
        var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        _waiters.Add(completion);
        SnapTo(index);
        return completion.Task;
    }

    public void Expand()
    {
        SnapTo(LastIndex);
    }

    public void Collapse()
    {
        SnapTo(0);
    }

    public void Hide()
    {
        SnapTo(-1);
    }

    public void Show()
    {
        SnapTo(Math.Max(_lastVisibleIndex, 0));
    }

    public void Toggle()
    {
        if (IsExpanded)
        {
            Collapse();
        }
        else
        {
            Expand();
        }
    }

    public Task ExpandAsync()
    {
        return SnapToAsync(LastIndex);
    }

    public Task CollapseAsync()
    {
        return SnapToAsync(0);
    }

    public Task HideAsync()
    {
        return SnapToAsync(-1);
    }

    public Task ShowAsync()
    {
        return SnapToAsync(Math.Max(_lastVisibleIndex, 0));
    }

    public void CycleSnap()
    {
        if (_snapPoints.Count > 0)
        {
            SnapTo((SnapIndex + 1) % _snapPoints.Count);
        }
    }

    public bool TryClose()
    {
        if (!IsHideable)
        {
            SnapTo(0);
            return true;
        }

        if (!RaiseClosing())
        {
            return false;
        }

        SnapTo(-1);
        return true;
    }

    public int NearestSnapIndex(double size)
    {
        return _snapPoints.Count > 0 ? NearestIndex(_snapPoints, size) : -1;
    }

    public void Refresh()
    {
        ComputeSnaps();
    }

    protected override void OnApplyTemplate()
    {
        CancelDrag();
        DetachInteraction();

        base.OnApplyTemplate();

        _root = GetTemplateChild(PartRoot) as Grid;
        _scrim = GetTemplateChild(PartScrim) as Rectangle;
        _sheet = GetTemplateChild(PartSheet) as Border;
        _handle = GetTemplateChild(PartHandle) as BottomSheetHandle;
        _header = GetTemplateChild(PartHeader) as ContentPresenter;
        _body = GetTemplateChild(PartBody) as ContentPresenter;

        if (_sheet != null)
        {
            _sheet.RenderTransform = _translate;
        }

        AttachInteraction();
        UpdateClip(new Size(ActualWidth, ActualHeight));
        UpdateEdge();
        ComputeSnaps();
    }

    private static void OnSheetContentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (e.OldValue is DependencyObject oldContent)
        {
            oldContent.ClearValue(ScrollViewer.VerticalScrollModeProperty);
        }

        ((BottomSheet)d).ApplyScrollLock();
    }

    private static void OnEdgeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var sheet = (BottomSheet)d;
        sheet.CancelDrag();
        sheet.StopAnimation();
        sheet._velocity = 0;
        sheet.UpdateEdge();
        sheet.ComputeSnaps();
    }

    private static void OnSnapSettingsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((BottomSheet)d).ComputeSnaps();
    }

    private static void OnSnapIndexPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((BottomSheet)d).OnSnapIndexUpdated((int)e.NewValue);
    }

    private static void OnLockContentScrollChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((BottomSheet)d).ApplyScrollLock();
    }

    private static void OnSheetBoundsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((BottomSheet)d).UpdateSheetBounds();
    }

    private static void OnScrimSettingsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((BottomSheet)d).ApplySize();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        ComputeSnaps();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (IsLoaded)
        {
            return;
        }

        CancelDrag();
        StopAnimation();
        _velocity = 0;
        _size = _target;
        ApplySize();
        CompleteWaiters();
    }

    private void OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        UpdateClip(e.NewSize);
        ComputeSnaps();
    }

    private void OnSnapIndexUpdated(int index)
    {
        int upper = _snapPoints.Count > 0 ? _snapPoints.Count - 1 : int.MaxValue;
        int clamped = Math.Clamp(index, -1, upper);

        if (clamped != index)
        {
            SnapIndex = clamped;
            return;
        }

        if (index >= 0)
        {
            _lastVisibleIndex = index;
        }

        ApplyScrollLock();
        StartSpring(SizeOf(index));
        SnapIndexChanged?.Invoke(this, index);
    }

    private bool RaiseClosing()
    {
        var args = new SheetClosingEventArgs();
        Closing?.Invoke(this, args);
        return !args.Cancel;
    }

    private void UpdateClip(Size size)
    {
        if (_root != null)
        {
            _root.Clip = new RectangleGeometry { Rect = new Rect(0, 0, size.Width, size.Height) };
        }
    }

    private void UpdateEdge()
    {
        VisualStateManager.GoToState(this, $"{Edge}Edge", false);
        UpdateSheetBounds();
    }

    private void UpdateSheetBounds()
    {
        if (_sheet == null)
        {
            return;
        }

        double radius = Math.Max(SheetCornerRadius, 0);

        _sheet.CornerRadius = Edge switch
        {
            BottomSheetEdge.Bottom => new CornerRadius(radius, radius, 0, 0),
            BottomSheetEdge.Top => new CornerRadius(0, 0, radius, radius),
            BottomSheetEdge.Left => new CornerRadius(0, radius, radius, 0),
            _ => new CornerRadius(radius, 0, 0, radius)
        };
        _sheet.MaxWidth = IsSide ? double.PositiveInfinity : MaxSheetWidth;
        _sheet.MaxHeight = IsSide ? MaxSheetHeight : double.PositiveInfinity;
    }

    private void ComputeSnaps()
    {
        double length = AxisLength;

        if (length <= 0)
        {
            ApplySize();
            return;
        }

        _snapPoints = (SnapPoints ?? new DoubleCollection())
            .Where(double.IsFinite)
            .Select(point => SnapUnit switch
            {
                BottomSheetSnapUnit.Ratio => point * length,
                BottomSheetSnapUnit.Pixels => point,
                _ => point <= 1 ? point * length : point
            })
            .Select(size => Math.Round(Math.Min(size, length), 2))
            .Where(size => size >= 1)
            .Distinct()
            .OrderBy(size => size)
            .ToList();
        _maxSize = _snapPoints.Count > 0 ? _snapPoints[^1] : 0;

        if (_sheet != null)
        {
            double extent = _maxSize + Overscroll;
            _sheet.Width = IsSide ? extent : double.NaN;
            _sheet.Height = IsSide ? double.NaN : extent;
        }

        if (_snapPoints.Count > 0 && SnapIndex >= _snapPoints.Count)
        {
            SnapIndex = _snapPoints.Count - 1;
        }

        _target = SizeOf(SnapIndex);
        bool isIdle = !_isDragging && !_isAnimating;

        if (isIdle)
        {
            _size = _target;
        }

        ApplyScrollLock();
        ApplySize();

        if (isIdle && _sheet != null)
        {
            UpdateOpenState();
            CompleteWaiters();
        }
    }

    private double SizeOf(int index)
    {
        if (index < 0 || _snapPoints.Count == 0)
        {
            return 0;
        }

        return _snapPoints[Math.Min(index, _snapPoints.Count - 1)];
    }

    private static int NearestIndex(List<double> values, double target)
    {
        int nearest = 0;

        for (int i = 1; i < values.Count; i++)
        {
            if (Math.Abs(values[i] - target) < Math.Abs(values[nearest] - target))
            {
                nearest = i;
            }
        }

        return nearest;
    }

    private void ApplyScrollLock()
    {
        if (SheetContent is not DependencyObject content)
        {
            return;
        }

        if (IsSide || !LockContentScroll || IsExpanded)
        {
            content.ClearValue(ScrollViewer.VerticalScrollModeProperty);
        }
        else
        {
            ScrollViewer.SetVerticalScrollMode(content, ScrollMode.Disabled);
        }
    }

    private void StartSpring(double target)
    {
        _target = target;

        if (_isDragging || _sheet == null || AxisLength <= 0)
        {
            return;
        }

        bool isAtTarget = Math.Abs(_target - _size) < 0.3 && Math.Abs(_velocity) < 5;

        if (isAtTarget || !IsLoaded)
        {
            StopAnimation();
            _size = _target;
            _velocity = 0;
            ApplySize();
            OnSettled();
            return;
        }

        if (!_isAnimating)
        {
            _isAnimating = true;
            _lastFrame = _clock.Elapsed.TotalSeconds;
            CompositionTarget.Rendering += OnRendering;
        }
    }

    private void StopAnimation()
    {
        if (_isAnimating)
        {
            _isAnimating = false;
            CompositionTarget.Rendering -= OnRendering;
        }
    }

    private void OnRendering(object? sender, object e)
    {
        if (!_isAnimating)
        {
            return;
        }

        double now = _clock.Elapsed.TotalSeconds;
        double elapsed = Math.Min(now - _lastFrame, 0.05);
        _lastFrame = now;

        double stiffness = Math.Clamp(SpringStiffness, 1, MaxStiffness);
        double damping = 2 * Math.Clamp(SpringDamping, 0.1, MaxDamping) * Math.Sqrt(stiffness);
        int steps = Math.Max((int)Math.Ceiling(elapsed / SpringStep), 1);
        double step = elapsed / steps;

        for (int i = 0; i < steps; i++)
        {
            _velocity += (stiffness * (_target - _size) - damping * _velocity) * step;
            _size += _velocity * step;
        }

        double ceiling = _maxSize + Overscroll;

        if (_size > ceiling)
        {
            _size = ceiling;
            _velocity = Math.Min(_velocity, 0);
        }

        if (_size < 0)
        {
            _size = 0;
            _velocity = Math.Max(_velocity, 0);
        }

        bool isSettled = Math.Abs(_target - _size) < 0.3 && Math.Abs(_velocity) < 5;

        if (isSettled)
        {
            _size = _target;
            _velocity = 0;
            StopAnimation();
        }

        ApplySize();

        if (isSettled)
        {
            OnSettled();
        }
    }

    private void OnSettled()
    {
        UpdateOpenState();
        SnapSettled?.Invoke(this, SnapIndex);
        CompleteWaiters();
    }

    private void CompleteWaiters()
    {
        TaskCompletionSource<bool>[] pending = _waiters.ToArray();
        _waiters.Clear();

        foreach (TaskCompletionSource<bool> waiter in pending)
        {
            waiter.TrySetResult(true);
        }
    }

    private void UpdateOpenState()
    {
        bool isOpen = _target > 0.5;

        if (isOpen == _isOpenNotified)
        {
            return;
        }

        _isOpenNotified = isOpen;

        if (isOpen)
        {
            Opened?.Invoke(this, EventArgs.Empty);
        }
        else
        {
            Dismissed?.Invoke(this, EventArgs.Empty);
        }
    }

    private void ApplySize()
    {
        if (_sheet == null)
        {
            return;
        }

        double offset = Math.Max(_maxSize + Overscroll - _size, 0);

        _translate.X = Edge switch
        {
            BottomSheetEdge.Left => -offset,
            BottomSheetEdge.Right => offset,
            _ => 0
        };
        _translate.Y = Edge switch
        {
            BottomSheetEdge.Top => -offset,
            BottomSheetEdge.Bottom => offset,
            _ => 0
        };

        double lower = _snapPoints.Count > 1 ? _snapPoints[0] : 0;
        _progress = _maxSize > lower ? Math.Clamp((_size - lower) / (_maxSize - lower), 0, 1) : 0;

        bool isSheetVisible = (_size > 0.5 || _isDragging) && _snapPoints.Count > 0;
        VisualStateManager.GoToState(this, isSheetVisible ? "SheetVisible" : "SheetHidden", false);

        double scrimOpacity = ShowScrim ? Math.Clamp(_progress * ScrimOpacity, 0, 1) : 0;

        if (_scrim != null)
        {
            _scrim.Opacity = scrimOpacity;
        }

        VisualStateManager.GoToState(this, scrimOpacity > 0.01 ? "ScrimVisible" : "ScrimHidden", false);

        if (double.IsNaN(_reportedSize) || Math.Abs(_size - _reportedSize) > 0.5 || (_size == _target && _size != _reportedSize))
        {
            _reportedSize = _size;
            SheetHeightChanged?.Invoke(this, _size);
        }
    }
}
