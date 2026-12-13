using System.Collections;
using System.Globalization;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Text;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Input;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;
using Windows.System;
using FontWeight = Windows.UI.Text.FontWeight;

namespace DevWinUI;

[TemplatePart(Name = PartScroll, Type = typeof(ScrollViewer))]
[TemplatePart(Name = PartCells, Type = typeof(Canvas))]
[TemplatePart(Name = PartRowHeaders, Type = typeof(Canvas))]
[TemplatePart(Name = PartColumnHeaders, Type = typeof(Canvas))]
[TemplatePart(Name = PartLegendBar, Type = typeof(Border))]
[TemplatePart(Name = PartLegendTicks, Type = typeof(Canvas))]
public sealed partial class Heatmap : Control
{
    private const string PartScroll = "PART_Scroll";
    private const string PartCells = "PART_Cells";
    private const string PartRowHeaders = "PART_RowHeaders";
    private const string PartColumnHeaders = "PART_ColumnHeaders";
    private const string PartLegendBar = "PART_LegendBar";
    private const string PartLegendTicks = "PART_LegendTicks";
    private const int LegendSamples = 128;
    private const int MaxPoolSize = 2048;
    private const double HeaderGap = 8;
    private const double LegendFontSize = 12;

    private readonly record struct CellPosition(int Row, int Column);

    private readonly Dictionary<int, HeatmapCell> _live = [];
    private readonly Stack<HeatmapCell> _pool = new();
    private readonly List<int> _staleCells = [];
    private readonly Dictionary<int, TextBlock> _rowHeaderElements = [];
    private readonly Dictionary<int, TextBlock> _columnHeaderElements = [];
    private readonly List<int> _staleHeaders = [];

    private ScrollViewer? _scroll;
    private Canvas? _dataCanvas;
    private Canvas? _rowHeaderCanvas;
    private Canvas? _columnHeaderCanvas;
    private Border? _legendBar;
    private Canvas? _legendTicks;

    private double[][] _data = [];
    private string[] _rowLabels = [];
    private string[] _columnLabels = [];
    private double[]? _thresholdValues;
    private HeatmapColorScale? _scale;
    private HeatmapCell? _selectedCell;
    private int _rows;
    private int _columns;
    private int _appliedRow = -1;
    private int _appliedColumn = -1;

    private bool _calendarActive;
    private DateTime _calendarStart;
    private DateTime _calendarEnd;
    private DateTime _gridStart;

    private double _rowHeaderWidth;
    private double _columnHeaderHeight;
    private double _columnAnchorY;
    private double _headerTextHeight;

    private bool _rebuildQueued;
    private int _requestVersion;
    private int _builtVersion;
    private bool _applyQueued;
    private bool _realizeQueued;
    private bool _rangeDirty = true;
    private bool _suppressSelection;

    public Heatmap()
    {
        DefaultStyleKey = typeof(Heatmap);
        ActualThemeChanged += OnActualThemeChanged;
    }

    public void Refresh()
    {
        RequestRebuild();
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        if (_scroll is not null)
        {
            _scroll.ViewChanged -= OnScrollViewChanged;
            _scroll.SizeChanged -= OnScrollSizeChanged;
        }

        _rowHeaderCanvas?.SizeChanged -= OnHeaderCanvasSizeChanged;
        _columnHeaderCanvas?.SizeChanged -= OnHeaderCanvasSizeChanged;

        _live.Clear();
        _pool.Clear();
        _rowHeaderElements.Clear();
        _columnHeaderElements.Clear();

        _scroll = GetTemplateChild(PartScroll) as ScrollViewer;
        _dataCanvas = GetTemplateChild(PartCells) as Canvas;
        _rowHeaderCanvas = GetTemplateChild(PartRowHeaders) as Canvas;
        _columnHeaderCanvas = GetTemplateChild(PartColumnHeaders) as Canvas;
        _legendBar = GetTemplateChild(PartLegendBar) as Border;
        _legendTicks = GetTemplateChild(PartLegendTicks) as Canvas;

        if (_scroll is not null)
        {
            _scroll.ViewChanged += OnScrollViewChanged;
            _scroll.SizeChanged += OnScrollSizeChanged;
        }

        _rowHeaderCanvas?.SizeChanged += OnHeaderCanvasSizeChanged;
        _columnHeaderCanvas?.SizeChanged += OnHeaderCanvasSizeChanged;

        _requestVersion++;
        Rebuild();
        ApplyVisuals();
    }

    protected override void OnKeyDown(KeyRoutedEventArgs e)
    {
        base.OnKeyDown(e);

        if (_rows == 0 || _columns == 0)
        {
            return;
        }

        var row = SelectedRow;
        var column = SelectedColumn;
        var hasSelection = IsCellPresent(row, column);
        int deltaRow = 0, deltaColumn = 0;

        switch (e.Key)
        {
            case VirtualKey.Left:
                deltaColumn = -1;
                break;
            case VirtualKey.Right:
                deltaColumn = 1;
                break;
            case VirtualKey.Up:
                deltaRow = -1;
                break;
            case VirtualKey.Down:
                deltaRow = 1;
                break;
            case VirtualKey.Home:
                deltaColumn = -_columns;
                break;
            case VirtualKey.End:
                deltaColumn = _columns;
                break;
            case VirtualKey.Enter:
            case VirtualKey.Space:
                if (hasSelection)
                {
                    RaiseCellInvoked(row, column);
                    e.Handled = true;
                }

                return;
            default:
                return;
        }

        if (!IsSelectionEnabled)
        {
            return;
        }

        e.Handled = true;

        if (!hasSelection)
        {
            if (TryFindFirstCell(out var first))
            {
                SetSelection(first.Row, first.Column);
            }

            return;
        }

        var nextRow = Math.Clamp(row + deltaRow, 0, _rows - 1);
        var nextColumn = Math.Clamp(column + deltaColumn, 0, _columns - 1);

        if (IsCellPresent(nextRow, nextColumn))
        {
            SetSelection(nextRow, nextColumn);
        }
    }

