namespace DevWinUI;

internal readonly record struct MultiSelectOptionStrings(string Label, string AccessibleName, string ExpanderName);

public sealed partial class MultiSelectComboBoxOption
{
    private readonly Action<MultiSelectComboBoxOption, bool> _setExpanded;

    internal MultiSelectComboBoxOption(object item, string text, object? count, int level, Action<MultiSelectComboBoxOption, bool> setExpanded)
    {
        Item = item;
        Text = text;
        Label = text;
        Count = count;
        Level = level;
        _setExpanded = setExpanded;
    }

    internal event Action? Changed;

    public object Item { get; }

    public string Text { get; }

    public string Label { get; private set; }

    public bool? CheckState { get; private set; } = false;

    internal object? Count { get; }

    internal int Level { get; }

    internal List<MultiSelectComboBoxOption> Children { get; } = [];

    internal List<object> Leaves { get; } = [];

    internal List<object> ScopeLeaves { get; } = [];

    internal bool IsMatch { get; set; }

    internal bool IsExpanded { get; private set; } = true;

    internal bool CanExpand { get; private set; }

    internal bool ShowCheckBox { get; private set; } = true;

    internal bool IsHighlighted { get; private set; }

    internal string ExpanderName { get; private set; } = string.Empty;

    internal string AccessibleName { get; private set; } = string.Empty;

    internal void Update(MultiSelectOptionStrings strings, bool? state, bool expanded, bool canExpand, MultiSelectComboBoxVisual visual)
    {
        Label = strings.Label;
        AccessibleName = strings.AccessibleName;
        ExpanderName = strings.ExpanderName;
        CheckState = state;
        IsExpanded = expanded;
        ShowCheckBox = visual == MultiSelectComboBoxVisual.CheckBox;
        IsHighlighted = visual == MultiSelectComboBoxVisual.Highlight && state != false;
        CanExpand = canExpand && Children.Count > 0;
        Changed?.Invoke();
    }

    internal void SetExpanded(bool expanded)
    {
        _setExpanded(this, expanded);
    }

    public override string ToString()
    {
        return Label;
    }
}
