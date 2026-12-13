using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace DevWinUI;

[TemplatePart(Name = PartButton, Type = typeof(DropDownButton))]
[TemplatePart(Name = PartLabel, Type = typeof(TextBlock))]
[TemplatePart(Name = PartDropDown, Type = typeof(Grid))]
[TemplatePart(Name = PartSearch, Type = typeof(Microsoft.UI.Xaml.Controls.TextBox))]
[TemplatePart(Name = PartList, Type = typeof(ListView))]
[TemplatePart(Name = PartEmptyText, Type = typeof(TextBlock))]
public sealed partial class FontPicker : Control
{
    private const string PartButton = "PART_Button";
    private const string PartLabel = "PART_Label";
    private const string PartDropDown = "PART_DropDown";
    private const string PartSearch = "PART_Search";
    private const string PartList = "PART_List";
    private const string PartEmptyText = "PART_EmptyText";
    private const string HasSelectionState = "HasSelection";
    private const string NoSelectionState = "NoSelection";
    private static readonly FontPickerItemTemplate DefaultItemTemplateResources = new();
    private static readonly DataTemplate DefaultFontItemTemplate =
        (DataTemplate)DefaultItemTemplateResources["FontPickerListItemTemplate"];
    private readonly List<FontItem> _added = [];
    private readonly HashSet<string> _removed = [with(StringComparer.CurrentCultureIgnoreCase)];

    private DropDownButton? _button;
    private TextBlock? _label;
    private Flyout? _flyout;
    private Grid? _dropDown;
    private Microsoft.UI.Xaml.Controls.TextBox? _search;
    private ListView? _list;
    private TextBlock? _emptyText;
    private List<FontItem>? _items;
    private Task<List<FontItem>>? _systemTask;
    private int _loadVersion;

    public FontPicker()
    {
        DefaultStyleKey = typeof(FontPicker);

        Loaded += OnLoaded;
    }

    public event EventHandler<string?>? SelectedFontChanged;

    public event EventHandler? FontsLoaded;

    public event EventHandler? DropDownOpened;

    public event EventHandler? DropDownClosed;

    public event EventHandler<string>? SearchTextChanged;

    public DataTemplate FontItemTemplate
    {
        get { return (DataTemplate)GetValue(FontItemTemplateProperty); }
        set { SetValue(FontItemTemplateProperty, value); }
    }
    public static readonly DependencyProperty FontItemTemplateProperty =
        DependencyProperty.Register(nameof(FontItemTemplate), typeof(DataTemplate), typeof(FontPicker), new PropertyMetadata(DefaultFontItemTemplate));

    public string? SelectedFontFamily
    {
        get { return (string?)GetValue(SelectedFontFamilyProperty); }
        set { SetValue(SelectedFontFamilyProperty, value); }
    }

    public static readonly DependencyProperty SelectedFontFamilyProperty =
        DependencyProperty.Register(nameof(SelectedFontFamily), typeof(string), typeof(FontPicker), new PropertyMetadata("Segoe UI", OnSelectedFontFamilyChanged));

    public IEnumerable<FontItem>? Fonts
    {
        get { return (IEnumerable<FontItem>?)GetValue(FontsProperty); }
        set { SetValue(FontsProperty, value); }
    }

    public static readonly DependencyProperty FontsProperty =
        DependencyProperty.Register(nameof(Fonts), typeof(IEnumerable<FontItem>), typeof(FontPicker), new PropertyMetadata(null, OnSourceChanged));

    public bool IncludeSystemFonts
    {
        get { return (bool)GetValue(IncludeSystemFontsProperty); }
        set { SetValue(IncludeSystemFontsProperty, value); }
    }

    public static readonly DependencyProperty IncludeSystemFontsProperty =
        DependencyProperty.Register(nameof(IncludeSystemFonts), typeof(bool), typeof(FontPicker), new PropertyMetadata(false, OnSourceChanged));

    public string PlaceholderText
    {
        get { return (string)GetValue(PlaceholderTextProperty); }
        set { SetValue(PlaceholderTextProperty, value); }
    }

