namespace DevWinUI;

public partial class Chip
{
    private const string DefaultCheckPartName = "DefaultCheck";
    private const string CustomCheckBoxPartName = "CustomCheckBox";
    private const string CustomCheckPartName = "CustomCheck";

    private FontIcon? _defaultCheck;
    private Viewbox? _customCheckBox;
    private ContentPresenter? _customCheck;

    internal IconSource? EffectiveSelectedIcon => SelectedIconSource ?? _owner?.DefaultSelectedIconSource;

    internal bool ShowsSelectedIcon =>
        IsSetLocally(IsSelectedIconVisibleProperty) ? IsSelectedIconVisible : IsSelectedIconVisible && (_owner?.DefaultIsSelectedIconVisible ?? true);

    private void AttachSelectionParts()
    {
        _defaultCheck = GetTemplateChild(DefaultCheckPartName) as FontIcon;
        _customCheckBox = GetTemplateChild(CustomCheckBoxPartName) as Viewbox;
        _customCheck = GetTemplateChild(CustomCheckPartName) as ContentPresenter;
    }

    private void UpdateSelectedIcon()
    {
        var hasCustom = ShowIconSource(_customCheck, EffectiveSelectedIcon);

        _customCheckBox?.Visibility = hasCustom ? Visibility.Visible : Visibility.Collapsed;
        _defaultCheck?.Visibility = hasCustom ? Visibility.Collapsed : Visibility.Visible;
    }
}
