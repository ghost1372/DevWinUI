using Windows.ApplicationModel.DataTransfer;

namespace DevWinUI;

public partial class ColorPalette : GridView
{
    public event EventHandler<ColorPaletteColorChangedEventArgs>? ColorChanged;
    private ObservableCollection<ColorPaletteItem> internalColors = null!;

    internal readonly ObservableCollection<ColorPaletteItem> BasicColors = new()
    {
        new ColorPaletteItem { Color = ColorHelper.GetColorFromHex("#00000000"), ColorName = Strings.ColorPalette_Transparent.GetLocalized()},
        new ColorPaletteItem { Color = ColorHelper.GetColorFromHex("#FF000000"), ColorName = Strings.ColorPalette_Black.GetLocalized()},
        new ColorPaletteItem { Color = ColorHelper.GetColorFromHex("#FFf44336"), ColorName = Strings.ColorPalette_Red.GetLocalized()},
        new ColorPaletteItem { Color = ColorHelper.GetColorFromHex("#FFe91e63"), ColorName = Strings.ColorPalette_Pink.GetLocalized()},
        new ColorPaletteItem { Color = ColorHelper.GetColorFromHex("#FF9c27b0"), ColorName = Strings.ColorPalette_Purple.GetLocalized()},
        new ColorPaletteItem { Color = ColorHelper.GetColorFromHex("#FF673ab7"), ColorName = Strings.ColorPalette_DeepPurple.GetLocalized()},
        new ColorPaletteItem { Color = ColorHelper.GetColorFromHex("#FF3f51b5"), ColorName = Strings.ColorPalette_Indigo.GetLocalized()},
        new ColorPaletteItem { Color = ColorHelper.GetColorFromHex("#FF2196f3"), ColorName = Strings.ColorPalette_Blue.GetLocalized()},
        new ColorPaletteItem { Color = ColorHelper.GetColorFromHex("#FF03a9f4"), ColorName = Strings.ColorPalette_LightBlue.GetLocalized()},
        new ColorPaletteItem { Color = ColorHelper.GetColorFromHex("#FF00bcd4"), ColorName = Strings.ColorPalette_Cyan.GetLocalized()},
        new ColorPaletteItem { Color = ColorHelper.GetColorFromHex("#FF009688"), ColorName = Strings.ColorPalette_Teal.GetLocalized()},
        new ColorPaletteItem { Color = ColorHelper.GetColorFromHex("#FF4caf50"), ColorName = Strings.ColorPalette_Green.GetLocalized()},
        new ColorPaletteItem { Color = ColorHelper.GetColorFromHex("#FF8bc34a"), ColorName = Strings.ColorPalette_LightGreen.GetLocalized()},
        new ColorPaletteItem { Color = ColorHelper.GetColorFromHex("#FFcddc39"), ColorName = Strings.ColorPalette_Lime.GetLocalized()},
        new ColorPaletteItem { Color = ColorHelper.GetColorFromHex("#FFffeb3b"), ColorName = Strings.ColorPalette_Yellow.GetLocalized()},
        new ColorPaletteItem { Color = ColorHelper.GetColorFromHex("#FFffc107"), ColorName = Strings.ColorPalette_Amber.GetLocalized()},
        new ColorPaletteItem { Color = ColorHelper.GetColorFromHex("#FFff9800"), ColorName = Strings.ColorPalette_Orange.GetLocalized()},
        new ColorPaletteItem { Color = ColorHelper.GetColorFromHex("#FFff5722"), ColorName = Strings.ColorPalette_DeepOrange.GetLocalized()},
        new ColorPaletteItem { Color = ColorHelper.GetColorFromHex("#FF795548"), ColorName = Strings.ColorPalette_Brown.GetLocalized()},
        new ColorPaletteItem { Color = ColorHelper.GetColorFromHex("#FF9e9e9e"), ColorName = Strings.ColorPalette_Grey.GetLocalized()}
    };

