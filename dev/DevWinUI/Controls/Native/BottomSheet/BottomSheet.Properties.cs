namespace DevWinUI;

public partial class BottomSheet
{
    public object SheetContent
    {
        get { return GetValue(SheetContentProperty); }
        set { SetValue(SheetContentProperty, value); }
    }

    public static readonly DependencyProperty SheetContentProperty =
        DependencyProperty.Register(nameof(SheetContent), typeof(object), typeof(BottomSheet), new PropertyMetadata(null, OnSheetContentChanged));

    public object HeaderContent
    {
        get { return GetValue(HeaderContentProperty); }
        set { SetValue(HeaderContentProperty, value); }
    }

    public static readonly DependencyProperty HeaderContentProperty =
        DependencyProperty.Register(nameof(HeaderContent), typeof(object), typeof(BottomSheet), new PropertyMetadata(null));

    public BottomSheetEdge Edge
    {
        get { return (BottomSheetEdge)GetValue(EdgeProperty); }
        set { SetValue(EdgeProperty, value); }
    }

    public static readonly DependencyProperty EdgeProperty =
        DependencyProperty.Register(nameof(Edge), typeof(BottomSheetEdge), typeof(BottomSheet), new PropertyMetadata(BottomSheetEdge.Bottom, OnEdgeChanged));

    public DoubleCollection SnapPoints
    {
        get { return (DoubleCollection)GetValue(SnapPointsProperty); }
        set { SetValue(SnapPointsProperty, value); }
    }

    public static readonly DependencyProperty SnapPointsProperty =
        DependencyProperty.Register(nameof(SnapPoints), typeof(DoubleCollection), typeof(BottomSheet), new PropertyMetadata(null, OnSnapSettingsChanged));

    public BottomSheetSnapUnit SnapUnit
    {
        get { return (BottomSheetSnapUnit)GetValue(SnapUnitProperty); }
        set { SetValue(SnapUnitProperty, value); }
    }

    public static readonly DependencyProperty SnapUnitProperty =
        DependencyProperty.Register(nameof(SnapUnit), typeof(BottomSheetSnapUnit), typeof(BottomSheet), new PropertyMetadata(BottomSheetSnapUnit.Ratio, OnSnapSettingsChanged));

    public int SnapIndex
    {
        get { return (int)GetValue(SnapIndexProperty); }
        set { SetValue(SnapIndexProperty, value); }
    }

    public static readonly DependencyProperty SnapIndexProperty =
        DependencyProperty.Register(nameof(SnapIndex), typeof(int), typeof(BottomSheet), new PropertyMetadata(0, OnSnapIndexPropertyChanged));

    public bool IsHideable
    {
        get { return (bool)GetValue(IsHideableProperty); }
        set { SetValue(IsHideableProperty, value); }
    }

    public static readonly DependencyProperty IsHideableProperty =
        DependencyProperty.Register(nameof(IsHideable), typeof(bool), typeof(BottomSheet), new PropertyMetadata(false, OnSnapSettingsChanged));

    public bool IsDraggable
    {
        get { return (bool)GetValue(IsDraggableProperty); }
        set { SetValue(IsDraggableProperty, value); }
    }

    public static readonly DependencyProperty IsDraggableProperty =
        DependencyProperty.Register(nameof(IsDraggable), typeof(bool), typeof(BottomSheet), new PropertyMetadata(true, OnIsDraggableChanged));

    public bool DragFromContent
    {
        get { return (bool)GetValue(DragFromContentProperty); }
        set { SetValue(DragFromContentProperty, value); }
    }

    public static readonly DependencyProperty DragFromContentProperty =
        DependencyProperty.Register(nameof(DragFromContent), typeof(bool), typeof(BottomSheet), new PropertyMetadata(true, OnDragFromContentChanged));

    public bool ScrollHandoff
    {
        get { return (bool)GetValue(ScrollHandoffProperty); }
        set { SetValue(ScrollHandoffProperty, value); }
    }

    public static readonly DependencyProperty ScrollHandoffProperty =
        DependencyProperty.Register(nameof(ScrollHandoff), typeof(bool), typeof(BottomSheet), new PropertyMetadata(true));

    public bool LockContentScroll
    {
        get { return (bool)GetValue(LockContentScrollProperty); }
        set { SetValue(LockContentScrollProperty, value); }
    }

    public static readonly DependencyProperty LockContentScrollProperty =
        DependencyProperty.Register(nameof(LockContentScroll), typeof(bool), typeof(BottomSheet), new PropertyMetadata(true, OnLockContentScrollChanged));

    public double SpringStiffness
    {
        get { return (double)GetValue(SpringStiffnessProperty); }
        set { SetValue(SpringStiffnessProperty, value); }
    }

    public static readonly DependencyProperty SpringStiffnessProperty =
        DependencyProperty.Register(nameof(SpringStiffness), typeof(double), typeof(BottomSheet), new PropertyMetadata(420.0));

    public double SpringDamping
    {
        get { return (double)GetValue(SpringDampingProperty); }
        set { SetValue(SpringDampingProperty, value); }
    }

    public static readonly DependencyProperty SpringDampingProperty =
        DependencyProperty.Register(nameof(SpringDamping), typeof(double), typeof(BottomSheet), new PropertyMetadata(0.85));

    public bool HandleVisible
    {
        get { return (bool)GetValue(HandleVisibleProperty); }
        set { SetValue(HandleVisibleProperty, value); }
    }

