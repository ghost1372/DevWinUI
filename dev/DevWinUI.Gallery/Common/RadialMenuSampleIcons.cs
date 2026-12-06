using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Storage.Streams;

namespace DevWinUIGallery.Common;

internal static partial class RadialMenuSampleIcons
{
    private const string Head = "<svg xmlns='http://www.w3.org/2000/svg' width='48' height='48' viewBox='0 0 48 48'>";
    private const string Tail = "</svg>";

    public static ImageSource Folder(string color)
    {
        return Create(FolderShape(color));
    }

    public static ImageSource DownloadFolder()
    {
        return Create(FolderShape("#26A69A") + "<path d='M24 20v13m-6-6 6 6 6-6' stroke='white' stroke-width='3' fill='none' stroke-linecap='round' stroke-linejoin='round'/>");
    }

    public static ImageSource MusicFolder()
    {
        return Create(FolderShape("#F08A5D") + "<circle cx='21' cy='33' r='4' fill='white'/><path d='M25 33V20l9 3' stroke='white' stroke-width='3' fill='none'/>");
    }

    public static ImageSource Video()
    {
        return Create("<rect x='5' y='9' width='38' height='30' rx='4' fill='#7B4DFF'/><path d='M20 17l11 7-11 7z' fill='white'/>");
    }

    public static ImageSource Bolt(string fill)
    {
        return Create("<path d='M27 3 11 27h11l-3 18 18-26H26z' fill='" + fill + "' stroke='#222' stroke-width='2.5' stroke-linejoin='round'/>");
    }

    public static ImageSource Pdf()
    {
        return Create("<path d='M10 4h20l10 10v30H10z' fill='#EEEEEE'/><path d='M30 4v10h10z' fill='#BDBDBD'/><rect x='6' y='22' width='30' height='13' rx='2' fill='#E02020'/><path d='M12 28h18' stroke='white' stroke-width='3' stroke-linecap='round'/>");
    }

    public static ImageSource Ring(string color)
    {
        return Create("<circle cx='24' cy='24' r='16' fill='none' stroke='" + color + "' stroke-width='9'/><circle cx='24' cy='24' r='6' fill='none' stroke='white' stroke-width='2' stroke-opacity='.7'/>");
    }

    public static ImageSource Picture(string from, string to)
    {
        return Create("<defs><linearGradient id='g' x1='0' y1='0' x2='1' y2='1'><stop offset='0' stop-color='" + from + "'/><stop offset='1' stop-color='" + to + "'/></linearGradient></defs>"
            + "<rect x='4' y='4' width='40' height='40' rx='5' fill='url(#g)'/><circle cx='32' cy='16' r='5' fill='white' fill-opacity='.85'/><path d='M4 36l12-12 10 10 6-6 12 12v4a5 5 0 0 1-5 5H9a5 5 0 0 1-5-5z' fill='white' fill-opacity='.45'/>");
    }

    public static ImageSource ClipboardPicture(string from, string to)
    {
        return Create("<defs><linearGradient id='g' x1='0' y1='0' x2='1' y2='1'><stop offset='0' stop-color='" + from + "'/><stop offset='1' stop-color='" + to + "'/></linearGradient></defs>"
            + "<rect x='6' y='8' width='36' height='38' rx='6' fill='none' stroke='white' stroke-width='3'/><rect x='17' y='3' width='14' height='8' rx='2' fill='none' stroke='white' stroke-width='3'/>"
            + "<rect x='12' y='16' width='24' height='25' rx='2' fill='url(#g)'/>");
    }

    private static string FolderShape(string color)
    {
        return "<path d='M4 12a3 3 0 0 1 3-3h11l4 5h19a3 3 0 0 1 3 3v21a3 3 0 0 1-3 3H7a3 3 0 0 1-3-3z' fill='" + color + "'/>";
    }

    private static SvgImageSource Create(string body)
    {
        var source = new SvgImageSource
        {
            RasterizePixelWidth = 128,
            RasterizePixelHeight = 128
        };

        Load(source, Head + body + Tail);
        return source;
    }

    private static async void Load(SvgImageSource source, string markup)
    {
        try
        {
            using var stream = new InMemoryRandomAccessStream();

            using (var writer = new DataWriter(stream))
            {
                writer.WriteString(markup);
                await writer.StoreAsync();
                writer.DetachStream();
            }

            stream.Seek(0);
            await source.SetSourceAsync(stream);
        }
        catch (Exception)
        {
        }
    }
}