    private void OnActualThemeChanged(FrameworkElement sender, object args)
    {
        _scale = null;
        RequestRebuild();
    }

    private void RequestRebuild()
    {
        if (_rebuildQueued)
        {
            return;
        }

        _rebuildQueued = true;
        _requestVersion++;
        Enqueue(() =>
        {
            _rebuildQueued = false;
            if (_builtVersion == _requestVersion)
            {
                return;
            }

            Rebuild();
            ApplyVisuals();
        });
    }

    private void RequestApply()
    {
        if (_applyQueued)
        {
            return;
        }

        _applyQueued = true;
        Enqueue(() =>
        {
            _applyQueued = false;
            ApplyVisuals();
        });
    }

    private void RequestRealize()
    {
        if (_realizeQueued)
        {
            return;
        }

        _realizeQueued = true;
        Enqueue(() =>
        {
            _realizeQueued = false;
            Realize(false);
        });
    }

    private void Enqueue(Action action)
    {
        if (DispatcherQueue is null)
        {
            action();
            return;
        }

        DispatcherQueue.TryEnqueue(() => action());
    }

    private void OnScrollViewChanged(object? sender, ScrollViewerViewChangedEventArgs e)
    {
        Realize(false);
    }

    private void OnScrollSizeChanged(object sender, SizeChangedEventArgs e)
    {
        RequestRealize();
    }

    private static void OnHeaderCanvasSizeChanged(object sender, SizeChangedEventArgs e)
    {
        ((Canvas)sender).Clip = new RectangleGeometry
        {
            Rect = new Rect(0, 0, e.NewSize.Width, e.NewSize.Height)
        };
    }

    private void Rebuild()
    {
        if (_scroll is null || _dataCanvas is null)
        {
            return;
        }

        _builtVersion = _requestVersion;

        ClearRealized();

        _selectedCell = null;
        _appliedRow = -1;
        _appliedColumn = -1;

        ReadData();
        BuildLabels();
        UpdateExtents(_dataCanvas);
        UpdateHeaderMetrics();

        _rangeDirty = true;
    }

    private void ClearRealized()
    {
        foreach (var cell in _live.Values)
        {
            cell.ClearSelection();
            if (_pool.Count < MaxPoolSize)
            {
                _pool.Push(cell);
            }
        }

        _live.Clear();
        _dataCanvas?.Children.Clear();
        _rowHeaderCanvas?.Children.Clear();
        _columnHeaderCanvas?.Children.Clear();
        _rowHeaderElements.Clear();
        _columnHeaderElements.Clear();
    }

    private void UpdateExtents(Canvas dataCanvas)
    {
        var stepWidth = CellWidth + CellSpacing;
        var stepHeight = CellHeight + CellSpacing;

        dataCanvas.Width = _columns > 0 ? Math.Max(0, _columns * stepWidth - CellSpacing) : 0;
        dataCanvas.Height = _rows > 0 ? Math.Max(0, _rows * stepHeight - CellSpacing) : 0;
    }

    private void UpdateHeaderMetrics()
    {
        var probe = CreateHeader("Ag", FontWeights.Normal);
        probe.TextTrimming = TextTrimming.None;
        _headerTextHeight = MeasureText(probe, "Ag").Height;

        var rowWidth = WidestLabel(probe, _rowLabels, _rows);
        _rowHeaderWidth = rowWidth > 0 ? Math.Ceiling(rowWidth) + HeaderGap : 0;

        var columnWidth = WidestLabel(probe, _columnLabels, _columns);
        var rotation = EffectiveRotation;

        if (columnWidth <= 0)
        {
            _columnHeaderHeight = 0;
            _columnAnchorY = 0;
        }
        else if (rotation == 0)
        {
            _columnHeaderHeight = Math.Ceiling(_headerTextHeight) + 4;
            _columnAnchorY = 0;
        }
        else
        {
            var radians = Math.Abs(rotation) * Math.PI / 180d;
            var halfHeight = _headerTextHeight / 2 * Math.Cos(radians);
            _columnAnchorY = columnWidth * Math.Sin(radians) + halfHeight;
            _columnHeaderHeight = Math.Ceiling(_columnAnchorY + halfHeight) + 4;
        }

        _rowHeaderCanvas?.Width = _rowHeaderWidth;
        _columnHeaderCanvas?.Height = _columnHeaderHeight;

        UpdateTitleStates();
    }

