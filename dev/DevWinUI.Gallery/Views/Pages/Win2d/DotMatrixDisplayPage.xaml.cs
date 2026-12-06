namespace DevWinUIGallery.Views;

public sealed partial class DotMatrixDisplayPage : Page
{
    public DotMatrixDisplayPage()
    {
        InitializeComponent();

        QueueBoard.Messages.Add("{icon:check} {green}Build passed{/} - 128 tests");
        QueueBoard.Messages.Add("{icon:bell} {yellow}Warning:{/} 3 nullable warnings");
        QueueBoard.Messages.Add("{icon:cross} {red}Deploy failed{/} - retrying in 5 min");
    }

    private void Board_MessageChanged(object? sender, int index)
    {
        StatusText.Text = $"Message {index + 1} of {Board.Messages.Count}";
    }

    private void Board_LoopCompleted(object? sender, EventArgs e)
    {
        StatusText.Text = "Loop completed";
    }

    private void Board_ScrollCompleted(object? sender, EventArgs e)
    {
        StatusText.Text = "Scroll completed";
    }

    private void QueueBoard_MessageChanged(object? sender, int index)
    {
        QueueStatusText.Text = $"Message {index + 1} of {QueueBoard.Messages.Count}";
    }

    private void SpriteBoard_Loaded(object sender, RoutedEventArgs e)
    {
        string[] invader =
        {
            "..#.....#..",
            "...#...#...",
            "..#######..",
            ".##.###.##.",
            "###########",
            "#.#######.#",
            "#.#.....#.#",
            "...##.##...",
        };

        // One byte per column, bit 0 is the top row. Three empty columns trail the sprite.
        var columns = new byte[invader[0].Length + 3];
        for (int x = 0; x < invader[0].Length; x++)
        {
            for (int y = 0; y < invader.Length; y++)
            {
                if (invader[y][x] == '#')
                {
                    columns[x] |= (byte)(1 << y);
                }
            }
        }

        SpriteBoard.SetBitmap(columns);
    }

    private void ControlExample_ResetRequested(object sender, EventArgs e)
    {
        Board.Restart();
        QueueBoard.Restart();
        SpriteBoard.Restart();
    }
}
