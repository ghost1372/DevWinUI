using Microsoft.UI.Xaml.Controls.Primitives;

namespace DevWinUIGallery.Views;

public sealed partial class AlignmentPickerPage : Page
{
    public AlignmentPickerPage()
    {
        InitializeComponent();
        UpdateResult();
    }

    private void Picker_AnchorChanged(AlignmentPicker sender, AlignmentPickerAnchorPositionChangedEventArgs args)
    {
        UpdateResult();
    }

    private void Picker_SelectionChanged(AlignmentPicker sender, AlignmentPickerAnchorCellChangedEventArgs args)
    {
        UpdateResult();
    }

    private void Picker_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        PreviewFrame.Width = e.NewSize.Width;
        PreviewFrame.Height = e.NewSize.Height;
    }

    private void RowsBox_ValueChanged(NumberBox sender, NumberBoxValueChangedEventArgs args)
    {
        if (Picker is not null && !double.IsNaN(args.NewValue))
        {
            Picker.Rows = (int)args.NewValue;
            UpdateResult();
        }
    }

    private void ColumnsBox_ValueChanged(NumberBox sender, NumberBoxValueChangedEventArgs args)
    {
        if (Picker is not null && !double.IsNaN(args.NewValue))
        {
            Picker.Columns = (int)args.NewValue;
            UpdateResult();
        }
    }

    private void Radius_ValueChanged(object sender, RangeBaseValueChangedEventArgs e)
    {
        if (Picker is not null)
        {
            Picker.CellCornerRadius = new CornerRadius(e.NewValue);
        }
    }

    private void ShowPreview_Toggled(object sender, RoutedEventArgs e)
    {
        if (PreviewPanel is not null)
        {
            PreviewPanel.Visibility = TglPreview.IsOn ? Visibility.Visible : Visibility.Collapsed;
        }
    }

    private void UpdateResult()
    {
        if (ResultText is null || Picker is null)
        {
            return;
        }

        ResultText.Text =
            $"Row {Picker.SelectedRow + 1}, column {Picker.SelectedColumn + 1} of {Picker.Rows}×{Picker.Columns}  →  " +
            $"{Picker.SelectedAnchor}  (Horizontal: {Picker.HorizontalAnchor}, Vertical: {Picker.VerticalAnchor})";
    }

    private void ControlExample_ResetRequested(object? sender, EventArgs e)
    {
        RowsBox.Value = 3;
        ColumnsBox.Value = 3;
        Picker.AllowedAxes = AlignmentPickerAnchorAxes.Both;
        Picker.IndicatorStyle = AlignmentPickerAnchorIndicatorStyle.Centered;
        Picker.Shape = AlignmentPickerAnchorShape.Full;

        Picker.Glyph = "●";
        Picker.CellSize = 36;
        Picker.CellSpacing = 4;
        SldRadius.Value = 6;
        Picker.ShowCenter = true;

        Picker.AllowDragSelection = true;
        Picker.IsEnabled = true;
        TglPreview.IsOn = true;

        Picker.SelectAnchor(AlignmentPickerAnchorPosition.Center);
        UpdateResult();
    }
}
