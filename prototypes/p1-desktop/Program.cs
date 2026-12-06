using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Reflection;

namespace Tuanzi.P1;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        try
        {
            using var resource = Assembly.GetExecutingAssembly()
                .GetManifestResourceStream("Tuanzi.P1.Pet")
                ?? throw new InvalidOperationException("找不到团子的原型图片。");
            using var image = new Bitmap(resource);
            using var window = new PetWindow(image);
            Application.Run(window);
        }
        catch (Exception error) when (error is Win32Exception or InvalidOperationException or ArgumentException)
        {
            MessageBox.Show(error.Message, "团子原型启动失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Environment.ExitCode = 1;
        }
    }
}

internal sealed class PetWindow : Form
{
    private const int DefaultSpriteSize = 220;
    private const int PaddingSize = 12;
    private const int DefaultSizePercent = 100;
    private static readonly (string Label, int Percent)[] SizePresets =
    [
        ("小", 75), ("标准", DefaultSizePercent), ("大", 125), ("特大", 150)
    ];

    private readonly Bitmap _image;
    private readonly Rectangle _spriteBounds;
    private readonly ContextMenuStrip _menu = new();
    private Bitmap _surface;
    private Point? _dragOffset;

    public PetWindow(Bitmap image)
    {
        Text = "团子桌宠 · P1";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        AutoScaleMode = AutoScaleMode.None;
        ShowInTaskbar = false;
        TopMost = true;
        KeyPreview = true;
        Cursor = Cursors.Hand;

        _image = image;
        _spriteBounds = FindSpriteBounds(image);
        _surface = CreateSurface(DefaultSizePercent);
        Size = _surface.Size;
        var area = Screen.FromPoint(Cursor.Position).WorkingArea;
        Location = KeepOnScreen(new Point(area.Right - Width - 24, area.Bottom - Height - 24), Size, area);

        var sizes = new ToolStripMenuItem("大小");
        foreach (var (label, percent) in SizePresets)
        {
            var option = new ToolStripMenuItem($"{label}  {percent}%")
            {
                Checked = percent == DefaultSizePercent
            };
            option.Click += (_, _) => SelectSize(percent, option, sizes);
            sizes.DropDownItems.Add(option);
        }
        _menu.Items.Add(sizes);
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add("退出团子", image: null, (_, _) => Close());
        ContextMenuStrip = _menu;
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var parameters = base.CreateParams;
            parameters.ExStyle |= LayeredSurface.LayeredWindowStyle;
            return parameters;
        }
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        var area = Screen.FromRectangle(Bounds).WorkingArea;
        var location = KeepOnScreen(new Point(area.Right - _surface.Width - 24,
            area.Bottom - _surface.Height - 24), _surface.Size, area);
        LayeredSurface.Present(Handle, location, _surface);
        UpdateBounds();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left)
            return;

        var cursor = Cursor.Position;
        _dragOffset = new Point(cursor.X - Left, cursor.Y - Top);
        Capture = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_dragOffset is not { } offset)
            return;

        var cursor = Cursor.Position;
        Location = new Point(cursor.X - offset.X, cursor.Y - offset.Y);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left || _dragOffset is null)
            return;

        var area = Screen.FromPoint(Cursor.Position).WorkingArea;
        Location = KeepOnScreen(Location, Size, area);
        _dragOffset = null;
        Capture = false;
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        if (!Capture)
            _dragOffset = null;
    }

    protected override bool ProcessCmdKey(ref Message message, Keys keys)
    {
        if (keys != Keys.Escape)
            return base.ProcessCmdKey(ref message, keys);

        Close();
        return true;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _menu.Dispose();
            _surface.Dispose();
        }
        base.Dispose(disposing);
    }

    private void SelectSize(int percent, ToolStripMenuItem option, ToolStripMenuItem sizes)
    {
        if (option.Checked)
            return;

        var nextSurface = CreateSurface(percent);
        var oldBounds = Bounds;
        // Padding is unchanged, so preserving the bottom edge also preserves the sprite baseline.
        var anchored = new Point(oldBounds.Left + oldBounds.Width / 2 - nextSurface.Width / 2,
            oldBounds.Bottom - nextSurface.Height);
        var location = KeepOnScreen(anchored, nextSurface.Size, Screen.FromRectangle(oldBounds).WorkingArea);
        try
        {
            LayeredSurface.Present(Handle, location, nextSurface);
        }
        catch (Win32Exception error)
        {
            nextSurface.Dispose();
            MessageBox.Show(this, error.Message, "无法调整团子大小", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        // UpdateLayeredWindow changes the HWND bounds without refreshing WinForms' cache.
        UpdateBounds();
        _surface.Dispose();
        _surface = nextSurface;
        foreach (ToolStripMenuItem item in sizes.DropDownItems)
            item.Checked = item == option;
    }

    private static Point KeepOnScreen(Point location, Size size, Rectangle area) => new(
        Math.Clamp(location.X, area.Left, Math.Max(area.Left, area.Right - size.Width)),
        Math.Clamp(location.Y, area.Top, Math.Max(area.Top, area.Bottom - size.Height)));

    private static Rectangle FindSpriteBounds(Bitmap image)
    {
        // The generated prototype sprite can have generous transparent margins.
        var minX = image.Width;
        var minY = image.Height;
        var maxX = -1;
        var maxY = -1;
        for (var y = 0; y < image.Height; y++)
        for (var x = 0; x < image.Width; x++)
        {
            if (image.GetPixel(x, y).A == 0)
                continue;
            minX = Math.Min(minX, x);
            minY = Math.Min(minY, y);
            maxX = Math.Max(maxX, x);
            maxY = Math.Max(maxY, y);
        }

        if (maxX < minX)
            throw new InvalidOperationException("原型图片完全透明。");
        return Rectangle.FromLTRB(minX, minY, maxX + 1, maxY + 1);
    }

    private Bitmap CreateSurface(int percent)
    {
        var scale = DefaultSpriteSize * (percent / 100d) / Math.Max(_spriteBounds.Width, _spriteBounds.Height);
        var width = Math.Max(1, (int)Math.Round(_spriteBounds.Width * scale));
        var height = Math.Max(1, (int)Math.Round(_spriteBounds.Height * scale));

        // Leave a few zero-alpha pixels around the dog to exercise OS hit testing.
        var surface = new Bitmap(width + 2 * PaddingSize, height + 2 * PaddingSize,
            PixelFormat.Format32bppPArgb);
        using var graphics = Graphics.FromImage(surface);
        graphics.Clear(Color.Transparent);
        graphics.CompositingMode = CompositingMode.SourceCopy;
        graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
        graphics.DrawImage(_image, new Rectangle(PaddingSize, PaddingSize, width, height),
            _spriteBounds, GraphicsUnit.Pixel);
        return surface;
    }
}
