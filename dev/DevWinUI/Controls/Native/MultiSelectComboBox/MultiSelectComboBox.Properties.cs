namespace DevWinUI;

public partial class MultiSelectComboBox
{
    public string Header
    {
        get { return (string)GetValue(HeaderProperty); }
        set { SetValue(HeaderProperty, value); }
    }

    public static readonly DependencyProperty HeaderProperty =
        DependencyProperty.Register(nameof(Header), typeof(string), typeof(MultiSelectComboBox), new PropertyMetadata(string.Empty, OnAppearanceChanged));

    public string Description
    {
        get { return (string)GetValue(DescriptionProperty); }
        set { SetValue(DescriptionProperty, value); }
    }

    public static readonly DependencyProperty DescriptionProperty =
        DependencyProperty.Register(nameof(Description), typeof(string), typeof(MultiSelectComboBox), new PropertyMetadata(string.Empty, OnAppearanceChanged));

    public string PlaceholderText
    {
        get { return (string)GetValue(PlaceholderTextProperty); }
        set { SetValue(PlaceholderTextProperty, value); }
    }

    public static readonly DependencyProperty PlaceholderTextProperty =
        DependencyProperty.Register(nameof(PlaceholderText), typeof(string), typeof(MultiSelectComboBox), new PropertyMetadata(Strings.MultiSelectComboBox_PlaceholderText.GetLocalized(), OnAppearanceChanged));

    public string CompactPlaceholderFormat
    {
        get { return (string)GetValue(CompactPlaceholderFormatProperty); }
        set { SetValue(CompactPlaceholderFormatProperty, value); }
    }

    public static readonly DependencyProperty CompactPlaceholderFormatProperty =
        DependencyProperty.Register(nameof(CompactPlaceholderFormat), typeof(string), typeof(MultiSelectComboBox), new PropertyMetadata("{0} ({1})", OnAppearanceChanged));

    public string SearchPlaceholderText
    {
        get { return (string)GetValue(SearchPlaceholderTextProperty); }
        set { SetValue(SearchPlaceholderTextProperty, value); }
    }

    public static readonly DependencyProperty SearchPlaceholderTextProperty =
        DependencyProperty.Register(nameof(SearchPlaceholderText), typeof(string), typeof(MultiSelectComboBox), new PropertyMetadata(Strings.MultiSelectComboBox_SearchPlaceholderText.GetLocalized()));

    public string SearchBoxAutomationName
    {
        get { return (string)GetValue(SearchBoxAutomationNameProperty); }
        set { SetValue(SearchBoxAutomationNameProperty, value); }
    }

    public static readonly DependencyProperty SearchBoxAutomationNameProperty =
        DependencyProperty.Register(nameof(SearchBoxAutomationName), typeof(string), typeof(MultiSelectComboBox), new PropertyMetadata(Strings.MultiSelectComboBox_SearchBoxAutomationName.GetLocalized()));

    public string SelectAllText
    {
        get { return (string)GetValue(SelectAllTextProperty); }
        set { SetValue(SelectAllTextProperty, value); }
    }

    public static readonly DependencyProperty SelectAllTextProperty =
        DependencyProperty.Register(nameof(SelectAllText), typeof(string), typeof(MultiSelectComboBox), new PropertyMetadata(Strings.MultiSelectComboBox_SelectAllText.GetLocalized(), OnAppearanceChanged));

    public string SelectAllResultsText
    {
        get { return (string)GetValue(SelectAllResultsTextProperty); }
        set { SetValue(SelectAllResultsTextProperty, value); }
    }

    public static readonly DependencyProperty SelectAllResultsTextProperty =
        DependencyProperty.Register(nameof(SelectAllResultsText), typeof(string), typeof(MultiSelectComboBox), new PropertyMetadata(Strings.MultiSelectComboBox_SelectAllResultsText.GetLocalized(), OnAppearanceChanged));

    public string SelectAllFormat
    {
        get { return (string)GetValue(SelectAllFormatProperty); }
        set { SetValue(SelectAllFormatProperty, value); }
    }

    public static readonly DependencyProperty SelectAllFormatProperty =
        DependencyProperty.Register(nameof(SelectAllFormat), typeof(string), typeof(MultiSelectComboBox), new PropertyMetadata("{0} ({1})", OnAppearanceChanged));

    public string NoMatchesText
    {
        get { return (string)GetValue(NoMatchesTextProperty); }
        set { SetValue(NoMatchesTextProperty, value); }
    }

