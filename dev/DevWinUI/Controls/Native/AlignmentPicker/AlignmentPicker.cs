using System.Globalization;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Input;
using Windows.System;
using Windows.UI.Core;

namespace DevWinUI;

[TemplatePart(Name = CellGridPartName, Type = typeof(Grid))]
public partial class AlignmentPicker : Control
{
    private const string CellGridPartName = "PART_CellGrid";
    private const int MinGridSize = 1;
    private const int MaxGridSize = 10;

    private readonly List<AlignmentPickerCell> _cells = [];
    private Grid? _cellGrid;
    private bool _syncing;
    private int _row = 1;
    private int _column = 1;
    private int _requestedRow = 1;
    private int _requestedColumn = 1;
    private AlignmentPickerAnchorPosition? _requestedAnchor;
    private AlignmentPickerAnchorPosition _anchor = AlignmentPickerAnchorPosition.Center;

    public AlignmentPicker()
    {
        DefaultStyleKey = typeof(AlignmentPicker);
    }

    public event TypedEventHandler<AlignmentPicker, AlignmentPickerAnchorCellChangedEventArgs>? SelectionChanged;

    public event TypedEventHandler<AlignmentPicker, AlignmentPickerAnchorPositionChangedEventArgs>? AnchorChanged;

    public int SelectedIndex
    {
        get { return _row * Columns + _column; }
    }

    internal AlignmentPickerCell? SelectedCell
    {
        get
        {
            var index = SelectedIndex;
            return index < _cells.Count ? _cells[index] : null;
        }
    }

    public static AlignmentPickerAnchorPosition FromAlignment(HorizontalAlignment horizontal, VerticalAlignment vertical)
    {
        return (AlignmentPickerAnchorPosition)(VerticalIndex(vertical) * 3 + HorizontalIndex(horizontal));
    }

    public void SetAnchor(HorizontalAlignment horizontal, VerticalAlignment vertical)
    {
        SelectAnchor(FromAlignment(horizontal, vertical));
    }

    public void SelectAnchor(AlignmentPickerAnchorPosition anchor)
    {
        if (!Enum.IsDefined(anchor))
        {
            throw new ArgumentOutOfRangeException(nameof(anchor));
        }

        _requestedAnchor = anchor;
        ApplySelection();
    }

    public void SelectCell(int row, int column)
    {
        _requestedAnchor = null;
        _requestedRow = row;
        _requestedColumn = column;
        ApplySelection();
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _cellGrid?.Children.Clear();
        _cellGrid = GetTemplateChild(CellGridPartName) as Grid;

        RebuildCells();
        RefreshVisuals();
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new AlignmentPickerAutomationPeer(this);
    }

    private void RebuildCells()
    {
        _cells.Clear();

        if (_cellGrid is null)
        {
            return;
        }

        _cellGrid.Children.Clear();
        _cellGrid.RowDefinitions.Clear();
        _cellGrid.ColumnDefinitions.Clear();

        var rows = Rows;
        var columns = Columns;

        for (var r = 0; r < rows; r++)
        {
            _cellGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        }

        for (var c = 0; c < columns; c++)
        {
            _cellGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        }

        for (var r = 0; r < rows; r++)
        {
            for (var c = 0; c < columns; c++)
            {
                BuildCell(_cellGrid, r, c);
            }
        }
    }

    private void BuildCell(Grid host, int row, int column)
    {
        var cell = new AlignmentPickerCell
        {
            Owner = this,
            Row = row,
            Column = column,
        };

        ApplyCellName(cell);
        ApplyCellStyle(cell);
        ApplyCell(cell);

        cell.Click += Cell_Click;
        cell.GotFocus += Cell_GotFocus;
        cell.LostFocus += Cell_LostFocus;
        cell.KeyDown += Cell_KeyDown;
        cell.PointerMoved += Cell_PointerMoved;

        Grid.SetRow(cell, row);
        Grid.SetColumn(cell, column);
        host.Children.Add(cell);
        _cells.Add(cell);
    }

    private string GetCellName(int row, int column)
    {
        if (Rows == 3 && Columns == 3)
        {
            return GetAnchorName(AnchorFor(row, column));
        }

        if (Rows == 1)
        {
            return FormatName(ColumnNameFormat, column + 1);
        }

        if (Columns == 1)
        {
            return FormatName(RowNameFormat, row + 1);
        }

        return FormatName(CellNameFormat, row + 1, column + 1);
    }

