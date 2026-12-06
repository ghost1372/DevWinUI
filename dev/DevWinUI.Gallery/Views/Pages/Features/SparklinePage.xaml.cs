using Microsoft.UI.Dispatching;

namespace DevWinUIGallery.Views;

public sealed partial class SparklinePage : Page
{
    private const int MaxLivePoints = 40;
    private const int LargePointCount = 50_000;
    private const int GoldWindow = 300;

    private readonly Random _random = new();
    private readonly DispatcherQueueTimer _goldTimer;
    private int _nextSample;
    private double _goldPrice = 2351.40;

    public ObservableCollection<double> LiveValues { get; } = new(new double[]
    {
        42, 48, 45, 58, 63, 55, 60, 72, 68, 75, 70, 82, 78, 64, 59, 66, 74, 81, 77, 85
    });

    public ObservableCollection<double> LivePrevious { get; } = new(new double[]
    {
        38, 44, 47, 52, 58, 60, 57, 62, 66, 64, 69, 72, 70, 66, 61, 63, 68, 73, 75, 78
    });

    public ObservableCollection<string> LiveLabels { get; } = new();

    public ObservableCollection<double> GoldPrices { get; } = new();

    public double GoldPreviousClose { get; } = 2345.10;

    public string[] Months { get; } = { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };

    public string[] Days { get; } = Enumerable.Range(1, 14).Select(day => $"Nov {day}").ToArray();

    public string[] Games { get; } = Enumerable.Range(1, 12).Select(game => $"Game {game}").ToArray();

    public string[] Hours { get; } = Enumerable.Range(0, 12).Select(hour => $"{hour * 2:00}:00").ToArray();

    public double[] Revenue { get; } = { 12, 15, 14, 18, 22, 20, 26, 29, 27, 33, 38, 41 };

    public double[] RevenueLastYear { get; } = { 10, 13, 14, 15, 17, 19, 21, 24, 25, 27, 30, 33 };

    public double[] Temperature { get; } = { 16, 15, 15, 17, 20, 23, 26, 27, 25, 22, 19, 17 };

    public double[] LargeSeries { get; } = CreateLargeSeries(LargePointCount);

    public int LargeSeriesCount { get; } = LargePointCount;

    public double[] Churn { get; } = { 5.2, 5.0, 5.4, 4.9, 4.8, 4.6, 4.7, 4.3, 4.1, 4.0, 3.9, 3.8 };

    public double[] Traffic { get; } = { 320, 410, 380, 520, 610, 480, 540, 720, 690, 810, 760, 880, 640, 720 };

    public double[] Profit { get; } = { 120, -40, 80, 160, -90, -30, 140, 210, 60, -70, 180, 220, 90, -20 };

    public double[] Matches { get; } = { 1, 1, -1, 1, 0, -1, 1, 1, 1, -1, 1, 1 };

    public double[] Servers { get; } = { 4, 4, 6, 6, 6, 8, 8, 5, 5, 5, 7, 7 };

    public double[] Cpu { get; } = { 22, 30, 28, 45, 38, 52, 41, 35, 48, 39, 33, 38 };

    public double[] Memory { get; } = { 4.1, 4.3, 4.8, 5.2, 5.0, 5.6, 5.9, 6.1, 5.8, 6.0, 6.3, 6.2 };

    public double[] Latency { get; } = { 32, 41, 38, 55, 47, 39, 61, 44, 36, 50, 42, 38 };

    public SparklinePage()
    {
        for (int i = 0; i < LiveValues.Count; i++)
        {
            LiveLabels.Add(NextSampleLabel());
        }

        for (int i = 0; i < GoldWindow; i++)
        {
            GoldPrices.Add(NextGoldPrice());
        }

        _goldTimer = DispatcherQueue.GetForCurrentThread().CreateTimer();
        _goldTimer.Interval = TimeSpan.FromMilliseconds(50);
        _goldTimer.Tick += GoldTimer_Tick;

        InitializeComponent();

        UpdateGoldText();
        Unloaded += (_, _) => _goldTimer.Stop();
    }

    public static double ToTarget(bool isOn)
    {
        return isOn ? 75d : double.NaN;
    }

    public static double ToRangeMinimum(bool isOn)
    {
        return isOn ? 40d : double.NaN;
    }

    public static double ToRangeMaximum(bool isOn)
    {
        return isOn ? 60d : double.NaN;
    }

    public static string FormatRendered(int rendered, int total)
    {
        return rendered == 0 ? $"{total:N0} points" : $"{total:N0} points, {rendered:N0} drawn";
    }

