using System.Diagnostics;
using System.Numerics;
using Microsoft.UI.Xaml.Media;

namespace DevWinUIGallery.Views;

public sealed partial class JoystickPadPage : Page
{
    private const double Speed = 180;
    private const double DotRadius = 10;
    private const int MaxLogLines = 6;

    private readonly Queue<string> _log = new();
    private long _last;
    private double _x = 160;
    private double _y = 110;

    public JoystickPadPage()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private string FormatValue(double value) => value.ToString("0.00");

    private string FormatAngle(double value) => $"{value:0}°";

    private string FormatBool(bool value) => value ? "yes" : "no";

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _last = Stopwatch.GetTimestamp();
        CompositionTarget.Rendering += OnRendering;
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        CompositionTarget.Rendering -= OnRendering;
    }

    private void OnRendering(object? sender, object e)
    {
        var now = Stopwatch.GetTimestamp();
        var dt = Math.Min((now - _last) / (double)Stopwatch.Frequency, 0.05);
        _last = now;

        // Pad.Y is positive when the stick is pushed up, so it is subtracted for screen coordinates.
        _x = Math.Clamp(_x + Pad.X * Speed * dt, DotRadius, Arena.Width - DotRadius);
        _y = Math.Clamp(_y - Pad.Y * Speed * dt, DotRadius, Arena.Height - DotRadius);

        Canvas.SetLeft(Dot, _x - DotRadius);
        Canvas.SetTop(Dot, _y - DotRadius);
    }

    private static string Direction(Vector2 value)
    {
        const float threshold = 0.3f;

        var vertical = value.Y > threshold ? "Up" : value.Y < -threshold ? "Down" : "";
        var horizontal = value.X > threshold ? "Right" : value.X < -threshold ? "Left" : "";
        var text = $"{vertical} {horizontal}".Trim();

        return text.Length == 0 ? "Center" : text;
    }

    private void FourWayPad_ValueChanged(JoystickPad sender, Vector2 value)
    {
        FourWayText.Text = Direction(value);
    }

    private void EightWayPad_ValueChanged(JoystickPad sender, Vector2 value)
    {
        EightWayText.Text = Direction(value);
    }

    private void DualPad_ValueChanged(JoystickPad sender, Vector2 value)
    {
        if (MovePad is null || LookPad is null)
        {
            return;
        }

        DualText.Text = $"Move: {MovePad.X:0.00}, {MovePad.Y:0.00}   Look: {LookPad.X:0.00}, {LookPad.Y:0.00}";
    }

    private void EventPad_InteractionStarted(object? sender, EventArgs e)
    {
        Log("InteractionStarted");
    }

    private void EventPad_InteractionEnded(object? sender, EventArgs e)
    {
        Log("InteractionEnded");
    }

    private void EventPad_ValueChanged(JoystickPad sender, Vector2 value)
    {
        Log($"ValueChanged {value.X:0.00}, {value.Y:0.00}");
    }

    private void Recenter_Click(object sender, RoutedEventArgs e)
    {
        EventPad.Recenter();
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
        Pad.ReturnToCenter = true;
        Pad.DeadZone = 0.1;
        Pad.IsEnabled = true;

        Pad.SpringStiffness = 200;
        Pad.SpringDamping = 12;

        Pad.ShowAxes = true;
        Pad.ShowDeadZoneRing = true;
        Pad.ThumbSizeRatio = 0.4;

        Pad.Recenter(false);

        _x = 160;
        _y = 110;
    }
}