    private string GetAnchorName(AlignmentPickerAnchorPosition anchor)
    {
        var name = anchor switch
        {
            AlignmentPickerAnchorPosition.TopLeft => TopLeftName,
            AlignmentPickerAnchorPosition.TopCenter => TopCenterName,
            AlignmentPickerAnchorPosition.TopRight => TopRightName,
            AlignmentPickerAnchorPosition.MiddleLeft => MiddleLeftName,
            AlignmentPickerAnchorPosition.MiddleRight => MiddleRightName,
            AlignmentPickerAnchorPosition.BottomLeft => BottomLeftName,
            AlignmentPickerAnchorPosition.BottomCenter => BottomCenterName,
            AlignmentPickerAnchorPosition.BottomRight => BottomRightName,
            _ => CenterName,
        };

        return string.IsNullOrEmpty(name) ? anchor.ToString() : name;
    }

    private static string FormatName(string? format, params object[] args)
    {
        if (string.IsNullOrEmpty(format))
        {
            return string.Join(", ", args);
        }

        try
        {
            return string.Format(CultureInfo.CurrentCulture, format, args);
        }
        catch (FormatException)
        {
            return format;
        }
    }

    private void ApplyCellName(AlignmentPickerCell cell)
    {
        var name = GetCellName(cell.Row, cell.Column);

        AutomationProperties.SetName(cell, name);
        ToolTipService.SetToolTip(cell, name);
    }

    private void ApplyAllCellNames()
    {
        foreach (var cell in _cells)
        {
            ApplyCellName(cell);
        }
    }

    private bool IsExcluded(int row, int column)
    {
        if (Shape != AlignmentPickerAnchorShape.Cross || Rows < 3 || Columns < 3)
        {
            return false;
        }

        var edgeRow = row == 0 || row == Rows - 1;
        var edgeColumn = column == 0 || column == Columns - 1;

        return (edgeRow && edgeColumn) || (!ShowCenter && !edgeRow && !edgeColumn);
    }

    private (int Row, int Column) NearestIncluded(int row, int column)
    {
        var centerRow = (Rows - 1) / 2;
        var centerColumn = (Columns - 1) / 2;

        if (!IsExcluded(centerRow, centerColumn))
        {
            return (centerRow, centerColumn);
        }

        var best = (Row: row, Column: column);
        var bestDistance = int.MaxValue;

        for (var r = 0; r < Rows; r++)
        {
            for (var c = 0; c < Columns; c++)
            {
                var distance = (r - row) * (r - row) + (c - column) * (c - column);

                if (!IsExcluded(r, c) && distance < bestDistance)
                {
                    best = (r, c);
                    bestDistance = distance;
                }
            }
        }

        return best;
    }

    private HorizontalAlignment HorizontalFor(int column)
    {
        if (Columns == 1)
        {
            return HorizontalAlignment.Center;
        }

        if (column == 0)
        {
            return HorizontalAlignment.Left;
        }

        return column == Columns - 1 ? HorizontalAlignment.Right : HorizontalAlignment.Center;
    }

    private VerticalAlignment VerticalFor(int row)
    {
        if (Rows == 1)
        {
            return VerticalAlignment.Center;
        }

        if (row == 0)
        {
            return VerticalAlignment.Top;
        }

        return row == Rows - 1 ? VerticalAlignment.Bottom : VerticalAlignment.Center;
    }

    private static int HorizontalIndex(HorizontalAlignment horizontal)
    {
        return horizontal switch
        {
            HorizontalAlignment.Left => 0,
            HorizontalAlignment.Right => 2,
            _ => 1,
        };
    }

    private static int VerticalIndex(VerticalAlignment vertical)
    {
        return vertical switch
        {
            VerticalAlignment.Top => 0,
            VerticalAlignment.Bottom => 2,
            _ => 1,
        };
    }

    private AlignmentPickerAnchorPosition AnchorFor(int row, int column)
    {
        return (AlignmentPickerAnchorPosition)(VerticalIndex(VerticalFor(row)) * 3 + HorizontalIndex(HorizontalFor(column)));
    }

    private int RowForAnchor(AlignmentPickerAnchorPosition anchor)
    {
        return ((int)anchor / 3) switch
        {
            0 => 0,
            1 => (Rows - 1) / 2,
            _ => Rows - 1,
        };
    }

