using Microsoft.UI.Xaml.Media;
using Windows.ApplicationModel.DataTransfer;

namespace DevWinUIGallery.Views;

public sealed partial class HeatmapPage : Page
{
    private const string DefaultSelectionText = "Click a cell or use the arrow keys";
    private static readonly string[] Days = ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"];

    public HeatmapPage()
    {
        InitializeComponent();

        ActivityMap.RowHeaders = Days;
        ActivityMap.ColumnHeaders = Enumerable.Range(0, 24).Select(h => h.ToString("00")).ToArray();
        ActivityMap.ItemsSource = BuildActivity();

        var names = "ABCDEFGH".Select(c => c.ToString()).ToArray();
        CorrelationMap.RowHeaders = names;
        CorrelationMap.ColumnHeaders = names;
        CorrelationMap.ItemsSource = BuildCorrelation(names.Length);

        CalendarMap.Thresholds = [1, 4, 7, 10];
        CalendarMap.ItemsSource = BuildContributions();

        TemplateMap.RowHeaders = new[] { "North", "South", "East", "West" };
        TemplateMap.ColumnHeaders = new[] { "Q1", "Q2", "Q3", "Q4" };
        TemplateMap.ItemsSource = BuildSales();

        LargeMap.RowHeaders = Enumerable.Range(1, 2000).Select(i => $"Row {i}").ToArray();
        LargeMap.ColumnHeaders = Enumerable.Range(1, 120).Select(i => $"C{i}").ToArray();
        LargeMap.ItemsSource = BuildLarge(2000, 120);

        ActualThemeChanged += OnActualThemeChanged;
    }

    public static Brush? ResolveScale(object item)
    {
        return item is ComboBoxItem { Tag: Brush brush } ? brush : null;
    }

    public static int ToInt(double value)
    {
        return (int)value;
    }

    public static DoubleCollection? ToThresholds(bool enabled)
    {
        return enabled ? [20, 40, 60, 80] : null;
    }

    public static double ToLowerPercentile(bool clip)
    {
        return clip ? 2 : 0;
    }

    public static double ToUpperPercentile(bool clip)
    {
        return clip ? 98 : 100;
    }

    public static HeatmapNoDataStyle ToNoDataStyle(bool hatched)
    {
        return hatched ? HeatmapNoDataStyle.Hatched : HeatmapNoDataStyle.Solid;
    }

    public static TimeSpan ToDuration(bool animate)
    {
        return animate ? TimeSpan.FromMilliseconds(250) : TimeSpan.Zero;
    }

    private static double[,] BuildActivity()
    {
        var random = new Random(7);
        var data = new double[7, 24];

        for (var r = 0; r < 7; r++)
        {
            for (var c = 0; c < 24; c++)
            {
                var peak = Math.Exp(-Math.Pow((c - 14) / 5.0, 2)) * 70;
                data[r, c] = Math.Round(peak + random.NextDouble() * 30);
            }
        }

        data[2, 10] = 260;
        data[3, 5] = double.NaN;
        return data;
    }

    private static double[,] BuildCorrelation(int size)
    {
        var random = new Random(11);
        var data = new double[size, size];

        for (var i = 0; i < size; i++)
        {
            data[i, i] = 1;
            for (var j = i + 1; j < size; j++)
            {
                var value = Math.Round(-0.5 + random.NextDouble() * 1.4, 2);
                data[i, j] = value;
                data[j, i] = value;
            }
        }

        return data;
    }

    private static Dictionary<DateTime, double> BuildContributions()
    {
        var random = new Random(3);
        var data = new Dictionary<DateTime, double>();
        var end = DateTime.Today;

        for (var day = end.AddYears(-1).AddDays(1); day <= end; day = day.AddDays(1))
        {
            if (random.NextDouble() < 0.35)
            {
                continue;
            }

            var weight = day.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday ? 0.3 : 1d;
            data[day] = Math.Round(random.NextDouble() * random.NextDouble() * 14 * weight);
        }

        return data;
    }

    private static double[,] BuildSales()
    {
        var random = new Random(5);
        var data = new double[4, 4];

        for (var r = 0; r < 4; r++)
        {
            for (var c = 0; c < 4; c++)
            {
                data[r, c] = Math.Round(40 + random.NextDouble() * 160);
            }
        }

        return data;
    }

    private static double[,] BuildLarge(int rows, int columns)
    {
        var random = new Random(21);
        var data = new double[rows, columns];

        for (var r = 0; r < rows; r++)
        {
            for (var c = 0; c < columns; c++)
            {
                data[r, c] = Math.Sin(r / 40.0) * Math.Cos(c / 12.0) + random.NextDouble() * 0.3;
            }
        }

        return data;
    }

    private void OnActualThemeChanged(FrameworkElement sender, object args)
    {
        DispatcherQueue.TryEnqueue(Bindings.Update);
    }

    private void ActivityMap_CellInvoked(Heatmap sender, HeatmapCellEventArgs e)
    {
        var value = double.IsFinite(e.Value) ? e.Value.ToString("0.##") : "no data";
        SelectionText.Text = $"{Days[e.Row]} {e.Column:00}:00 - {value}";
    }

    private void CalendarMap_CellInvoked(Heatmap sender, HeatmapCellEventArgs e)
    {
        var value = double.IsFinite(e.Value) ? e.Value.ToString("0") : "no contributions";
        CalendarText.Text = $"{e.Date:D} - {value}";
    }

    private void CopyCsv_Click(object sender, RoutedEventArgs e)
    {
        var package = new DataPackage();
        package.SetText(ActivityMap.ExportCsv());
        Clipboard.SetContent(package);
    }

    private void ControlExample_ResetRequested(object? sender, EventArgs e)
    {
        CmbScale.SelectedIndex = 0;
        SldSteps.Value = 0;
        TglThresholds.IsOn = false;
        TglReverse.IsOn = false;

        TglValues.IsOn = true;
        TglClip.IsOn = false;
        TglHatch.IsOn = false;
        SldTicks.Value = 2;

        TglAnimate.IsOn = false;
        SldRotation.Value = 0;

        ActivityMap.SelectedRow = -1;
        ActivityMap.SelectedColumn = -1;
        SelectionText.Text = DefaultSelectionText;
    }
}
