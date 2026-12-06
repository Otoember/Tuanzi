using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using Tuanzi.P1;

namespace Tuanzi;

internal sealed class SpriteOverlay : Form
{
    private Bitmap? _lastFrame;
    private Point _lastPosition;

    public SpriteOverlay(string name)
    {
        Name = name;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        AutoScaleMode = AutoScaleMode.None;
        TopMost = true;
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var settings = base.CreateParams;
            settings.ExStyle |= LayeredSurface.LayeredWindowStyle | 0x08000000 | 0x20; // No activation and no input.
            return settings;
        }
    }

    public void Display(Bitmap bitmap, Point position)
    {
        if (Visible && _lastFrame == bitmap && _lastPosition == position) return;
        if (!Visible) Show();
        LayeredSurface.Present(Handle, position, bitmap);
        UpdateBounds();
        _lastFrame = bitmap;
        _lastPosition = position;
    }

    public static Bitmap BlueBall(int diameter)
    {
        var bitmap = new Bitmap(diameter, diameter, PixelFormat.Format32bppPArgb);
        using var art = Graphics.FromImage(bitmap);
        art.SmoothingMode = SmoothingMode.AntiAlias;
        var boundary = new Rectangle(1, 1, diameter - 2, diameter - 2);
        using var fill = new LinearGradientBrush(boundary, Color.FromArgb(129, 200, 240), Color.FromArgb(41, 100, 175), 65f);
        using var rim = new Pen(Color.FromArgb(32, 71, 114), 1.4f);
        using var seam = new Pen(Color.FromArgb(215, 238, 255), 1.1f);
        art.FillEllipse(fill, boundary);
        art.DrawEllipse(rim, boundary);
        art.DrawArc(seam, diameter * .18f, diameter * .22f, diameter * .54f, diameter * .52f, 160f, 105f);
        return bitmap;
    }

    public static Bitmap Toy(int diameter, ToyAppearance? appearance, Bitmap? illustration = null)
    {
        if (illustration is not null)
        {
            var sprite = new Bitmap(diameter, diameter, PixelFormat.Format32bppPArgb);
            using var canvas = Graphics.FromImage(sprite);
            canvas.InterpolationMode = InterpolationMode.HighQualityBicubic;
            var factor = (float)diameter / Math.Max(illustration.Width, illustration.Height);
            var width = illustration.Width * factor;
            var height = illustration.Height * factor;
            canvas.DrawImage(illustration, new RectangleF((diameter - width) / 2, (diameter - height) / 2, width, height));
            return sprite;
        }
        if (appearance is null) return BlueBall(diameter);
        var bitmap = new Bitmap(diameter, diameter, PixelFormat.Format32bppPArgb);
        using var art = Graphics.FromImage(bitmap);
        art.SmoothingMode = SmoothingMode.AntiAlias;
        art.ScaleTransform(diameter / 28f, diameter / 28f);
        var color = ColorTranslator.FromHtml(appearance.Color);
        var dark = ControlPaint.Dark(color, .35f);
        var light = ControlPaint.LightLight(color);

        if (appearance.Shape == ToyShape.Rope)
        {
            using var cord = new Pen(dark, 7) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            using var braid = new Pen(color, 5) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            using var thread = new Pen(light, 1.2f) { DashStyle = DashStyle.Dash, StartCap = LineCap.Round, EndCap = LineCap.Round };
            using var knot = new SolidBrush(color);
            art.DrawBezier(cord, 4, 21, 10, 21, 15, 4, 24, 7);
            art.DrawBezier(braid, 4, 21, 10, 21, 15, 4, 24, 7);
            art.DrawBezier(thread, 4, 21, 10, 21, 15, 4, 24, 7);
            art.FillEllipse(knot, 1, 18, 8, 8);
            art.FillEllipse(knot, 19, 3, 8, 8);
            return bitmap;
        }

        var disc = appearance.Shape == ToyShape.Disc;
        var surface = disc ? new RectangleF(1, 7, 26, 14) : new RectangleF(1, 1, 26, 26);
        using var fill = new LinearGradientBrush(surface, light, color, 56f);
        using var edge = new Pen(dark, disc ? 1.7f : 1.2f);
        using var shine = new Pen(light, 1.25f);
        art.FillEllipse(fill, surface);
        art.DrawEllipse(edge, surface);
        if (disc) art.DrawEllipse(shine, 5, 9.6f, 18, 8);
        else art.DrawArc(shine, 5, 6, 16, 14, 164, 120);
        return bitmap;
    }

    public static Bitmap Palm(int phase, float scale)
    {
        var bitmap = new Bitmap((int)Math.Round(58 * scale), (int)Math.Round(61 * scale), PixelFormat.Format32bppPArgb);
        using var art = Graphics.FromImage(bitmap);
        art.SmoothingMode = SmoothingMode.AntiAlias;
        art.ScaleTransform(scale, scale);
        art.TranslateTransform(29 + phase * 1.6f, 27 + Math.Abs(phase) * 1.1f);
        art.RotateTransform(-16f + phase * 6f);

        using var hand = new GraphicsPath();
        hand.AddBezier(-7, -18, -10, -14, -8, -9, -10, -5);
        hand.AddBezier(-10, -5, -16, -5, -21, 0, -16, 4);
        hand.AddBezier(-16, 4, -10, 8, -10, 13, -8, 17);
        hand.AddBezier(-8, 17, -7, 21, -3, 22, -3, 15);
        hand.AddBezier(-3, 15, -3, 27, 4, 25, 4, 16);
        hand.AddBezier(4, 16, 6, 25, 11, 23, 10, 14);
        hand.AddBezier(10, 14, 15, 19, 20, 16, 15, 7);
        hand.AddBezier(15, 7, 14, 0, 10, -9, 8, -18);
        hand.CloseFigure();
        using var skin = new LinearGradientBrush(new Rectangle(-24, -22, 47, 48),
            Color.FromArgb(255, 240, 209), Color.FromArgb(235, 167, 118), 85f);
        using var outline = new Pen(Color.FromArgb(122, 68, 49), 1.6f) { LineJoin = LineJoin.Round };
        using var cuff = new SolidBrush(Color.FromArgb(68, 121, 106));
        art.FillPath(skin, hand);
        art.DrawPath(outline, hand);
        art.FillRectangle(cuff, -9, -23, 18, 7);
        art.DrawRectangle(outline, -9, -23, 18, 7);
        return bitmap;
    }
}
