using System;
using DevWinUI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace DevWinUIGallery.Common;

internal static partial class SankeySamples
{
    public static readonly string[] Names =
    {
        "Monthly budget", "User journey", "Marketing funnel", "Job applications",
        "Course paths", "Energy use", "Sales breakdown", "Migration with legend", "Headquarters to project",
    };

    private const uint Blue = 0x4E79A7, Orange = 0xF28E2B, Red = 0xE15759, Teal = 0x76B7B2, Green = 0x59A14F,
        Yellow = 0xEDC948, Purple = 0xB07AA1, Pink = 0xFF9DA7, Brown = 0x9C755F, Gray = 0xBAB0AC;

    public static void Reset(SankeyDiagram d)
    {
        DependencyProperty[] properties =
        {
            SankeyDiagram.NodeWidthProperty, SankeyDiagram.NodePaddingProperty, SankeyDiagram.LinkOpacityProperty,
            SankeyDiagram.ShowValuesProperty, SankeyDiagram.OptimizeNodeOrderProperty,
            SankeyDiagram.HideOverlappingLabelsProperty, SankeyDiagram.ValueFormatProperty,
            SankeyDiagram.PaletteProperty, SankeyDiagram.LabelFontSizeProperty, SankeyDiagram.LinkColorModeProperty,
            SankeyDiagram.LinkCurvatureProperty, SankeyDiagram.LinkGapProperty, SankeyDiagram.ShowLinkLabelsProperty,
            SankeyDiagram.LinkLabelFormatProperty, SankeyDiagram.LinkLabelPositionProperty,
            SankeyDiagram.ColumnAlignmentProperty, SankeyDiagram.NodeArrangementProperty,
            SankeyDiagram.NodeShapeProperty, SankeyDiagram.NodeCornerRadiusProperty,
            SankeyDiagram.NodeStrokeProperty, SankeyDiagram.NodeStrokeThicknessProperty,
            SankeyDiagram.ShowEmptyNodesProperty, SankeyDiagram.ShowValuesInNodesProperty,
            SankeyDiagram.ShowLabelsProperty, SankeyDiagram.LabelPlacementProperty,
            SankeyDiagram.LabelFormatProperty, SankeyDiagram.LabelForegroundProperty,
            SankeyDiagram.LabelBackgroundProperty, SankeyDiagram.LabelFontWeightProperty,
            SankeyDiagram.TitleProperty, SankeyDiagram.ShowLegendProperty, SankeyDiagram.PalettePresetProperty,
        };

        foreach (var property in properties)
        {
            d.ClearValue(property);
        }

        d.ResetLayout();
        d.ClearSelection();
        d.Links.Clear();
        d.Nodes.Clear();
    }

    public static void Load(SankeyDiagram d, int index)
    {
        switch (index)
        {
            case 0: Budget(d); break;
            case 1: UserJourney(d); break;
            case 2: Funnel(d); break;
            case 3: Jobs(d); break;
            case 4: Courses(d); break;
            case 5: Energy(d); break;
            case 6: Sales(d); break;
            case 7: Migration(d); break;
            case 8: Headquarters(d); break;
        }
    }

    private static Brush ThemeBrush(string key)
    {
        return (Brush)Application.Current.Resources[key];
    }

    private static Color Rgb(uint value)
        => Color.FromArgb(255, (byte)(value >> 16), (byte)(value >> 8), (byte)value);

    private static void Node(SankeyDiagram d, string id, uint? color = null, string? label = null,
        int? column = null, string? group = null, SankeyLabelPlacement? placement = null)
    {
        var node = new SankeyNode
        {
            Id = id,
            Label = label,
            Column = column,
            Group = group,
            LabelPlacement = placement,
        };
        if (color is { } value) node.Color = Rgb(value);
        d.Nodes.Add(node);
    }

    private static void Link(SankeyDiagram d, string source, string target, double value, uint? color = null)
    {
        var link = new SankeyLink(source, target, value);
        if (color is { } rgb) link.Color = Rgb(rgb);
        d.Links.Add(link);
    }