    public static readonly DependencyProperty HandleVisibleProperty =
        DependencyProperty.Register(nameof(HandleVisible), typeof(bool), typeof(BottomSheet), new PropertyMetadata(true));

    public Brush HandleBrush
    {
        get { return (Brush)GetValue(HandleBrushProperty); }
        set { SetValue(HandleBrushProperty, value); }
    }

    public static readonly DependencyProperty HandleBrushProperty =
        DependencyProperty.Register(nameof(HandleBrush), typeof(Brush), typeof(BottomSheet), new PropertyMetadata(null));

    public double HandleWidth
    {
        get { return (double)GetValue(HandleWidthProperty); }
        set { SetValue(HandleWidthProperty, value); }
    }

    public static readonly DependencyProperty HandleWidthProperty =
        DependencyProperty.Register(nameof(HandleWidth), typeof(double), typeof(BottomSheet), new PropertyMetadata(36.0));

    public double HandleHeight
    {
        get { return (double)GetValue(HandleHeightProperty); }
        set { SetValue(HandleHeightProperty, value); }
    }

    public static readonly DependencyProperty HandleHeightProperty =
        DependencyProperty.Register(nameof(HandleHeight), typeof(double), typeof(BottomSheet), new PropertyMetadata(4.0));

    public CornerRadius HandleCornerRadius
    {
        get { return (CornerRadius)GetValue(HandleCornerRadiusProperty); }
        set { SetValue(HandleCornerRadiusProperty, value); }
    }

    public static readonly DependencyProperty HandleCornerRadiusProperty =
        DependencyProperty.Register(nameof(HandleCornerRadius), typeof(CornerRadius), typeof(BottomSheet), new PropertyMetadata(default(CornerRadius)));

    public Brush SheetBackground
    {
        get { return (Brush)GetValue(SheetBackgroundProperty); }
        set { SetValue(SheetBackgroundProperty, value); }
    }

    public static readonly DependencyProperty SheetBackgroundProperty =
        DependencyProperty.Register(nameof(SheetBackground), typeof(Brush), typeof(BottomSheet), new PropertyMetadata(null));

    public Brush SheetBorderBrush
    {
        get { return (Brush)GetValue(SheetBorderBrushProperty); }
        set { SetValue(SheetBorderBrushProperty, value); }
    }

    public static readonly DependencyProperty SheetBorderBrushProperty =
        DependencyProperty.Register(nameof(SheetBorderBrush), typeof(Brush), typeof(BottomSheet), new PropertyMetadata(null));

    public double SheetCornerRadius
    {
        get { return (double)GetValue(SheetCornerRadiusProperty); }
        set { SetValue(SheetCornerRadiusProperty, value); }
    }

    public static readonly DependencyProperty SheetCornerRadiusProperty =
        DependencyProperty.Register(nameof(SheetCornerRadius), typeof(double), typeof(BottomSheet), new PropertyMetadata(16.0, OnSheetBoundsChanged));

    public double MaxSheetWidth
    {
        get { return (double)GetValue(MaxSheetWidthProperty); }
        set { SetValue(MaxSheetWidthProperty, value); }
    }

    public static readonly DependencyProperty MaxSheetWidthProperty =
        DependencyProperty.Register(nameof(MaxSheetWidth), typeof(double), typeof(BottomSheet), new PropertyMetadata(double.PositiveInfinity, OnSheetBoundsChanged));

    public double MaxSheetHeight
    {
        get { return (double)GetValue(MaxSheetHeightProperty); }
        set { SetValue(MaxSheetHeightProperty, value); }
    }

    public static readonly DependencyProperty MaxSheetHeightProperty =
        DependencyProperty.Register(nameof(MaxSheetHeight), typeof(double), typeof(BottomSheet), new PropertyMetadata(double.PositiveInfinity, OnSheetBoundsChanged));

    public bool ShowScrim
    {
        get { return (bool)GetValue(ShowScrimProperty); }
        set { SetValue(ShowScrimProperty, value); }
    }

    public static readonly DependencyProperty ShowScrimProperty =
        DependencyProperty.Register(nameof(ShowScrim), typeof(bool), typeof(BottomSheet), new PropertyMetadata(true, OnScrimSettingsChanged));

    public Brush ScrimBrush
    {
        get { return (Brush)GetValue(ScrimBrushProperty); }
        set { SetValue(ScrimBrushProperty, value); }
    }

    public static readonly DependencyProperty ScrimBrushProperty =
        DependencyProperty.Register(nameof(ScrimBrush), typeof(Brush), typeof(BottomSheet), new PropertyMetadata(null));

    public double ScrimOpacity
    {
        get { return (double)GetValue(ScrimOpacityProperty); }
        set { SetValue(ScrimOpacityProperty, value); }
    }

    public static readonly DependencyProperty ScrimOpacityProperty =
        DependencyProperty.Register(nameof(ScrimOpacity), typeof(double), typeof(BottomSheet), new PropertyMetadata(0.45, OnScrimSettingsChanged));

    public bool DismissOnScrimTap
    {
        get { return (bool)GetValue(DismissOnScrimTapProperty); }
        set { SetValue(DismissOnScrimTapProperty, value); }
    }

    public static readonly DependencyProperty DismissOnScrimTapProperty =
        DependencyProperty.Register(nameof(DismissOnScrimTap), typeof(bool), typeof(BottomSheet), new PropertyMetadata(true));
}
