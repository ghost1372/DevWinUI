using Windows.UI;

namespace DevWinUIGallery.Views;

public sealed partial class GradientEditorPage : Page
{
    private bool _syncing;

    public GradientEditorPage()
    {
        InitializeComponent();
    }

    private void Editor_Loaded(object sender, RoutedEventArgs e)
    {
        SyncOffset();
    }

    private void Editor_GradientChanged(object? sender, EventArgs e)
    {
        SyncOffset();
    }

    private void Editor_SelectedStopChanged(object? sender, SelectedStopChangedEventArgs e)
    {
        SyncOffset();
    }

    private void Editor_StopAdded(object? sender, GradientStopEventArgs e)
    {
        StatusText.Text = $"Added stop at {e.Stop.Offset:P0}";
    }

    private void Editor_StopRemoved(object? sender, GradientStopEventArgs e)
    {
        StatusText.Text = $"Removed stop at {e.Stop.Offset:P0}";
    }

    private void Editor_StopInvoked(object? sender, GradientStopEventArgs e)
    {
        StatusText.Text = $"Double-tapped stop at {e.Stop.Offset:P0}";
    }

    private void Editor_StopDragCompleted(object? sender, StopDragEventArgs e)
    {
        StatusText.Text = e.WasRemoved
            ? "Stop dragged away and removed"
            : $"Stop moved {e.StartOffset:P0} to {e.EndOffset:P0}";
    }

    private void SyncOffset()
    {
        if (OffsetBox is null || Editor is null)
        {
            return;
        }

        var stop = Editor.SelectedStop;
        OffsetBox.IsEnabled = stop != null;

        if (stop == null)
        {
            return;
        }

        var value = Math.Round(stop.Offset * 100, 1);
        if (OffsetBox.Value == value)
        {
            return;
        }

        _syncing = true;
        try
        {
            OffsetBox.Value = value;
        }
        finally
        {
            _syncing = false;
        }
    }

    private void OffsetBox_ValueChanged(NumberBox sender, NumberBoxValueChangedEventArgs args)
    {
        if (_syncing || double.IsNaN(args.NewValue) || Editor?.SelectedStop == null)
        {
            return;
        }

        Editor.SelectedStop.Offset = args.NewValue / 100;
    }

    private void Reverse_Click(object sender, RoutedEventArgs e)
    {
        Editor.Reverse();
    }

    private void Distribute_Click(object sender, RoutedEventArgs e)
    {
        Editor.DistributeEvenly();
    }

    private void Remove_Click(object sender, RoutedEventArgs e)
    {
        Editor.RemoveSelectedStop();
    }

    private void ControlExample_ResetRequested(object? sender, EventArgs e)
    {
        Editor.Angle = 90;
        Editor.ShowCaption = true;
        Editor.Stops =
        [
            new(0, Color.FromArgb(255, 255, 95, 109)),
            new(1, Color.FromArgb(255, 255, 195, 113))
        ];
        StatusText.Text = string.Empty;

        DeclarativeEditor.Angle = 90;
        DeclarativeEditor.IsAddStopsEnabled = true;
        DeclarativeEditor.SmoothInterpolation = false;
        DeclarativeEditor.Stops =
        [
            new(0, Color.FromArgb(255, 255, 0, 0)),
            new(0.3, Color.FromArgb(255, 0, 255, 0)),
            new(0.66, Color.FromArgb(255, 0, 0, 255)),
            new(1, Color.FromArgb(255, 255, 0, 0))
        ];
    }
}
