using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;

namespace DevWinUI;

public partial class SplitFlapDisplay
{
    public string Text
    {
        get { return (string)GetValue(TextProperty); }
        set { SetValue(TextProperty, value); }
    }

    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(nameof(Text), typeof(string), typeof(SplitFlapDisplay), new PropertyMetadata(string.Empty, OnTextChanged));

    public int CharacterCount
    {
        get { return (int)GetValue(CharacterCountProperty); }
        set { SetValue(CharacterCountProperty, value); }
    }

    public static readonly DependencyProperty CharacterCountProperty =
        DependencyProperty.Register(nameof(CharacterCount), typeof(int), typeof(SplitFlapDisplay), new PropertyMetadata(10, OnCharacterCountChanged));

    public double CellSpacing
    {
        get { return (double)GetValue(CellSpacingProperty); }
        set { SetValue(CellSpacingProperty, value); }
    }

    public static readonly DependencyProperty CellSpacingProperty =
        DependencyProperty.Register(nameof(CellSpacing), typeof(double), typeof(SplitFlapDisplay), new PropertyMetadata(6.0));

    public TextAlignment TextAlign
    {
        get { return (TextAlignment)GetValue(TextAlignProperty); }
        set { SetValue(TextAlignProperty, value); }
    }

    public static readonly DependencyProperty TextAlignProperty =
        DependencyProperty.Register(nameof(TextAlign), typeof(TextAlignment), typeof(SplitFlapDisplay), new PropertyMetadata(TextAlignment.Left, OnTextAlignChanged));

    public double FlipDuration
    {
        get { return (double)GetValue(FlipDurationProperty); }
        set { SetValue(FlipDurationProperty, value); }
    }

    public static readonly DependencyProperty FlipDurationProperty =
        DependencyProperty.Register(nameof(FlipDuration), typeof(double), typeof(SplitFlapDisplay), new PropertyMetadata(45.0, OnCellAppearanceChanged));

    public int StaggerMs
    {
        get { return (int)GetValue(StaggerMsProperty); }
        set { SetValue(StaggerMsProperty, value); }
    }

    public static readonly DependencyProperty StaggerMsProperty =
        DependencyProperty.Register(nameof(StaggerMs), typeof(int), typeof(SplitFlapDisplay), new PropertyMetadata(35));

    public bool Use3DFlip
    {
        get { return (bool)GetValue(Use3DFlipProperty); }
        set { SetValue(Use3DFlipProperty, value); }
    }

    public static readonly DependencyProperty Use3DFlipProperty =
        DependencyProperty.Register(nameof(Use3DFlip), typeof(bool), typeof(SplitFlapDisplay), new PropertyMetadata(false, OnCellAppearanceChanged));

    public string GroupBreaks
    {
        get { return (string)GetValue(GroupBreaksProperty); }
        set { SetValue(GroupBreaksProperty, value); }
    }

    public static readonly DependencyProperty GroupBreaksProperty =
        DependencyProperty.Register(nameof(GroupBreaks), typeof(string), typeof(SplitFlapDisplay), new PropertyMetadata(string.Empty, OnLayoutChanged));

    public double GroupGap
    {
        get { return (double)GetValue(GroupGapProperty); }
        set { SetValue(GroupGapProperty, value); }
    }

    public static readonly DependencyProperty GroupGapProperty =
        DependencyProperty.Register(nameof(GroupGap), typeof(double), typeof(SplitFlapDisplay), new PropertyMetadata(0.0, OnLayoutChanged));

    public Brush? FlapBrush
    {
        get { return (Brush?)GetValue(FlapBrushProperty); }
        set { SetValue(FlapBrushProperty, value); }
    }

    public static readonly DependencyProperty FlapBrushProperty =
        DependencyProperty.Register(nameof(FlapBrush), typeof(Brush), typeof(SplitFlapDisplay), new PropertyMetadata(null, OnCellAppearanceChanged));

    public Brush? CharacterBrush
    {
        get { return (Brush?)GetValue(CharacterBrushProperty); }
        set { SetValue(CharacterBrushProperty, value); }
    }

    public static readonly DependencyProperty CharacterBrushProperty =
        DependencyProperty.Register(nameof(CharacterBrush), typeof(Brush), typeof(SplitFlapDisplay), new PropertyMetadata(null, OnCellAppearanceChanged));

    private static void OnTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (SplitFlapDisplay)d;
        control.UpdateText();

        if (AutomationPeer.ListenerExists(AutomationEvents.PropertyChanged) &&
            FrameworkElementAutomationPeer.FromElement(control) is AutomationPeer peer)
        {
            peer.RaisePropertyChangedEvent(AutomationElementIdentifiers.NameProperty, e.OldValue, e.NewValue);
        }
    }

    private static void OnCharacterCountChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((SplitFlapDisplay)d).RebuildCells();
    }

    private static void OnTextAlignChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((SplitFlapDisplay)d).UpdateText();
    }

    private static void OnCellAppearanceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((SplitFlapDisplay)d).ApplyToCells();
    }

    private static void OnLayoutChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((SplitFlapDisplay)d).ApplyLayout();
    }
}
