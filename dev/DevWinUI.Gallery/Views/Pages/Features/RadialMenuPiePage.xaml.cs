using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;

namespace DevWinUIGallery.Views;

public sealed partial class RadialMenuPiePage : Page
{
    private const string IconFont = "Segoe Fluent Icons, Segoe MDL2 Assets";

    public RadialMenuPiePage()
    {
        InitializeComponent();

        BuildPlayground();
        BuildDisc();
        BuildGallery();
        BuildOffice();
        BuildRing();
        BuildThemes();
        BuildGameWheel();
        BuildTools();
        BuildSystems();
        BuildBrowse();

        Menu.ItemInvoked += Report;
        DiscMenu.ItemInvoked += Report;
        GalleryMenu.ItemInvoked += Report;
        OfficeMenu.ItemInvoked += Report;
        RingMenu.ItemInvoked += Report;
        ThemeMenuA.ItemInvoked += Report;
        ThemeMenuB.ItemInvoked += Report;
        ThemeMenuC.ItemInvoked += Report;
        GameMenu.ItemInvoked += Report;
        ToolMenu.ItemInvoked += Report;
        SystemsMenu.ItemInvoked += Report;
        BrowseMenu.ItemInvoked += Report;
        ToolMenu.SelectionChanged += Select;
        SystemsMenu.SelectionChanged += Select;
        BrowseMenu.SelectionChanged += Select;
        DiscMenu.CenterInvoked += (s, e) => StatusText.Text = "Center button clicked";
        Menu.Opened += (s, e) => StatusText.Text = "Opened";
        Menu.Closed += (s, e) => StatusText.Text = "Closed";
    }

    private static SolidColorBrush B(uint argb)
    {
        return new SolidColorBrush(Microsoft.UI.ColorHelper.FromArgb((byte)(argb >> 24), (byte)(argb >> 16), (byte)(argb >> 8), (byte)argb));
    }

    private static Brush ThemeBrush(string key)
    {
        return (Brush)Application.Current.Resources[key];
    }

    private void Select(object? sender, RadialMenuItem item)
    {
        StatusText.Text = "Selected: " + item.Label;
    }

    private void Report(object? sender, RadialMenuItem item)
    {
        StatusText.Text = "Invoked: " + item.Label;
    }

    private void OpenButton_Click(object sender, RoutedEventArgs e)
    {
        Menu.IsOpen = true;
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Menu.Close();
    }

    private void GameToggle_Click(object sender, RoutedEventArgs e)
    {
        if (GameMenu.IsOpen)
        {
            GameMenu.Close();
        }
        else
        {
            GameMenu.IsOpen = true;
        }
    }

    private void ControlExample_ResetRequested(object? sender, EventArgs e)
    {
        Menu.Close();

        Menu.InnerRadius = 40;
        Menu.OuterRadius = 130;
        Menu.SliceSpacing = 2;
        Menu.StartAngle = -90;
        Menu.SweepAngle = 360;

        Menu.ShowLabels = false;
        StrokeSwitch.IsOn = false;
        BackdropSwitch.IsOn = false;
        Menu.IsAnimationEnabled = true;

        Menu.NodeSize = 44;
        Menu.SelectOnInvoke = false;
        Menu.CollapseOnInvoke = false;

        StatusText.Text = "Open the menu, then click, hover or use the arrow keys.";
    }

    private void BuildPlayground()
    {
        Menu.Items.Add(new RadialMenuItem { Label = "Copy", Glyph = "" });
        Menu.Items.Add(new RadialMenuItem { Label = "Paste", Glyph = "" });
        Menu.Items.Add(new RadialMenuItem { Label = "Cut", Glyph = "" });
        Menu.Items.Add(new RadialMenuItem
        {
            Label = "Edit",
            Glyph = "",
            Children =
            {
                new RadialMenuItem { Label = "Undo", Glyph = "" },
                new RadialMenuItem { Label = "Redo", Glyph = "" },
                new RadialMenuItem
                {
                    Label = "Select",
                    Glyph = "",
                    Children =
                    {
                        new RadialMenuItem { Label = "Word", Glyph = "" },
                        new RadialMenuItem { Label = "Line", Glyph = "" },
                        new RadialMenuItem { Label = "All", Glyph = "" }
                    }
                },
                new RadialMenuItem { Label = "Find", Glyph = "" }
            }
        });
        Menu.Items.Add(new RadialMenuItem { Label = "Favorite", Glyph = "", IsCheckable = true, IsChecked = true });
        Menu.Items.Add(new RadialMenuItem { Label = "Photos", Glyph = "" });
        Menu.Items.Add(new RadialMenuItem { Label = "Share", Glyph = "", IsEnabled = false });
        Menu.Items.Add(new RadialMenuItem { Label = "Delete", Glyph = "", Fill = ThemeBrush("SystemFillColorCriticalBrush") });
    }