    private void UpdateTitleStates()
    {
        var showColumnTitle = !string.IsNullOrEmpty(ColumnAxisTitle) && _columns > 0;
        var showRowTitle = !string.IsNullOrEmpty(RowAxisTitle);

        VisualStateManager.GoToState(this, showColumnTitle ? "ColumnTitleVisible" : "ColumnTitleHidden", false);
        VisualStateManager.GoToState(this, showRowTitle ? "RowTitleVisible" : "RowTitleHidden", false);
    }

    private static double WidestLabel(TextBlock probe, string[] labels, int limit)
    {
        var count = Math.Min(labels.Length, limit);
        if (count == 0)
        {
            return 0;
        }

        var source = labels.Take(count);
        var candidates = count <= 64 ? source : source.OrderByDescending(l => l.Length).Take(32);

        var widest = 0d;
        foreach (var label in candidates)
        {
            if (string.IsNullOrEmpty(label))
            {
                continue;
            }

            widest = Math.Max(widest, MeasureText(probe, label).Width);
        }

        return widest;
    }

    private static Size MeasureText(TextBlock probe, string text)
    {
        probe.Text = text;
        probe.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        return probe.DesiredSize;
    }

    private double EffectiveRotation
    {
        get
        {
            var rotation = Math.Clamp(ColumnHeaderRotation, -90d, 90d);
            return Math.Abs(rotation) < 0.01 ? 0 : rotation;
        }
    }

    private TextBlock CreateHeader(string text, FontWeight weight)
    {
        var block = new TextBlock
        {
            Text = text,
            FontWeight = weight,
            FontFamily = FontFamily,
            FontSize = FontSize,
            TextTrimming = TextTrimming.CharacterEllipsis,
            IsHitTestVisible = false
        };

        var foreground = HeaderForeground;
        if (foreground is not null)
        {
            block.Foreground = foreground;
        }

        return block;
    }

    private TextBlock CreateRowHeader(int row)
    {
        var block = CreateHeader(_rowLabels[row], FontWeights.Normal);
        block.Width = Math.Max(0, _rowHeaderWidth - HeaderGap);
        block.TextAlignment = TextAlignment.Right;
        block.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        return block;
    }

    private TextBlock CreateColumnHeader(int column)
    {
        var block = CreateHeader(_columnLabels[column], FontWeights.Normal);
        var rotation = EffectiveRotation;

        if (rotation == 0)
        {
            if (_calendarActive)
            {
                block.TextTrimming = TextTrimming.None;
            }
            else
            {
                block.Width = CellWidth;
                block.TextAlignment = TextAlignment.Center;
            }
        }
        else
        {
            block.TextTrimming = TextTrimming.None;
            block.RenderTransformOrigin = new Point(rotation < 0 ? 0d : 1d, 0.5);
            block.RenderTransform = new RotateTransform { Angle = rotation };
        }

        block.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        return block;
    }

    private void PositionRowHeader(int row, TextBlock block)
    {
        var top = row * (CellHeight + CellSpacing) - (_scroll?.VerticalOffset ?? 0);
        Canvas.SetLeft(block, 0);
        Canvas.SetTop(block, top + Math.Max(0, (CellHeight - block.DesiredSize.Height) / 2));
    }

    private void PositionColumnHeader(int column, TextBlock block)
    {
        var left = column * (CellWidth + CellSpacing) - (_scroll?.HorizontalOffset ?? 0);
        var rotation = EffectiveRotation;

        if (rotation == 0)
        {
            Canvas.SetLeft(block, left);
            Canvas.SetTop(block, 0);
            return;
        }

        var anchorX = left + CellWidth / 2;
        Canvas.SetLeft(block, rotation < 0 ? anchorX : anchorX - block.DesiredSize.Width);
        Canvas.SetTop(block, _columnAnchorY - block.DesiredSize.Height / 2);
    }

    private void ApplyVisuals()
    {
        if (_scroll is null)
        {
            return;
        }

        Realize(true);
        ApplySelection(false);
        UpdateLegend();
    }

    private void EnsureRange()
    {
        if (!_rangeDirty)
        {
            return;
        }

        ComputeRange();
        _rangeDirty = false;
    }

    private HeatmapColorScale? ResolveScale()
    {
        return _scale ??= HeatmapColorScale.FromBrush(ColorScale);
    }

