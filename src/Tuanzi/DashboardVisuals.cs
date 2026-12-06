using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Reflection;

namespace Tuanzi;

internal enum HomeGlyph { None, Bag, Compass, Medal, Book, Settings }

internal class HomePanel : Panel
{
    public HomePanel() =>
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
}

internal sealed class CompositedHost : HomePanel
{
    private const int Composited = 0x02000000;

    protected override CreateParams CreateParams
    {
        get
        {
            var parameters = base.CreateParams;
            parameters.ExStyle |= Composited;
            return parameters;
        }
    }
}

internal sealed class HomeLayout : TableLayoutPanel
{
    public HomeLayout() => DoubleBuffered = true;
}

internal sealed class HomeFlow : FlowLayoutPanel
{
    public HomeFlow() => DoubleBuffered = true;
}

internal sealed class HomeLabel : Label
{
    public HomeLabel() => DoubleBuffered = true;
}

internal sealed class HomeButton : Button
{
    private readonly int _radius;
    private bool _hover;
    private bool _pressed;

    public HomeButton(int radius)
    {
        _radius = radius;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal HomeGlyph Glyph { get; set; }
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal Color Outline { get; set; } = Color.Transparent;
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal Color HoverFill { get; set; } = Color.Empty;

    protected override void OnPaint(PaintEventArgs e)
    {
        if (Width < 2 || Height < 2) return;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var surface = Parent?.BackColor ?? BackColor;
        g.Clear(surface);
        var fill = !Enabled ? ControlPaint.Light(surface, .20f) : _pressed ? ControlPaint.Dark(BackColor, .1f)
            : _hover ? (HoverFill.IsEmpty ? ControlPaint.Light(BackColor, .15f) : HoverFill) : BackColor;
        var area = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = HomeSurface.Rounded(area, _radius);
        using var brush = new SolidBrush(fill);
        g.FillPath(brush, path);
        if (Outline.A != 0)
        {
            using var outline = new Pen(Outline);
            g.DrawPath(outline, path);
        }
        var textArea = new Rectangle(Padding.Left, Padding.Top, Width - Padding.Horizontal, Height - Padding.Vertical);
        var ink = Enabled ? ForeColor : Color.FromArgb(107, 113, 105);
        if (Glyph != HomeGlyph.None)
        {
            var size = Math.Min(Height / 2f, Font.Height * .90f);
            HomeIcons.Draw(g, Glyph, ink, new RectangleF(Padding.Left, (Height - size) / 2f, size, size));
            textArea.X += (int)(size * 1.47f);
            textArea.Width -= (int)(size * 1.47f);
        }
        var position = TextAlign == ContentAlignment.MiddleLeft ? TextFormatFlags.Left : TextFormatFlags.HorizontalCenter;
        if (textArea.Width > 0 && textArea.Height > 0)
            TextRenderer.DrawText(g, Text, Font, textArea, ink, position | TextFormatFlags.VerticalCenter
                | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        if (Focused && ShowFocusCues)
        {
            var focus = Rectangle.Inflate(area, -4, -4);
            if (focus.Width > 0 && focus.Height > 0) ControlPaint.DrawFocusRectangle(g, focus, ink, fill);
        }
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = _pressed = false; Invalidate(); }
    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); _pressed = e.Button == MouseButtons.Left; Invalidate(); }
    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); _pressed = false; Invalidate(); }
    protected override void OnMouseCaptureChanged(EventArgs e) { base.OnMouseCaptureChanged(e); _pressed = false; Invalidate(); }
}

internal sealed class HomeSurface : TableLayoutPanel
{
    private readonly int _radius;
    private readonly Color _border;

    public HomeSurface(int radius, Color border)
    {
        _radius = radius;
        _border = border;
        DoubleBuffered = true;
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? BackColor);
        if (Width <= 1 || Height <= 1) return;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var inset = new Rectangle(0, 0, Width - 1, Height - 1);
        using var shape = Rounded(inset, _radius);
        using var fill = new SolidBrush(BackColor);
        g.FillPath(fill, shape);
        if (_border.A == 0) return;
        using var pen = new Pen(_border);
        g.DrawPath(pen, shape);
    }

    internal static GraphicsPath Rounded(Rectangle area, int radius)
    {
        var path = new GraphicsPath();
        var size = Math.Min(radius, Math.Min(area.Width, area.Height) / 2f);
        if (size > 0) path.AddRoundedRectangle(area, new SizeF(size, size));
        else path.AddRectangle(area);
        return path;
    }
}