    private void BuildDisc()
    {
        var gold = B(0xFFF5B301);
        var red = B(0xFFE5484D);
        var navy = B(0xFF1E40AF);
        var purple = B(0xFF7C3AED);

        DiscMenu.Items.Add(new RadialMenuItem { Label = "Favorites", Glyph = "", GlyphForeground = gold });
        DiscMenu.Items.Add(new RadialMenuItem
        {
            Label = "Mail",
            Glyph = "",
            GlyphForeground = red,
            Children =
            {
                new RadialMenuItem { Label = "Inbox", Glyph = "", GlyphForeground = red },
                new RadialMenuItem { Label = "Compose", Glyph = "", GlyphForeground = red },
                new RadialMenuItem { Label = "Sent", Glyph = "", GlyphForeground = red },
                new RadialMenuItem { Label = "Delete", Glyph = "", GlyphForeground = red }
            }
        });
        DiscMenu.Items.Add(new RadialMenuItem
        {
            Label = "Settings",
            Glyph = "",
            GlyphForeground = navy,
            Children =
            {
                new RadialMenuItem { Label = "Wi-Fi", Glyph = "", GlyphForeground = navy },
                new RadialMenuItem { Label = "Bluetooth", Glyph = "", GlyphForeground = navy },
                new RadialMenuItem { Label = "Display", Glyph = "", GlyphForeground = navy },
                new RadialMenuItem { Label = "Sound", Glyph = "", GlyphForeground = navy }
            }
        });
        DiscMenu.Items.Add(new RadialMenuItem { Label = "Videos", Glyph = "", GlyphForeground = B(0xFFA78BFA), IsEnabled = false });
        DiscMenu.Items.Add(new RadialMenuItem
        {
            Label = "Camera",
            Glyph = "",
            GlyphForeground = purple,
            Children =
            {
                new RadialMenuItem { Label = "Photo", Glyph = "", GlyphForeground = purple },
                new RadialMenuItem { Label = "Video", Glyph = "", GlyphForeground = purple },
                new RadialMenuItem { Label = "Timer", Glyph = "", GlyphForeground = purple }
            }
        });
        DiscMenu.Items.Add(new RadialMenuItem { Label = "Upload", Glyph = "", GlyphForeground = B(0xFF38BDF8) });
        DiscMenu.Items.Add(new RadialMenuItem { Label = "File", Glyph = "", GlyphForeground = B(0xFF84CC16) });
        DiscMenu.Items.Add(new RadialMenuItem { Label = "Account", Glyph = "", GlyphForeground = B(0xFF22C55E) });

        var blue = B(0xFF2F6BFF);
        var gray = B(0xFFE5E7EB);

        DiscMenu.OuterItems.Add(new RadialMenuItem { Glyph = "", Fill = blue, Weight = 46 });
        DiscMenu.OuterItems.Add(new RadialMenuItem { Glyph = "", Fill = blue, Weight = 40 });
        DiscMenu.OuterItems.Add(new RadialMenuItem { Glyph = "", Fill = blue, Weight = 50 });
        DiscMenu.OuterItems.Add(new RadialMenuItem { IsSpacer = true, Fill = gray, Weight = 40 });
        DiscMenu.OuterItems.Add(new RadialMenuItem { Glyph = "", Fill = blue, Weight = 47 });
        DiscMenu.OuterItems.Add(new RadialMenuItem { Glyph = "", Fill = blue, Weight = 44 });
        DiscMenu.OuterItems.Add(new RadialMenuItem { IsSpacer = true, Fill = gray, Weight = 93 });
    }

