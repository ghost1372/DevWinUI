namespace DevWinUI;

internal sealed partial class SpoilerBlockEngineRevealGate
{
    public bool IsPending { get; private set; }

    public async Task<bool> ConfirmAsync(object sender, EventHandler<SpoilerBlockRevealingEventArgs>? handler, SpoilerBlockRevealSource source)
    {
        var args = new SpoilerBlockRevealingEventArgs(source);
        handler?.Invoke(sender, args);

        if (args.IsDeferred)
        {
            IsPending = true;

            try
            {
                await args.WaitForDeferralsAsync();
            }
            finally
            {
                IsPending = false;
            }
        }

        return !args.Cancel;
    }
}