    private int ColumnForAnchor(AlignmentPickerAnchorPosition anchor)
    {
        return ((int)anchor % 3) switch
        {
            0 => 0,
            1 => (Columns - 1) / 2,
            _ => Columns - 1,
        };
    }

    private void ApplyCellStyle(AlignmentPickerCell cell)
    {
        if (CellStyle is { } style)
        {
            cell.Style = style;
        }
        else
        {
            cell.ClearValue(StyleProperty);
        }
    }

    private void ApplyCell(AlignmentPickerCell cell)
    {
        var size = CellSize;

        cell.Width = size;
        cell.Height = size;
        cell.CornerRadius = CellCornerRadius;
        cell.Content = Glyph;
        cell.FontSize = Math.Max(6, size * 0.3);

        if (IndicatorStyle == AlignmentPickerAnchorIndicatorStyle.Positioned)
        {
            cell.Padding = new Thickness(size * 0.18);
            cell.HorizontalContentAlignment = HorizontalFor(cell.Column);
            cell.VerticalContentAlignment = VerticalFor(cell.Row);
        }
        else
        {
            cell.Padding = new Thickness(0);
            cell.HorizontalContentAlignment = HorizontalAlignment.Center;
            cell.VerticalContentAlignment = VerticalAlignment.Center;
        }
    }

    private void ApplyAllCells()
    {
        foreach (var cell in _cells)
        {
            ApplyCell(cell);
        }
    }

    private void ApplyAllCellStyles()
    {
        foreach (var cell in _cells)
        {
            ApplyCellStyle(cell);
        }
    }

    private void ApplySelection()
    {
        if (_requestedAnchor is { } requested)
        {
            _requestedRow = RowForAnchor(requested);
            _requestedColumn = ColumnForAnchor(requested);
        }

        var row = Math.Clamp(_requestedRow, 0, Rows - 1);
        var column = Math.Clamp(_requestedColumn, 0, Columns - 1);

        if (IsExcluded(row, column))
        {
            (row, column) = NearestIncluded(row, column);
        }

        var oldCell = new AnchorCell(_row, _column);
        var newCell = new AnchorCell(row, column);
        var oldAnchor = _anchor;
        var anchor = AnchorFor(row, column);

        _row = row;
        _column = column;
        _anchor = anchor;

        _syncing = true;

        try
        {
            SelectedRow = row;
            SelectedColumn = column;
            SelectedAnchor = anchor;
            HorizontalAnchor = HorizontalFor(column);
            VerticalAnchor = VerticalFor(row);
        }
        finally
        {
            _syncing = false;
        }

        RefreshVisuals();

        if (oldCell != newCell)
        {
            SelectionChanged?.Invoke(this, new AlignmentPickerAnchorCellChangedEventArgs(oldCell, newCell));
        }

        if (oldAnchor != anchor)
        {
            AnchorChanged?.Invoke(this, new AlignmentPickerAnchorPositionChangedEventArgs(oldAnchor, anchor));

            if (Command is { } command && command.CanExecute(anchor))
            {
                command.Execute(anchor);
            }
        }
    }

    private void RefreshVisuals()
    {
        if (_cells.Count == 0 || _cells.Count != Rows * Columns)
        {
            return;
        }

        UpdateChecks();
        UpdateCellStates();
        UpdateTabStops();
    }

    private void UpdateChecks()
    {
        var selected = SelectedCell;

        foreach (var cell in _cells)
        {
            cell.IsChecked = ReferenceEquals(cell, selected);
        }
    }

    private void UpdateCellStates()
    {
        var total = 0;

        foreach (var cell in _cells)
        {
            if (!IsExcluded(cell.Row, cell.Column))
            {
                total++;
            }
        }

        var position = 0;

        foreach (var cell in _cells)
        {
            if (IsExcluded(cell.Row, cell.Column))
            {
                cell.Visibility = Visibility.Collapsed;
                cell.IsEnabled = false;
                continue;
            }

            cell.Visibility = Visibility.Visible;
            cell.IsEnabled = AllowedAxes switch
            {
                AlignmentPickerAnchorAxes.Horizontal => cell.Row == _row,
                AlignmentPickerAnchorAxes.Vertical => cell.Column == _column,
                _ => true,
            };

            AutomationProperties.SetPositionInSet(cell, ++position);
            AutomationProperties.SetSizeOfSet(cell, total);
        }
    }

