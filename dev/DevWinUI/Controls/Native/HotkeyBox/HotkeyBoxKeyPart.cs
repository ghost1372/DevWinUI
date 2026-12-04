namespace DevWinUI;

[Bindable]
public sealed partial class HotkeyBoxKeyPart(string text, HotkeyBoxKeyPartKind kind)
{
    public string Text { get; } = text;

    public HotkeyBoxKeyPartKind Kind { get; } = kind;

    public Visibility SeparatorVisibility { get; internal set; } = Visibility.Collapsed;
}
