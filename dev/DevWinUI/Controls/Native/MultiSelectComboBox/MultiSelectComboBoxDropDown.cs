using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace DevWinUI;

internal readonly record struct MultiSelectDropDownState(
    object Items,
    bool ShowSearchBox,
    bool ShowSelectAll,
    string SelectAllText,
    bool? SelectAllState,
    bool IsSelectAllEnabled,
    bool ShowNoMatches,
    string CountText,
    bool IsClearEnabled,
    bool ShowApplyButton);

public sealed partial class MultiSelectComboBoxDropDown : Control
{
    private const string SearchBoxPartName = "PART_SearchBox";
    private const string SelectAllBoxPartName = "PART_SelectAllBox";
    private const string ItemListPartName = "PART_ItemList";
    private const string ClearButtonPartName = "PART_ClearButton";
    private const string CountTextPartName = "PART_CountText";
    private const string ApplyButtonPartName = "PART_ApplyButton";
    private static readonly MultiSelectComboBoxTemplate DefaultMultiSelectComboBoxTemplateResources = [];
    private static readonly DataTemplate DefaultDropDownStateItemTemplate =
        (DataTemplate)DefaultMultiSelectComboBoxTemplateResources["DefaultDropDownStateItemTemplate"];

    private Microsoft.UI.Xaml.Controls.TextBox? _searchBox;
    private CheckBox? _selectAllBox;
    private ListView? _itemList;
    private HyperlinkButton? _clearButton;
    private TextBlock? _countText;
    private Button? _applyButton;
    private MultiSelectDropDownState? _state;

    public DataTemplate ItemTemplate
    {
        get { return (DataTemplate)GetValue(ItemTemplateProperty); }
        set { SetValue(ItemTemplateProperty, value); }
    }

    public static readonly DependencyProperty ItemTemplateProperty =
        DependencyProperty.Register(nameof(ItemTemplate), typeof(DataTemplate), typeof(MultiSelectComboBoxDropDown), new PropertyMetadata(DefaultDropDownStateItemTemplate));

    public string SearchPlaceholderText
    {
        get { return (string)GetValue(SearchPlaceholderTextProperty); }
        set { SetValue(SearchPlaceholderTextProperty, value); }
    }

    public static readonly DependencyProperty SearchPlaceholderTextProperty =
        DependencyProperty.Register(nameof(SearchPlaceholderText), typeof(string), typeof(MultiSelectComboBoxDropDown), new PropertyMetadata(Strings.MultiSelectComboBox_SearchPlaceholderText.GetLocalized()));

    public string SearchBoxAutomationName
    {
        get { return (string)GetValue(SearchBoxAutomationNameProperty); }
        set { SetValue(SearchBoxAutomationNameProperty, value); }
    }

    public static readonly DependencyProperty SearchBoxAutomationNameProperty =
        DependencyProperty.Register(nameof(SearchBoxAutomationName), typeof(string), typeof(MultiSelectComboBoxDropDown), new PropertyMetadata(Strings.MultiSelectComboBox_SearchBoxAutomationName.GetLocalized()));

    public string NoMatchesText
    {
        get { return (string)GetValue(NoMatchesTextProperty); }
        set { SetValue(NoMatchesTextProperty, value); }
    }

    public static readonly DependencyProperty NoMatchesTextProperty =
        DependencyProperty.Register(nameof(NoMatchesText), typeof(string), typeof(MultiSelectComboBoxDropDown), new PropertyMetadata(Strings.MultiSelectComboBox_NoMatchesText.GetLocalized()));

    public string ClearAllText
    {
        get { return (string)GetValue(ClearAllTextProperty); }
        set { SetValue(ClearAllTextProperty, value); }
    }

    public static readonly DependencyProperty ClearAllTextProperty =
        DependencyProperty.Register(nameof(ClearAllText), typeof(string), typeof(MultiSelectComboBoxDropDown), new PropertyMetadata(Strings.MultiSelectComboBox_ClearAllText.GetLocalized()));

    public string ApplyButtonText
    {
        get { return (string)GetValue(ApplyButtonTextProperty); }
        set { SetValue(ApplyButtonTextProperty, value); }
    }

    public static readonly DependencyProperty ApplyButtonTextProperty =
        DependencyProperty.Register(nameof(ApplyButtonText), typeof(string), typeof(MultiSelectComboBoxDropDown), new PropertyMetadata(Strings.MultiSelectComboBox_ApplyButtonText.GetLocalized()));

    public MultiSelectComboBoxDropDown()
    {
        DefaultStyleKey = typeof(MultiSelectComboBoxDropDown);
    }

