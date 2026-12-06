namespace DevWinUI;

internal sealed partial class SpoilerBlockEngineVersion
{
    private object? _dataContext;

    public int Value { get; private set; }

    public void Bump()
    {
        Value++;
    }

    public bool TrackDataContext(object? value, out bool hadPrevious)
    {
        var changed = !Equals(_dataContext, value);
        hadPrevious = _dataContext != null;

        if (changed)
        {
            Value++;
        }

        _dataContext = value;

        return changed;
    }
}
