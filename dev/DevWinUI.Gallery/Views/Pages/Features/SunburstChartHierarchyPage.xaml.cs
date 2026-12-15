namespace DevWinUIGallery.Views;

public sealed partial class SunburstChartHierarchyPage : Page
{
    private const string NothingSelectedText = "Nothing selected";

    public ObservableCollection<SunburstNode> Data { get; } = [.. CreateData()];

    public SunburstChartHierarchyPage()
    {
        InitializeComponent();
    }

    public TimeSpan ToMilliseconds(double milliseconds) => TimeSpan.FromMilliseconds(milliseconds);

    public int GetOutlineLevel(bool isOutlined) => isOutlined ? 2 : -1;

    public string GetHoverText(SunburstNode? node) => $"Hover: {node?.Label ?? "-"}";

    private void Chart_ItemInvoked(object? sender, SunburstNode node)
    {
        SelectionText.Text = $"Selected: {node.Label}";
    }

    private void Randomize_Click(object sender, RoutedEventArgs e)
    {
        foreach (SunburstNode leaf in Leaves(Data))
        {
            leaf.Value = Random.Shared.Next(3, 25);
        }
    }

    private void AddNode_Click(object sender, RoutedEventArgs e)
    {
        Data.Add(new SunburstNode { Label = $"New {Data.Count}", Value = Random.Shared.Next(5, 20) });
    }

    private void ZoomOut_Click(object sender, RoutedEventArgs e)
    {
        Chart.ZoomOut();
    }

    private void ResetZoom_Click(object sender, RoutedEventArgs e)
    {
        Chart.ResetZoom();
    }

    private void ControlExample_ResetRequested(object? sender, EventArgs e)
    {
        Chart.ResetZoom();
        Chart.SelectedItem = null;

        Data.Clear();
        foreach (SunburstNode node in CreateData())
        {
            Data.Add(node);
        }

        SldInnerRadius.Value = 60;
        SldRingGap.Value = 2;
        SldSegmentSpacing.Value = 0.6;
        SldStartAngle.Value = -90;
        SldLevelTintStep.Value = 0.16;
        SldStrokeThickness.Value = 0;
        SldAnimationDuration.Value = 500;
        TglOutline.IsOn = false;

        Chart.ShowLabels = true;
        Chart.LabelContent = SunburstLabelContent.Label;
        Chart.LabelPlacement = SunburstLabelPlacement.Inside;
        Chart.LabelOrientation = SunburstLabelOrientation.Auto;
        Chart.LabelWrapping = false;
        Chart.LabelFontSize = 11;
        Chart.OuterLabelMargin = 80;
        Chart.DrillDownEnabled = true;
        Chart.IsAnimationEnabled = true;

        SelectionText.Text = NothingSelectedText;
    }

    private static SunburstNode[] CreateData()
    {
        return
        [
            new SunburstNode
            {
                Label = "Apps",
                Children =
                {
                    new SunburstNode { Label = "Office", Children = { new SunburstNode { Label = "Word", Value = 8 }, new SunburstNode { Label = "Excel", Value = 12, RadialScale = 1.5 }, new SunburstNode { Label = "PPT", Value = 5 } } },
                    new SunburstNode { Label = "Dev", Children = { new SunburstNode { Label = "VS", Value = 20, RadialScale = 1.8 }, new SunburstNode { Label = "Code", Value = 15 } } }
                }
            },
            new SunburstNode
            {
                Label = "Media",
                Children =
                {
                    new SunburstNode { Label = "Video", Children = { new SunburstNode { Label = "4K", Value = 18 }, new SunburstNode { Label = "HD", Value = 9 } } },
                    new SunburstNode { Label = "Music", Value = 11 }
                }
            },
            new SunburstNode { Label = "Docs", Value = 14 }
        ];
    }

    private static IEnumerable<SunburstNode> Leaves(IEnumerable<SunburstNode> nodes)
    {
        foreach (SunburstNode node in nodes)
        {
            if (node.Children.Count == 0)
            {
                yield return node;
            }
            else
            {
                foreach (SunburstNode leaf in Leaves(node.Children))
                {
                    yield return leaf;
                }
            }
        }
    }
}
