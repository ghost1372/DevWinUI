using System.Diagnostics;
using Microsoft.UI.Xaml.Automation.Peers;

namespace DevWinUI;

[TemplatePart(Name = PartPanel, Type = typeof(StackPanel))]
public partial class SplitFlapDisplay : Control
{
    private const string PartPanel = "PART_Panel";

    private readonly List<SplitFlapDisplayCharacter> _cells = [];
    private readonly DispatcherTimer _staggerTimer = new() { Interval = TimeSpan.FromMilliseconds(15) };
    private readonly Stopwatch _clock = new();

    private StackPanel? _panel;
    private string[] _targets = [];
    private int _nextIndex;
    private bool _wasBusy;

    public SplitFlapDisplay()
    {
        DefaultStyleKey = typeof(SplitFlapDisplay);

        _staggerTimer.Tick += OnStaggerTick;
        Unloaded += OnUnloaded;
    }

    public event EventHandler? Settled;

    public bool IsFlipping
    {
        get { return _nextIndex < _targets.Length || _cells.Any(c => c.IsFlipping); }
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _panel = GetTemplateChild(PartPanel) as StackPanel;
        RebuildCells();
    }

    protected override AutomationPeer OnCreateAutomationPeer()
    {
        return new SplitFlapDisplayAutomationPeer(this);
    }

    private void RebuildCells()
    {
        _staggerTimer.Stop();
        _targets = [];
        _nextIndex = 0;
        _wasBusy = false;

        foreach (var cell in _cells)
        {
            cell.Settled -= OnCellSettled;
        }
        _cells.Clear();

        if (_panel == null)
        {
            return;
        }

        _panel.Children.Clear();

        var count = Math.Max(1, CharacterCount);
        for (var i = 0; i < count; i++)
        {
            var cell = new SplitFlapDisplayCharacter();
            cell.Settled += OnCellSettled;
            _cells.Add(cell);
            _panel.Children.Add(cell);
        }

        ApplyLayout();
        ApplyToCells();
        UpdateText();
    }

    private void ApplyLayout()
    {
        var breaks = new HashSet<int>();
        foreach (var part in (GroupBreaks ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (int.TryParse(part, out var position) && position > 0)
            {
                breaks.Add(position);
            }
        }

        for (var i = 0; i < _cells.Count; i++)
        {
            var hasGap = i < _cells.Count - 1 && breaks.Contains(i + 1);
            _cells[i].Margin = new Thickness(0, 0, hasGap ? Math.Max(0, GroupGap) : 0, 0);
        }
    }

    private void ApplyToCells()
    {
        foreach (var cell in _cells)
        {
            cell.Use3DFlip = Use3DFlip;
            cell.FlipDuration = FlipDuration;
            SetOrClear(cell, SplitFlapDisplayCharacter.FlapBrushProperty, FlapBrush);
            SetOrClear(cell, SplitFlapDisplayCharacter.CharacterBrushProperty, CharacterBrush);
        }
    }

    private static void SetOrClear(DependencyObject target, DependencyProperty property, object? value)
    {
        if (value == null)
        {
            target.ClearValue(property);
        }
        else
        {
            target.SetValue(property, value);
        }
    }

    private void UpdateText()
    {
        if (_cells.Count == 0)
        {
            return;
        }

        var count = _cells.Count;
        var text = (Text ?? string.Empty).ToUpperInvariant();
        if (text.Length > count)
        {
            text = text[..count];
        }

        var padded = TextAlign switch
        {
            TextAlignment.Right => text.PadLeft(count),
            TextAlignment.Center => text.PadLeft(text.Length + (count - text.Length) / 2).PadRight(count),
            _ => text.PadRight(count)
        };

        _staggerTimer.Stop();
        _targets = new string[count];
        for (var i = 0; i < count; i++)
        {
            _targets[i] = padded[i].ToString();
        }
        _nextIndex = 0;
        _wasBusy = true;

        _clock.Restart();
        AssignDue();
        if (_nextIndex < count)
        {
            _staggerTimer.Start();
        }
        CheckSettled();
    }

    private void AssignDue()
    {
        var stagger = Math.Max(0, StaggerMs);
        var elapsed = _clock.Elapsed.TotalMilliseconds;

        while (_nextIndex < _targets.Length && _nextIndex < _cells.Count &&
               (stagger == 0 || elapsed >= _nextIndex * (double)stagger))
        {
            _cells[_nextIndex].Character = _targets[_nextIndex];
            _nextIndex++;
        }
    }

    private void OnStaggerTick(object? sender, object e)
    {
        AssignDue();
        if (_nextIndex >= _targets.Length)
        {
            _staggerTimer.Stop();
        }
        CheckSettled();
    }

    private void OnCellSettled(object? sender, EventArgs e)
    {
        CheckSettled();
    }

    private void CheckSettled()
    {
        if (!_wasBusy || IsFlipping)
        {
            return;
        }

        _wasBusy = false;
        Settled?.Invoke(this, EventArgs.Empty);
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _staggerTimer.Stop();
        for (; _nextIndex < _targets.Length && _nextIndex < _cells.Count; _nextIndex++)
        {
            _cells[_nextIndex].Character = _targets[_nextIndex];
        }
        _wasBusy = false;
    }
}
