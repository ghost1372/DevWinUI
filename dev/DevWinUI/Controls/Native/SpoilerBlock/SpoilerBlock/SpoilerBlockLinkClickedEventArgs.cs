namespace DevWinUI;

public sealed partial class SpoilerBlockLinkClickedEventArgs : EventArgs
{
    internal SpoilerBlockLinkClickedEventArgs(Uri uri)
    {
        Uri = uri;
    }

    public Uri Uri { get; }

    public bool Handled { get; set; }
}