internal static class HomeIcons
{
    public static void Draw(Graphics graphics, HomeGlyph glyph, Color color, RectangleF area)
    {
        var state = graphics.Save();
        graphics.TranslateTransform(area.Left, area.Top);
        graphics.ScaleTransform(area.Width / 20, area.Height / 20);
        using var pen = new Pen(color, 1.5f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round };
        switch (glyph)
        {
            case HomeGlyph.Bag:
                graphics.DrawRoundedRectangle(pen, new RectangleF(3, 6, 14, 11), new SizeF(2, 2));
                graphics.DrawArc(pen, 6, 2, 8, 8, 180, 180);
                break;
            case HomeGlyph.Compass:
                graphics.DrawEllipse(pen, 2, 2, 16, 16);
                graphics.DrawPolygon(pen, [new Point(8, 8), new Point(14, 6), new Point(12, 12), new Point(6, 14)]);
                break;
            case HomeGlyph.Medal:
                graphics.DrawEllipse(pen, 5, 2, 10, 10);
                graphics.DrawLines(pen, [new Point(6, 11), new Point(4, 18), new Point(8, 16), new Point(10, 18),
                    new Point(12, 16), new Point(16, 18), new Point(14, 11)]);
                break;
            case HomeGlyph.Book:
                graphics.DrawRoundedRectangle(pen, new RectangleF(4, 2, 12, 16), new SizeF(1.8f, 1.8f));
                graphics.DrawLine(pen, 7, 3, 7, 17);
                graphics.DrawLine(pen, 10, 7, 13, 7);
                break;
            case HomeGlyph.Settings:
                graphics.DrawLine(pen, 3, 5, 17, 5);
                graphics.DrawLine(pen, 3, 10, 17, 10);
                graphics.DrawLine(pen, 3, 15, 17, 15);
                using (var stop = new Pen(color, 3.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    graphics.DrawLine(stop, 8, 4, 8, 6);
                    graphics.DrawLine(stop, 13, 9, 13, 11);
                    graphics.DrawLine(stop, 7, 14, 7, 16);
                }
                break;
        }
        graphics.Restore(state);
    }
}

internal sealed class HomeArtwork : IDisposable
{
    private Bitmap? _backpackAtlas;
    private Bitmap? _shopBanner;

    public void Draw(Graphics graphics, Rectangle area, bool backpack)
    {
        if (area.Width < 4 || area.Height < 4) return;
        var image = backpack
            ? (_backpackAtlas ??= Load("Tuanzi.home-artwork.png"))
            : (_shopBanner ??= Load("Tuanzi.shop-banner.png"));
        var tile = backpack
            ? new Rectangle(4, image.Height / 2 + 3, image.Width - 8, image.Height / 2 - 6)
            : new Rectangle(0, 0, image.Width, image.Height);
        var drawWidth = Math.Min(area.Width, (int)Math.Round(area.Height * tile.Width / (float)tile.Height));
        var width = Math.Min(tile.Width, (int)Math.Round(tile.Height * drawWidth / (float)area.Height));
        var focusX = image.Width * (backpack ? .62 : .58);
        var left = (int)Math.Clamp(focusX - width * .5, tile.Left, tile.Right - width);
        graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        var target = new Rectangle(area.Right - drawWidth, area.Top, drawWidth, area.Height);
        using var mask = HomeSurface.Rounded(target, area.Height / 12);
        graphics.SetClip(mask, CombineMode.Intersect);
        graphics.DrawImage(image, target, new Rectangle(left, tile.Top, width, tile.Height), GraphicsUnit.Pixel);
    }

    private static Bitmap Load(string name)
    {
        using var source = Assembly.GetExecutingAssembly().GetManifestResourceStream(name)
            ?? throw new InvalidDataException("小窝插画缺失。");
        using var image = new Bitmap(source);
        return new Bitmap(image);
    }

    public void Dispose()
    {
        _backpackAtlas?.Dispose();
        _shopBanner?.Dispose();
    }
}

internal sealed class HomePicture : Control
{
    private readonly Action<Graphics, Rectangle> _draw;
    private readonly int _radius;

    public HomePicture(string name, string accessibleName, Action<Graphics, Rectangle> draw, int radius = 0)
    {
        Name = name;
        AccessibleName = accessibleName;
        AccessibleRole = AccessibleRole.Graphic;
        _draw = draw;
        _radius = radius;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
            | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (Width <= 4 || Height <= 4) return;
        if (_radius > 0)
        {
            using var clip = HomeSurface.Rounded(ClientRectangle, _radius);
            e.Graphics.SetClip(clip, CombineMode.Intersect);
        }
        _draw(e.Graphics, ClientRectangle);
    }
}
