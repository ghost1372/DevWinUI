namespace DevWinUI;

public sealed partial class HotkeyBoxKeyPartTemplateSelector : DataTemplateSelector
{
    public DataTemplate Normal { get; set; } = null!;

    public DataTemplate Pressed { get; set; } = null!;

    public DataTemplate Ghost { get; set; } = null!;

    protected override DataTemplate SelectTemplateCore(object item)
    {
        if (item is HotkeyBoxKeyPart part)
        {
            return part.Kind switch
            {
                HotkeyBoxKeyPartKind.Pressed => Pressed,
                HotkeyBoxKeyPartKind.Ghost => Ghost,
                _ => Normal
            };
        }

        return Normal;
    }

    protected override DataTemplate SelectTemplateCore(object item, DependencyObject container)
    {
        return SelectTemplateCore(item);
    }
}
