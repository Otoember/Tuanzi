using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Reflection;

namespace Tuanzi;

internal sealed class AchievementArtwork : IDisposable
{
    private const int Columns = 4;
    private const int TilesPerAtlas = Columns * Columns;
    public const int TileCount = 2 * TilesPerAtlas;
    private readonly Bitmap?[] _atlases = new Bitmap?[2];

    public void Draw(Graphics graphics, int illustration, Rectangle destination, bool earned)
    {
        var index = illustration - 1;
        var atlasIndex = index / TilesPerAtlas;
        var atlas = _atlases[atlasIndex] ??= Load(atlasIndex);
        var tile = index % TilesPerAtlas;
        var column = tile % Columns;
        var row = tile / Columns;
        var source = Rectangle.FromLTRB(column * atlas.Width / Columns, row * atlas.Height / Columns,
            (column + 1) * atlas.Width / Columns, (row + 1) * atlas.Height / Columns);
        source.Inflate(-3, -3);

        graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        if (earned)
        {
            graphics.DrawImage(atlas, destination, source, GraphicsUnit.Pixel);
            return;
        }

        // Desaturate without making a locked illustration too dark to recognize.
        using var tone = new ImageAttributes();
        tone.SetColorMatrix(new ColorMatrix(
        [
            [.42f, .19f, .19f, 0, 0], [.51f, .74f, .51f, 0, 0], [.07f, .07f, .30f, 0, 0],
            [0, 0, 0, .76f, 0], [0, 0, 0, 0, 1]
        ]));
        graphics.DrawImage(atlas, destination, source.X, source.Y, source.Width, source.Height, GraphicsUnit.Pixel, tone);
    }

    private static Bitmap Load(int index)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream($"Tuanzi.achievement-{index + 1}.png")
            ?? throw new InvalidDataException("成就图集缺失。");
        using var atlas = new Bitmap(stream);
        return new Bitmap(atlas);
    }

    public void Dispose()
    {
        foreach (var atlas in _atlases) atlas?.Dispose();
    }
}

internal sealed class AchievementPicture : Control
{
    private readonly AchievementArtwork _art;
    private readonly int? _illustration;
    private readonly bool _earned;
    private readonly bool _secret;

    public AchievementPicture(AchievementArtwork art, Achievement? entry, bool earned)
    {
        _art = art;
        _illustration = entry?.Illustration;
        _earned = earned;
        _secret = entry is null;
        AccessibleName = entry is null ? "隐藏成就图标" : entry.Name + "插画";
        AccessibleRole = AccessibleRole.Graphic;
        Name = entry is null ? "AchievementArt_Secret" : "AchievementArt_" + entry.Id;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
            | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (Width < 4 || Height < 4) return;
        var graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var area = new Rectangle(1, 1, Width - 2, Height - 2);
        using var background = new GraphicsPath();
        var radius = Width * .13f;
        background.AddRoundedRectangle(area, new SizeF(radius, radius));
        using var fill = new SolidBrush(Color.FromArgb(232, 223, 211));
        graphics.FillPath(fill, background);
        if (_illustration is { } tile)
        {
            var state = graphics.Save();
            graphics.SetClip(background);
            _art.Draw(graphics, tile, area, _earned);
            graphics.Restore(state);
        }
        else
        {
            using var font = new Font(Font.FontFamily, Width * .42f, FontStyle.Bold, GraphicsUnit.Pixel);
            TextRenderer.DrawText(graphics, _secret ? "?" : "★", font, area, Color.FromArgb(119, 88, 68),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }
}