    private void BuildGallery()
    {
        var menu2 = new RadialMenuItem
        {
            Label = "Menu 2",
            Children =
            {
                new RadialMenuItem { ImageSource = RadialMenuSampleIcons.ClipboardPicture("#E8B07A", "#7A3E1D"), Fill = B(0xFF3A3B40) },
                new RadialMenuItem { ImageSource = RadialMenuSampleIcons.ClipboardPicture("#F4C95D", "#C2412D") },
                new RadialMenuItem { Label = "Logo1", ImageSource = RadialMenuSampleIcons.Ring("#4C8DFF") },
                new RadialMenuItem { Label = "Logo4", ImageSource = RadialMenuSampleIcons.Ring("#8B5CF6") },
                new RadialMenuItem { Label = "Untitled", ImageSource = RadialMenuSampleIcons.Bolt("#FFFFFF") },
                new RadialMenuItem { Label = "Report", ImageSource = RadialMenuSampleIcons.Pdf() }
            }
        };

        var menu1 = new RadialMenuItem
        {
            Label = "Menu 1",
            Children =
            {
                new RadialMenuItem { Label = "Paste Email", Glyph = "" },
                new RadialMenuItem { Label = "Midjourney Owl", ImageSource = RadialMenuSampleIcons.Picture("#FF9DB8", "#6EA8FF") },
                new RadialMenuItem { Label = "Sea bottle", ImageSource = RadialMenuSampleIcons.Picture("#7FE3FF", "#1F7FBF") },
                menu2
            }
        };

        GalleryMenu.Items.Add(new RadialMenuItem { Label = "Desktop", ImageSource = RadialMenuSampleIcons.Folder("#22A7E0") });
        GalleryMenu.Items.Add(menu1);
        GalleryMenu.Items.Add(new RadialMenuItem { Label = "Downloads", ImageSource = RadialMenuSampleIcons.DownloadFolder() });
        GalleryMenu.Items.Add(new RadialMenuItem { Label = "Music", ImageSource = RadialMenuSampleIcons.MusicFolder() });
        GalleryMenu.Items.Add(new RadialMenuItem { Label = "Videos", ImageSource = RadialMenuSampleIcons.Video() });
        GalleryMenu.Items.Add(new RadialMenuItem { Label = "My Macro", ImageSource = RadialMenuSampleIcons.Bolt("#FFC400") });
        GalleryMenu.Items.Add(new RadialMenuItem { Label = "Games", ImageSource = RadialMenuSampleIcons.Folder("#FFC83D") });
        GalleryMenu.Items.Add(new RadialMenuItem { Label = "Notes", ImageSource = RadialMenuSampleIcons.Folder("#FFC83D") });
        GalleryMenu.Items.Add(new RadialMenuItem
        {
            Label = "Projects",
            Children =
            {
                new RadialMenuItem { Label = "Alpha", Glyph = "" },
                new RadialMenuItem { Label = "Beta", Glyph = "" }
            }
        });

        GalleryMenu.CenterContent = CreateCenterTools();
        GalleryMenu.Opened += (s, e) => GalleryMenu.Expand(menu1, menu2);
    }

    private Canvas CreateCenterTools()
    {
        var foreground = B(0xFFFFFFFF);
        var canvas = new Canvas { Width = 60, Height = 60 };

        AddTool(canvas, "", foreground, B(0xFF2ECC71), 2, 20, true);
        AddTool(canvas, "", foreground, B(0xFFE74C3C), 38, 20, true);
        AddTool(canvas, "", B(0xFFF1C40F), null, 21, 2, false);
        AddTool(canvas, "", B(0xFF9CA3AF), null, 21, 38, false);

        return canvas;
    }