    private static void Budget(SankeyDiagram d)
    {
        string[] nodes =
        {
            "salary|Salary", "freelance|Freelance", "invest|Investments",
            "income|Income",
            "housing|Housing", "food|Food", "savings|Savings", "transport|Transport", "other|Other",
            "rent|Rent", "utilities|Utilities", "groceries|Groceries", "dining|Dining out",
            "emergency|Emergency fund", "retirement|Retirement", "travel|Travel",
        };
        foreach (var entry in nodes)
        {
            var parts = entry.Split('|');
            Node(d, parts[0], label: parts[1]);
        }

        Link(d, "salary", "income", 5000);
        Link(d, "freelance", "income", 1200);
        Link(d, "invest", "income", 300);

        Link(d, "income", "housing", 2200);
        Link(d, "income", "food", 900);
        Link(d, "income", "savings", 1800);
        Link(d, "income", "transport", 500);
        Link(d, "income", "other", 1100);

        Link(d, "housing", "rent", 1800);
        Link(d, "housing", "utilities", 400);
        Link(d, "food", "groceries", 650);
        Link(d, "food", "dining", 250);
        Link(d, "savings", "emergency", 600);
        Link(d, "savings", "retirement", 900);
        Link(d, "savings", "travel", 300);

        d.NodeWidth = 16;
        d.NodePadding = 14;
        d.ValueFormat = "N0";
    }

    private static void UserJourney(SankeyDiagram d)
    {
        string[] pages = { "Home", "Cart", "Category", "Brand", "Product", "Register", "History", "Purchase" };
        uint[] colors = { Red, Orange, Teal, Brown, Purple, Pink, Green, Blue };
        const int steps = 5;
        var random = new Random(11);

        for (int step = 0; step < steps; step++)
        {
            for (int p = 0; p < pages.Length; p++)
            {
                Node(d, $"{step}-{p}", colors[p], pages[p], step, pages[p]);
            }
        }

        for (int step = 0; step < steps - 1; step++)
        {
            for (int from = 0; from < pages.Length; from++)
            {
                for (int n = 0; n < 3; n++)
                {
                    int to = random.Next(pages.Length);
                    Link(d, $"{step}-{from}", $"{step + 1}-{to}", random.Next(2, 40) * Math.Pow(0.65, step));
                }
            }
        }

        d.NodeWidth = 18;
        d.NodePadding = 10;
        d.LinkOpacity = 0.5;
        d.ShowValues = false;
        d.OptimizeNodeOrder = true;
        d.NodeArrangement = SankeyNodeArrangement.Top;
        d.NodeCornerRadius = 0;
        d.NodeStroke = ThemeBrush("TextFillColorTertiaryBrush");
        d.LabelFontWeight = Microsoft.UI.Text.FontWeights.Bold;
    }

    private static void Funnel(SankeyDiagram d)
    {
        Node(d, "Social Media", 0x2A8AE4);
        Node(d, "Organic Search", 0xE33030);
        Node(d, "Google Ads", 0x96F2F2);
        Node(d, "Email Campaign", 0x96A443);
        Node(d, "Blog", 0xF6B54D);
        Node(d, "Pricing Page", 0x1DBABA);
        Node(d, "Product Pages", 0xBF44BF);
        Node(d, "Start Trial", 0x3D923D);
        Node(d, "Add to Cart", 0xF5E595);
        Node(d, "Exit", 0xFF8519);
        Node(d, "Newsletter Signup", 0xFF6292);
        Node(d, "Purchase", 0xFF9EC8);
        Node(d, "Contact Sales", 0x96C6F7);
        Node(d, "Paid Conversion", 0xFFC38A);
        Node(d, "Churn", 0x4C5AE0);

        Link(d, "Social Media", "Product Pages", 100);
        Link(d, "Social Media", "Blog", 120);
        Link(d, "Organic Search", "Product Pages", 170);
        Link(d, "Organic Search", "Blog", 150);
        Link(d, "Organic Search", "Pricing Page", 80);
        Link(d, "Google Ads", "Product Pages", 240);
        Link(d, "Google Ads", "Blog", 95);
        Link(d, "Google Ads", "Pricing Page", 110);
        Link(d, "Email Campaign", "Product Pages", 60);
        Link(d, "Email Campaign", "Pricing Page", 90);
        Link(d, "Blog", "Exit", 150);
        Link(d, "Blog", "Product Pages", 85);
        Link(d, "Blog", "Newsletter Signup", 130);
        Link(d, "Product Pages", "Exit", 350);
        Link(d, "Product Pages", "Add to Cart", 230);
        Link(d, "Pricing Page", "Exit", 45);
        Link(d, "Pricing Page", "Start Trial", 170);
        Link(d, "Pricing Page", "Contact Sales", 75);
        Link(d, "Add to Cart", "Exit", 70);
        Link(d, "Add to Cart", "Purchase", 160);
        Link(d, "Start Trial", "Paid Conversion", 98);
        Link(d, "Start Trial", "Churn", 72);

        d.NodeWidth = 22;
        d.NodePadding = 12;
        d.LinkOpacity = 0.22;
        d.ShowValues = false;
        d.NodeCornerRadius = 0;
        d.NodeArrangement = SankeyNodeArrangement.Relaxed;
        d.LabelPlacement = SankeyLabelPlacement.Right;
    }

