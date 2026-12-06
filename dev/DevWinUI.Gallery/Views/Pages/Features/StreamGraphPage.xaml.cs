using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Media;

namespace DevWinUIGallery.Views;

public sealed partial class StreamGraphPage : Page
{
    private const int Points = 48;
    private const double DimmedOpacity = 0.5;
    private const string DefaultHoverText = "Hover a layer";

    private static readonly TimeSpan MorphDuration = TimeSpan.FromMilliseconds(650);

    private static readonly string[] Names =
    [
        "Rock", "Jazz", "Pop", "Classical", "Hip-hop", "Electronic", "Folk", "Metal",
        "Blues", "Country", "Reggae", "Soul", "Punk", "Ambient", "Latin", "Opera"
    ];

    private static readonly string[] PaletteKeys =
    [
        "StreamGraphVividPalette",
        "StreamGraphPastelPalette",
        "StreamGraphOceanPalette",
        "StreamGraphSunsetPalette",
        "StreamGraphAuroraPalette",
        "StreamGraphMonoPalette",
    ];

    private readonly ObservableCollection<StreamGraphSeries> _series = [];
    private readonly DispatcherTimer _timer = new();
    private readonly double[] _freq = new double[16];
    private readonly double[] _phase = new double[16];
    private readonly double[] _amp = new double[16];
    private readonly double[] _burst = new double[16];

    private Random _rnd = new(7);
    private double _tick;
    private bool _syncingSelection;

    public StreamGraphPage()
    {
        InitializeComponent();

        Graph.XLabels = [.. Enumerable.Range(1, Points).Select(i => $"Week {i}")];
        Graph.Series = _series;
        SyncLayerCount();

        for (var i = 0; i < _freq.Length; i++)
        {
            _freq[i] = 0.04 + _rnd.NextDouble() * 0.16;
            _phase[i] = _rnd.NextDouble() * Math.PI * 2;
            _amp[i] = 0.6 + _rnd.NextDouble() * 2.2;
        }

        _timer.Tick += Timer_Tick;
        Unloaded += (_, _) => _timer.Stop();
    }

    public IReadOnlyList<StreamGraphPalette> Palettes { get; } =
        [.. PaletteKeys.Select(key => (StreamGraphPalette)Application.Current.Resources[key])];

    private void SyncLayerCount()
    {
        var count = (int)CountSlider.Value;

        while (_series.Count > count)
        {
            var removed = _series[^1];
            if (ReferenceEquals(Graph.SelectedSeries, removed))
            {
                Graph.SelectedSeries = null;
            }

            _series.RemoveAt(_series.Count - 1);
            Legend.Items.RemoveAt(Legend.Items.Count - 1);
        }

        while (_series.Count < count)
        {
            var i = _series.Count;
            var length = i > 0 ? _series[0].Values.Length : Points;
            var series = new StreamGraphSeries { Name = Names[i % Names.Length], Values = MakeBumpy(length) };
            _series.Add(series);

            // The legend is a ChipGroup, each chip is tinted with its layer color
            Legend.Items.Add(new Chip
            {
                Text = series.Name,
                Tag = series,
                TintColor = GetTint(series)
            });
        }
    }

    private Windows.UI.Color GetTint(StreamGraphSeries series)
    {
        return Graph.GetSeriesFill(series) is SolidColorBrush brush ? brush.Color : Colors.Transparent;
    }

    private Chip? FindChip(StreamGraphSeries? series)
    {
        return series == null ? null : Legend.Items.OfType<Chip>().FirstOrDefault(c => ReferenceEquals(c.Tag, series));
    }

    private double[] MakeBumpy(int n)
    {
        var values = new double[n];
        var bumps = _rnd.Next(1, 4);

        for (var b = 0; b < bumps; b++)
        {
            var center = _rnd.NextDouble() * n;
            var width = 2 + _rnd.NextDouble() * 6;
            var height = 1 + _rnd.NextDouble() * 5;

            for (var i = 0; i < n; i++)
            {
                values[i] += height * Math.Exp(-Math.Pow(i - center, 2) / (2 * width * width));
            }
        }

        for (var i = 0; i < n; i++)
        {
            values[i] += _rnd.NextDouble() * 0.25;
        }

        return values;
    }

    private void RefreshLegendTints()
    {
        foreach (var chip in Legend.Items.OfType<Chip>())
        {
            if (chip.Tag is StreamGraphSeries series)
            {
                chip.TintColor = GetTint(series);
            }
        }
    }

