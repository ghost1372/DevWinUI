using Microsoft.UI.Text;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Documents;
using System.Globalization;
using Windows.UI.Text;

namespace DevWinUI;

[TemplatePart(Name = PartCapBlock, Type = typeof(TextBlock))]
[TemplatePart(Name = PartHeadBlock, Type = typeof(RichTextBlock))]
[TemplatePart(Name = PartTailBlock, Type = typeof(RichTextBlockOverflow))]
public sealed partial class DropCapTextLarge : Control
{
    private const string PartCapBlock = "PART_CapBlock";
    private const string PartHeadBlock = "PART_HeadBlock";
    private const string PartTailBlock = "PART_TailBlock";
    private const string NormalState = "Normal";
    private const string DisabledState = "Disabled";
    private const double CapTopCorrection = 0.12;
    private const double FallbackHeightRatio = 0.72;

    private TextBlock? _capBlock;
    private RichTextBlock? _headBlock;
    private RichTextBlockOverflow? _tailBlock;
    private bool _rebuildQueued;

    public DropCapTextLarge()
    {
        DefaultStyleKey = typeof(DropCapTextLarge);

        RegisterPropertyChangedCallback(FontSizeProperty, OnFontChanged);
        RegisterPropertyChangedCallback(FontFamilyProperty, OnFontChanged);
        IsEnabledChanged += OnIsEnabledChanged;
    }

    public string Text
    {
        get { return (string)GetValue(TextProperty); }
        set { SetValue(TextProperty, value); }
    }

    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(nameof(Text), typeof(string), typeof(DropCapTextLarge), new PropertyMetadata(string.Empty, OnLayoutPropertyChanged));

    public int DropCapLines
    {
        get { return (int)GetValue(DropCapLinesProperty); }
        set { SetValue(DropCapLinesProperty, value); }
    }

    public static readonly DependencyProperty DropCapLinesProperty =
        DependencyProperty.Register(nameof(DropCapLines), typeof(int), typeof(DropCapTextLarge), new PropertyMetadata(3, OnLayoutPropertyChanged));

    public Brush? DropCapForeground
    {
        get { return (Brush?)GetValue(DropCapForegroundProperty); }
        set { SetValue(DropCapForegroundProperty, value); }
    }

    public static readonly DependencyProperty DropCapForegroundProperty =
        DependencyProperty.Register(nameof(DropCapForeground), typeof(Brush), typeof(DropCapTextLarge), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public FontFamily? DropCapFontFamily
    {
        get { return (FontFamily?)GetValue(DropCapFontFamilyProperty); }
        set { SetValue(DropCapFontFamilyProperty, value); }
    }

    public static readonly DependencyProperty DropCapFontFamilyProperty =
        DependencyProperty.Register(nameof(DropCapFontFamily), typeof(FontFamily), typeof(DropCapTextLarge), new PropertyMetadata(null, OnLayoutPropertyChanged));

    public FontWeight DropCapFontWeight
    {
        get { return (FontWeight)GetValue(DropCapFontWeightProperty); }
        set { SetValue(DropCapFontWeightProperty, value); }
    }

    public static readonly DependencyProperty DropCapFontWeightProperty =
        DependencyProperty.Register(nameof(DropCapFontWeight), typeof(FontWeight), typeof(DropCapTextLarge), new PropertyMetadata(FontWeights.Bold, OnLayoutPropertyChanged));

    public double DropCapSpacing
    {
        get { return (double)GetValue(DropCapSpacingProperty); }
        set { SetValue(DropCapSpacingProperty, value); }
    }

    public static readonly DependencyProperty DropCapSpacingProperty =
        DependencyProperty.Register(nameof(DropCapSpacing), typeof(double), typeof(DropCapTextLarge), new PropertyMetadata(8.0, OnLayoutPropertyChanged));

    public double DropCapHeightRatio
    {
        get { return (double)GetValue(DropCapHeightRatioProperty); }
        set { SetValue(DropCapHeightRatioProperty, value); }
    }

    public static readonly DependencyProperty DropCapHeightRatioProperty =
        DependencyProperty.Register(nameof(DropCapHeightRatio), typeof(double), typeof(DropCapTextLarge), new PropertyMetadata(0.72, OnLayoutPropertyChanged));

    public double DropCapOffsetY
    {
        get { return (double)GetValue(DropCapOffsetYProperty); }
        set { SetValue(DropCapOffsetYProperty, value); }
    }

    public static readonly DependencyProperty DropCapOffsetYProperty =
        DependencyProperty.Register(nameof(DropCapOffsetY), typeof(double), typeof(DropCapTextLarge), new PropertyMetadata(0.0, OnLayoutPropertyChanged));

    public bool IncludeLeadingPunctuation
    {
        get { return (bool)GetValue(IncludeLeadingPunctuationProperty); }
        set { SetValue(IncludeLeadingPunctuationProperty, value); }
    }

    public static readonly DependencyProperty IncludeLeadingPunctuationProperty =
        DependencyProperty.Register(nameof(IncludeLeadingPunctuation), typeof(bool), typeof(DropCapTextLarge), new PropertyMetadata(true, OnLayoutPropertyChanged));

    public double LineHeightFactor
    {
        get { return (double)GetValue(LineHeightFactorProperty); }
        set { SetValue(LineHeightFactorProperty, value); }
    }

    public static readonly DependencyProperty LineHeightFactorProperty =
        DependencyProperty.Register(nameof(LineHeightFactor), typeof(double), typeof(DropCapTextLarge), new PropertyMetadata(1.5, OnLayoutPropertyChanged));

    public double ParagraphIndent
    {
        get { return (double)GetValue(ParagraphIndentProperty); }
        set { SetValue(ParagraphIndentProperty, value); }
    }

    public static readonly DependencyProperty ParagraphIndentProperty =
        DependencyProperty.Register(nameof(ParagraphIndent), typeof(double), typeof(DropCapTextLarge), new PropertyMetadata(0.0, OnLayoutPropertyChanged));

    public TextAlignment TextAlignment
    {
        get { return (TextAlignment)GetValue(TextAlignmentProperty); }
        set { SetValue(TextAlignmentProperty, value); }
    }

    public static readonly DependencyProperty TextAlignmentProperty =
        DependencyProperty.Register(nameof(TextAlignment), typeof(TextAlignment), typeof(DropCapTextLarge), new PropertyMetadata(TextAlignment.Left, OnLayoutPropertyChanged));

    public bool IsTextSelectionEnabled
    {
        get { return (bool)GetValue(IsTextSelectionEnabledProperty); }
        set { SetValue(IsTextSelectionEnabledProperty, value); }
    }

    public static readonly DependencyProperty IsTextSelectionEnabledProperty =
        DependencyProperty.Register(nameof(IsTextSelectionEnabled), typeof(bool), typeof(DropCapTextLarge), new PropertyMetadata(false, OnLayoutPropertyChanged));

    private static void OnLayoutPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((DropCapTextLarge)d).QueueRebuild();
    }