    private static void Jobs(SankeyDiagram d)
    {
        Node(d, "Applications", Gray);
        Node(d, "Rejected", Blue);
        Node(d, "Interviews", Orange);
        Node(d, "No Answer", Red);
        Node(d, "Offers", Teal);
        Node(d, "No Offer", Red);
        Node(d, "Accepted", Green);
        Node(d, "Declined", Yellow);

        Link(d, "Applications", "Rejected", 18);
        Link(d, "Applications", "Interviews", 8);
        Link(d, "Applications", "No Answer", 8);
        Link(d, "Interviews", "Offers", 4);
        Link(d, "Interviews", "No Offer", 4);
        Link(d, "Offers", "Accepted", 2);
        Link(d, "Offers", "Declined", 2);

        d.NodeWidth = 24;
        d.NodePadding = 40;
        d.ShowValues = false;
        d.NodeCornerRadius = 0;
        d.LabelFontSize = 16;
        d.LinkColorMode = SankeyLinkColorMode.Target;
        d.ColumnAlignment = SankeyColumnAlignment.Left;
        d.NodeArrangement = SankeyNodeArrangement.Relaxed;
        d.LabelPlacement = SankeyLabelPlacement.Outside;
        d.LabelBackground = ThemeBrush("CardBackgroundFillColorSecondaryBrush");
    }

    private static void Courses(SankeyDiagram d)
    {
        string[] programs = { "Digital Foundations", "Growth Accelerator", "Innovation Leaders", "Digital Masters" };
        uint[] programColors = { Blue, Orange, Green, Teal };
        string[] roles = { "Marketer", "Developer", "Analyst", "Designer" };
        uint[] roleColors = { Red, Brown, Gray, Teal };
        string[] courses =
        {
            "Social Media Basics", "Web Essentials", "Business Analytics", "Design Thinking",
            "Digital Storytelling", "Content Strategy", "JavaScript Fundamentals", "Data Visualization",
            "Brand Design", "Search Marketing", "React Development", "Growth Hacking",
            "Backend Integration", "Statistical Modeling", "User Research", "Market Analysis",
        };

        for (int i = 0; i < programs.Length; i++)
        {
            Node(d, programs[i], programColors[i], column: 0);
            Node(d, $"L{i + 1}", programColors[i], column: 1);
            Link(d, programs[i], $"L{i + 1}", 4);
        }

        uint[] courseColors = { Green, Purple, Pink, Yellow, Gray, Red };
        for (int i = 0; i < courses.Length; i++)
        {
            Node(d, courses[i], courseColors[i % courseColors.Length], column: 2, placement: SankeyLabelPlacement.Left);
            Link(d, $"L{i / 4 + 1}", courses[i], 1);
        }

        for (int i = 0; i < roles.Length; i++)
        {
            Node(d, roles[i], roleColors[i], column: 3, placement: SankeyLabelPlacement.Left);
        }

        for (int i = 0; i < courses.Length; i++)
        {
            Link(d, courses[i], roles[(i * 3 + i / 4) % roles.Length], 1);
        }

        d.NodeWidth = 8;
        d.NodePadding = 4;
        d.ShowValues = false;
        d.LabelFontSize = 10;
        d.LinkColorMode = SankeyLinkColorMode.Source;
        d.NodeArrangement = SankeyNodeArrangement.Justify;
    }

