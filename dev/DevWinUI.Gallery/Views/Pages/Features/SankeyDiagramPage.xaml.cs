using Microsoft.UI.Xaml.Controls.Primitives;
using Windows.Foundation;

namespace DevWinUIGallery.Views;

public sealed partial class SankeyDiagramPage : Page
{
    private readonly SankeyLink _cycleLink = new("retirement", "income", 400);

    private int _preset;

    public string[] PresetNames { get; } = SankeySamples.Names;

    public SankeyDiagramPage()
    {
        InitializeComponent();
        SankeySamples.Load(Diagram, 0);
    }

    private void PresetOption_ValueChanged(ChoiceOption sender, object? value)
    {
        if (Diagram is null)
        {
            return;
        }

        int index = Array.IndexOf(SankeySamples.Names, value as string);
        if (index < 0 || index == _preset)
        {
            return;
        }

        LoadPreset(index);
    }

    private void LoadPreset(int index)
    {
        _preset = index;

        TglCycle.IsOn = false;
        TglCycle.IsEnabled = index == 0;

        SankeySamples.Reset(Diagram);
        SankeySamples.Load(Diagram, index);
    }

    private void OnCycleToggled(object sender, RoutedEventArgs e)
    {
        if (((ToggleSwitch)sender).IsOn)
        {
            Diagram.Links.Add(_cycleLink);
        }
        else
        {
            Diagram.Links.Remove(_cycleLink);
        }
    }

    private void OnResetLayoutClick(object sender, RoutedEventArgs e)
    {
        Diagram.ResetLayout();
    }

    private void OnReplayClick(object sender, RoutedEventArgs e)
    {
        Diagram.PlayEntrance();
    }

    private void OnSelectAllClick(object sender, RoutedEventArgs e)
    {
        Diagram.SelectAll();
    }

    private void OnClearSelectionClick(object sender, RoutedEventArgs e)
    {
        Diagram.ClearSelection();
    }

    private void OnDiagramSelectionChanged(object? sender, SankeySelectionChangedEventArgs e)
    {
        int count = Diagram.SelectedNodes.Count + Diagram.SelectedLinks.Count + Diagram.SelectedLegendEntries.Count;
        StatusText.Text = count == 0
            ? "Nothing selected"
            : $"{count} selected, {Diagram.GetSelectionTotal():N0} total";
    }

    private void OnNodeHovered(object? sender, SankeyNode? node)
    {
        HoverText.Text = node is null ? string.Empty : $"{node.Label ?? node.Id}: {Diagram.GetNodeTotal(node):N0}";
    }

    private void OnLinkHovered(object? sender, SankeyLink? link)
    {
        HoverText.Text = link is null ? string.Empty : $"Flow: {link.Source} → {link.Target} ({link.Value:N0})";
    }

    private void OnNodeRightTapped(object? sender, SankeyNodeRightTappedEventArgs e)
    {
        bool selected = Diagram.SelectedNodes.Contains(e.Node);
        ShowMenu(e.Position, selected, () => Diagram.Select(e.Node), () => Diagram.Deselect(e.Node));
    }

    private void OnLinkRightTapped(object? sender, SankeyLinkRightTappedEventArgs e)
    {
        bool selected = Diagram.SelectedLinks.Contains(e.Link);
        ShowMenu(e.Position, selected, () => Diagram.Select(e.Link), () => Diagram.Deselect(e.Link));
    }

    private void ShowMenu(Point position, bool selected, Action select, Action deselect)
    {
        var toggle = new MenuFlyoutItem { Text = selected ? "Deselect" : "Select" };
        toggle.Click += (_, _) => (selected ? deselect : select)();

        var clear = new MenuFlyoutItem { Text = "Clear selection" };
        clear.Click += (_, _) => Diagram.ClearSelection();

        var flyout = new MenuFlyout();
        flyout.Items.Add(toggle);
        flyout.Items.Add(clear);
        flyout.ShowAt(Diagram, new FlyoutShowOptions { Position = position });
    }

    private void ControlExample_ResetRequested(object? sender, EventArgs e)
    {
        LoadPreset(0);
        CmbPreset.Value = SankeySamples.Names[0];

        Diagram.SelectionMode = SankeySelectionMode.Single;
        Diagram.SelectionHighlight = SankeySelectionHighlight.Union;
        Diagram.LockHighlightOnSelection = true;
        Diagram.AllowNodeDragging = false;
        Diagram.AnimationsEnabled = true;
        Diagram.ShowFlowShimmer = true;
        Diagram.RichTooltips = true;

        StatusText.Text = "Nothing selected";
        HoverText.Text = string.Empty;
    }
}
