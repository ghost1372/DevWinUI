using Microsoft.UI.Dispatching;

namespace DevWinUI;

internal sealed partial class SpoilerBlockEngineDebouncer(TimeSpan delay, Action callback)
{
    private DispatcherQueueTimer? _timer;

    public void Schedule(DispatcherQueue queue)
    {
        if (_timer is null)
        {
            _timer = queue.CreateTimer();
            _timer.Interval = delay;
            _timer.IsRepeating = false;
            _timer.Tick += (_, _) => callback();
        }

        _timer.Stop();
        _timer.Start();
    }

    public void Stop()
    {
        _timer?.Stop();
    }
}