    private static void Energy(SankeyDiagram d)
    {
        const uint gas = 0x7FA8FF, power2 = 0x48C9A0, power1 = 0xFF9282, dark = 0x333333;

        Node(d, "Gas", gas, column: 0);
        Node(d, "Electricity2", power2, column: 0);
        Node(d, "Electricity1", power1, column: 0);
        Node(d, "Diesel", dark, column: 0);
        Node(d, "g1", gas, " ", 1);
        Node(d, "b1", power2, " ", 1);
        Node(d, "a1", power1, " ", 1);
        Node(d, "g2", gas, " ", 2);
        Node(d, "b2", power2, " ", 2);
        Node(d, "a2", power1, " ", 2);

        string[] uses =
        {
            "Heating station", "Line 3", "Line 1", "Line 2", "Afterburning", "Others",
            "Water treatment", "Office building", "Storage area", "Compressed air",
        };
        foreach (var use in uses)
        {
            Node(d, use, dark, column: 3);
        }

        Link(d, "Gas", "g1", 100, gas);
        Link(d, "Electricity2", "b1", 50, power2);
        Link(d, "Electricity1", "a1", 50, power1);
        Link(d, "g1", "g2", 50, gas);
        Link(d, "g1", "Heating station", 50, gas);
        Link(d, "b1", "b2", 46.75, power2);
        Link(d, "b1", "Storage area", 3.25, power2);
        Link(d, "a1", "a2", 50, power1);
        Link(d, "g2", "Line 3", 14, gas);
        Link(d, "g2", "Line 1", 14, gas);
        Link(d, "g2", "Line 2", 14, gas);
        Link(d, "g2", "Afterburning", 8, gas);
        Link(d, "b2", "Line 3", 20, power2);
        Link(d, "b2", "Line 1", 20, power2);
        Link(d, "b2", "Line 2", 6.75, power2);
        Link(d, "a2", "Heating station", 35.5, power1);
        Link(d, "a2", "Afterburning", 5.25, power1);
        Link(d, "a2", "Others", 2.25, power1);
        Link(d, "a2", "Water treatment", 4.5, power1);
        Link(d, "a2", "Office building", 2.5, power1);

        d.NodeWidth = 20;
        d.NodePadding = 20;
        d.ShowValues = false;
        d.ShowEmptyNodes = true;
        d.ShowValuesInNodes = true;
        d.ShowLinkLabels = true;
        d.LinkLabelFormat = "0.## 'MWh/y'";
        d.LinkLabelPosition = 0.75;
        d.NodeShape = SankeyNodeShape.Arrow;
        d.NodeArrangement = SankeyNodeArrangement.Bottom;
        d.LabelPlacement = SankeyLabelPlacement.Outside;
    }

    private static void Sales(SankeyDiagram d)
    {
        string[][] stages =
        {
            new[] { "Home Office", "Corporate", "Consumer" },
            new[] { "Binders", "Storage", "Phones", "Art", "Tables", "Chairs", "Paper", "Copiers" },
            new[] { "West", "South", "East", "Central" },
            new[] { "Standard Class", "Second Class", "First Class", "Same Day" },
        };
        uint[] colors = { 0xA0CBE8, 0xB59B2D, 0xF1CE63, Orange, Red, Pink, Brown, Blue, Green, Teal };
        var random = new Random(5);
        int next = 0;

        foreach (var stage in stages)
        {
            foreach (var name in stage)
            {
                Node(d, name, colors[next++ % colors.Length]);
            }
        }

        for (int s = 0; s < stages.Length - 1; s++)
        {
            foreach (var from in stages[s])
            {
                foreach (var to in stages[s + 1])
                {
                    Link(d, from, to, random.Next(2, 30));
                }
            }
        }

        d.NodeWidth = 70;
        d.NodePadding = 8;
        d.ShowValues = false;
        d.NodeCornerRadius = 0;
        d.LinkOpacity = 0.5;
        d.LinkColorMode = SankeyLinkColorMode.Source;
        d.NodeArrangement = SankeyNodeArrangement.Justify;
        d.LabelPlacement = SankeyLabelPlacement.Center;
    }