    public static readonly DependencyProperty PlaceholderTextProperty =
        DependencyProperty.Register(nameof(PlaceholderText), typeof(string), typeof(FontPicker), new PropertyMetadata(Strings.FontPicker_PlaceholderText.GetLocalized(), OnPlaceholderTextChanged));

    public bool ShowFontPreview
    {
        get { return (bool)GetValue(ShowFontPreviewProperty); }
        set { SetValue(ShowFontPreviewProperty, value); }
    }

    public static readonly DependencyProperty ShowFontPreviewProperty =
        DependencyProperty.Register(nameof(ShowFontPreview), typeof(bool), typeof(FontPicker), new PropertyMetadata(false, OnPreviewChanged));

    public string PreviewText
    {
        get { return (string)GetValue(PreviewTextProperty); }
        set { SetValue(PreviewTextProperty, value); }
    }

    public static readonly DependencyProperty PreviewTextProperty =
        DependencyProperty.Register(nameof(PreviewText), typeof(string), typeof(FontPicker), new PropertyMetadata("AaBb 123", OnPreviewChanged));

    public FontItem? SelectedItem
    {
        get { return Find(SelectedFontFamily); }
    }

    public FontFamily? SelectedFont
    {
        get
        {
            var source = SelectedItem?.Source ?? SelectedFontFamily;
            return string.IsNullOrWhiteSpace(source) ? null : new FontFamily(source);
        }
    }

    public IReadOnlyList<FontItem> AvailableFonts
    {
        get
        {
            if (_items == null)
            {
                return Array.Empty<FontItem>();
            }

            return _items.AsReadOnly();
        }
    }

    private bool NeedsSystemFonts
    {
        get { return Fonts == null || IncludeSystemFonts; }
    }