    private void Realize(bool configureAll)
    {
        if (_scroll is null || _dataCanvas is null)
        {
            return;
        }

        EnsureRange();

        if (configureAll)
        {
            foreach (var pair in _live)
            {
                ConfigureCell(pair.Value, pair.Key / _columns, pair.Key % _columns);
            }
        }

        var stepWidth = CellWidth + CellSpacing;
        var stepHeight = CellHeight + CellSpacing;
        var viewWidth = _scroll.ViewportWidth > 0 ? _scroll.ViewportWidth : _scroll.ActualWidth;
        var viewHeight = _scroll.ViewportHeight > 0 ? _scroll.ViewportHeight : _scroll.ActualHeight;

        int firstRow = 0, lastRow = -1, firstColumn = 0, lastColumn = -1;

        if (_rows > 0 && _columns > 0 && stepWidth > 0 && stepHeight > 0 && viewWidth > 0 && viewHeight > 0)
        {
            firstColumn = Math.Max(0, (int)Math.Floor(_scroll.HorizontalOffset / stepWidth) - 1);
            lastColumn = Math.Min(_columns - 1, (int)Math.Ceiling((_scroll.HorizontalOffset + viewWidth) / stepWidth));
            firstRow = Math.Max(0, (int)Math.Floor(_scroll.VerticalOffset / stepHeight) - 1);
            lastRow = Math.Min(_rows - 1, (int)Math.Ceiling((_scroll.VerticalOffset + viewHeight) / stepHeight));
        }

        _staleCells.Clear();
        foreach (var pair in _live)
        {
            var row = pair.Key / _columns;
            var column = pair.Key % _columns;
            if (row < firstRow || row > lastRow || column < firstColumn || column > lastColumn)
            {
                _staleCells.Add(pair.Key);
            }
        }

        foreach (var key in _staleCells)
        {
            ReleaseCell(_live[key]);
            _live.Remove(key);
        }

        for (var r = firstRow; r <= lastRow; r++)
        {
            for (var c = firstColumn; c <= lastColumn; c++)
            {
                if (!IsCellPresent(r, c))
                {
                    continue;
                }

                var key = r * _columns + c;
                if (_live.ContainsKey(key))
                {
                    continue;
                }

                var cell = AcquireCell(r, c, stepWidth, stepHeight);
                _live[key] = cell;
                _dataCanvas.Children.Add(cell);

                if (r == _appliedRow && c == _appliedColumn)
                {
                    cell.SetSelection(SelectionBrush);
                    _selectedCell = cell;
                }
            }
        }

        SyncHeaders(_rowHeaderCanvas, _rowHeaderElements, _rowLabels, firstRow, lastRow, CreateRowHeader, PositionRowHeader);
        SyncHeaders(_columnHeaderCanvas, _columnHeaderElements, _columnLabels, firstColumn, lastColumn, CreateColumnHeader, PositionColumnHeader);
    }

    private HeatmapCell AcquireCell(int row, int column, double stepWidth, double stepHeight)
    {
        var cell = _pool.Count > 0 ? _pool.Pop() : CreateCell();
        cell.Tag = new CellPosition(row, column);
        cell.CellContext = BuildContext(row, column);
        cell.ResetTransition();
        Canvas.SetLeft(cell, column * stepWidth);
        Canvas.SetTop(cell, row * stepHeight);
        ConfigureCell(cell, row, column);
        return cell;
    }

    private HeatmapCell CreateCell()
    {
        var cell = new HeatmapCell();
        cell.Tapped += OnCellTapped;
        cell.PointerEntered += OnCellPointerEntered;
        return cell;
    }

    private void ReleaseCell(HeatmapCell cell)
    {
        _dataCanvas?.Children.Remove(cell);

        if (ReferenceEquals(cell, _selectedCell))
        {
            _selectedCell = null;
        }

        cell.ClearSelection();

        if (_pool.Count < MaxPoolSize)
        {
            _pool.Push(cell);
        }
    }

    private void SyncHeaders(
        Canvas? canvas,
        Dictionary<int, TextBlock> live,
        string[] labels,
        int first,
        int last,
        Func<int, TextBlock> create,
        Action<int, TextBlock> position)
    {
        if (canvas is null)
        {
            return;
        }

        _staleHeaders.Clear();
        foreach (var index in live.Keys)
        {
            if (index < first || index > last)
            {
                _staleHeaders.Add(index);
            }
        }

        foreach (var index in _staleHeaders)
        {
            canvas.Children.Remove(live[index]);
            live.Remove(index);
        }

        for (var i = first; i <= last && i < labels.Length; i++)
        {
            if (string.IsNullOrEmpty(labels[i]))
            {
                continue;
            }

            if (!live.TryGetValue(i, out var block))
            {
                block = create(i);
                live[i] = block;
                canvas.Children.Add(block);
            }

            position(i, block);
        }
    }

    private HeatmapCellContext BuildContext(int row, int column)
    {
        return new HeatmapCellContext(
            row,
            column,
            row < _rowLabels.Length ? _rowLabels[row] : string.Empty,
            column < _columnLabels.Length ? _columnLabels[column] : string.Empty,
            _calendarActive ? DateOf(row, column) : null);
    }

    private void ConfigureCell(HeatmapCell cell, int row, int column)
    {
        if (cell.Width != CellWidth)
        {
            cell.Width = CellWidth;
        }

        if (cell.Height != CellHeight)
        {
            cell.Height = CellHeight;
        }

        if (!cell.CornerRadius.Equals(CellCornerRadius))
        {
            cell.CornerRadius = CellCornerRadius;
        }

        if (cell.FontSize != CellFontSize)
        {
            cell.FontSize = CellFontSize;
        }

        var customNoData = NoDataBrush;

        cell.Minimum = ActualMinimum;
        cell.Maximum = ActualMaximum;
        cell.Midpoint = Midpoint;
        cell.StepCount = StepCount;
        cell.Thresholds = ResolveThresholds();
        cell.ColorScale = ResolveScale();
        cell.IsReversed = IsReversed;
        cell.ShowValue = ShowValues;
        cell.ValueFormat = ValueFormat;
        cell.ValueFormatter = ValueFormatter;
        cell.NoDataBrush = customNoData ?? NoDataFallbackBrush;
        cell.HatchBrush = NoDataHatchBrush;
        cell.NoDataText = NoDataText;
        cell.NoDataStyle = customNoData is null ? NoDataStyle : HeatmapNoDataStyle.Solid;
        cell.ForegroundMode = ForegroundMode;
        cell.LightForeground = LightCellForeground;
        cell.DarkForeground = DarkCellForeground;
        cell.ColorTransitionDuration = ColorTransitionDuration;
        cell.ContentTemplate = CellTemplate;
        cell.Value = _data[row][column];
        cell.Update();

        AutomationProperties.SetName(cell, Describe(row, column));

        if (cell.ToolTipAssigned)
        {
            ToolTipService.SetToolTip(cell, null);
            cell.ToolTipAssigned = false;
        }
    }

