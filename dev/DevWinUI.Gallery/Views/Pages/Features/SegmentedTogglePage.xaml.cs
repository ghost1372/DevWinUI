namespace DevWinUIGallery.Views;

public sealed partial class SegmentedTogglePage : Page
{
    private int _inboxCount = 3;

    public SegmentedTogglePage()
    {
        ViewChangedCommand = DelegateCommand.Create(OnViewChanged);

        InitializeComponent();

        ModeToggle.Loaded += (_, _) => UpdateModeStatus();
        UpdateModeStatus();
    }

    public IReadOnlyList<string> Sizes { get; } = (string[])["Small", "Medium", "Large"];

    public IReadOnlyList<SegmentedToggleViewOption> Views { get; } =
        (SegmentedToggleViewOption[])[
        new SegmentedToggleViewOption("List", "list"),
        new SegmentedToggleViewOption("Grid", "grid"),
        new SegmentedToggleViewOption("Details", "details")
    ];

    public IDelegateCommand ViewChangedCommand { get; }

    private void ModeToggle_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        UpdateModeStatus();
    }

    private void SelectGrid_Click(object sender, RoutedEventArgs e)
    {
        ViewToggle.SelectedValue = "grid";
    }

    private void ClearView_Click(object sender, RoutedEventArgs e)
    {
        ViewToggle.SelectedValue = null;
        CommandStatus.Text = "Selection cleared";
    }

    private void OnViewChanged(object? parameter)
    {
        CommandStatus.Text = $"Command executed with '{parameter}'";
    }

    private void AddMessage_Click(object sender, RoutedEventArgs e)
    {
        _inboxCount++;
        InboxItem.Badge = _inboxCount;
    }

    private void ClearMessages_Click(object sender, RoutedEventArgs e)
    {
        _inboxCount = 0;
        InboxItem.Badge = null;
    }

    private void UpdateModeStatus()
    {
        if (ModeStatus is null)
        {
            return;
        }

        string selected = (ModeToggle.SelectedItem as ContentControl)?.Content?.ToString() ?? "None";
        ModeStatus.Text = $"Selected: {selected} (index {ModeToggle.SelectedIndex})";
    }

    private void ControlExample_ResetRequested(object? sender, EventArgs e)
    {
        // Appearance
        MainToggle.Kind = SegmentedToggleKind.Fill;
        MainToggle.BackgroundStyle = SegmentedToggleBackgroundStyle.Soft;
        MainToggle.Orientation = Orientation.Horizontal;
        MainToggle.IconPlacement = SegmentedToggleIconPlacement.Left;
        MainToggle.IsCompact = false;
        MainToggle.ClearValue(SegmentedToggle.SelectionIndicatorBrushProperty);
        IndicatorBrushOption.Reset();

        // Indicator
        MainToggle.IndicatorPlacement = SegmentedToggleIndicatorPlacement.Bottom;
        MainToggle.IndicatorSize = SegmentedToggleIndicatorSize.Small;
        MainToggle.ShowSelectionIndicator = true;
        MainToggle.ShowUnderlineTrack = true;

        // Behavior
        MainToggle.AnimationKind = SegmentedToggleAnimationKind.Elastic;
        MainToggle.IsSpotlightEnabled = false;
        MainToggle.IsDragSelectionEnabled = false;

        MainToggle.SelectedIndex = 0;
    }
}

[WinRT.GeneratedBindableCustomProperty]
public sealed partial class SegmentedToggleViewOption
{
    public SegmentedToggleViewOption(string name, string key)
    {
        Name = name;
        Key = key;
    }

    public string Name { get; }

    public string Key { get; }

    public override string ToString()
    {
        return Name;
    }
}
