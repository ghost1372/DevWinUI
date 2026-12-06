namespace DevWinUI;

public sealed partial class SpoilerBlockRevealingEventArgs : EventArgs
{
    private TaskCompletionSource<bool>? _completion;
    private int _deferralCount;

    internal SpoilerBlockRevealingEventArgs(SpoilerBlockRevealSource source)
    {
        Source = source;
    }

    public SpoilerBlockRevealSource Source { get; }

    public bool Cancel { get; set; }

    internal bool IsDeferred
    {
        get { return _completion != null; }
    }

    public Deferral GetDeferral()
    {
        _completion ??= new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        Interlocked.Increment(ref _deferralCount);

        var completion = _completion;

        return new Deferral(() =>
        {
            if (Interlocked.Decrement(ref _deferralCount) == 0)
            {
                completion.TrySetResult(true);
            }
        });
    }

    internal Task WaitForDeferralsAsync()
    {
        return _completion?.Task ?? Task.CompletedTask;
    }
}