    private static void AddTool(Canvas canvas, string glyph, Brush glyphBrush, Brush? fillBrush, double x, double y, bool filled)
    {
        var text = new TextBlock
        {
            Text = glyph,
            FontFamily = new FontFamily(IconFont),
            FontSize = filled ? 11 : 17,
            Foreground = glyphBrush,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        UIElement element = text;

        if (filled)
        {
            var host = new Grid { Width = 20, Height = 20 };
            host.Children.Add(new Ellipse { Fill = fillBrush });
            host.Children.Add(text);
            element = host;
        }

        Canvas.SetLeft(element, x);
        Canvas.SetTop(element, y);
        canvas.Children.Add(element);
    }

    private List<RadialMenuItem> CreateTextItems()
    {
        return
        [
            new RadialMenuItem
            {
                Label = "Font",
                Glyph = "",
                Children =
                {
                    new RadialMenuItem { Label = "Bold", Glyph = "" },
                    new RadialMenuItem { Label = "Italic", Glyph = "" },
                    new RadialMenuItem { Label = "Underline", Glyph = "" }
                }
            },
            new RadialMenuItem
            {
                Label = "Edit",
                Glyph = "",
                Children =
                {
                    new RadialMenuItem { Label = "Cut", Glyph = "" },
                    new RadialMenuItem { Label = "Copy", Glyph = "" },
                    new RadialMenuItem { Label = "Paste", Glyph = "" }
                }
            },
            new RadialMenuItem
            {
                Label = "List",
                Glyph = "",
                Children =
                {
                    new RadialMenuItem { Label = "Bullets", Glyph = "" },
                    new RadialMenuItem { Label = "Checklist", Glyph = "" }
                }
            },
            new RadialMenuItem
            {
                Label = "Undo",
                Glyph = "",
                Fill = B(0xFFFFE4E1),
                RimFill = B(0xFFF4B0AA),
                Foreground = B(0xFFB42318)
            },
            new RadialMenuItem
            {
                Label = "Size",
                Glyph = "",
                Children =
                {
                    new RadialMenuItem { Label = "Larger", Glyph = "" },
                    new RadialMenuItem { Label = "Smaller", Glyph = "" }
                }
            },
            new RadialMenuItem
            {
                Label = "Color",
                Glyph = "",
                IsChecked = true,
                Children =
                {
                    new RadialMenuItem { Label = "Red", Fill = B(0xFFE53935) },
                    new RadialMenuItem { Label = "Blue", Fill = B(0xFF1E88E5) },
                    new RadialMenuItem { Label = "Green", Fill = B(0xFF43A047) },
                    new RadialMenuItem { Label = "Black", Fill = B(0xFF212121) }
                }
            }
        ];
    }

    private void BuildOffice()
    {
        foreach (var item in CreateTextItems())
        {
            OfficeMenu.Items.Add(item);
        }
    }

    private void BuildThemes()
    {
        foreach (var menu in new[] { ThemeMenuA, ThemeMenuB, ThemeMenuC })
        {
            foreach (var item in CreateTextItems())
            {
                menu.Items.Add(item);
            }
        }
    }

    private void BuildRing()
    {
        string[] glyphs =
        [
            "", "", "", "", "", "", "",
            "", "", "", "", "", "", ""
        ];

        string[] labels =
        [
            "Code", "Text", "Draw", "Sound", "Web", "Calendar", "Search",
            "Camera", "Files", "Mail", "People", "Favorites", "Settings", "List"
        ];

        for (var i = 0; i < glyphs.Length; i++)
        {
            RingMenu.Items.Add(new RadialMenuItem { Label = labels[i], Glyph = glyphs[i], IsChecked = i == 0 });
        }

        AddChildren(RingMenu.Items[0], ("Run", ""), ("Stop", ""), ("Settings", ""));
        AddChildren(RingMenu.Items[1], ("Font", ""), ("Color", ""), ("Size", ""));
        AddChildren(RingMenu.Items[3], ("Mute", ""), ("Volume", ""), ("Settings", ""));
    }

    private static void AddChildren(RadialMenuItem parent, params (string Label, string Glyph)[] children)
    {
        foreach (var (label, glyph) in children)
        {
            parent.Children.Add(new RadialMenuItem { Label = label, Glyph = glyph });
        }
    }

    private void BuildTools()
    {
        ToolMenu.Items.Add(new RadialMenuItem { Label = "Move Tool", Glyph = "", Shortcut = "V" });
        ToolMenu.Items.Add(new RadialMenuItem
        {
            Label = "Pen Tool",
            Glyph = "",
            Shortcut = "P",
            Children =
            {
                new RadialMenuItem { Label = "Pen", Glyph = "", Shortcut = "P" },
                new RadialMenuItem { Label = "Pencil", Glyph = "", Shortcut = "N" },
                new RadialMenuItem { Label = "Brush", Glyph = "", Shortcut = "B" }
            }
        });
        ToolMenu.Items.Add(new RadialMenuItem
        {
            Label = "Text",
            Glyph = "",
            Shortcut = "T",
            Children =
            {
                new RadialMenuItem { Label = "Text", Glyph = "", Shortcut = "T" },
                new RadialMenuItem { Label = "Vertical Text", Glyph = "", Shortcut = "Y" }
            }
        });
        ToolMenu.Items.Add(new RadialMenuItem
        {
            Label = "Actions",
            Glyph = "",
            Children =
            {
                new RadialMenuItem { Label = "Undo", Glyph = "", Shortcut = "Z" },
                new RadialMenuItem { Label = "Redo", Glyph = "", Shortcut = "Y" },
                new RadialMenuItem { Label = "Duplicate", Glyph = "", Shortcut = "D" }
            }
        });
        ToolMenu.Items.Add(new RadialMenuItem
        {
            Label = "More",
            Shortcut = "•••",
            ShowNode = false,
            Children =
            {
                new RadialMenuItem { Label = "Hand", Glyph = "", Shortcut = "H" },
                new RadialMenuItem { Label = "Zoom", Glyph = "", Shortcut = "Z" },
                new RadialMenuItem { Label = "Eraser", Glyph = "", Shortcut = "E" }
            }
        });
        ToolMenu.Items.Add(new RadialMenuItem { Label = "Comment", Glyph = "", Shortcut = "C" });
        ToolMenu.Items.Add(new RadialMenuItem
        {
            Label = "Objects",
            Glyph = "",
            Shortcut = "O",
            Children =
            {
                new RadialMenuItem { Label = "Rectangle", Glyph = "", Shortcut = "R" },
                new RadialMenuItem { Label = "Ellipse", Glyph = "", Shortcut = "E" },
                new RadialMenuItem { Label = "Line", Glyph = "", Shortcut = "L" }
            }
        });
        ToolMenu.Items.Add(new RadialMenuItem
        {
            Label = "Frame",
            Glyph = "",
            Shortcut = "F",
            Children =
            {
                new RadialMenuItem { Label = "Frame", Glyph = "", Shortcut = "F" },
                new RadialMenuItem { Label = "Slice", Glyph = "", Shortcut = "S" }
            }
        });
    }

    private void BuildSystems()
    {
        string[] codes = ["NAV", "SHD", "WPN", "COM", "ENG", "SNS"];
        string[] info =
        [
            "plotting course", "shields at full strength", "weapons on standby",
            "channel open", "engine output nominal", "scanning sector"
        ];

        for (var i = 0; i < codes.Length; i++)
        {
            SystemsMenu.Items.Add(new RadialMenuItem { Label = codes[i], Description = info[i] });
        }

        AddDescribed(SystemsMenu.Items[0], ("PLOT", "plot new course"), ("AUTO", "engage autopilot"), ("HOLD", "hold position"));
        AddDescribed(SystemsMenu.Items[1], ("RAISE", "raise shields"), ("LOWER", "lower shields"), ("PHASE", "rotate shield phase"));
        AddDescribed(SystemsMenu.Items[2], ("ARM", "arm weapons"), ("FIRE", "fire at target"), ("SAFE", "disarm weapons"));
        AddDescribed(SystemsMenu.Items[3], ("HAIL", "hail nearest ship"), ("OPEN", "open channel"), ("MUTE", "silence channel"));
        AddDescribed(SystemsMenu.Items[4], ("BOOST", "boost engine output"), ("IDLE", "reduce to idle"), ("DIAG", "run diagnostics"));
        AddDescribed(SystemsMenu.Items[5], ("SCAN", "scan this sector"), ("LONG", "long range sweep"), ("PASS", "passive listening"));
    }

    private static void AddDescribed(RadialMenuItem parent, params (string Label, string Description)[] children)
    {
        foreach (var (label, description) in children)
        {
            parent.Children.Add(new RadialMenuItem { Label = label, Description = description });
        }
    }

    private void BuildBrowse()
    {
        string[] labels = ["Home", "Series", "Films", "Live", "Sports", "Kids", "Music", "My list"];

        foreach (var label in labels)
        {
            BrowseMenu.Items.Add(new RadialMenuItem { Label = label });
        }

        AddLabels(BrowseMenu.Items[1], "Drama", "Comedy", "Crime", "Anime");
        AddLabels(BrowseMenu.Items[2], "New", "Popular", "Classics");
        AddLabels(BrowseMenu.Items[3], "News", "Events", "Channels");
        AddLabels(BrowseMenu.Items[4], "Soccer", "Basketball", "Tennis");
        AddLabels(BrowseMenu.Items[5], "Cartoons", "Learning", "Stories");
        AddLabels(BrowseMenu.Items[6], "Pop", "Rock", "Jazz", "Classical");
    }

    private void BuildGameWheel()
    {
        string[] labels = ["Help", "Spawn", "Home", "Set Home", "Say Hello", "Ping Action", "Left Swing", "Ice Staff"];

        foreach (var label in labels)
        {
            GameMenu.Items.Add(new RadialMenuItem { Label = label });
        }

        AddLabels(GameMenu.Items[0], "Commands", "Tutorial", "Report Bug");
        AddLabels(GameMenu.Items[1], "Zombie", "Skeleton", "Creeper", "Pig");
        AddLabels(GameMenu.Items[7], "Cast", "Aim", "Reload");

        GameMenu.ItemInvoked += (s, item) => GameMenu.CenterText = "Current: " + item.Label;
        GameMenu.Opened += (s, e) => GameToggle.Content = "CLOSE";
        GameMenu.Closed += (s, e) => GameToggle.Content = "OPEN";
    }

    private static void AddLabels(RadialMenuItem parent, params string[] labels)
    {
        foreach (var label in labels)
        {
            parent.Children.Add(new RadialMenuItem { Label = label });
        }
    }
}
