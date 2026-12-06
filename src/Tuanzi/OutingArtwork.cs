using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Reflection;

namespace Tuanzi;

internal sealed class OutingArtwork : IDisposable
{
    private const int ScenesPerAtlas = 3;
    private const int OptionColumns = 4;
    public const int SceneCount = ScenesPerAtlas * 2;
    public const int OptionCount = OptionColumns * OptionColumns;
    private readonly Bitmap?[] _scenes = new Bitmap?[2];
    private Bitmap? _options;

    public void DrawScene(Graphics g, int? artwork, Rectangle target, Color accent, bool muted = false)
    {
        if (artwork is not { } index)
        {
            using var fallback = new LinearGradientBrush(target, ControlPaint.Light(accent), accent, 78f);
            g.FillRectangle(fallback, target);
            return;
        }
        var sheet = (index - 1) / ScenesPerAtlas;
        var image = _scenes[sheet] ??= Load("Tuanzi.outing-scenes-" + (sheet + 1) + ".png");
        var row = (index - 1) % ScenesPerAtlas;
        var tile = Rectangle.FromLTRB(2, row * image.Height / ScenesPerAtlas + 2,
            image.Width - 2, (row + 1) * image.Height / ScenesPerAtlas - 2);
        // Preserve the vertical composition so the same path can support the sprite at every window width.
        var cropWidth = Math.Min(tile.Width, (int)Math.Round(tile.Height * target.Width / (float)target.Height));
        var source = new Rectangle(tile.Left + (tile.Width - cropWidth) / 2, tile.Top, cropWidth, tile.Height);
        Draw(g, image, source, target, muted);
    }

    public void DrawOption(Graphics g, int artwork, Rectangle target)
    {
        var image = _options ??= Load("Tuanzi.outing-options.png");
        var column = (artwork - 1) % OptionColumns;
        var row = (artwork - 1) / OptionColumns;
        var source = Rectangle.FromLTRB(column * image.Width / OptionColumns + 2, row * image.Height / OptionColumns + 2,
            (column + 1) * image.Width / OptionColumns - 2, (row + 1) * image.Height / OptionColumns - 2);
        Draw(g, image, source, target, false);
    }

    private static void Draw(Graphics g, Bitmap image, Rectangle source, Rectangle target, bool muted)
    {
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        if (!muted)
        {
            g.DrawImage(image, target, source, GraphicsUnit.Pixel);
            return;
        }
        using var tone = new ImageAttributes();
        tone.SetColorMatrix(new ColorMatrix(
        [
            [.59f, .14f, .14f, 0, 0], [.33f, .80f, .33f, 0, 0], [.08f, .06f, .53f, 0, 0],
            [0, 0, 0, .72f, 0], [0, 0, 0, 0, 1]
        ]));
        g.DrawImage(image, target, source.X, source.Y, source.Width, source.Height, GraphicsUnit.Pixel, tone);
    }

    private static Bitmap Load(string resource)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resource)
            ?? throw new InvalidDataException("外出插画缺失。");
        using var image = new Bitmap(stream);
        return new Bitmap(image);
    }

    public void Dispose()
    {
        foreach (var scene in _scenes) scene?.Dispose();
        _options?.Dispose();
    }
}
