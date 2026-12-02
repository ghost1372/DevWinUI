using System.ComponentModel;

namespace DevWinUI;

public sealed partial class StoryItem : INotifyPropertyChanged
{
    private bool _isSeen;
    private ImageSource? _resolved;

    public object? Id { get; set; }

    public string? Title { get; set; }

    public object? Content { get; set; }

    public ImageSource? Image { get; set; }

    public Uri? ImageUri { get; set; }

    public Uri? MediaUri { get; set; }

    public string? Caption { get; set; }

    public TimeSpan? Duration { get; set; }

    public object? Tag { get; set; }

    public bool IsSeen
    {
        get { return _isSeen; }
        set
        {
            if (_isSeen == value)
            {
                return;
            }

            _isSeen = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSeen)));
        }
    }

    public StoryLoadState LoadState { get; private set; }

    public string? LoadError { get; private set; }

    public event PropertyChangedEventHandler? PropertyChanged;

    internal event EventHandler? LoadStateChanged;

    internal ImageSource? ResolveImage()
    {
        if (_resolved != null && (Image == null || ReferenceEquals(Image, _resolved)))
        {
            return _resolved;
        }

        ImageSource? source = Image;
        if (source == null && ImageUri != null)
        {
            source = new BitmapImage(ImageUri);
        }

        if (source == null)
        {
            return null;
        }

        _resolved = source;

        if (source is BitmapImage bitmap)
        {
            if (bitmap.PixelWidth > 0)
            {
                SetState(StoryLoadState.Opened, null);
            }
            else
            {
                SetState(StoryLoadState.Loading, null);
                bitmap.ImageOpened += (_, _) => SetState(StoryLoadState.Opened, null);
                bitmap.ImageFailed += (_, e) => SetState(StoryLoadState.Failed, e.ErrorMessage);
            }
        }
        else
        {
            SetState(StoryLoadState.Opened, null);
        }

        return source;
    }

    private void SetState(StoryLoadState state, string? error)
    {
        LoadState = state;
        LoadError = error;
        LoadStateChanged?.Invoke(this, EventArgs.Empty);
    }
}