    private double[] ResolveThresholds()
    {
        if (_thresholdValues is not null)
        {
            return _thresholdValues;
        }

        var source = Thresholds;
        _thresholdValues = source is null
            ? []
            : [.. source.Where(double.IsFinite).Distinct().OrderBy(v => v)];

        return _thresholdValues;
    }

    private DateTime DateOf(int row, int column)
    {
        return _gridStart.AddDays(column * 7 + row);
    }

    private bool IsCellPresent(int row, int column)
    {
        if (row < 0 || row >= _rows || column < 0 || column >= _columns)
        {
            return false;
        }

        if (!_calendarActive)
        {
            return true;
        }

        var date = DateOf(row, column);
        return date >= _calendarStart && date <= _calendarEnd;
    }

    private bool TryFindFirstCell(out CellPosition position)
    {
        for (var c = 0; c < _columns; c++)
        {
            for (var r = 0; r < _rows; r++)
            {
                if (IsCellPresent(r, c))
                {
                    position = new CellPosition(r, c);
                    return true;
                }
            }
        }

        position = default;
        return false;
    }

    private string Describe(int row, int column)
    {
        var value = _data[row][column];
        var text = double.IsFinite(value) ? FormatValue(value) : Strings.Heatmap_NoData.GetLocalized();

        if (_calendarActive)
        {
            return $"{DateOf(row, column).ToString("D", CultureInfo.CurrentCulture)}: {text}";
        }

        var rowLabel = row < _rowLabels.Length ? _rowLabels[row] : Strings.Heatmap_RowFormat.GetLocalized(row + 1);
        var columnLabel = column < _columnLabels.Length ? _columnLabels[column] : Strings.Heatmap_ColumnFormat.GetLocalized(column + 1);
        return $"{rowLabel}, {columnLabel}: {text}";
    }

    private string FormatValue(double value)
    {
        var formatter = ValueFormatter;
        return formatter is null ? value.ToString(ValueFormat, CultureInfo.CurrentCulture) : formatter(value);
    }

    private void ReadData()
    {
        _calendarActive = DisplayMode == HeatmapDisplayMode.Calendar;

        if (_calendarActive)
        {
            ReadCalendar();
            return;
        }

        switch (ItemsSource)
        {
            case double[,] matrix:
                _rows = matrix.GetLength(0);
                _columns = matrix.GetLength(1);
                _data = new double[_rows][];
                for (var r = 0; r < _rows; r++)
                {
                    _data[r] = new double[_columns];
                    for (var c = 0; c < _columns; c++)
                    {
                        _data[r][c] = matrix[r, c];
                    }
                }

                break;

            case IEnumerable source:
                ReadRows(source);
                break;

            default:
                _rows = 0;
                _columns = 0;
                _data = [];
                break;
        }
    }

    private void ReadCalendar()
    {
        var values = new Dictionary<DateTime, double>();

        switch (ItemsSource)
        {
            case IEnumerable<KeyValuePair<DateTime, double>> byDate:
                foreach (var pair in byDate)
                {
                    values[pair.Key.Date] = pair.Value;
                }

                break;
            case IEnumerable<KeyValuePair<DateOnly, double>> byDateOnly:
                foreach (var pair in byDateOnly)
                {
                    values[pair.Key.ToDateTime(TimeOnly.MinValue)] = pair.Value;
                }

                break;
            case IEnumerable<DateTime> events:
                foreach (var day in events)
                {
                    var key = day.Date;
                    values[key] = values.GetValueOrDefault(key) + 1;
                }

                break;
            case IEnumerable<DateTimeOffset> offsetEvents:
                foreach (var moment in offsetEvents)
                {
                    var key = moment.Date;
                    values[key] = values.GetValueOrDefault(key) + 1;
                }

                break;
            case IEnumerable<DateOnly> dateOnlyEvents:
                foreach (var day in dateOnlyEvents)
                {
                    var key = day.ToDateTime(TimeOnly.MinValue);
                    values[key] = values.GetValueOrDefault(key) + 1;
                }

                break;
        }

        var end = (CalendarEnd?.Date ?? DateTime.Today).Date;
        var start = (CalendarStart?.Date ?? end.AddYears(-1).AddDays(1)).Date;
        if (start > end)
        {
            start = end;
        }

        var lead = ((int)start.DayOfWeek - (int)FirstDayOfWeek + 7) % 7;
        _calendarStart = start;
        _calendarEnd = end;
        _gridStart = start.AddDays(-lead);

        var days = (end - _gridStart).Days + 1;
        _rows = 7;
        _columns = (days + 6) / 7;
        _data = new double[_rows][];

        for (var r = 0; r < _rows; r++)
        {
            _data[r] = new double[_columns];
            Array.Fill(_data[r], double.NaN);
        }

        foreach (var pair in values)
        {
            if (pair.Key < start || pair.Key > end)
            {
                continue;
            }

            var index = (pair.Key - _gridStart).Days;
            _data[index % 7][index / 7] = pair.Value;
        }
    }

