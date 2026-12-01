namespace DevWinUI;

public sealed partial class FontItem
{
    public FontItem(string familyName) : this(familyName, familyName)
    {
    }

    public FontItem(string name, string source)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(source);

        Name = name;
        Source = source;
    }

    public string Name { get; }

    public string Source { get; }

    public FontFamily Family
    {
        get { return field ??= new FontFamily(Source); }
    }

    public override string ToString()
    {
        return Name;
    }
}
