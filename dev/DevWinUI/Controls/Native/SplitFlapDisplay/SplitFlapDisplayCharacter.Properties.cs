namespace DevWinUI;

public partial class SplitFlapDisplayCharacter
{
    public string Character
    {
        get { return (string)GetValue(CharacterProperty); }
        set { SetValue(CharacterProperty, value); }
    }

    public static readonly DependencyProperty CharacterProperty =
        DependencyProperty.Register(nameof(Character), typeof(string), typeof(SplitFlapDisplayCharacter), new PropertyMetadata(" ", OnCharacterChanged));

    public double FlipDuration
    {
        get { return (double)GetValue(FlipDurationProperty); }
        set { SetValue(FlipDurationProperty, value); }
    }

    public static readonly DependencyProperty FlipDurationProperty =
        DependencyProperty.Register(nameof(FlipDuration), typeof(double), typeof(SplitFlapDisplayCharacter), new PropertyMetadata(45.0));

    public bool Use3DFlip
    {
        get { return (bool)GetValue(Use3DFlipProperty); }
        set { SetValue(Use3DFlipProperty, value); }
    }

    public static readonly DependencyProperty Use3DFlipProperty =
        DependencyProperty.Register(nameof(Use3DFlip), typeof(bool), typeof(SplitFlapDisplayCharacter), new PropertyMetadata(false, OnUse3DFlipChanged));

    public Brush? FlapBrush
    {
        get { return (Brush?)GetValue(FlapBrushProperty); }
        set { SetValue(FlapBrushProperty, value); }
    }

    public static readonly DependencyProperty FlapBrushProperty =
        DependencyProperty.Register(nameof(FlapBrush), typeof(Brush), typeof(SplitFlapDisplayCharacter), new PropertyMetadata(null));

    public Brush? CharacterBrush
    {
        get { return (Brush?)GetValue(CharacterBrushProperty); }
        set { SetValue(CharacterBrushProperty, value); }
    }

    public static readonly DependencyProperty CharacterBrushProperty =
        DependencyProperty.Register(nameof(CharacterBrush), typeof(Brush), typeof(SplitFlapDisplayCharacter), new PropertyMetadata(null));

    private static void OnCharacterChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((SplitFlapDisplayCharacter)d).UpdateTarget();
    }

    private static void OnUse3DFlipChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((SplitFlapDisplayCharacter)d).ApplyFlipMode();
    }
}
