using System.Globalization;

namespace DevWinUI;

public sealed partial class KeyframeTimeline
{
    public string FormatTime(double time)
    {
        return TimeFormat switch
        {
            KeyframeTimelineTimeFormat.Frames => string.Create(CultureInfo.InvariantCulture, $"{Math.Round(time * FramesPerSecond):0} f"),
            KeyframeTimelineTimeFormat.Timecode => FormatTimecode(time),
            _ => string.Create(CultureInfo.InvariantCulture, $"{time:0.###} s"),
        };
    }

    private string FormatTimecode(double time)
    {
        var nominal = Math.Max(1, (long)Math.Round(FramesPerSecond));
        var total = (long)Math.Round(time * FramesPerSecond);
        var frames = total % nominal;
        var seconds = total / nominal;
        var minutes = seconds % 3600 / 60;
        var secondsPart = seconds % 60;

        return Duration >= 3600
            ? string.Create(CultureInfo.InvariantCulture, $"{seconds / 3600}:{minutes:00}:{secondsPart:00}:{frames:00}")
            : string.Create(CultureInfo.InvariantCulture, $"{minutes:00}:{secondsPart:00}:{frames:00}");
    }

    private (double Major, double Minor) GetTick()
    {
        var pixels = PixelsPerSecond;
        var format = TimeFormat;

        if (format != KeyframeTimelineTimeFormat.Seconds)
        {
            var frame = 1 / FramesPerSecond;

            foreach (var (major, minor) in FrameTickSteps)
            {
                var majorSeconds = major * frame;

                if (format == KeyframeTimelineTimeFormat.Timecode && majorSeconds >= 1)
                {
                    break;
                }

                if (majorSeconds * pixels >= MinimumMajorTickSpacing)
                {
                    return (majorSeconds, minor * frame);
                }
            }

            if (format == KeyframeTimelineTimeFormat.Frames)
            {
                var (major, minor) = FrameTickSteps[^1];
                return (major * frame, minor * frame);
            }
        }

        foreach (var step in TickSteps)
        {
            if ((format == KeyframeTimelineTimeFormat.Seconds || step.Major >= 1) && step.Major * pixels >= MinimumMajorTickSpacing)
            {
                return step;
            }
        }

        return TickSteps[^1];
    }

    private void UpdateRuler(bool force)
    {
        if (_rulerLayer is null)
        {
            return;
        }

        var scroller = _scroller;
        var viewport = scroller is not null && scroller.ViewportWidth > 0 ? scroller.ViewportWidth : DefaultViewportWidth;
        var offset = scroller?.HorizontalOffset ?? 0;

        if (!force && offset >= _rulerFrom && offset + viewport <= _rulerTo)
        {
            return;
        }

        _rulerFrom = Math.Max(0, offset - viewport);
        _rulerTo = offset + viewport * 2;
        _rulerLayer.Children.Clear();

        var (major, minor) = GetTick();
        var ratio = Math.Max(1, (int)Math.Round(major / minor));
        var count = (int)Math.Floor(Duration / minor + 1e-6);
        var first = Math.Max(0, (int)Math.Floor(TimeAt(_rulerFrom) / minor));
        var last = Math.Min(count, (int)Math.Ceiling(TimeAt(_rulerTo) / minor));

        for (var i = first; i <= last; i++)
        {
            var time = Math.Round(i * minor, 6);
            var x = XAt(time);
            var isMajor = i % ratio == 0;
            var tickHeight = isMajor ? 12 : 6;

            AddRect(_rulerLayer, x, RulerHeight - tickHeight, 1, tickHeight, nameof(TickBrush));

            if (!isMajor)
            {
                continue;
            }

            var label = new TextBlock
            {
                Text = FormatTime(time),
                FontSize = 11,
                IsHitTestVisible = false,
            };

            Bind(label, TextBlock.ForegroundProperty, nameof(TickBrush));
            Canvas.SetLeft(label, x + 4);
            Canvas.SetTop(label, 2);
            _rulerLayer.Children.Add(label);
        }
    }
}