    private void OnFontChanged(DependencyObject sender, DependencyProperty dp)
    {
        QueueRebuild();
    }

    private void OnIsEnabledChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        UpdateVisualState(true);
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _capBlock = GetTemplateChild(PartCapBlock) as TextBlock;
        _headBlock = GetTemplateChild(PartHeadBlock) as RichTextBlock;
        _tailBlock = GetTemplateChild(PartTailBlock) as RichTextBlockOverflow;

        if (_headBlock != null && _tailBlock != null)
        {
            _headBlock.OverflowContentTarget = _tailBlock;
        }

        if (_capBlock != null)
        {
            AutomationProperties.SetAccessibilityView(_capBlock, AccessibilityView.Raw);
        }

        UpdateVisualState(false);
        QueueRebuild();
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new DropCapTextLargeAutomationPeer(this);
    }

    private void UpdateVisualState(bool useTransitions)
    {
        VisualStateManager.GoToState(this, IsEnabled ? NormalState : DisabledState, useTransitions);
    }

    private void QueueRebuild()
    {
        if (_rebuildQueued)
        {
            return;
        }

        _rebuildQueued = true;

        if (!DispatcherQueue.TryEnqueue(() =>
        {
            _rebuildQueued = false;
            Rebuild();
        }))
        {
            _rebuildQueued = false;
            Rebuild();
        }
    }

    private void Rebuild()
    {
        if (_capBlock is null || _headBlock is null)
        {
            return;
        }

        _headBlock.Blocks.Clear();

        var text = (Text ?? string.Empty).Trim();
        if (text.Length == 0)
        {
            _capBlock.Text = string.Empty;
            return;
        }

        var cap = TakeCap(text);
        var rest = text[cap.Length..];

        var fontSize = FontSize;
        var lineHeight = fontSize * Math.Max(1.0, LineHeightFactor);
        var lines = Math.Max(1, DropCapLines);
        var ratio = DropCapHeightRatio > 0.1 ? DropCapHeightRatio : FallbackHeightRatio;

        _headBlock.LineHeight = lineHeight;
        _headBlock.Height = lineHeight * lines;

        var capHeight = lineHeight * (lines - 1) + fontSize * ratio;
        _capBlock.Text = cap;
        _capBlock.FontSize = capHeight / ratio;
        _capBlock.FontFamily = DropCapFontFamily ?? FontFamily;
        _capBlock.Margin = new Thickness(
            0,
            (lineHeight - fontSize) / 2 + fontSize * CapTopCorrection + DropCapOffsetY,
            Math.Max(DropCapSpacing, 0),
            0);

        var index = 0;
        foreach (var line in rest.Split('\n'))
        {
            var paragraph = new Paragraph();
            if (index > 0 && ParagraphIndent > 0)
            {
                paragraph.TextIndent = ParagraphIndent;
            }

            paragraph.Inlines.Add(new Run { Text = line.TrimEnd('\r') });
            _headBlock.Blocks.Add(paragraph);
            index++;
        }
    }

    private string TakeCap(string text)
    {
        var first = StringInfo.GetNextTextElement(text);
        if (!IncludeLeadingPunctuation || first.Length >= text.Length || !IsOpeningPunctuation(first))
        {
            return first;
        }

        var next = StringInfo.GetNextTextElement(text, first.Length);
        return next.Length > 0 && !char.IsWhiteSpace(next[0]) ? first + next : first;
    }

    private static bool IsOpeningPunctuation(string element)
    {
        var category = CharUnicodeInfo.GetUnicodeCategory(element, 0);
        return category is UnicodeCategory.OpenPunctuation or UnicodeCategory.InitialQuotePunctuation
            || element is "\"" or "'";
    }
}
