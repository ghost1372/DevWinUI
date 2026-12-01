namespace DevWinUI;

public sealed partial class SignalQualityChangedEventArgs : EventArgs
{
    public SignalQualityChangedEventArgs(SignalQuality oldQuality, SignalQuality newQuality)
    {
        OldQuality = oldQuality;
        NewQuality = newQuality;
    }

    public SignalQuality OldQuality { get; }

    public SignalQuality NewQuality { get; }
}