    internal event Action<MultiSelectComboBoxOption>? ItemInvoked;

    internal event EventHandler<string>? SearchTextChanged;

    internal event EventHandler? SelectAllInvoked;

    internal event EventHandler? ClearInvoked;

    internal event EventHandler? ApplyInvoked;

    internal string SearchText
    {
        get { return _searchBox?.Text ?? string.Empty; }
        set
        {
            _searchBox?.Text = value;
        }
    }

    internal void Update(MultiSelectDropDownState state)
    {
        _state = state;
        Apply();
    }

    internal void FocusSearch()
    {
        _searchBox?.Focus(FocusState.Programmatic);
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        DetachParts();

        _searchBox = GetTemplateChild(SearchBoxPartName) as Microsoft.UI.Xaml.Controls.TextBox;
        _selectAllBox = GetTemplateChild(SelectAllBoxPartName) as CheckBox;
        _itemList = GetTemplateChild(ItemListPartName) as ListView;
        _clearButton = GetTemplateChild(ClearButtonPartName) as HyperlinkButton;
        _countText = GetTemplateChild(CountTextPartName) as TextBlock;
        _applyButton = GetTemplateChild(ApplyButtonPartName) as Button;

        _searchBox?.TextChanged += OnSearchBoxTextChanged;

        _selectAllBox?.Click += OnSelectAllBoxClick;

        if (_itemList is not null)
        {
            _itemList.ItemClick += OnItemListItemClick;
            _itemList.KeyDown += OnItemListKeyDown;
        }

        _clearButton?.Click += OnClearButtonClick;

        _applyButton?.Click += OnApplyButtonClick;

        Apply();
    }

    private void DetachParts()
    {
        _searchBox?.TextChanged -= OnSearchBoxTextChanged;

        _selectAllBox?.Click -= OnSelectAllBoxClick;

        if (_itemList is not null)
        {
            _itemList.ItemClick -= OnItemListItemClick;
            _itemList.KeyDown -= OnItemListKeyDown;
        }

        _clearButton?.Click -= OnClearButtonClick;

        _applyButton?.Click -= OnApplyButtonClick;
    }

    private void Apply()
    {
        if (_state is not { } state)
        {
            return;
        }

        if (_selectAllBox is not null)
        {
            _selectAllBox.Content = state.SelectAllText;
            _selectAllBox.IsChecked = state.SelectAllState;
        }

        _countText?.Text = state.CountText;

        if (_itemList is not null && !ReferenceEquals(_itemList.ItemsSource, state.Items))
        {
            _itemList.ItemsSource = state.Items;
        }

        VisualStateManager.GoToState(this, state.ShowSearchBox ? "SearchBoxVisible" : "SearchBoxCollapsed", false);
        VisualStateManager.GoToState(this, !state.ShowSelectAll ? "SelectAllCollapsed" : state.IsSelectAllEnabled ? "SelectAllEnabled" : "SelectAllDisabled", false);
        VisualStateManager.GoToState(this, state.IsClearEnabled ? "ClearEnabled" : "ClearDisabled", false);
        VisualStateManager.GoToState(this, state.ShowApplyButton ? "ApplyVisible" : "ApplyCollapsed", false);
        VisualStateManager.GoToState(this, state.ShowNoMatches ? "NoMatchesVisible" : "NoMatchesCollapsed", false);
    }

    private void OnSearchBoxTextChanged(object sender, TextChangedEventArgs e)
    {
        SearchTextChanged?.Invoke(this, SearchText);
    }

    private void OnSelectAllBoxClick(object sender, RoutedEventArgs e)
    {
        SelectAllInvoked?.Invoke(this, EventArgs.Empty);
    }

    private void OnClearButtonClick(object sender, RoutedEventArgs e)
    {
        ClearInvoked?.Invoke(this, EventArgs.Empty);
    }

    private void OnApplyButtonClick(object sender, RoutedEventArgs e)
    {
        ApplyInvoked?.Invoke(this, EventArgs.Empty);
    }

    private void OnItemListItemClick(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is MultiSelectComboBoxOption option)
        {
            ItemInvoked?.Invoke(option);
        }
    }

    private void OnItemListKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key is not (VirtualKey.Left or VirtualKey.Right))
        {
            return;
        }

        if (FocusManager.GetFocusedElement(XamlRoot) is not ListViewItem { Content: MultiSelectComboBoxOption { CanExpand: true } option })
        {
            return;
        }

        option.SetExpanded(e.Key == VirtualKey.Right);
        e.Handled = true;
    }
}
