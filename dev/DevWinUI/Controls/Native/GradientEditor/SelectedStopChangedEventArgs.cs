namespace DevWinUI;

public sealed partial class SelectedStopChangedEventArgs(GradientEditorStop? oldStop, GradientEditorStop? newStop) : EventArgs
{
    public GradientEditorStop? OldStop { get; } = oldStop;
    public GradientEditorStop? NewStop { get; } = newStop;
}
