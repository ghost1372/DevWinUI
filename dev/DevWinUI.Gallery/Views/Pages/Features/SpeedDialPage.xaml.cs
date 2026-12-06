using Microsoft.UI.Xaml.Controls.Primitives;

namespace DevWinUIGallery.Views;

public sealed partial class SpeedDialPage : Page
{
    private const int MaxLogLines = 8;
    private readonly Queue<string> _log = new();
    private readonly List<SpeedDialItem> _extraItems = [];
    private int _extraCount;
    private bool _blockOpening;

    public SpeedDialPage()
    {
        InitializeComponent();
    }

    private void CustomMainSpacing_Toggled(object sender, RoutedEventArgs e)
    {
        if (Dial is null)
        {
            return;
        }

        var on = ((ToggleSwitch)sender).IsOn;
        SldMainSpacing.IsEnabled = on;
        Dial.MainSpacing = on ? SldMainSpacing.Value : double.NaN;
    }

    private void MainSpacing_ValueChanged(object sender, RangeBaseValueChangedEventArgs e)
    {
        if (Dial is not null && SldMainSpacing.IsEnabled)
        {
            Dial.MainSpacing = e.NewValue;
        }
    }

    private void OpenGlyph_Toggled(object sender, RoutedEventArgs e)
    {
        if (Dial is not null)
        {
            Dial.OpenGlyph = ((ToggleSwitch)sender).IsOn ? "\uE711" : null;
        }
    }

    private void BlockOpening_Toggled(object sender, RoutedEventArgs e)
    {
        _blockOpening = ((ToggleSwitch)sender).IsOn;
    }

    private void SwapEditIcon_Click(object sender, RoutedEventArgs e)
    {
        EditItem.Glyph = EditItem.Glyph == "\uE70F" ? "\uE74E" : "\uE70F";
    }

    private void AddItem_Click(object sender, RoutedEventArgs e)
    {
        _extraCount++;

        var item = new SpeedDialItem { Glyph = "\uE734", Label = $"Extra {_extraCount}" };
        _extraItems.Add(item);
        Dial.Items.Add(item);
    }

    private void RemoveItem_Click(object sender, RoutedEventArgs e)
    {
        if (_extraItems.Count == 0)
        {
            return;
        }

        var item = _extraItems[^1];
        _extraItems.RemoveAt(_extraItems.Count - 1);
        Dial.Items.Remove(item);
    }

    private void Dial_ItemInvoked(SpeedDial sender, SpeedDialItem item)
    {
        StatusText.Text = $"You picked: {item.Label}";
        Log($"ItemInvoked {item.Label}");
    }

    private void Dial_Opening(SpeedDial sender, SpeedDialOpenCloseEventArgs e)
    {
        if (_blockOpening)
        {
            e.Cancel = true;
            Log("Opening (cancelled)");
            return;
        }

        Log("Opening");
    }

    private void Dial_Closing(SpeedDial sender, SpeedDialOpenCloseEventArgs e)
    {
        Log("Closing");
    }

    private void Dial_Opened(SpeedDial sender, object? args)
    {
        Log("Opened");
    }

    private void Dial_Closed(SpeedDial sender, object? args)
    {
        Log("Closed");
    }

    private void Dial_NavigationChanged(SpeedDial sender, SpeedDialNavigationChangedEventArgs e)
    {
        Log($"NavigationChanged {e.OldGroup?.Label ?? "top"} -> {e.NewGroup?.Label ?? "top"} (depth {e.Depth})");
    }

    private void Log(string line)
    {
        if (EventLog is null)
        {
            return;
        }

        _log.Enqueue(line);
        while (_log.Count > MaxLogLines)
        {
            _log.Dequeue();
        }

        EventLog.Text = string.Join("\n", _log);
    }

    private void ControlExample_ResetRequested(object? sender, EventArgs e)
    {
        Dial.Close();

        Dial.Mode = SpeedDialMode.Arc;
        Dial.ShowLabels = false;
        Dial.ItemSize = 44;
        Dial.ItemSpacing = 8;
        TglCustomMainSpacing.IsOn = false;
        SldMainSpacing.Value = 12;

        Dial.AnimationStyle = SpeedDialAnimation.Fan;
        Dial.AnimationDuration = 240;
        Dial.StaggerDelay = 40;
        Dial.IsAnimated = true;

        TglOpenGlyph.IsOn = false;
        Dial.CloseOnItemInvoked = true;
        TglBlockOpening.IsOn = false;

        foreach (var item in _extraItems)
        {
            Dial.Items.Remove(item);
        }

        _extraItems.Clear();
        _extraCount = 0;
        EditItem.Glyph = "\uE70F";

        _log.Clear();
        EventLog.Text = "No events yet";
        StatusText.Text = "Tap the + button";
    }
}