    private void BuildLabels()
    {
        if (_calendarActive)
        {
            _rowLabels = RowHeaders is null ? BuildWeekdayLabels() : ToLabels(RowHeaders);
            _columnLabels = ColumnHeaders is null ? BuildMonthLabels() : ToLabels(ColumnHeaders);
            return;
        }

        _rowLabels = ToLabels(RowHeaders);
        _columnLabels = ToLabels(ColumnHeaders);
    }

    private string[] BuildWeekdayLabels()
    {
        var format = CultureInfo.CurrentCulture.DateTimeFormat;
        var labels = new string[7];

        for (var r = 0; r < 7; r++)
        {
            labels[r] = r % 2 == 1
                ? format.GetAbbreviatedDayName((DayOfWeek)(((int)FirstDayOfWeek + r) % 7))
                : string.Empty;
        }

        return labels;
    }

    private string[] BuildMonthLabels()
    {
        var format = CultureInfo.CurrentCulture.DateTimeFormat;
        var labels = new string[_columns];
        var nextMonth = new DateTime(_calendarStart.Year, _calendarStart.Month, 1).AddMonths(1);
        var showFirst = (nextMonth - _calendarStart).Days >= 14;

        for (var c = 0; c < _columns; c++)
        {
            labels[c] = string.Empty;
            var weekStart = _gridStart.AddDays(c * 7);

            for (var d = 0; d < 7; d++)
            {
                var day = weekStart.AddDays(d);
                if (day.Day == 1 && day >= _calendarStart && day <= _calendarEnd)
                {
                    labels[c] = format.GetAbbreviatedMonthName(day.Month);
                    break;
                }
            }

            if (c == 0 && showFirst && labels[c].Length == 0)
            {
                labels[c] = format.GetAbbreviatedMonthName(_calendarStart.Month);
            }
        }

        return labels;
    }

    private void ReadRows(IEnumerable source)
    {
        var items = source.Cast<object>().ToList();
        var rows = new List<double[]>();

        if (items.Count > 0 && items.All(i => i is not IEnumerable || i is string))
        {
            rows.Add([.. items.Select(ToDouble)]);
        }
        else
        {
            foreach (var item in items)
            {
                rows.Add(item is IEnumerable inner && item is not string
                    ? [.. inner.Cast<object>().Select(ToDouble)]
                    : []);
            }
        }

        _rows = rows.Count;
        _columns = rows.Count == 0 ? 0 : rows.Max(r => r.Length);
        _data = new double[_rows][];

        for (var r = 0; r < _rows; r++)
        {
            var row = new double[_columns];
            Array.Fill(row, double.NaN);
            Array.Copy(rows[r], row, rows[r].Length);
            _data[r] = row;
        }
    }

    private static double ToDouble(object? value)
    {
        return value switch
        {
            null => double.NaN,
            double d => d,
            float f => f,
            int i => i,
            long l => l,
            decimal m => (double)m,
            IConvertible convertible => TryConvert(convertible),
            _ => double.NaN
        };
    }

    private static double TryConvert(IConvertible value)
    {
        try
        {
            return value.ToDouble(CultureInfo.InvariantCulture);
        }
        catch (Exception)
        {
            return double.NaN;
        }
    }

    private static string[] ToLabels(IEnumerable? source)
    {
        return source is null
            ? []
            : [.. source.Cast<object>().Select(o => o?.ToString() ?? string.Empty)];
    }

    private void ComputeRange()
    {
        if (!AutoRange)
        {
            ActualMinimum = Minimum;
            ActualMaximum = Maximum;
            return;
        }

        var lowerPercentile = Math.Clamp(LowerPercentile, 0d, 100d);
        var upperPercentile = Math.Clamp(UpperPercentile, lowerPercentile, 100d);
        var clip = !(lowerPercentile <= 0 && upperPercentile >= 100);
        var values = clip ? new List<double>() : null;
        var min = double.PositiveInfinity;
        var max = double.NegativeInfinity;

        foreach (var row in _data)
        {
            foreach (var value in row)
            {
                if (!double.IsFinite(value))
                {
                    continue;
                }

                if (value < min)
                {
                    min = value;
                }

                if (value > max)
                {
                    max = value;
                }

                values?.Add(value);
            }
        }

        if (double.IsPositiveInfinity(min))
        {
            ActualMinimum = 0;
            ActualMaximum = 1;
            return;
        }

        double lower, upper;

        if (values is null)
        {
            lower = min;
            upper = max;
        }
        else
        {
            values.Sort();
            lower = Percentile(values, lowerPercentile);
            upper = Percentile(values, upperPercentile);
        }

        if (!(upper > lower))
        {
            lower -= 0.5;
            upper += 0.5;
        }

        ActualMinimum = lower;
        ActualMaximum = upper;
    }

