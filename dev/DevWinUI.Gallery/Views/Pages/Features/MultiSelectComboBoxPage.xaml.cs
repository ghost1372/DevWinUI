namespace DevWinUIGallery.Views;

public sealed partial class MultiSelectComboBoxPage : Page
{
    public record Country(string Name, string Code);

    public record Product(string Name, IReadOnlyList<Product>? Children = null);

    public record Topic(string Name, int Count);

    private readonly List<Country> _countries =
    [
        new("Germany", "DE"),
        new("Japan", "JP"),
        new("Brazil", "BR"),
        new("Canada", "CA"),
        new("India", "IN"),
        new("Kenya", "KE"),
        new("Norway", "NO"),
        new("Singapore", "SG"),
    ];

    public MultiSelectComboBoxPage()
    {
        InitializeComponent();

        // Main sample: objects need a DisplayMemberSelector to show their text.
        CountryBox.DisplayMemberSelector = o => ((Country)o).Name;
        CountryBox.ItemsSource = _countries;
        CountryBox.SelectItems(_countries.Take(2));

        // Chips and overflow
        ChipLimitBox.DisplayMemberSelector = o => ((Country)o).Name;
        ChipLimitBox.ItemsSource = _countries;
        ChipLimitBox.SelectItems(_countries.Take(4));

        var cities = new List<string> { "Tokyo", "New York", "London", "Madrid", "Los Angeles", "Paris", "Beijing", "Singapore" };
        CityBox.ItemsSource = cities;
        CityBox.SelectItems(cities.Take(4));

        FruitBox.ItemsSource = new List<string> { "Apple", "Banana", "Cherry", "Mango", "Peach", "Plum" };

        var options = new List<string> { "Option A", "Option B", "Option C", "Option D", "Option E", "Option F" };
        foreach (var box in new[] { StackedBox, SolidBox, LightBox, FadeBox })
        {
            box.ItemsSource = options;
            box.SelectItems(options.Take(4));
        }

        // Hierarchy: children are discovered through ChildrenSelector.
        var products = new List<Product>
        {
            new("Compass"),
            new("Atlas", [new("Vector Search"), new("Atlas CLI")]),
            new("Relational Migrator"),
        };
        ProductBox.DisplayMemberSelector = o => ((Product)o).Name;
        ProductBox.ChildrenSelector = o => ((Product)o).Children;
        ProductBox.ItemsSource = products;
        ProductBox.SelectItems(products.Take(2));

        // Counts: CountSelector adds a count next to each item.
        TopicBox.DisplayMemberSelector = o => ((Topic)o).Name;
        TopicBox.CountSelector = o => ((Topic)o).Count;
        TopicBox.ItemsSource = new List<Topic>
        {
            new("green building", 70),
            new("industry 4.0", 15),
            new("internet of things", 1),
            new("labor market", 1),
            new("leadership", 1),
            new("logistics", 109),
            new("mobility-as-a-service", 1),
            new("nutrition", 4),
        };

        GermanBox.DisplayMemberSelector = o => ((Country)o).Name;
        GermanBox.ItemsSource = _countries;
    }

    private static int ToInt(double value)
    {
        return double.IsNaN(value) ? 0 : (int)value;
    }

    #region MultiSelectComboBox

    private void CountryBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var names = CountryBox.SelectedItems.Cast<Country>().Select(c => c.Name).ToList();
        CountryResult.Text = names.Count == 0
            ? "Nothing selected"
            : $"Selected: {string.Join(", ", names)}";
    }

    private void MultiSelect_ResetRequested(object? sender, EventArgs e)
    {
        CountryBox.Header = "Countries";
        CountryBox.Description = string.Empty;
        CountryBox.PlaceholderText = "Pick countries…";
        MaxChipsBox.Value = 2;
        CountryBox.OverflowStyle = MultiSelectComboBoxOverflowStyle.Summary;
        CountryBox.SelectionVisual = MultiSelectComboBoxVisual.CheckBox;
        CountryBox.WrapChips = false;
        CountryBox.IsCompact = false;
        CountryBox.ShowSearchBox = true;
        CountryBox.ShowSelectAll = true;
        CountryBox.ShowClearButton = true;
        CountryBox.ShowChipRemoveButtons = true;
        CountryBox.ShowApplyButton = false;
        CountryBox.IsEnabled = true;

        CountryBox.ClearSelection();
        CountryBox.SelectItems(_countries.Take(2));
    }

    #endregion

    #region Hierarchy and counts

    private void TopicBox_Applied(object? sender, EventArgs e)
    {
        ApplyResult.Text = TopicBox.SelectedItems.Count == 0
            ? "Applied: all topics"
            : $"Applied: {TopicBox.GetSelectedText(", ")}";
    }

    #endregion
}