    public static readonly DependencyProperty NoMatchesTextProperty =
        DependencyProperty.Register(nameof(NoMatchesText), typeof(string), typeof(MultiSelectComboBox), new PropertyMetadata(Strings.MultiSelectComboBox_NoMatchesText.GetLocalized()));

    public string ClearAllText
    {
        get { return (string)GetValue(ClearAllTextProperty); }
        set { SetValue(ClearAllTextProperty, value); }
    }

    public static readonly DependencyProperty ClearAllTextProperty =
        DependencyProperty.Register(nameof(ClearAllText), typeof(string), typeof(MultiSelectComboBox), new PropertyMetadata(Strings.MultiSelectComboBox_ClearAllText.GetLocalized()));

    public string ClearButtonAutomationName
    {
        get { return (string)GetValue(ClearButtonAutomationNameProperty); }
        set { SetValue(ClearButtonAutomationNameProperty, value); }
    }

    public static readonly DependencyProperty ClearButtonAutomationNameProperty =
        DependencyProperty.Register(nameof(ClearButtonAutomationName), typeof(string), typeof(MultiSelectComboBox), new PropertyMetadata(Strings.MultiSelectComboBox_ClearButtonAutomationName.GetLocalized()));

    public string CountFormat
    {
        get { return (string)GetValue(CountFormatProperty); }
        set { SetValue(CountFormatProperty, value); }
    }

    public static readonly DependencyProperty CountFormatProperty =
        DependencyProperty.Register(nameof(CountFormat), typeof(string), typeof(MultiSelectComboBox), new PropertyMetadata(Strings.MultiSelectComboBox_CountFormat.GetLocalized(), OnAppearanceChanged));

    public string NoItemsText
    {
        get { return (string)GetValue(NoItemsTextProperty); }
        set { SetValue(NoItemsTextProperty, value); }
    }

    public static readonly DependencyProperty NoItemsTextProperty =
        DependencyProperty.Register(nameof(NoItemsText), typeof(string), typeof(MultiSelectComboBox), new PropertyMetadata(Strings.MultiSelectComboBox_NoItemsText.GetLocalized(), OnAppearanceChanged));

    public string ApplyButtonText
    {
        get { return (string)GetValue(ApplyButtonTextProperty); }
        set { SetValue(ApplyButtonTextProperty, value); }
    }

    public static readonly DependencyProperty ApplyButtonTextProperty =
        DependencyProperty.Register(nameof(ApplyButtonText), typeof(string), typeof(MultiSelectComboBox), new PropertyMetadata(Strings.MultiSelectComboBox_ApplyButtonText.GetLocalized()));

    public string SummaryChipFormat
    {
        get { return (string)GetValue(SummaryChipFormatProperty); }
        set { SetValue(SummaryChipFormatProperty, value); }
    }

    public static readonly DependencyProperty SummaryChipFormatProperty =
        DependencyProperty.Register(nameof(SummaryChipFormat), typeof(string), typeof(MultiSelectComboBox), new PropertyMetadata(Strings.MultiSelectComboBox_SummaryChipFormat.GetLocalized(), OnAppearanceChanged));

    public string OverflowChipFormat
    {
        get { return (string)GetValue(OverflowChipFormatProperty); }
        set { SetValue(OverflowChipFormatProperty, value); }
    }

    public static readonly DependencyProperty OverflowChipFormatProperty =
        DependencyProperty.Register(nameof(OverflowChipFormat), typeof(string), typeof(MultiSelectComboBox), new PropertyMetadata("+{0}", OnAppearanceChanged));

    public string RemoveChipFormat
    {
        get { return (string)GetValue(RemoveChipFormatProperty); }
        set { SetValue(RemoveChipFormatProperty, value); }
    }

    public static readonly DependencyProperty RemoveChipFormatProperty =
        DependencyProperty.Register(nameof(RemoveChipFormat), typeof(string), typeof(MultiSelectComboBox), new PropertyMetadata(Strings.MultiSelectComboBox_RemoveChipFormat.GetLocalized(), OnAppearanceChanged));

    public string ItemCountFormat
    {
        get { return (string)GetValue(ItemCountFormatProperty); }
        set { SetValue(ItemCountFormatProperty, value); }
    }

