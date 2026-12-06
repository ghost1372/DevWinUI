namespace DevWinUIGallery.Views;

public sealed partial class SplitFlapDisplayPage : Page
{
    private static readonly string[][] Sets =
    [
        [
            FormatRow("SQ321", "TOKYO", "B12", "ON TIME"),
            FormatRow("BA012", "LONDON", "C04", "BOARD"),
            FormatRow("EK355", "DUBAI", "A21", "DELAYED"),
            FormatRow("QF002", "SYDNEY", "D07", "ON TIME"),
        ],
        [
            FormatRow("CX710", "HONG KONG", "B03", "BOARD"),
            FormatRow("AF257", "PARIS", "C11", "ON TIME"),
            FormatRow("KE646", "SEOUL", "A09", "DELAYED"),
            FormatRow("UA838", "NEW YORK", "D15", "CLOSED"),
        ],
    ];

    private int _set;

    public SplitFlapDisplayPage()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private static string FormatRow(string flight, string destination, string gate, string status)
    {
        return $"{flight,-5}{destination,-9}{gate,-3}{status,-7}";
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        ShowSet(_set);
    }

    private void ShowSet(int index)
    {
        HeaderRow.Text = FormatRow("FLT", "DEST", "GT", "STATUS");

        SplitFlapDisplay[] rows = [Row0, Row1, Row2, Row3];
        for (var i = 0; i < rows.Length; i++)
        {
            rows[i].Text = Sets[index][i];
        }
    }

    private void NextFlights_Click(object sender, RoutedEventArgs e)
    {
        _set = (_set + 1) % Sets.Length;
        ShowSet(_set);
    }

    private void ControlExample_ResetRequested(object? sender, EventArgs e)
    {
        SldFlipDuration.Value = 45;
        SldStagger.Value = 35;
        SldCellSpacing.Value = 6;
        Tg3DFlip.IsOn = false;
        CharacterColor.Reset();

        _set = 0;
        ShowSet(_set);
    }
}
