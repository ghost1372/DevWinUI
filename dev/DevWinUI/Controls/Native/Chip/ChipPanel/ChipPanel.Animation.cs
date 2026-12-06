namespace DevWinUI;

public sealed partial class ChipPanel
{
    private Dictionary<UIElement, Point> _positions = [];
    private Dictionary<UIElement, Point> _nextPositions = [];
    private bool _hasArranged;
    private int _appearingCount;

    public ChipPanel()
    {
        Loaded += OnPanelLoaded;
    }

    // The overflow flyout's panel is not an items host, so it borrows its group's settings.
    internal ChipGroup? AnimationSource { get; set; }

    private ChipGroup? AnimationGroup => Group ?? AnimationSource;

    private void OnPanelLoaded(object sender, RoutedEventArgs e)
    {
        // Leaving the tree (a tab or page switch) plays the implicit hide animation and leaves every chip
        // at opacity 0 and scale 0.85. Chips still in _positions count as already shown, so nothing would
        // undo that when the panel comes back, and the group looks empty. Start over as a first layout.
        _positions = [];
        _nextPositions = [];
        _hasArranged = false;

        foreach (var child in Children)
        {
            ChipAnimator.Reset(child);
        }

        InvalidateArrange();
    }

    // Chips that left the panel must be forgotten right away. A chip can be removed and added back while the
    // group is collapsed, so no arrange pass runs in between. It would still count as shown, keep the opacity
    // its exit animation left behind, and never be reset.
    internal void ForgetRemovedChildren()
    {
        if (_positions.Count == 0)
        {
            return;
        }

        var present = new HashSet<UIElement>(Children);
        foreach (var child in _positions.Keys.Where(child => !present.Contains(child)).ToList())
        {
            _positions.Remove(child);
        }
    }

    private void BeginArrange()
    {
        _nextPositions = [];
        _appearingCount = 0;
    }

    private void ArrangeVisible(UIElement child, Rect rect)
    {
        child.Arrange(rect);

        var position = new Point(rect.X, rect.Y);
        var size = new Size(rect.Width, rect.Height);
        _nextPositions[child] = position;

        var group = AnimationGroup;
        var isEnabled = group is { AreAnimationsEnabled: true };
        var wasVisible = _positions.TryGetValue(child, out var previous);

        if (!wasVisible)
        {
            ChipAnimator.Reset(child);

            // The first layout shows the chips as they are.
            if (isEnabled && _hasArranged)
            {
                ChipAnimator.Appear(child, size, group!.AppearAnimation, _appearingCount++);
            }
        }
        else if (isEnabled && (Math.Abs(previous.X - position.X) > 0.5 || Math.Abs(previous.Y - position.Y) > 0.5))
        {
            ChipAnimator.Move(child, new Vector3((float)(previous.X - position.X), (float)(previous.Y - position.Y), 0));
        }

        ChipAnimator.SetExit(child, isEnabled && group!.AppearAnimation != ChipAnimation.None);
    }

    private void ArrangeHidden(UIElement child, Size size)
    {
        ChipAnimator.SetExit(child, false);
        child.Arrange(new Rect(OffScreen.X, OffScreen.Y, size.Width, size.Height));
    }

    private void EndArrange()
    {
        _positions = _nextPositions;
        _hasArranged = true;
    }
}