    public static readonly DependencyProperty ItemCountFormatProperty =
        DependencyProperty.Register(nameof(ItemCountFormat), typeof(string), typeof(MultiSelectComboBox), new PropertyMetadata("{0} ({1})", OnAppearanceChanged));

    public string ExpandItemFormat
    {
        get { return (string)GetValue(ExpandItemFormatProperty); }
        set { SetValue(ExpandItemFormatProperty, value); }
    }

    public static readonly DependencyProperty ExpandItemFormatProperty =
        DependencyProperty.Register(nameof(ExpandItemFormat), typeof(string), typeof(MultiSelectComboBox), new PropertyMetadata(Strings.MultiSelectComboBox_ExpandItemFormat.GetLocalized(), OnAppearanceChanged));

    public string CollapseItemFormat
    {
        get { return (string)GetValue(CollapseItemFormatProperty); }
        set { SetValue(CollapseItemFormatProperty, value); }
    }

    public static readonly DependencyProperty CollapseItemFormatProperty =
        DependencyProperty.Register(nameof(CollapseItemFormat), typeof(string), typeof(MultiSelectComboBox), new PropertyMetadata(Strings.MultiSelectComboBox_CollapseItemFormat.GetLocalized(), OnAppearanceChanged));

    public string SelectedItemFormat
    {
        get { return (string)GetValue(SelectedItemFormatProperty); }
        set { SetValue(SelectedItemFormatProperty, value); }
    }

    public static readonly DependencyProperty SelectedItemFormatProperty =
        DependencyProperty.Register(nameof(SelectedItemFormat), typeof(string), typeof(MultiSelectComboBox), new PropertyMetadata(Strings.MultiSelectComboBox_SelectedItemFormat.GetLocalized(), OnAppearanceChanged));

    public string PartlySelectedItemFormat
    {
        get { return (string)GetValue(PartlySelectedItemFormatProperty); }
        set { SetValue(PartlySelectedItemFormatProperty, value); }
    }

    public static readonly DependencyProperty PartlySelectedItemFormatProperty =
        DependencyProperty.Register(nameof(PartlySelectedItemFormat), typeof(string), typeof(MultiSelectComboBox), new PropertyMetadata(Strings.MultiSelectComboBox_PartlySelectedItemFormat.GetLocalized(), OnAppearanceChanged));

    public string UnselectedItemFormat
    {
        get { return (string)GetValue(UnselectedItemFormatProperty); }
        set { SetValue(UnselectedItemFormatProperty, value); }
    }

    public static readonly DependencyProperty UnselectedItemFormatProperty =
        DependencyProperty.Register(nameof(UnselectedItemFormat), typeof(string), typeof(MultiSelectComboBox), new PropertyMetadata(Strings.MultiSelectComboBox_UnselectedItemFormat.GetLocalized(), OnAppearanceChanged));

    public string SelectedItemsSeparator
    {
        get { return (string)GetValue(SelectedItemsSeparatorProperty); }
        set { SetValue(SelectedItemsSeparatorProperty, value); }
    }

    public static readonly DependencyProperty SelectedItemsSeparatorProperty =
        DependencyProperty.Register(nameof(SelectedItemsSeparator), typeof(string), typeof(MultiSelectComboBox), new PropertyMetadata(", ", OnAppearanceChanged));

    public string SelectionAutomationFormat
    {
        get { return (string)GetValue(SelectionAutomationFormatProperty); }
        set { SetValue(SelectionAutomationFormatProperty, value); }
    }

    public static readonly DependencyProperty SelectionAutomationFormatProperty =
        DependencyProperty.Register(nameof(SelectionAutomationFormat), typeof(string), typeof(MultiSelectComboBox), new PropertyMetadata("{0}: {1}", OnAppearanceChanged));

    public int MaxVisibleChips
    {
        get { return (int)GetValue(MaxVisibleChipsProperty); }
        set { SetValue(MaxVisibleChipsProperty, value); }
    }

    public static readonly DependencyProperty MaxVisibleChipsProperty =
        DependencyProperty.Register(nameof(MaxVisibleChips), typeof(int), typeof(MultiSelectComboBox), new PropertyMetadata(2, OnAppearanceChanged));

    public MultiSelectComboBoxOverflowStyle OverflowStyle
    {
        get { return (MultiSelectComboBoxOverflowStyle)GetValue(OverflowStyleProperty); }
        set { SetValue(OverflowStyleProperty, value); }
    }