    public static string FormatHover(double? value)
    {
        return value is null ? "Hover, click, or Tab in and use the arrow keys" : $"Value: {value:0.0}";
    }

    public static string FormatSelection(int index, double? value)
    {
        return value is null ? "No point selected" : $"Selected point {index + 1}: {value:0.0}";
    }

    public static string FormatTrend(SparklineTrend trend)
    {
        return $"Trend: {trend}";
    }

    private static double[] CreateLargeSeries(int count)
    {
        var random = new Random(7);
        var values = new double[count];
        double value = 100;

        for (int i = 0; i < count; i++)
        {
            value += (random.NextDouble() - 0.5) * 4 + Math.Sin(i / 900d) * 0.8;
            values[i] = value;
        }

        return values;
    }

    private double NextGoldPrice()
    {
        _goldPrice += (_random.NextDouble() - 0.5) * 0.8;
        return Math.Round(_goldPrice, 2);
    }

    private void UpdateGoldText()
    {
        double change = _goldPrice - GoldPreviousClose;

        GoldPriceText.Text = $"{_goldPrice:#,##0.00}";
        GoldChangeText.Text = $"{change:+0.00;-0.00;0.00} ({change / GoldPreviousClose:+0.00%;-0.00%;0.00%})";
    }

    private string NextSampleLabel()
    {
        _nextSample++;
        return $"#{_nextSample}";
    }

    private void GoldSparkline_Loaded(object sender, RoutedEventArgs e)
    {
        if (GoldLiveSwitch.IsOn)
        {
            _goldTimer.Start();
        }
    }

    private void GoldSparkline_Unloaded(object sender, RoutedEventArgs e)
    {
        _goldTimer.Stop();
    }

    private void GoldLive_Toggled(object sender, RoutedEventArgs e)
    {
        if (GoldLiveSwitch.IsOn)
        {
            _goldTimer.Start();
        }
        else
        {
            _goldTimer.Stop();
        }
    }

    private void GoldTimer_Tick(DispatcherQueueTimer sender, object args)
    {
        GoldPrices.Add(NextGoldPrice());

        if (GoldPrices.Count > GoldWindow)
        {
            GoldPrices.RemoveAt(0);
        }

        UpdateGoldText();
    }

    private void TglPrevious_Toggled(object sender, RoutedEventArgs e)
    {
        LiveSparkline.PreviousValues = TglPrevious.IsOn ? LivePrevious : null;
    }

    private void AddPoint_Click(object sender, RoutedEventArgs e)
    {
        double last = LiveValues.Count > 0 ? LiveValues[^1] : 50;
        double lastPrevious = LivePrevious.Count > 0 ? LivePrevious[^1] : 50;
        LiveLabels.Add(NextSampleLabel());
        LivePrevious.Add(Math.Clamp(lastPrevious + (_random.NextDouble() - 0.5) * 24, 0, 100));
        LiveValues.Add(Math.Clamp(last + (_random.NextDouble() - 0.5) * 30, 0, 100));

        if (LiveValues.Count > MaxLivePoints)
        {
            LiveLabels.RemoveAt(0);
            LivePrevious.RemoveAt(0);
            LiveValues.RemoveAt(0);
        }
    }

    private void Randomize_Click(object sender, RoutedEventArgs e)
    {
        LiveValues.Clear();
        LivePrevious.Clear();
        LiveLabels.Clear();
        _nextSample = 0;

        double value = 50;
        double previous = 50;

        for (int i = 0; i < 24; i++)
        {
            value = Math.Clamp(value + (_random.NextDouble() - 0.5) * 30, 0, 100);
            previous = Math.Clamp(previous + (_random.NextDouble() - 0.5) * 24, 0, 100);
            LiveLabels.Add(NextSampleLabel());
            LivePrevious.Add(previous);
            LiveValues.Add(value);
        }
    }

    private void ClearSelection_Click(object sender, RoutedEventArgs e)
    {
        LiveSparkline.SelectedIndex = -1;
    }

    private void Replay_Click(object sender, RoutedEventArgs e)
    {
        LiveSparkline.PlayEntranceAnimation();
    }

    private void RevenueSparkline_PointInvoked(Sparkline sender, SparklinePointInvokedEventArgs args)
    {
        RevenueStatus.Text = $"{args.Label}: ${args.Value:0.0}k";
    }

    private void ProfitSparkline_PointInvoked(Sparkline sender, SparklinePointInvokedEventArgs args)
    {
        ProfitStatus.Text = $"{args.Label}: {args.Value:+$#,0;-$#,0;$0}";
    }
}
