using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.Graphics;

namespace DevWinUI;

public partial class ScreenRuler
{
    public ScreenRulerMode Mode
    {
        get { return (ScreenRulerMode)GetValue(ModeProperty); }
        set { SetValue(ModeProperty, value); }
    }

    public static readonly DependencyProperty ModeProperty =
        DependencyProperty.Register(nameof(Mode), typeof(ScreenRulerMode), typeof(ScreenRuler), new PropertyMetadata(ScreenRulerMode.Spacing, OnModeChanged));

    public ScreenRulerUnit Unit
    {
        get { return (ScreenRulerUnit)GetValue(UnitProperty); }
        set { SetValue(UnitProperty, value); }
    }

    public static readonly DependencyProperty UnitProperty =
        DependencyProperty.Register(nameof(Unit), typeof(ScreenRulerUnit), typeof(ScreenRuler), new PropertyMetadata(ScreenRulerUnit.Pixel, OnUnitChanged));

    public int Tolerance
    {
        get { return (int)GetValue(ToleranceProperty); }
        set { SetValue(ToleranceProperty, value); }
    }

    public static readonly DependencyProperty ToleranceProperty =
        DependencyProperty.Register(nameof(Tolerance), typeof(int), typeof(ScreenRuler), new PropertyMetadata(10, OnSharedPropertyChanged));

    public Brush? LineBrush
    {
        get { return (Brush?)GetValue(LineBrushProperty); }
        set { SetValue(LineBrushProperty, value); }
    }

    public static readonly DependencyProperty LineBrushProperty =
        DependencyProperty.Register(nameof(LineBrush), typeof(Brush), typeof(ScreenRuler), new PropertyMetadata(null, OnSharedPropertyChanged));

    public Brush? BoundsFillBrush
    {
        get { return (Brush?)GetValue(BoundsFillBrushProperty); }
        set { SetValue(BoundsFillBrushProperty, value); }
    }

    public static readonly DependencyProperty BoundsFillBrushProperty =
        DependencyProperty.Register(nameof(BoundsFillBrush), typeof(Brush), typeof(ScreenRuler), new PropertyMetadata(null, OnSharedPropertyChanged));

    public bool IsContinuousCapture
    {
        get { return (bool)GetValue(IsContinuousCaptureProperty); }
        set { SetValue(IsContinuousCaptureProperty, value); }
    }

    public static readonly DependencyProperty IsContinuousCaptureProperty =
        DependencyProperty.Register(nameof(IsContinuousCapture), typeof(bool), typeof(ScreenRuler), new PropertyMetadata(true, OnSharedPropertyChanged));

    public bool CopyToClipboard
    {
        get { return (bool)GetValue(CopyToClipboardProperty); }
        set { SetValue(CopyToClipboardProperty, value); }
    }

    public static readonly DependencyProperty CopyToClipboardProperty =
        DependencyProperty.Register(nameof(CopyToClipboard), typeof(bool), typeof(ScreenRuler), new PropertyMetadata(true, OnSharedPropertyChanged));

    public bool CopyPosition
    {
        get { return (bool)GetValue(CopyPositionProperty); }
        set { SetValue(CopyPositionProperty, value); }
    }

    public static readonly DependencyProperty CopyPositionProperty =
        DependencyProperty.Register(nameof(CopyPosition), typeof(bool), typeof(ScreenRuler), new PropertyMetadata(false, OnSharedPropertyChanged));

    public bool IsToolbarVisible
    {
        get { return (bool)GetValue(IsToolbarVisibleProperty); }
        set { SetValue(IsToolbarVisibleProperty, value); }
    }

    public static readonly DependencyProperty IsToolbarVisibleProperty =
        DependencyProperty.Register(nameof(IsToolbarVisible), typeof(bool), typeof(ScreenRuler), new PropertyMetadata(true, OnIsToolbarVisibleChanged));

    public TimeSpan LiveCaptureInterval
    {
        get { return (TimeSpan)GetValue(LiveCaptureIntervalProperty); }
        set { SetValue(LiveCaptureIntervalProperty, value); }
    }

    public static readonly DependencyProperty LiveCaptureIntervalProperty =
        DependencyProperty.Register(nameof(LiveCaptureInterval), typeof(TimeSpan), typeof(ScreenRuler), new PropertyMetadata(TimeSpan.Zero, OnLiveCaptureIntervalChanged));

    public ScreenRulerMode MeasuredMode
    {
        get { return (ScreenRulerMode)GetValue(MeasuredModeProperty); }
        private set { SetValue(MeasuredModeProperty, value); }
    }

    public static readonly DependencyProperty MeasuredModeProperty =
        DependencyProperty.Register(nameof(MeasuredMode), typeof(ScreenRulerMode), typeof(ScreenRuler), new PropertyMetadata(ScreenRulerMode.None));

    public RectInt32 MeasuredBounds
    {
        get { return (RectInt32)GetValue(MeasuredBoundsProperty); }
        private set { SetValue(MeasuredBoundsProperty, value); }
    }

    public static readonly DependencyProperty MeasuredBoundsProperty =
        DependencyProperty.Register(nameof(MeasuredBounds), typeof(RectInt32), typeof(ScreenRuler), new PropertyMetadata(new RectInt32()));

    public double MeasuredWidth
    {
        get { return (double)GetValue(MeasuredWidthProperty); }
        private set { SetValue(MeasuredWidthProperty, value); }
    }

    public static readonly DependencyProperty MeasuredWidthProperty =
        DependencyProperty.Register(nameof(MeasuredWidth), typeof(double), typeof(ScreenRuler), new PropertyMetadata(0d));

    public double MeasuredHeight
    {
        get { return (double)GetValue(MeasuredHeightProperty); }
        private set { SetValue(MeasuredHeightProperty, value); }
    }

    public static readonly DependencyProperty MeasuredHeightProperty =
        DependencyProperty.Register(nameof(MeasuredHeight), typeof(double), typeof(ScreenRuler), new PropertyMetadata(0d));

    public string MeasuredText
    {
        get { return (string)GetValue(MeasuredTextProperty); }
        private set { SetValue(MeasuredTextProperty, value); }
    }

    public static readonly DependencyProperty MeasuredTextProperty =
        DependencyProperty.Register(nameof(MeasuredText), typeof(string), typeof(ScreenRuler), new PropertyMetadata(string.Empty));
}
