namespace DevWinUI;

public partial class ThermometerColorBandChangedEventArgs(int bandIndex, Brush brush) : EventArgs
{
    public int BandIndex { get; } = bandIndex;

    public Brush Brush { get; } = brush;
}