    internal readonly ObservableCollection<ColorPaletteItem> ExtendedColors = new()
    {
        new ColorPaletteItem { Color = ColorHelper.GetColorFromHex("#00000000"), ColorName = Strings.ColorPalette_Transparent.GetLocalized()},
        new ColorPaletteItem { Color = ColorHelper.GetColorFromHex("#FF000000"), ColorName = Strings.ColorPalette_Black.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 255, 185, 0), ColorName = Strings.ColorPalette_Amber.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 255, 140, 0), ColorName = Strings.ColorPalette_DarkOrange.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 247, 99, 12), ColorName = Strings.ColorPalette_OrangeRed.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 202, 80, 16), ColorName = Strings.ColorPalette_Pumpkin.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 218, 59, 1), ColorName = Strings.ColorPalette_DarkOrangeRed.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 239, 105, 80), ColorName = Strings.ColorPalette_Coral.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 209, 52, 56), ColorName = Strings.ColorPalette_FireBrick.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 255, 67, 67), ColorName = Strings.ColorPalette_Red.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 231, 72, 86), ColorName = Strings.ColorPalette_Crimson.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 232, 17, 35), ColorName = Strings.ColorPalette_Scarlet.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 234, 0, 94), ColorName = Strings.ColorPalette_RosePink.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 195, 0, 82), ColorName = Strings.ColorPalette_DarkMagenta.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 227, 0, 140), ColorName = Strings.ColorPalette_Magenta.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 191, 0, 119), ColorName = Strings.ColorPalette_DeepPink.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 194, 57, 179), ColorName = Strings.ColorPalette_Orchid.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 154, 0, 137), ColorName = Strings.ColorPalette_Purple.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 0, 120, 212), ColorName = Strings.ColorPalette_RoyalBlue.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 0, 99, 177), ColorName = Strings.ColorPalette_MediumBlue.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 142, 140, 216), ColorName = Strings.ColorPalette_LightSlateBlue.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 107, 105, 214), ColorName = Strings.ColorPalette_SlateBlue.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 135, 100, 184), ColorName = Strings.ColorPalette_MediumPurple.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 116, 77, 169), ColorName = Strings.ColorPalette_RebeccaPurple.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 177, 70, 194), ColorName = Strings.ColorPalette_MediumOrchid.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 136, 23, 152), ColorName = Strings.ColorPalette_DarkViolet.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 0, 153, 188), ColorName = Strings.ColorPalette_DeepSkyBlue.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 45, 125, 154), ColorName = Strings.ColorPalette_SteelBlue.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 0, 183, 195), ColorName = Strings.ColorPalette_Cyan.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 3, 131, 135), ColorName = Strings.ColorPalette_Teal.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 0, 178, 148), ColorName = Strings.ColorPalette_MediumTurquoise.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 1, 133, 116), ColorName = Strings.ColorPalette_DarkCyan.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 0, 204, 106), ColorName = Strings.ColorPalette_MediumSeaGreen.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 16, 137, 62), ColorName = Strings.ColorPalette_ForestGreen.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 122, 117, 116), ColorName = Strings.ColorPalette_DimGray.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 93, 90, 88), ColorName = Strings.ColorPalette_SlateGray.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 104, 118, 138), ColorName = Strings.ColorPalette_CadetBlue.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 81, 92, 107), ColorName = Strings.ColorPalette_LightSlateGray.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 86, 124, 115), ColorName = Strings.ColorPalette_DarkSeaGreen.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 72, 104, 96), ColorName = Strings.ColorPalette_SeaGreen.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 73, 130, 5), ColorName = Strings.ColorPalette_OliveDrab.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 16, 124, 16), ColorName = Strings.ColorPalette_Green.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 118, 118, 118), ColorName = Strings.ColorPalette_Gray.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 76, 74, 72), ColorName = Strings.ColorPalette_DarkSlateGray.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 105, 121, 126), ColorName = Strings.ColorPalette_LightSteelBlue.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 74, 84, 89), ColorName = Strings.ColorPalette_SlateGray.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 100, 124, 100), ColorName = Strings.ColorPalette_DarkOliveGreen.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 82, 94, 84), ColorName = Strings.ColorPalette_OliveGreen.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 132, 117, 69), ColorName = Strings.ColorPalette_Tan.GetLocalized()},
        new ColorPaletteItem { Color = Windows.UI.Color.FromArgb(255, 126, 115, 95), ColorName = Strings.ColorPalette_SaddleBrown.GetLocalized() }
    };
    internal readonly ObservableCollection<ColorPaletteItem> ShadeColors = new()
    {
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x5F,  G = 0x16, B = 0x16  }, ColorName = Strings.ColorPalette_Red.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x7F,  G = 0x1D, B = 0x1D  }, ColorName = Strings.ColorPalette_Red.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x99,  G = 0x1B, B = 0x1B  }, ColorName = Strings.ColorPalette_Red.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xB9,  G = 0x1C, B = 0x1C  }, ColorName = Strings.ColorPalette_Red.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xEF,  G = 0x10, B = 0x10  }, ColorName = Strings.ColorPalette_Red.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xEF,  G = 0x34, B = 0x34  }, ColorName = Strings.ColorPalette_Red.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xF8,  G = 0x71, B = 0x71  }, ColorName = Strings.ColorPalette_Red.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xFC,  G = 0xA5, B = 0xA5  }, ColorName = Strings.ColorPalette_Red.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xFE,  G = 0xCA, B = 0xCA  }, ColorName = Strings.ColorPalette_Red.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xFE,  G = 0xE2, B = 0xE2  }, ColorName = Strings.ColorPalette_Red.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x58,  G = 0x20, B = 0x0D  }, ColorName = Strings.ColorPalette_Orange.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x7C,  G = 0x2D, B = 0x12  }, ColorName = Strings.ColorPalette_Orange.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x9A,  G = 0x34, B = 0x12  }, ColorName = Strings.ColorPalette_Orange.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xC2,  G = 0x41, B = 0x0C  }, ColorName = Strings.ColorPalette_Orange.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xEA,  G = 0x58, B = 0x0C  }, ColorName = Strings.ColorPalette_Orange.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xF9,  G = 0x73, B = 0x16  }, ColorName = Strings.ColorPalette_Orange.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xFB,  G = 0x92, B = 0x3C  }, ColorName = Strings.ColorPalette_Orange.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xFD,  G = 0xBA, B = 0x74  }, ColorName = Strings.ColorPalette_Orange.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xFE,  G = 0xD7, B = 0xAA  }, ColorName = Strings.ColorPalette_Orange.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xFF,  G = 0xED, B = 0xD5  }, ColorName = Strings.ColorPalette_Orange.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x5A,  G = 0x27, B = 0x0B  }, ColorName = Strings.ColorPalette_Amber.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x78,  G = 0x35, B = 0x0F  }, ColorName = Strings.ColorPalette_Amber.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x92,  G = 0x40, B = 0x0E  }, ColorName = Strings.ColorPalette_Amber.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xB4,  G = 0x53, B = 0x09  }, ColorName = Strings.ColorPalette_Amber.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xD9,  G = 0x77, B = 0x06  }, ColorName = Strings.ColorPalette_Amber.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xF5,  G = 0x9E, B = 0x0B  }, ColorName = Strings.ColorPalette_Amber.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xFB,  G = 0xBF, B = 0x24  }, ColorName = Strings.ColorPalette_Amber.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xFC,  G = 0xD3, B = 0x4D  }, ColorName = Strings.ColorPalette_Amber.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xFD,  G = 0xE6, B = 0x8A  }, ColorName = Strings.ColorPalette_Amber.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xFE,  G = 0xF3, B = 0xC7  }, ColorName = Strings.ColorPalette_Amber.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x53,  G = 0x2E, B = 0x0D  }, ColorName = Strings.ColorPalette_Yellow.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x71,  G = 0x3F, B = 0x12  }, ColorName = Strings.ColorPalette_Yellow.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x85,  G = 0x4D, B = 0x0E  }, ColorName = Strings.ColorPalette_Yellow.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xA1,  G = 0x62, B = 0x07  }, ColorName = Strings.ColorPalette_Yellow.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xCA,  G = 0x8A, B = 0x04  }, ColorName = Strings.ColorPalette_Yellow.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xEA,  G = 0xB3, B = 0x08  }, ColorName = Strings.ColorPalette_Yellow.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xFA,  G = 0xCC, B = 0x15  }, ColorName = Strings.ColorPalette_Yellow.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xFD,  G = 0xE0, B = 0x47  }, ColorName = Strings.ColorPalette_Yellow.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xFE,  G = 0xF0, B = 0x8A  }, ColorName = Strings.ColorPalette_Yellow.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xFE,  G = 0xF9, B = 0xC3  }, ColorName = Strings.ColorPalette_Yellow.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x23,  G = 0x35, B = 0x0C  }, ColorName = Strings.ColorPalette_Lime.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x36,  G = 0x53, B = 0x14  }, ColorName = Strings.ColorPalette_Lime.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x3F,  G = 0x62, B = 0x12  }, ColorName = Strings.ColorPalette_Lime.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x4D,  G = 0x7C, B = 0x0F  }, ColorName = Strings.ColorPalette_Lime.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x65,  G = 0xA3, B = 0x0D  }, ColorName = Strings.ColorPalette_Lime.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x84,  G = 0xCC, B = 0x16  }, ColorName = Strings.ColorPalette_Lime.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xA3,  G = 0xE6, B = 0x35  }, ColorName = Strings.ColorPalette_Lime.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xBE,  G = 0xF2, B = 0x64  }, ColorName = Strings.ColorPalette_Lime.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xD9,  G = 0xF9, B = 0x9D  }, ColorName = Strings.ColorPalette_Lime.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xEC,  G = 0xFC, B = 0xCB  }, ColorName = Strings.ColorPalette_Lime.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x0E,  G = 0x3D, B = 0x20  }, ColorName = Strings.ColorPalette_Green.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x14,  G = 0x53, B = 0x2D  }, ColorName = Strings.ColorPalette_Green.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x16,  G = 0x65, B = 0x34  }, ColorName = Strings.ColorPalette_Green.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x15,  G = 0x80, B = 0x3D  }, ColorName = Strings.ColorPalette_Green.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x16,  G = 0xA3, B = 0x4A  }, ColorName = Strings.ColorPalette_Green.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x22,  G = 0xC5, B = 0x5E  }, ColorName = Strings.ColorPalette_Green.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x4A,  G = 0xDE, B = 0x80  }, ColorName = Strings.ColorPalette_Green.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x86,  G = 0xEF, B = 0xAC  }, ColorName = Strings.ColorPalette_Green.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xBB,  G = 0xF7, B = 0xD0  }, ColorName = Strings.ColorPalette_Green.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xDC,  G = 0xFC, B = 0xE7  }, ColorName = Strings.ColorPalette_Green.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x04,  G = 0x3D, B = 0x2E  }, ColorName = Strings.ColorPalette_Emerald.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x06,  G = 0x4E, B = 0x3B  }, ColorName = Strings.ColorPalette_Emerald.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x06,  G = 0x5F, B = 0x46  }, ColorName = Strings.ColorPalette_Emerald.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x04,  G = 0x78, B = 0x57  }, ColorName = Strings.ColorPalette_Emerald.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x05,  G = 0x96, B = 0x69  }, ColorName = Strings.ColorPalette_Emerald.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x10,  G = 0xB9, B = 0x81  }, ColorName = Strings.ColorPalette_Emerald.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x34,  G = 0xD3, B = 0x99  }, ColorName = Strings.ColorPalette_Emerald.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x6E,  G = 0xE7, B = 0xB7  }, ColorName = Strings.ColorPalette_Emerald.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xA7,  G = 0xF3, B = 0xD0  }, ColorName = Strings.ColorPalette_Emerald.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xD1,  G = 0xFA, B = 0xE5  }, ColorName = Strings.ColorPalette_Emerald.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x0F,  G = 0x3D, B = 0x39  }, ColorName = Strings.ColorPalette_Teal.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x13,  G = 0x4E, B = 0x4A  }, ColorName = Strings.ColorPalette_Teal.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x11,  G = 0x5E, B = 0x59  }, ColorName = Strings.ColorPalette_Teal.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x0F,  G = 0x76, B = 0x6E  }, ColorName = Strings.ColorPalette_Teal.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x0D,  G = 0x94, B = 0x88  }, ColorName = Strings.ColorPalette_Teal.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x14,  G = 0xB8, B = 0xA6  }, ColorName = Strings.ColorPalette_Teal.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x2D,  G = 0xD4, B = 0xBF  }, ColorName = Strings.ColorPalette_Teal.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x5E,  G = 0xEA, B = 0xD4  }, ColorName = Strings.ColorPalette_Teal.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x99,  G = 0xF6, B = 0xE4  }, ColorName = Strings.ColorPalette_Teal.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xCC,  G = 0xFB, B = 0xF1  }, ColorName = Strings.ColorPalette_Teal.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x12,  G = 0x41, B = 0x53  }, ColorName = Strings.ColorPalette_Cyan.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x16,  G = 0x4E, B = 0x63  }, ColorName = Strings.ColorPalette_Cyan.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x15,  G = 0x5E, B = 0x75  }, ColorName = Strings.ColorPalette_Cyan.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x0E,  G = 0x74, B = 0x90  }, ColorName = Strings.ColorPalette_Cyan.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x08,  G = 0x91, B = 0xB2  }, ColorName = Strings.ColorPalette_Cyan.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x06,  G = 0xB6, B = 0xD4  }, ColorName = Strings.ColorPalette_Cyan.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x22,  G = 0xD3, B = 0xEE  }, ColorName = Strings.ColorPalette_Cyan.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x67,  G = 0xE8, B = 0xF9  }, ColorName = Strings.ColorPalette_Cyan.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xA5,  G = 0xF3, B = 0xFC  }, ColorName = Strings.ColorPalette_Cyan.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xCF,  G = 0xFA, B = 0xFE  }, ColorName = Strings.ColorPalette_Cyan.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x0A,  G = 0x3D, B = 0x5B  }, ColorName = Strings.ColorPalette_LightBlue.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x0C,  G = 0x4A, B = 0x6E  }, ColorName = Strings.ColorPalette_LightBlue.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x07,  G = 0x59, B = 0x85  }, ColorName = Strings.ColorPalette_LightBlue.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x03,  G = 0x69, B = 0xA1  }, ColorName = Strings.ColorPalette_LightBlue.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x02,  G = 0x84, B = 0xC7  }, ColorName = Strings.ColorPalette_LightBlue.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x0E,  G = 0xA5, B = 0xE9  }, ColorName = Strings.ColorPalette_LightBlue.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x38,  G = 0xBD, B = 0xF8  }, ColorName = Strings.ColorPalette_LightBlue.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x7D,  G = 0xD3, B = 0xFC  }, ColorName = Strings.ColorPalette_LightBlue.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xBA,  G = 0xE6, B = 0xFD  }, ColorName = Strings.ColorPalette_LightBlue.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xE0,  G = 0xF2, B = 0xFE  }, ColorName = Strings.ColorPalette_LightBlue.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x15,  G = 0x29, B = 0x60  }, ColorName = Strings.ColorPalette_Blue.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x1E,  G = 0x3A, B = 0x8A  }, ColorName = Strings.ColorPalette_Blue.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x1E,  G = 0x40, B = 0xAF  }, ColorName = Strings.ColorPalette_Blue.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x1D,  G = 0x4E, B = 0xD8  }, ColorName = Strings.ColorPalette_Blue.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x25,  G = 0x63, B = 0xEB  }, ColorName = Strings.ColorPalette_Blue.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x3B,  G = 0x82, B = 0xF6  }, ColorName = Strings.ColorPalette_Blue.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x60,  G = 0xA5, B = 0xFA  }, ColorName = Strings.ColorPalette_Blue.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x93,  G = 0xC5, B = 0xFD  }, ColorName = Strings.ColorPalette_Blue.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xBF,  G = 0xDB, B = 0xFE  }, ColorName = Strings.ColorPalette_Blue.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xDB,  G = 0xEA, B = 0xFE  }, ColorName = Strings.ColorPalette_Blue.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x22,  G = 0x20, B = 0x59  }, ColorName = Strings.ColorPalette_Indigo.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x31,  G = 0x2E, B = 0x81  }, ColorName = Strings.ColorPalette_Indigo.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x37,  G = 0x30, B = 0xA3  }, ColorName = Strings.ColorPalette_Indigo.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x43,  G = 0x38, B = 0xCA  }, ColorName = Strings.ColorPalette_Indigo.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x4F,  G = 0x46, B = 0xE5  }, ColorName = Strings.ColorPalette_Indigo.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x63,  G = 0x66, B = 0xF1  }, ColorName = Strings.ColorPalette_Indigo.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x81,  G = 0x8C, B = 0xF8  }, ColorName = Strings.ColorPalette_Indigo.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xA5,  G = 0xB4, B = 0xFC  }, ColorName = Strings.ColorPalette_Indigo.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xC7,  G = 0xD2, B = 0xFE  }, ColorName = Strings.ColorPalette_Indigo.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xE0,  G = 0xE7, B = 0xFF  }, ColorName = Strings.ColorPalette_Indigo.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x31,  G = 0x13, B = 0x61  }, ColorName = Strings.ColorPalette_Violet.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x4C,  G = 0x1D, B = 0x95  }, ColorName = Strings.ColorPalette_Violet.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x5B,  G = 0x21, B = 0xB6  }, ColorName = Strings.ColorPalette_Violet.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x6D,  G = 0x28, B = 0xD9  }, ColorName = Strings.ColorPalette_Violet.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x7C,  G = 0x3A, B = 0xED  }, ColorName = Strings.ColorPalette_Violet.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x8B,  G = 0x5C, B = 0xF6  }, ColorName = Strings.ColorPalette_Violet.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xA7,  G = 0x8B, B = 0xFA  }, ColorName = Strings.ColorPalette_Violet.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xC4,  G = 0xB5, B = 0xFD  }, ColorName = Strings.ColorPalette_Violet.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xDD,  G = 0xD6, B = 0xFE  }, ColorName = Strings.ColorPalette_Violet.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xED,  G = 0xE9, B = 0xFE  }, ColorName = Strings.ColorPalette_Violet.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x36,  G = 0x11, B = 0x54  }, ColorName = Strings.ColorPalette_Purple.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x58,  G = 0x1C, B = 0x87  }, ColorName = Strings.ColorPalette_Purple.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x6B,  G = 0x21, B = 0xA8  }, ColorName = Strings.ColorPalette_Purple.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x7E,  G = 0x22, B = 0xCE  }, ColorName = Strings.ColorPalette_Purple.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x93,  G = 0x33, B = 0xEA  }, ColorName = Strings.ColorPalette_Purple.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xA8,  G = 0x55, B = 0xF7  }, ColorName = Strings.ColorPalette_Purple.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xC0,  G = 0x84, B = 0xFC  }, ColorName = Strings.ColorPalette_Purple.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xD8,  G = 0xB4, B = 0xFE  }, ColorName = Strings.ColorPalette_Purple.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xE9,  G = 0xD5, B = 0xFF  }, ColorName = Strings.ColorPalette_Purple.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xF3,  G = 0xE8, B = 0xFF  }, ColorName = Strings.ColorPalette_Purple.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x46,  G = 0x10, B = 0x4A  }, ColorName = Strings.ColorPalette_Fuchsia.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x70,  G = 0x1A, B = 0x75  }, ColorName = Strings.ColorPalette_Fuchsia.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x86,  G = 0x19, B = 0x8F  }, ColorName = Strings.ColorPalette_Fuchsia.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xA2,  G = 0x1C, B = 0xAF  }, ColorName = Strings.ColorPalette_Fuchsia.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xC0,  G = 0x26, B = 0xD3  }, ColorName = Strings.ColorPalette_Fuchsia.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xD9,  G = 0x46, B = 0xEF  }, ColorName = Strings.ColorPalette_Fuchsia.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xE8,  G = 0x79, B = 0xF9  }, ColorName = Strings.ColorPalette_Fuchsia.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xF0,  G = 0xAB, B = 0xFC  }, ColorName = Strings.ColorPalette_Fuchsia.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xF5,  G = 0xD0, B = 0xFE  }, ColorName = Strings.ColorPalette_Fuchsia.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xFA,  G = 0xE8, B = 0xFF  }, ColorName = Strings.ColorPalette_Fuchsia.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x5E,  G = 0x11, B = 0x31  }, ColorName = Strings.ColorPalette_Pink.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x83,  G = 0x18, B = 0x43  }, ColorName = Strings.ColorPalette_Pink.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x9D,  G = 0x17, B = 0x4D  }, ColorName = Strings.ColorPalette_Pink.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xBE,  G = 0x18, B = 0x5D  }, ColorName = Strings.ColorPalette_Pink.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xDB,  G = 0x27, B = 0x77  }, ColorName = Strings.ColorPalette_Pink.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xEC,  G = 0x48, B = 0x99  }, ColorName = Strings.ColorPalette_Pink.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xF4,  G = 0x72, B = 0xB6  }, ColorName = Strings.ColorPalette_Pink.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xF9,  G = 0xA8, B = 0xD4  }, ColorName = Strings.ColorPalette_Pink.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xFB,  G = 0xCF, B = 0xE8  }, ColorName = Strings.ColorPalette_Pink.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xFC,  G = 0xE7, B = 0xF3  }, ColorName = Strings.ColorPalette_Pink.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x55,  G = 0x0B, B = 0x22  }, ColorName = Strings.ColorPalette_Rose.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x88,  G = 0x13, B = 0x37  }, ColorName = Strings.ColorPalette_Rose.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x9F,  G = 0x12, B = 0x39  }, ColorName = Strings.ColorPalette_Rose.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xBE,  G = 0x12, B = 0x3C  }, ColorName = Strings.ColorPalette_Rose.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xE1,  G = 0x1D, B = 0x48  }, ColorName = Strings.ColorPalette_Rose.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xF4,  G = 0x3F, B = 0x5E  }, ColorName = Strings.ColorPalette_Rose.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xFB,  G = 0x71, B = 0x85  }, ColorName = Strings.ColorPalette_Rose.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xFD,  G = 0xA4, B = 0xAF  }, ColorName = Strings.ColorPalette_Rose.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xFE,  G = 0xCD, B = 0xD3  }, ColorName = Strings.ColorPalette_Rose.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xFF,  G = 0xE4, B = 0xE6  }, ColorName = Strings.ColorPalette_Rose.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x09,  G = 0x0E, B = 0x1A  }, ColorName = Strings.ColorPalette_BlueGray.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x0F,  G = 0x17, B = 0x2A  }, ColorName = Strings.ColorPalette_BlueGray.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x1E,  G = 0x29, B = 0x3B  }, ColorName = Strings.ColorPalette_BlueGray.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x33,  G = 0x41, B = 0x55  }, ColorName = Strings.ColorPalette_BlueGray.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x47,  G = 0x55, B = 0x69  }, ColorName = Strings.ColorPalette_BlueGray.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x64,  G = 0x74, B = 0x8B  }, ColorName = Strings.ColorPalette_BlueGray.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x94,  G = 0xA3, B = 0xB8  }, ColorName = Strings.ColorPalette_BlueGray.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xCB,  G = 0xD5, B = 0xE1  }, ColorName = Strings.ColorPalette_BlueGray.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xE2,  G = 0xE8, B = 0xF0  }, ColorName = Strings.ColorPalette_BlueGray.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xF1,  G = 0xF5, B = 0xF9  }, ColorName = Strings.ColorPalette_BlueGray.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x00,  G = 0x00, B = 0x00  }, ColorName = Strings.ColorPalette_Gray.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x17,  G = 0x17, B = 0x17  }, ColorName = Strings.ColorPalette_Gray.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x26,  G = 0x26, B = 0x26  }, ColorName = Strings.ColorPalette_Gray.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x40,  G = 0x40, B = 0x40  }, ColorName = Strings.ColorPalette_Gray.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x52,  G = 0x52, B = 0x52  }, ColorName = Strings.ColorPalette_Gray.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0x73,  G = 0x73, B = 0x73  }, ColorName = Strings.ColorPalette_Gray.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xA3,  G = 0xA3, B = 0xA3  }, ColorName = Strings.ColorPalette_Gray.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xD4,  G = 0xD4, B = 0xD4  }, ColorName = Strings.ColorPalette_Gray.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xE5,  G = 0xE5, B = 0xE5  }, ColorName = Strings.ColorPalette_Gray.GetLocalized() },
        new ColorPaletteItem { Color = new() { A = 0xFF, R = 0xFF,  G = 0xFF, B = 0xFF }, ColorName = Strings.ColorPalette_Gray.GetLocalized() },
        new ColorPaletteItem { Color = ColorHelper.GetColorFromHex("#00000000"), ColorName = Strings.ColorPalette_Transparent.GetLocalized()}
    };

    public ColorPalette()
    {
        DefaultStyleKey = typeof(ColorPalette);
        if (Colors == null)
        {
            Colors = new ObservableCollection<ColorPaletteItem>();
        }
    }
    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        ItemClick -= OnItemClick;
        ItemClick += OnItemClick;

        SelectionChanged -= OnColorPaletteSelectionChanged;
        SelectionChanged += OnColorPaletteSelectionChanged;

        UpdateItemsSource();
        UpdateSelectedColor();
    }

    private void OnColorPaletteSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (SelectedItem is ColorPaletteItem item && item != null)
        {
            ColorChanged?.Invoke(this, new ColorPaletteColorChangedEventArgs(item.Color, item.ColorName, item));
            if (!SelectedColor.Equals(item.Color))
            {
                SelectedColor = item.Color;
            }
        }
    }

    private void UpdateShowHexCode()
    {
        foreach (ColorPaletteItem item in Items)
        {
            item.ShowHexCode = ShowHexCode;
        }
    }
    private void UpdateShowColorName()
    {
        foreach (ColorPaletteItem item in Items)
        {
            item.ShowColorName = ShowColorName;
        }
    }

    private void UpdateToolTip()
    {
        foreach (ColorPaletteItem item in Items)
        {
            item.ShowToolTip = ShowToolTip;
        }
    }

    private void UpdateItemsSource()
    {
        switch (ColorSet)
        {
            case ColorSetType.Custom:
                ItemsSource = Colors;
                internalColors = Colors;
                break;
            case ColorSetType.Basic:
                ItemsSource = BasicColors;
                internalColors = BasicColors;
                break;
            case ColorSetType.Extended:
                ItemsSource = ExtendedColors;
                internalColors = ExtendedColors;
                break;
            case ColorSetType.Shades:
                ItemsSource = ShadeColors;
                internalColors = ShadeColors;
                break;
        }

        UpdateItemTemplateAndSize();
        UpdateInternalColors();
        UpdateShowColorName();
        UpdateShowHexCode();
        UpdateToolTip();
    }

    private void UpdateInternalColors()
    {
        foreach (ColorPaletteItem item in Items)
        {
            switch (ColorSet)
            {
                case ColorSetType.Custom:
                    item.InternalColors = Colors;
                    break;
                case ColorSetType.Basic:
                    item.InternalColors = BasicColors;
                    break;
                case ColorSetType.Extended:
                    item.InternalColors = ExtendedColors;
                    break;
                case ColorSetType.Shades:
                    item.InternalColors = ShadeColors;
                    break;
            }
        }
    }
    private void OnItemClick(object sender, ItemClickEventArgs e)
    {
        if (IsCopyColorCodeOnClickEnabled)
        {
            // ItemClick is raised before SelectedItem is updated, so use the clicked item.
            if (e.ClickedItem is ColorPaletteItem color)
            {
                try
                {
                    var dataPackage = new DataPackage();
                    dataPackage.SetText(color.Color.ToString());
                    Clipboard.SetContent(dataPackage);
                    Clipboard.Flush();
                }
                catch (Exception)
                {
                    // Clipboard can be locked by another process.
                }
            }
        }
    }

    protected override void PrepareContainerForItemOverride(DependencyObject element, object item)
    {
        base.PrepareContainerForItemOverride(element, item);
        if (element is GridViewItem gridViewItem && item is ColorPaletteItem colorPaletteItem)
        {
            gridViewItem.IsEnabled = colorPaletteItem.IsEnabled;
            gridViewItem.MinHeight = 0;
            gridViewItem.MinWidth = 0;

            // Items added after the palette was set up haven't received the palette settings yet.
            ApplyItemSettings(colorPaletteItem);
        }
    }

    private void ApplyItemSettings(ColorPaletteItem item)
    {
        bool isTab = ItemShape == ColorItemShape.Tab;

        item.InternalColors = ColorSet switch
        {
            ColorSetType.Custom => Colors,
            ColorSetType.Basic => BasicColors,
            ColorSetType.Extended => ExtendedColors,
            ColorSetType.Shades => ShadeColors,
            _ => item.InternalColors
        };
        item.MinHeight = isTab ? 100 : 0;
        item.MinWidth = isTab ? 120 : 0;
        item.Width = ItemWidth;
        item.Height = ItemHeight;
        item.ItemShape = ItemShape;
        item.ShowHexCode = ShowHexCode;
        item.ShowColorName = ShowColorName;
        item.ShowToolTip = ShowToolTip;
    }

    private void UpdateItemTemplateAndSize()
    {
        var width = ItemWidth;
        var height = ItemHeight;
        var minHeight = 0.0;
        var minWidth = 0.0;
        if (ItemShape == ColorItemShape.Tab)
        {
            minHeight = 100;
            minWidth = 120;
        }
        else
        {
            minHeight = 0;
            minWidth = 0;
        }
        foreach (ColorPaletteItem item in Items)
        {
            item.MinHeight = minHeight;
            item.MinWidth = minWidth;
            item.Width = width;
            item.Height = height;
            item.ItemShape = ItemShape;
        }
    }
    private void UpdateSelectedColor()
    {
        if (internalColors == null)
            return;

        // Don't jump to another item that happens to share the same color.
        if (SelectedItem is ColorPaletteItem current && current.Color.Equals(SelectedColor))
            return;

        var foundItem = internalColors.FirstOrDefault(c => c.Color.Equals(SelectedColor));
        if (foundItem != null && !object.Equals(SelectedItem, foundItem))
        {
            SelectedItem = foundItem;
        }
    }
}