    private static double Percentile(List<double> sorted, double percentile)
    {
        var position = percentile / 100d * (sorted.Count - 1);
        var low = (int)Math.Floor(position);
        var high = (int)Math.Ceiling(position);
        return sorted[low] + (sorted[high] - sorted[low]) * (position - low);
    }

    private void UpdateLegend()
    {
        VisualStateManager.GoToState(this, ShowLegend ? "LegendVisible" : "LegendHidden", false);

        if (!ShowLegend || _legendBar is null)
        {
            return;
        }

        var minimum = ActualMinimum;
        var maximum = ActualMaximum;
        var scale = ResolveScale();
        var thresholds = ResolveThresholds();
        var useThresholds = thresholds.Length > 0 && maximum > minimum;

        _legendBar.Background = scale is null
            ? null
            : BuildLegendBrush(scale, minimum, maximum, thresholds, useThresholds);

        UpdateLegendTicks(minimum, maximum, useThresholds ? thresholds : null);
    }

    private LinearGradientBrush BuildLegendBrush(HeatmapColorScale scale, double minimum, double maximum, double[] thresholds, bool useThresholds)
    {
        var brush = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0.5),
            EndPoint = new Point(1, 0.5)
        };

        if (useThresholds)
        {
            var span = maximum - minimum;
            var edges = new List<double> { 0d };
            foreach (var threshold in thresholds)
            {
                var position = (threshold - minimum) / span;
                if (position > 0 && position < 1)
                {
                    edges.Add(position);
                }
            }

            edges.Add(1d);

            for (var i = 0; i < edges.Count - 1; i++)
            {
                var middle = minimum + (edges[i] + edges[i + 1]) / 2 * span;
                var t = HeatmapMath.Normalize(middle, minimum, maximum, Midpoint, StepCount, thresholds);
                var color = scale.GetColor(IsReversed ? 1d - t : t);
                brush.GradientStops.Add(new GradientStop { Offset = edges[i], Color = color });
                brush.GradientStops.Add(new GradientStop { Offset = edges[i + 1], Color = color });
            }

            return brush;
        }

        for (var i = 0; i < LegendSamples; i++)
        {
            var offset = (double)i / (LegendSamples - 1);
            var t = HeatmapMath.Normalize(minimum + offset * (maximum - minimum), minimum, maximum, Midpoint, StepCount);
            brush.GradientStops.Add(new GradientStop
            {
                Offset = offset,
                Color = scale.GetColor(IsReversed ? 1d - t : t)
            });
        }

        return brush;
    }

    private void UpdateLegendTicks(double minimum, double maximum, double[]? thresholds)
    {
        if (_legendTicks is null)
        {
            return;
        }

        _legendTicks.Children.Clear();

        var legendWidth = LegendWidth;
        var foreground = HeaderForeground;
        var ticks = new List<(double Offset, double Value)>();

        if (thresholds is not null)
        {
            ticks.Add((0d, minimum));
            foreach (var threshold in thresholds)
            {
                var offset = (threshold - minimum) / (maximum - minimum);
                if (offset > 0 && offset < 1)
                {
                    ticks.Add((offset, threshold));
                }
            }

            ticks.Add((1d, maximum));
        }
        else
        {
            var count = Math.Max(2, LegendTickCount);
            for (var i = 0; i < count; i++)
            {
                var offset = (double)i / (count - 1);
                ticks.Add((offset, minimum + offset * (maximum - minimum)));
            }
        }

        foreach (var (offset, value) in ticks)
        {
            var tick = new Microsoft.UI.Xaml.Shapes.Rectangle { Width = 1, Height = 4 };
            if (foreground is not null)
            {
                tick.Fill = foreground;
            }

            Canvas.SetLeft(tick, offset * (legendWidth - 1));
            _legendTicks.Children.Add(tick);

            var label = new TextBlock
            {
                Text = FormatValue(value),
                FontSize = LegendFontSize,
                IsHitTestVisible = false
            };

            if (foreground is not null)
            {
                label.Foreground = foreground;
            }

            label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));

            var width = label.DesiredSize.Width;
            var left = thresholds is null
                ? offset * (legendWidth - width)
                : Math.Clamp(offset * legendWidth - width / 2, 0, Math.Max(0, legendWidth - width));

            Canvas.SetLeft(label, left);
            Canvas.SetTop(label, 4);
            _legendTicks.Children.Add(label);
        }
    }

    private void OnCellTapped(object sender, TappedRoutedEventArgs e)
    {
        if (((FrameworkElement)sender).Tag is not CellPosition position)
        {
            return;
        }

        Focus(FocusState.Pointer);

        if (IsSelectionEnabled)
        {
            SetSelection(position.Row, position.Column);
        }

        RaiseCellInvoked(position.Row, position.Column);
    }

    private void SetSelection(int row, int column)
    {
        _suppressSelection = true;
        SelectedRow = row;
        SelectedColumn = column;
        _suppressSelection = false;
        ApplySelection(true);
    }

    private void ApplySelection(bool raise)
    {
        var row = SelectedRow;
        var column = SelectedColumn;
        var valid = IsSelectionEnabled && IsCellPresent(row, column);
        var targetRow = valid ? row : -1;
        var targetColumn = valid ? column : -1;
        var changed = targetRow != _appliedRow || targetColumn != _appliedColumn;

        _selectedCell?.ClearSelection();
        _selectedCell = null;

        _appliedRow = targetRow;
        _appliedColumn = targetColumn;

        if (!valid)
        {
            return;
        }

        if (_live.TryGetValue(row * _columns + column, out var cell))
        {
            cell.SetSelection(SelectionBrush);
            _selectedCell = cell;
        }

        if (raise && changed)
        {
            EnsureVisible(row, column);
            SelectionChanged?.Invoke(this, CreateArgs(row, column));
        }
    }

    private void EnsureVisible(int row, int column)
    {
        if (_scroll is null)
        {
            return;
        }

        var left = column * (CellWidth + CellSpacing);
        var top = row * (CellHeight + CellSpacing);
        var right = left + CellWidth;
        var bottom = top + CellHeight;
        var viewWidth = _scroll.ViewportWidth;
        var viewHeight = _scroll.ViewportHeight;

        if (viewWidth <= 0 || viewHeight <= 0)
        {
            return;
        }

        double? targetX = null;
        double? targetY = null;

        if (left < _scroll.HorizontalOffset)
        {
            targetX = left;
        }
        else if (right > _scroll.HorizontalOffset + viewWidth)
        {
            targetX = right - viewWidth;
        }

        if (top < _scroll.VerticalOffset)
        {
            targetY = top;
        }
        else if (bottom > _scroll.VerticalOffset + viewHeight)
        {
            targetY = bottom - viewHeight;
        }

        if (targetX is not null || targetY is not null)
        {
            _scroll.ChangeView(targetX, targetY, null, true);
        }
    }

    public string ExportCsv(string separator = ",")
    {
        var builder = new StringBuilder();

        if (_calendarActive)
        {
            builder.AppendLine("date" + separator + "value");

            for (var c = 0; c < _columns; c++)
            {
                for (var r = 0; r < _rows; r++)
                {
                    if (!IsCellPresent(r, c))
                    {
                        continue;
                    }

                    var value = _data[r][c];
                    builder.Append(DateOf(r, c).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
                    builder.Append(separator);
                    builder.AppendLine(double.IsFinite(value) ? value.ToString("R", CultureInfo.InvariantCulture) : string.Empty);
                }
            }

            return builder.ToString();
        }

        if (_columnLabels.Length > 0)
        {
            if (_rowLabels.Length > 0)
            {
                builder.Append(separator);
            }

            builder.AppendLine(string.Join(separator, _columnLabels.Select(l => EscapeCsv(l, separator))));
        }

        for (var r = 0; r < _rows; r++)
        {
            if (_rowLabels.Length > 0)
            {
                builder.Append(r < _rowLabels.Length ? EscapeCsv(_rowLabels[r], separator) : string.Empty);
                builder.Append(separator);
            }

            builder.AppendLine(string.Join(
                separator,
                _data[r].Select(v => double.IsFinite(v) ? v.ToString("R", CultureInfo.InvariantCulture) : string.Empty)));
        }

        return builder.ToString();
    }

    public async Task ExportPngAsync(IRandomAccessStream destination)
    {
        ArgumentNullException.ThrowIfNull(destination);

        if (XamlRoot is null)
        {
            throw new InvalidOperationException("The heatmap must be loaded before it can be exported.");
        }

        var bitmap = new RenderTargetBitmap();
        await bitmap.RenderAsync(this);
        var pixels = await bitmap.GetPixelsAsync();
        var dpi = 96d * XamlRoot.RasterizationScale;

        var encoder = await BitmapEncoder.CreateAsync(BitmapEncoder.PngEncoderId, destination);
        encoder.SetPixelData(
            BitmapPixelFormat.Bgra8,
            BitmapAlphaMode.Premultiplied,
            (uint)bitmap.PixelWidth,
            (uint)bitmap.PixelHeight,
            dpi,
            dpi,
            pixels.ToArray());
        await encoder.FlushAsync();
    }

    private static string EscapeCsv(string value, string separator)
    {
        if (value.Contains(separator) || value.Contains('"') || value.Contains('\n'))
        {
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        return value;
    }

    private void OnCellPointerEntered(object sender, PointerRoutedEventArgs e)
    {
        if (((FrameworkElement)sender).Tag is not CellPosition position)
        {
            return;
        }

        if (sender is HeatmapCell cell && !cell.ToolTipAssigned && IsCellPresent(position.Row, position.Column))
        {
            ToolTipService.SetToolTip(cell, Describe(position.Row, position.Column));
            cell.ToolTipAssigned = true;
        }

        CellPointerEntered?.Invoke(this, CreateArgs(position.Row, position.Column));
    }

    private void RaiseCellInvoked(int row, int column)
    {
        if (!IsCellPresent(row, column))
        {
            return;
        }

        CellInvoked?.Invoke(this, CreateArgs(row, column));
    }

    private HeatmapCellEventArgs CreateArgs(int row, int column)
    {
        return new HeatmapCellEventArgs(row, column, _data[row][column], _calendarActive ? DateOf(row, column) : null);
    }
}

public sealed partial class HeatmapCellEventArgs(int row, int column, double value, DateTime? date = null) : EventArgs
{
    public int Row { get; } = row;

    public int Column { get; } = column;

    public double Value { get; } = value;

    public DateTime? Date { get; } = date;
}