    private void PaletteOption_ValueChanged(ChoiceOption sender, object? value)
    {
        if (Graph == null || value is not StreamGraphPalette palette)
        {
            return;
        }

        Graph.Palette = palette;
        RefreshLegendTints();
    }

    private void CountSlider_ValueChanged(object sender, RangeBaseValueChangedEventArgs e)
    {
        if (Graph != null)
        {
            SyncLayerCount();
        }
    }

    private void AnimateSwitch_Toggled(object sender, RoutedEventArgs e)
    {
        if (Graph != null)
        {
            Graph.AnimationDuration = ((ToggleSwitch)sender).IsOn ? MorphDuration : TimeSpan.Zero;
        }
    }

    private void Randomize_Click(object sender, RoutedEventArgs e)
    {
        _rnd = new Random();
        foreach (var series in _series)
        {
            series.Values = MakeBumpy(Math.Max(2, series.Values.Length));
        }

        Graph.Refresh();
    }

    private void LiveSwitch_Toggled(object sender, RoutedEventArgs e)
    {
        if (Graph == null)
        {
            return;
        }

        if (LiveSwitch.IsOn)
        {
            var n = _series.Count > 0 ? _series[0].Values.Length : Points;
            var rate = RateSlider.Value;
            Graph.XLabels = [.. Enumerable.Range(0, n)
                .Select(i => DateTime.Now.AddSeconds(-(n - 1 - i) / rate).ToString("HH:mm:ss"))];

            Graph.MaxPoints = (int)WindowSlider.Value;
            Graph.FixedLabelFormatter = RelativeLabel;
            _timer.Interval = TimeSpan.FromMilliseconds(1000.0 / rate);
            _timer.Start();
        }
        else
        {
            _timer.Stop();
            Graph.MaxPoints = 0;
            Graph.FixedLabelFormatter = null;
        }
    }

    private string RelativeLabel(double agePoints)
    {
        if (agePoints < 0.5)
        {
            return "now";
        }

        var seconds = agePoints / RateSlider.Value;
        return $"-{seconds:0.#}s";
    }

    private void Timer_Tick(object? sender, object e)
    {
        _tick++;
        var values = new double[_series.Count];
        for (var i = 0; i < values.Length; i++)
        {
            var k = i % _freq.Length;
            _burst[k] *= 0.88;
            if (_rnd.NextDouble() < 0.015)
            {
                _burst[k] += 2 + _rnd.NextDouble() * 4;
            }

            values[i] = 0.4
                      + _amp[k] * (0.5 + 0.5 * Math.Sin(_tick * _freq[k] + _phase[k]))
                      + _burst[k]
                      + _rnd.NextDouble() * 0.25;
        }

        Graph.Push(values, DateTime.Now.ToString("HH:mm:ss"));
    }

    private void RateSlider_ValueChanged(object sender, RangeBaseValueChangedEventArgs e)
    {
        if (LiveSwitch == null)
        {
            return;
        }

        _timer.Interval = TimeSpan.FromMilliseconds(1000.0 / e.NewValue);
        if (LiveSwitch.IsOn && Graph != null)
        {
            Graph.FixedLabelFormatter = RelativeLabel;
        }
    }

    private void WindowSlider_ValueChanged(object sender, RangeBaseValueChangedEventArgs e)
    {
        if (Graph != null && LiveSwitch != null && LiveSwitch.IsOn)
        {
            Graph.MaxPoints = (int)e.NewValue;
        }
    }

    // Legend chip -> graph
    private void Legend_SelectionChanged(object? sender, ChipSelectionChangedEventArgs e)
    {
        if (_syncingSelection)
        {
            return;
        }

        _syncingSelection = true;
        Graph.SelectedSeries = (Legend.SelectedItem as Chip)?.Tag as StreamGraphSeries;
        _syncingSelection = false;
    }

    // Graph -> legend chip
    private void Graph_SelectedSeriesChanged(object? sender, StreamGraphSeries? series)
    {
        var selected = FindChip(series);

        if (!_syncingSelection)
        {
            _syncingSelection = true;
            Legend.SelectedItem = selected;
            _syncingSelection = false;
        }

        foreach (var chip in Legend.Items.OfType<Chip>())
        {
            chip.Opacity = series != null && !ReferenceEquals(chip, selected) ? DimmedOpacity : 1;
        }

        HoverText.Text = series?.Name ?? DefaultHoverText;
    }

    private void Graph_HoveredSeriesChanged(object? sender, StreamGraphSeries? series)
    {
        HoverText.Text = series?.Name ?? Graph.SelectedSeries?.Name ?? DefaultHoverText;
    }
}
