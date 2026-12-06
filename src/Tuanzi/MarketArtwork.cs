using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Reflection;

namespace Tuanzi;

internal sealed record ProductIllustration(Bitmap Image, Color Tint);

internal sealed class MarketArtwork : IDisposable
{
    private static readonly (string Key, string Tint)[] Tiles =
    [
        ("biscuit", "#F1DAB7"), ("berry", "#E9D9EE"), ("chicken_bites", "#F4DEC9"),
        ("sweet_potato", "#F0D3C0"), ("goat_milk", "#E3EBDD"), ("blue_ball", "#DDEAF3"),
        ("orange_ball", "#F5DDC8"), ("mint_disc", "#DDECE4"), ("purple_rope", "#E9E0F2")
    ];
    private static readonly (string Key, string Tint)[] FestivalTiles =
    [
        ("festival_zongzi", "#E1E8D0"), ("festival_jiaozi", "#DBE8EF"), ("festival_car", "#DEE8F6"),
        ("festival_lion", "#F5DED4"), ("festival_tangyuan", "#E8E4F1"), ("festival_qingtuan", "#DEEBDD"),
        ("festival_mooncake", "#F3E0B9"), ("festival_pinwheel", "#F5DFCC"), ("festival_star", "#DBE7F2")
    ];

    private readonly Dictionary<string, ProductIllustration> _images = new(StringComparer.Ordinal);

    public MarketArtwork()
    {
        try
        {
            LoadAtlas("Tuanzi.market-illustrations.png", Tiles, lastRowColumnCut: 816);
            LoadAtlas("Tuanzi.festival-illustrations.png", FestivalTiles, lastRowStart: 828, alpha: 52);
            LoadEggArtwork();
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    private void LoadAtlas(string resource, (string Key, string Tint)[] tiles,
        int? lastRowColumnCut = null, int? lastRowStart = null, byte alpha = 25)
    {
        using var source = Assembly.GetExecutingAssembly().GetManifestResourceStream(resource)
            ?? throw new InvalidDataException("商品插画图集缺失。");
        using var atlas = new Bitmap(source);
        var tileWidth = atlas.Width / 3;
        var tileHeight = atlas.Height / 3;
        int[] rows = [0, tileHeight, lastRowStart ?? 2 * tileHeight, atlas.Height];
        for (var index = 0; index < tiles.Length; index++)
        {
            var (key, tint) = tiles[index];
            var row = index / 3;
            var column = index % 3;
            int[] cuts = [0, tileWidth, row == 2 ? lastRowColumnCut ?? 2 * tileWidth : 2 * tileWidth, atlas.Width];
            var region = Rectangle.FromLTRB(cuts[column], rows[row], cuts[column + 1], rows[row + 1]);
            using var cell = atlas.Clone(region, PixelFormat.Format32bppArgb);
            _images.Add(key, new(SpriteLibrary.Crop(cell, out _, alpha), ColorTranslator.FromHtml(tint)));
        }
    }

    private void LoadEggArtwork()
    {
        using var source = Assembly.GetExecutingAssembly().GetManifestResourceStream("Tuanzi.open-gift.png")
            ?? throw new InvalidDataException("礼包图集缺失。");
        using var atlas = new Bitmap(source);
        var top = 2 * atlas.Height / 3;
        using var cell = atlas.Clone(new Rectangle(0, top, atlas.Width / 4, atlas.Height - top), PixelFormat.Format32bppArgb);
        _images.Add("egg", new(SpriteLibrary.Crop(cell, out _, 40), ColorTranslator.FromHtml("#F1E3CB")));
    }

    public static bool Contains(string key) => key == "egg" || Tiles.Any(tile => tile.Key == key) || FestivalTiles.Any(tile => tile.Key == key);

    public ProductIllustration? Get(string? key) => key is not null ? _images[key] : null;

    public void Dispose()
    {
        foreach (var art in _images.Values) art.Image.Dispose();
        _images.Clear();
    }
}

internal sealed class ProductPicture : Control
{
    private readonly ProductIllustration _illustration;

    public ProductPicture(Item item, ProductIllustration illustration)
    {
        _illustration = illustration;
        Name = "ProductArt_" + item.Id;
        AccessibleName = item.Name + "插画";
        AccessibleRole = AccessibleRole.Graphic;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
            | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (Width < 4 || Height < 4) return;
        var graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
        var radius = Height * .09f;
        using var background = new GraphicsPath();
        background.AddRoundedRectangle(new RectangleF(0, 0, Width - 1, Height - 1), new SizeF(radius, radius));
        using var fill = new LinearGradientBrush(ClientRectangle, ControlPaint.Light(_illustration.Tint, .40f), _illustration.Tint, 52f);
        graphics.FillPath(fill, background);

        var image = _illustration.Image;
        var scale = Math.Min(Width * .81f / image.Width, Height * .83f / image.Height);
        var width = image.Width * scale;
        var height = image.Height * scale;
        graphics.DrawImage(image, new RectangleF((Width - width) / 2f, (Height - height) / 2f, width, height));
    }
}
