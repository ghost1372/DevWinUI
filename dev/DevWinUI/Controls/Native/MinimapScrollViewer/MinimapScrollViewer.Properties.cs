namespace DevWinUI;

public sealed partial class MinimapScrollViewer
{
    public MinimapScrollViewerMinimapMode Mode
    {
        get { return (MinimapScrollViewerMinimapMode)GetValue(ModeProperty); }
        set { SetValue(ModeProperty, value); }
    }

    public static readonly DependencyProperty ModeProperty =
        DependencyProperty.Register(nameof(Mode), typeof(MinimapScrollViewerMinimapMode), typeof(MinimapScrollViewer), new PropertyMetadata(MinimapScrollViewerMinimapMode.VisualStudio, OnModeChanged));

    public double MapWidth
    {
        get { return (double)GetValue(MapWidthProperty); }
        set { SetValue(MapWidthProperty, value); }
    }

    public static readonly DependencyProperty MapWidthProperty =
        DependencyProperty.Register(nameof(MapWidth), typeof(double), typeof(MinimapScrollViewer), new PropertyMetadata(110d, OnGeometryChanged));

    public double MaxScale
    {
        get { return (double)GetValue(MaxScaleProperty); }
        set { SetValue(MaxScaleProperty, value); }
    }

    public static readonly DependencyProperty MaxScaleProperty =
        DependencyProperty.Register(nameof(MaxScale), typeof(double), typeof(MinimapScrollViewer), new PropertyMetadata(0.2d, OnGeometryChanged));

    public double PreviewWidth
    {
        get { return (double)GetValue(PreviewWidthProperty); }
        set { SetValue(PreviewWidthProperty, value); }
    }

    public static readonly DependencyProperty PreviewWidthProperty =
        DependencyProperty.Register(nameof(PreviewWidth), typeof(double), typeof(MinimapScrollViewer), new PropertyMetadata(640d));

    public double PreviewHeight
    {
        get { return (double)GetValue(PreviewHeightProperty); }
        set { SetValue(PreviewHeightProperty, value); }
    }

    public static readonly DependencyProperty PreviewHeightProperty =
        DependencyProperty.Register(nameof(PreviewHeight), typeof(double), typeof(MinimapScrollViewer), new PropertyMetadata(240d));

    public bool UseSyntaxColors
    {
        get { return (bool)GetValue(UseSyntaxColorsProperty); }
        set { SetValue(UseSyntaxColorsProperty, value); }
    }

    public static readonly DependencyProperty UseSyntaxColorsProperty =
        DependencyProperty.Register(nameof(UseSyntaxColors), typeof(bool), typeof(MinimapScrollViewer), new PropertyMetadata(false, OnRenderChanged));

    public Brush? MarkerBrush
    {
        get { return (Brush?)GetValue(MarkerBrushProperty); }
        set { SetValue(MarkerBrushProperty, value); }
    }

    public static readonly DependencyProperty MarkerBrushProperty =
        DependencyProperty.Register(nameof(MarkerBrush), typeof(Brush), typeof(MinimapScrollViewer), new PropertyMetadata(null));

    public Brush? SyntaxTagBrush
    {
        get { return (Brush?)GetValue(SyntaxTagBrushProperty); }
        set { SetValue(SyntaxTagBrushProperty, value); }
    }

    public static readonly DependencyProperty SyntaxTagBrushProperty =
        DependencyProperty.Register(nameof(SyntaxTagBrush), typeof(Brush), typeof(MinimapScrollViewer), new PropertyMetadata(null, OnRenderChanged));

    public Brush? SyntaxAttributeBrush
    {
        get { return (Brush?)GetValue(SyntaxAttributeBrushProperty); }
        set { SetValue(SyntaxAttributeBrushProperty, value); }
    }

    public static readonly DependencyProperty SyntaxAttributeBrushProperty =
        DependencyProperty.Register(nameof(SyntaxAttributeBrush), typeof(Brush), typeof(MinimapScrollViewer), new PropertyMetadata(null, OnRenderChanged));

    public Brush? SyntaxStringBrush
    {
        get { return (Brush?)GetValue(SyntaxStringBrushProperty); }
        set { SetValue(SyntaxStringBrushProperty, value); }
    }

    public static readonly DependencyProperty SyntaxStringBrushProperty =
        DependencyProperty.Register(nameof(SyntaxStringBrush), typeof(Brush), typeof(MinimapScrollViewer), new PropertyMetadata(null, OnRenderChanged));

    public Brush? SyntaxPunctuationBrush
    {
        get { return (Brush?)GetValue(SyntaxPunctuationBrushProperty); }
        set { SetValue(SyntaxPunctuationBrushProperty, value); }
    }

    public static readonly DependencyProperty SyntaxPunctuationBrushProperty =
        DependencyProperty.Register(nameof(SyntaxPunctuationBrush), typeof(Brush), typeof(MinimapScrollViewer), new PropertyMetadata(null, OnRenderChanged));

    public Brush? SyntaxNumberBrush
    {
        get { return (Brush?)GetValue(SyntaxNumberBrushProperty); }
        set { SetValue(SyntaxNumberBrushProperty, value); }
    }

    public static readonly DependencyProperty SyntaxNumberBrushProperty =
        DependencyProperty.Register(nameof(SyntaxNumberBrush), typeof(Brush), typeof(MinimapScrollViewer), new PropertyMetadata(null, OnRenderChanged));

    public Brush? SyntaxCommentBrush
    {
        get { return (Brush?)GetValue(SyntaxCommentBrushProperty); }
        set { SetValue(SyntaxCommentBrushProperty, value); }
    }

    public static readonly DependencyProperty SyntaxCommentBrushProperty =
        DependencyProperty.Register(nameof(SyntaxCommentBrush), typeof(Brush), typeof(MinimapScrollViewer), new PropertyMetadata(null, OnRenderChanged));

    private static void OnModeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((MinimapScrollViewer)d).ApplyMode();
    }

    private static void OnGeometryChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((MinimapScrollViewer)d).RefreshGeometry();
    }

    private static void OnRenderChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (MinimapScrollViewer)d;
        control._renderKey = default;
        control.RefreshGeometry();
    }
}
