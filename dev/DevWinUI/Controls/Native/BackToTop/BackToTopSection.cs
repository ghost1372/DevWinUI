namespace DevWinUI;

public sealed partial class BackToTopSection : DependencyObject
{
    public string? Title
    {
        get { return (string?)GetValue(TitleProperty); }
        set { SetValue(TitleProperty, value); }
    }

    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(nameof(Title), typeof(string), typeof(BackToTopSection), new PropertyMetadata(null, OnSectionChanged));

    public double Offset
    {
        get { return (double)GetValue(OffsetProperty); }
        set { SetValue(OffsetProperty, value); }
    }

    public static readonly DependencyProperty OffsetProperty =
        DependencyProperty.Register(nameof(Offset), typeof(double), typeof(BackToTopSection), new PropertyMetadata(double.NaN, OnSectionChanged));

    public FrameworkElement? Element
    {
        get { return (FrameworkElement?)GetValue(ElementProperty); }
        set { SetValue(ElementProperty, value); }
    }

    public static readonly DependencyProperty ElementProperty =
        DependencyProperty.Register(nameof(Element), typeof(FrameworkElement), typeof(BackToTopSection), new PropertyMetadata(null, OnSectionChanged));

    internal event EventHandler? Changed;

    private static void OnSectionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var section = (BackToTopSection)d;
        section.Changed?.Invoke(section, EventArgs.Empty);
    }
}