    public static readonly DependencyProperty OverflowStyleProperty =
        DependencyProperty.Register(nameof(OverflowStyle), typeof(MultiSelectComboBoxOverflowStyle), typeof(MultiSelectComboBox), new PropertyMetadata(MultiSelectComboBoxOverflowStyle.Summary, OnAppearanceChanged));

    public MultiSelectComboBoxVisual SelectionVisual
    {
        get { return (MultiSelectComboBoxVisual)GetValue(SelectionVisualProperty); }
        set { SetValue(SelectionVisualProperty, value); }
    }

    public static readonly DependencyProperty SelectionVisualProperty =
        DependencyProperty.Register(nameof(SelectionVisual), typeof(MultiSelectComboBoxVisual), typeof(MultiSelectComboBox), new PropertyMetadata(MultiSelectComboBoxVisual.CheckBox, OnAppearanceChanged));

    public bool WrapChips
    {
        get { return (bool)GetValue(WrapChipsProperty); }
        set { SetValue(WrapChipsProperty, value); }
    }

    public static readonly DependencyProperty WrapChipsProperty =
        DependencyProperty.Register(nameof(WrapChips), typeof(bool), typeof(MultiSelectComboBox), new PropertyMetadata(false, OnAppearanceChanged));

    public bool IsCompact
    {
        get { return (bool)GetValue(IsCompactProperty); }
        set { SetValue(IsCompactProperty, value); }
    }

    public static readonly DependencyProperty IsCompactProperty =
        DependencyProperty.Register(nameof(IsCompact), typeof(bool), typeof(MultiSelectComboBox), new PropertyMetadata(false, OnAppearanceChanged));

    public bool ShowSearchBox
    {
        get { return (bool)GetValue(ShowSearchBoxProperty); }
        set { SetValue(ShowSearchBoxProperty, value); }
    }

    public static readonly DependencyProperty ShowSearchBoxProperty =
        DependencyProperty.Register(nameof(ShowSearchBox), typeof(bool), typeof(MultiSelectComboBox), new PropertyMetadata(true, OnShowSearchBoxChanged));

    public bool ShowSelectAll
    {
        get { return (bool)GetValue(ShowSelectAllProperty); }
        set { SetValue(ShowSelectAllProperty, value); }
    }

    public static readonly DependencyProperty ShowSelectAllProperty =
        DependencyProperty.Register(nameof(ShowSelectAll), typeof(bool), typeof(MultiSelectComboBox), new PropertyMetadata(true, OnAppearanceChanged));

    public bool ShowClearButton
    {
        get { return (bool)GetValue(ShowClearButtonProperty); }
        set { SetValue(ShowClearButtonProperty, value); }
    }

    public static readonly DependencyProperty ShowClearButtonProperty =
        DependencyProperty.Register(nameof(ShowClearButton), typeof(bool), typeof(MultiSelectComboBox), new PropertyMetadata(true, OnAppearanceChanged));

    public bool ShowChipRemoveButtons
    {
        get { return (bool)GetValue(ShowChipRemoveButtonsProperty); }
        set { SetValue(ShowChipRemoveButtonsProperty, value); }
    }

    public static readonly DependencyProperty ShowChipRemoveButtonsProperty =
        DependencyProperty.Register(nameof(ShowChipRemoveButtons), typeof(bool), typeof(MultiSelectComboBox), new PropertyMetadata(true, OnAppearanceChanged));

    public bool ShowApplyButton
    {
        get { return (bool)GetValue(ShowApplyButtonProperty); }
        set { SetValue(ShowApplyButtonProperty, value); }
    }

    public static readonly DependencyProperty ShowApplyButtonProperty =
        DependencyProperty.Register(nameof(ShowApplyButton), typeof(bool), typeof(MultiSelectComboBox), new PropertyMetadata(false, OnShowApplyButtonChanged));

    private static void OnItemsSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (MultiSelectComboBox)d;
        control.Observe();
        control.ReloadItems();
    }

    private static void OnAppearanceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((MultiSelectComboBox)d).Refresh();
    }

    private static void OnShowSearchBoxChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (MultiSelectComboBox)d;
        if (!control.ShowSearchBox && control._dropDown is not null)
        {
            control._dropDown.SearchText = string.Empty;
        }
        control.Refresh();
    }

    private static void OnShowApplyButtonChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (MultiSelectComboBox)d;
        control._draft = [.. control.SelectedItems];
        control.Refresh();
    }
}
