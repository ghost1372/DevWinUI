using System.Collections.Specialized;
using System.ComponentModel;

namespace DevWinUIGallery.Views;

public sealed partial class CollectionViewPage : Page
{
    private readonly ObservableCollection<CollectionViewProduct> _products =
    [
        new("Laptop", "Computers", 1299, true),
        new("Monitor", "Computers", 329, false),
        new("Keyboard", "Accessories", 79, true),
        new("Mouse", "Accessories", 39, true),
        new("Headset", "Audio", 99, false),
        new("Speaker", "Audio", 149, true),
        new("Webcam", "Accessories", 89, true),
        new("Desktop", "Computers", 999, true),
    ];
    private readonly CollectionView<CollectionViewProduct> _view;
    private readonly bool _ready;
    private int _added;

    public CollectionViewPage()
    {
        this.InitializeComponent();

        _view = new CollectionView<CollectionViewProduct>(_products)
        {
            SearchDelay = TimeSpan.FromMilliseconds(200),
            IsLive = true,
        };
        _view.AddSearchField(p => p.Name)
             .AddSearchField(p => p.Category)
             .ObserveProperty(nameof(CollectionViewProduct.IsInStock));
        _view.CollectionChanged += OnViewChanged;

        _ready = true;
        ApplySort();
        ProductList.ItemsSource = _view;
        UpdateCount();
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        base.OnNavigatedFrom(e);
        _view.CollectionChanged -= OnViewChanged;
        _view.Dispose();
    }

    private void ApplySort()
    {
        var direction = DescendingSwitch.IsOn ? ListSortDirection.Descending : ListSortDirection.Ascending;
        var byName = CollectionViewSortDescription.Create<CollectionViewProduct, string>(
            p => p.Name, direction, StringComparer.CurrentCultureIgnoreCase);

        using (_view.DeferRefresh())
        {
            _view.SortDescriptions.Clear();

            if (SortBox.SelectedIndex == 1)
            {
                _view.SortDescriptions.Add(CollectionViewSortDescription.Create<CollectionViewProduct, double>(p => p.Price, direction));
            }
            else if (SortBox.SelectedIndex == 2)
            {
                _view.SortDescriptions.Add(CollectionViewSortDescription.Create<CollectionViewProduct, string>(p => p.Category, direction));
            }

            _view.SortDescriptions.Add(byName);
        }
    }

    private void UpdateCount() => CountText.Text = $"Showing {_view.Count} of {_products.Count}";

    private void OnViewChanged(object? sender, NotifyCollectionChangedEventArgs e) => UpdateCount();

    private void OnSearchChanged(object sender, TextChangedEventArgs e)
    {
        if (_ready)
        {
            _view.SearchText = ((Microsoft.UI.Xaml.Controls.TextBox)sender).Text;
        }
    }

    private void OnSortChanged(object sender, RoutedEventArgs e)
    {
        if (_ready)
        {
            ApplySort();
        }
    }

    private void OnStockFilterChanged(object sender, RoutedEventArgs e)
    {
        if (_ready)
        {
            _view.Filter = StockSwitch.IsOn ? p => p.IsInStock : null;
        }
    }

    private void OnLiveChanged(object sender, RoutedEventArgs e)
    {
        if (_ready)
        {
            _view.IsLive = LiveSwitch.IsOn;
            if (LiveSwitch.IsOn)
            {
                _view.Refresh();
            }
        }
    }

    private void OnAddClick(object sender, RoutedEventArgs e)
    {
        _added++;
        _products.Add(new($"New item {_added}", "Accessories", 10 * _added, true));
        UpdateCount();
    }

    private void OnRemoveClick(object sender, RoutedEventArgs e)
    {
        if (ProductList.SelectedItem is CollectionViewProduct product)
        {
            _products.Remove(product);
            UpdateCount();
        }
    }
}

public sealed partial class CollectionViewProduct(string name, string category, double price, bool isInStock) : ObservableObject
{
    public string Name { get; } = name;
    public string Category { get; } = category;
    public double Price { get; } = price;

    [ObservableProperty]
    public partial bool IsInStock { get; set; } = isInStock;
}