    private static void Migration(SankeyDiagram d)
    {
        string[] origins = { "Netherlands", "Canada", "Belgium", "Italy", "Mexico", "Russia", "Spain", "South Korea", "Germany" };
        string[] targets = { "United Kingdom", "United States", "France", "Switzerland", "Austria", "Sweden" };
        uint[] colors = { 0x5D62B5, 0x29C3BE, 0xF2726F, 0xFFC533, 0x62B58F, 0xBC95DF, 0x67CDF2 };
        int next = 0;

        foreach (var name in origins) Node(d, name, colors[next++ % colors.Length], column: 0);
        Node(d, "China", 0xF2726F, column: 1);
        Node(d, "European Union", 0xFFC533, column: 2);
        Node(d, "Japan", 0x62B58F, column: 2);
        Node(d, "Hong Kong", 0x29C3BE, column: 2);
        foreach (var name in targets) Node(d, name, colors[next++ % colors.Length], column: 3);

        Link(d, "Netherlands", "France", 5);
        Link(d, "Canada", "United States", 4);
        Link(d, "Belgium", "European Union", 4);
        Link(d, "Italy", "European Union", 3);
        Link(d, "Mexico", "United States", 3);
        Link(d, "Russia", "European Union", 3);
        Link(d, "Spain", "European Union", 2);
        Link(d, "South Korea", "China", 2);
        Link(d, "Germany", "United States", 4);
        Link(d, "Germany", "China", 3);
        Link(d, "China", "European Union", 3);
        Link(d, "China", "Japan", 1);
        Link(d, "China", "Hong Kong", 1);
        Link(d, "European Union", "United Kingdom", 4);
        Link(d, "European Union", "United States", 5);
        Link(d, "European Union", "Switzerland", 2);
        Link(d, "European Union", "Austria", 2);
        Link(d, "European Union", "Sweden", 2);
        Link(d, "Japan", "United States", 1);

        d.Title = "Immigrant flow for last month (in millions)";
        d.ShowLegend = true;
        d.ShowValues = false;
        d.LabelPlacement = SankeyLabelPlacement.Center;
        d.NodeArrangement = SankeyNodeArrangement.Relaxed;
    }

    private static void Headquarters(SankeyDiagram d)
    {
        string[] from = { "Australia", "France", "Germany", "Japan", "South Korea", "United Kingdom", "USA" };
        uint[] fromColors = { 0xEDCF57, 0xB9C24E, 0x8AB34D, 0x63A64C, 0x3E8A47, 0x2A7A3C, 0x1B6B31 };
        double[] fromWeights = { 6, 8, 11, 7, 6, 10, 34 };
        string[] to = { "Brazil", "China", "Colombia", "India", "Indonesia", "Peru", "Korea", "United States" };
        uint[] toColors = { 0xA8D1EE, 0x9AC4E6, 0x8DB8DE, 0x7BA9D1, 0x6C9AC4, 0x4F7FAE, 0x3E6C9C, 0x2F5C8A };
        var random = new Random(3);

        for (int i = 0; i < from.Length; i++) Node(d, from[i], fromColors[i], column: 0);
        for (int i = 0; i < to.Length; i++) Node(d, "to-" + to[i], toColors[i], to[i], 1);

        for (int i = 0; i < from.Length; i++)
        {
            foreach (var target in to)
            {
                for (int n = 0; n < 3; n++)
                {
                    Link(d, from[i], "to-" + target, fromWeights[i] * (0.2 + random.NextDouble()));
                }
            }
        }

        d.Title = "From headquarters location to project location";
        d.NodeWidth = 110;
        d.NodePadding = 0;
        d.NodeCornerRadius = 0;
        d.LinkGap = 20;
        d.LinkOpacity = 0.7;
        d.LinkColorMode = SankeyLinkColorMode.Source;
        d.LabelPlacement = SankeyLabelPlacement.Center;
        d.LabelFormat = "{0}\n{2:P2}";
    }
}
