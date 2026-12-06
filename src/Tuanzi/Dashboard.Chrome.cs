namespace Tuanzi;

internal sealed partial class Dashboard
{
    private static readonly Color Rail = Color.FromArgb(33, 58, 49);
    private static readonly Color RailSelected = Color.FromArgb(67, 101, 84);
    private static readonly Color RailHover = Color.FromArgb(45, 73, 61);
    private static readonly Color RailText = Color.FromArgb(214, 225, 210);
    private static readonly Color Mint = Color.FromArgb(230, 237, 223);
    private static readonly Color FooterPaper = Color.FromArgb(240, 237, 227);
    private static readonly Color Rose = Color.FromArgb(247, 231, 223);
    private static readonly Color Danger = Color.FromArgb(144, 64, 54);
    private readonly HomeArtwork _homeArtwork = new();
    private Bitmap _brandAvatar = null!;

    private Control BuildNavigation(Icon icon)
    {
        _brandAvatar = icon.ToBitmap();
        var rail = new HomeLayout
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Rail, Margin = Padding.Empty
        };
        rail.RowStyles.Add(new RowStyle(SizeType.Absolute, Px(91)));
        rail.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        rail.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        var mark = new HomeLayout
        {
            Dock = DockStyle.Fill, ColumnCount = 2, Margin = Padding.Empty, BackColor = Rail,
            Padding = new Padding(Px(15), 0, Px(7), 0)
        };
        mark.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Px(47)));
        mark.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        mark.Controls.Add(new HomePicture("HomeBrand", "团子", (g, area) =>
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using var color = new SolidBrush(Color.FromArgb(242, 224, 192));
            g.FillEllipse(color, 0, 0, area.Width - 1, area.Height - 1);
            var iconArea = Rectangle.Inflate(area, -Px(5), -Px(5));
            g.DrawImage(_brandAvatar, iconArea);
        })
        {
            Size = new Size(Px(37), Px(37)), Anchor = AnchorStyles.Left, Margin = Padding.Empty, BackColor = Rail
        }, 0, 0);
        var label = TextLabel("团子的小窝", Bold, Color.White);
        label.BackColor = Rail;
        label.Anchor = AnchorStyles.Left;
        label.Margin = Padding.Empty;
        mark.Controls.Add(label, 1, 0);
        rail.Controls.Add(mark, 0, 0);

        var navigation = new HomeFlow
        {
            Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Margin = Padding.Empty,
            BackColor = Rail, Padding = new Padding(Px(12), Px(1), Px(12), 0), AccessibleName = "小窝导航"
        };
        foreach (var (page, text, glyph) in new[]
        {
            (Page.Market, "商店与背包", HomeGlyph.Bag), (Page.Explore, "外出探索", HomeGlyph.Compass),
            (Page.Rewards, "成就", HomeGlyph.Medal), (Page.Diary, "陪伴日记", HomeGlyph.Book),
            (Page.Settings, "设置", HomeGlyph.Settings)
        })
        {
            var tab = MakeButton(text, () => Navigate(page), primary: false);
            tab.Glyph = glyph;
            tab.Outline = Color.Transparent;
            tab.AutoSize = false;
            tab.Size = new Size(Px(152), Px(42));
            tab.TextAlign = ContentAlignment.MiddleLeft;
            tab.Padding = new Padding(Px(13), 0, Px(6), 0);
            tab.Margin = new Padding(0, 0, 0, Px(5));
            _tabs.Add(page, tab);
            navigation.Controls.Add(tab);
        }
        rail.Controls.Add(navigation, 0, 1);
        return rail;
    }

    private int ContentSidePadding => Math.Max(Px(23), (_pageHost.ClientSize.Width - Px(950)) / 2);
    private int ContentBodyWidth => Math.Max(Px(160), _pageHost.ClientSize.Width - ContentSidePadding * 2);

    private void CenterPage()
    {
        var side = ContentSidePadding;
        var pagePadding = new Padding(side, Px(3), side, Px(14));
        if (_pages is not null && _pages.Padding != pagePadding) _pages.Padding = pagePadding;
        var headerPadding = new Padding(side, 0, side, 0);
        if (_header.Padding != headerPadding) _header.Padding = headerPadding;
    }

    private HomeSurface Surface(int columns, int padding, Color? fill = null, bool border = true) => new(Px(14),
        border ? Line : Color.Transparent)
    {
        AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = columns,
        Dock = DockStyle.Top, BackColor = fill ?? PanelColor,
        Margin = new Padding(0, 0, 0, Px(11)), Padding = new Padding(Px(padding))
    };
}