    private static void OnSelectedFontFamilyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (FontPicker)d;
        picker.UpdateLabel();
        picker.SelectedFontChanged?.Invoke(picker, (string?)e.NewValue);
    }

    private static void OnSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (FontPicker)d;
        if (picker.IsLoaded)
        {
            _ = picker.LoadAsync();
        }
    }

    private static void OnPlaceholderTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((FontPicker)d).UpdateLabel();
    }

    private static void OnPreviewChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((FontPicker)d).RefreshItems();
    }

    public void AddFont(FontItem font)
    {
        ArgumentNullException.ThrowIfNull(font);

        AddCore(font);
        Rebuild();
    }

    public void AddFonts(IEnumerable<FontItem> fonts)
    {
        ArgumentNullException.ThrowIfNull(fonts);

        foreach (var font in fonts.ToList())
        {
            AddCore(font);
        }

        Rebuild();
    }

    public void RemoveFont(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        _added.RemoveAll(f => Same(f.Name, name));
        _removed.Add(name);
        Rebuild();
    }

    public void ResetFonts()
    {
        _added.Clear();
        _removed.Clear();
        Fonts = null;
        IncludeSystemFonts = false;
        _ = LoadAsync();
    }

    public Task ReloadAsync()
    {
        _systemTask = null;
        return LoadAsync();
    }

    public bool SelectFont(string nameOrSource)
    {
        var item = Find(nameOrSource);
        if (item == null)
        {
            return false;
        }

        SelectedFontFamily = item.Source;
        return true;
    }

    public bool SelectNext()
    {
        return SelectByOffset(1);
    }

    public bool SelectPrevious()
    {
        return SelectByOffset(-1);
    }

    public void ClearSelection()
    {
        SelectedFontFamily = null;
    }

    public void OpenDropDown()
    {
        if (_flyout != null && _button != null)
        {
            _flyout.ShowAt(_button);
        }
    }

    public void CloseDropDown()
    {
        _flyout?.Hide();
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        Detach();

        _button = GetTemplateChild(PartButton) as DropDownButton;
        _label = GetTemplateChild(PartLabel) as TextBlock;
        _flyout = _button?.Flyout as Flyout;
        _dropDown = _flyout?.Content as Grid;
        _search = FindPart<Microsoft.UI.Xaml.Controls.TextBox>(PartSearch);
        _list = FindPart<ListView>(PartList);
        _emptyText = FindPart<TextBlock>(PartEmptyText);

        Attach();
        UpdateLabel();
        ApplyFilter();
    }

    private T? FindPart<T>(string name) where T : FrameworkElement
    {
        return _dropDown?.Children.OfType<T>().FirstOrDefault(child => child.Name == name);
    }

    private void Attach()
    {
        if (_flyout != null)
        {
            _flyout.Opening += OnFlyoutOpening;
            _flyout.Opened += OnFlyoutOpened;
            _flyout.Closed += OnFlyoutClosed;
        }

        if (_search != null)
        {
            _search.TextChanged += OnSearchTextChanged;
            _search.PreviewKeyDown += OnSearchKeyDown;
        }

        if (_list != null)
        {
            _list.ContainerContentChanging += OnContainerContentChanging;
            _list.ItemClick += OnListItemClick;
        }
    }

    private void Detach()
    {
        if (_flyout != null)
        {
            _flyout.Opening -= OnFlyoutOpening;
            _flyout.Opened -= OnFlyoutOpened;
            _flyout.Closed -= OnFlyoutClosed;
        }

        if (_search != null)
        {
            _search.TextChanged -= OnSearchTextChanged;
            _search.PreviewKeyDown -= OnSearchKeyDown;
        }

        if (_list != null)
        {
            _list.ContainerContentChanging -= OnContainerContentChanging;
            _list.ItemClick -= OnListItemClick;
        }
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (_items == null)
        {
            await LoadAsync();
        }
    }

    private void OnFlyoutOpening(object? sender, object e)
    {
        if (_dropDown != null && _button != null)
        {
            _dropDown.Width = _button.ActualWidth;
        }

        if (_search != null)
        {
            _search.Text = string.Empty;
        }

        ApplyFilter();
    }

    private void OnFlyoutOpened(object? sender, object e)
    {
        _search?.Focus(FocusState.Programmatic);
        ScrollToHighlighted();
        DropDownOpened?.Invoke(this, EventArgs.Empty);
    }

    private void OnFlyoutClosed(object? sender, object e)
    {
        DropDownClosed?.Invoke(this, EventArgs.Empty);
    }

    private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
    {
        ApplyFilter();
        SearchTextChanged?.Invoke(this, _search?.Text ?? string.Empty);
    }

    private void OnSearchKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (_list == null)
        {
            return;
        }

        var count = (_list.ItemsSource as List<FontItem>)?.Count ?? 0;

        switch (e.Key)
        {
            case VirtualKey.Down when count > 0:
                _list.SelectedIndex = Math.Min(_list.SelectedIndex + 1, count - 1);
                ScrollToHighlighted();
                e.Handled = true;
                break;

            case VirtualKey.Up when count > 0:
                _list.SelectedIndex = Math.Max(_list.SelectedIndex - 1, 0);
                ScrollToHighlighted();
                e.Handled = true;
                break;

            case VirtualKey.Enter:
                Commit(_list.SelectedItem as FontItem);
                e.Handled = true;
                break;
        }
    }

    private void OnListItemClick(object sender, ItemClickEventArgs e)
    {
        Commit(e.ClickedItem as FontItem);
    }

    private void OnContainerContentChanging(ListViewBase sender, ContainerContentChangingEventArgs args)
    {
        if (args.InRecycleQueue)
        {
            return;
        }

        if (args.ItemContainer.ContentTemplateRoot is not Grid row || row.Children.Count < 2 || row.Children[1] is not TextBlock preview)
        {
            return;
        }

        preview.Text = PreviewText;
        preview.Visibility = ShowFontPreview ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ApplyFilter()
    {
        if (_list == null)
        {
            return;
        }

        if (_items == null)
        {
            _list.ItemsSource = null;
            SetEmptyVisible(false);
            return;
        }

        var query = _search?.Text.Trim() ?? string.Empty;

        var filtered = query.Length == 0
            ? _items.ToList()
            : _items.Where(f => f.Name.Contains(query, StringComparison.CurrentCultureIgnoreCase)).ToList();

        var selected = SelectedItem;

        _list.ItemsSource = filtered;
        _list.SelectedItem = selected != null && filtered.Contains(selected)
            ? selected
            : query.Length > 0 ? filtered.FirstOrDefault() : null;

        SetEmptyVisible(filtered.Count == 0);
        ScrollToHighlighted();
    }

    private void SetEmptyVisible(bool visible)
    {
        _emptyText?.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ScrollToHighlighted()
    {
        if (_list == null || !_list.IsLoaded)
        {
            return;
        }

        DispatcherQueue.TryEnqueue(() =>
        {
            if (_list.SelectedItem is { } item)
            {
                _list.ScrollIntoView(item);
            }
        });
    }

    private void Commit(FontItem? font)
    {
        if (font == null)
        {
            return;
        }

        SelectedFontFamily = font.Source;
        _flyout?.Hide();
    }

    private static bool Same(string? a, string? b)
    {
        return string.Equals(a, b, StringComparison.CurrentCultureIgnoreCase);
    }

    private FontItem? Find(string? value)
    {
        if (value == null || _items == null)
        {
            return null;
        }

        return _items.FirstOrDefault(f => Same(f.Source, value)) ?? _items.FirstOrDefault(f => Same(f.Name, value));
    }

    private bool SelectByOffset(int offset)
    {
        if (_items == null || _items.Count == 0)
        {
            return false;
        }

        var current = SelectedItem;
        var index = current == null ? 0 : _items.IndexOf(current) + offset;
        if (index < 0 || index >= _items.Count)
        {
            return false;
        }

        SelectedFontFamily = _items[index].Source;
        return true;
    }

    private void UpdateLabel()
    {
        if (_label == null)
        {
            return;
        }

        var name = _items == null ? SelectedFontFamily : SelectedItem?.Name;

        if (string.IsNullOrWhiteSpace(name))
        {
            _label.Text = PlaceholderText;
            VisualStateManager.GoToState(this, NoSelectionState, true);
        }
        else
        {
            _label.Text = name;
            VisualStateManager.GoToState(this, HasSelectionState, true);
        }
    }

    private void RefreshItems()
    {
        if (_list == null)
        {
            return;
        }

        _list.ItemsSource = null;
        ApplyFilter();
    }

    private void AddCore(FontItem font)
    {
        _removed.Remove(font.Name);
        _added.RemoveAll(f => Same(f.Name, font.Name));
        _added.Add(font);
    }

    private async Task LoadAsync()
    {
        var version = ++_loadVersion;

        if (NeedsSystemFonts)
        {
            _systemTask ??= Task.Run(() => GetSystemFontNames()
                .Where(n => !string.IsNullOrWhiteSpace(n))
                .Select(n => new FontItem(n))
                .ToList());

            try
            {
                await _systemTask;
            }
            catch (Exception)
            {
                _systemTask = null;
                return;
            }
        }

        if (version == _loadVersion)
        {
            Rebuild();
        }
    }

    private void Rebuild()
    {
        IEnumerable<FontItem> system = Array.Empty<FontItem>();

        if (NeedsSystemFonts)
        {
            if (_systemTask is not { IsCompletedSuccessfully: true })
            {
                return;
            }

            system = _systemTask.Result;
        }

        _items = _added
            .Concat(Fonts ?? Enumerable.Empty<FontItem>())
            .Concat(system)
            .Where(f => !_removed.Contains(f.Name))
            .DistinctBy(f => f.Name, StringComparer.CurrentCultureIgnoreCase)
            .OrderBy(f => f.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        UpdateLabel();
        ApplyFilter();
        FontsLoaded?.Invoke(this, EventArgs.Empty);
    }

    private static string[] GetSystemFontNames()
    {
        try
        {
            return CanvasTextFormat.GetSystemFontFamilies()
                                   .Where(n => !n.StartsWith('@'))
                                   .ToArray();
        }
        catch (Exception)
        {
            return ["Segoe UI", "Arial", "Calibri", "Consolas", "Georgia", "Times New Roman", "Verdana"];
        }
    }
}