    private void UpdateTabStops(AlignmentPickerCell? focused = null)
    {
        var stop = focused ?? SelectedCell;

        foreach (var cell in _cells)
        {
            cell.IsTabStop = ReferenceEquals(cell, stop);
        }
    }

    private static bool IsSelectable(AlignmentPickerCell cell)
    {
        return cell.IsEnabled && cell.Visibility == Visibility.Visible;
    }

    private AlignmentPickerCell? Step(AlignmentPickerCell from, int deltaRow, int deltaColumn)
    {
        var row = from.Row + deltaRow;
        var column = from.Column + deltaColumn;

        while ((uint)row < (uint)Rows && (uint)column < (uint)Columns)
        {
            var cell = _cells[row * Columns + column];

            if (IsSelectable(cell))
            {
                return cell;
            }

            row += deltaRow;
            column += deltaColumn;
        }

        return null;
    }

    private AlignmentPickerCell? Scan(int start, int direction)
    {
        for (var i = start; i >= 0 && i < _cells.Count; i += direction)
        {
            if (IsSelectable(_cells[i]))
            {
                return _cells[i];
            }
        }

        return null;
    }

    private AlignmentPickerCell? ScanRow(int row, int startColumn, int direction)
    {
        for (var c = startColumn; c >= 0 && c < Columns; c += direction)
        {
            var cell = _cells[row * Columns + c];

            if (IsSelectable(cell))
            {
                return cell;
            }
        }

        return null;
    }

    private AnchorCell? HitTestCell(Point position)
    {
        if (_cellGrid is null || position.X < 0 || position.Y < 0 || position.X >= _cellGrid.ActualWidth || position.Y >= _cellGrid.ActualHeight)
        {
            return null;
        }

        var pitch = CellSize + CellSpacing;
        var column = Math.Min((int)(position.X / pitch), Columns - 1);
        var row = Math.Min((int)(position.Y / pitch), Rows - 1);

        return new AnchorCell(row, column);
    }

    private void Cell_Click(object sender, RoutedEventArgs e)
    {
        var cell = (AlignmentPickerCell)sender;
        SelectCell(cell.Row, cell.Column);
    }

    private void Cell_GotFocus(object sender, RoutedEventArgs e)
    {
        UpdateTabStops((AlignmentPickerCell)sender);
    }

    private void Cell_LostFocus(object sender, RoutedEventArgs e)
    {
        DispatcherQueue?.TryEnqueue(() =>
        {
            if (XamlRoot is not null && FocusManager.GetFocusedElement(XamlRoot) is AlignmentPickerCell focused && ReferenceEquals(focused.Owner, this))
            {
                return;
            }

            UpdateTabStops();
        });
    }

    private void Cell_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        var cell = (AlignmentPickerCell)sender;
        var step = FlowDirection == FlowDirection.RightToLeft ? -1 : 1;
        var control = InputKeyboardSource.GetKeyStateForCurrentThread(VirtualKey.Control).HasFlag(CoreVirtualKeyStates.Down);
        AlignmentPickerCell? target;

        switch (e.Key)
        {
            case VirtualKey.Left:
                target = Step(cell, 0, -step);
                break;
            case VirtualKey.Right:
                target = Step(cell, 0, step);
                break;
            case VirtualKey.Up:
                target = Step(cell, -1, 0);
                break;
            case VirtualKey.Down:
                target = Step(cell, 1, 0);
                break;
            case VirtualKey.Home:
                target = control ? Scan(0, 1) : ScanRow(cell.Row, 0, 1);
                break;
            case VirtualKey.End:
                target = control ? Scan(_cells.Count - 1, -1) : ScanRow(cell.Row, Columns - 1, -1);
                break;
            default:
                return;
        }

        e.Handled = true;
        target?.Focus(FocusState.Keyboard);
    }

    private void Cell_PointerMoved(object sender, PointerRoutedEventArgs e)
    {
        if (!AllowDragSelection || _cellGrid is null)
        {
            return;
        }

        var point = e.GetCurrentPoint(_cellGrid);
        var pressed = e.Pointer.PointerDeviceType == PointerDeviceType.Mouse
            ? point.Properties.IsLeftButtonPressed
            : e.Pointer.IsInContact;

        if (!pressed)
        {
            return;
        }

        if (HitTestCell(point.Position) is { } hit && IsSelectable(_cells[hit.Row * Columns + hit.Column]))
        {
            SelectCell(hit.Row, hit.Column);
        }
    }
}
