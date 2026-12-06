using System.Drawing.Drawing2D;

namespace Tuanzi;

internal sealed class NotebookLeftPage : TableLayoutPanel
{
    private readonly int _inset;
    private readonly int _rightMargin;

    public NotebookLeftPage(int inset, int rightMargin)
    {
        _inset = inset;
        _rightMargin = rightMargin;
        DoubleBuffered = true;
        BackColor = NotebookSpread.LeftPaper;
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(NotebookSpread.LeftPaper);
        if (Width <= _inset * 3 || Height <= _inset * 4 || Parent is not { } notebook) return;
        var pagesTop = _inset;
        var pagesHeight = notebook.Height - 2 * _inset - 2;
        var pagesBottom = pagesTop + pagesHeight;
        var countTop = Controls["DiaryCharacterCount"]?.Top ?? Height;
        var maxLocalY = Math.Min(pagesBottom - _inset * 4 - Top, countTop - _inset * 0.4f);
        var rightEnd = Width - Math.Max(0, _inset * 3 - _rightMargin);
        using var rules = new Pen(NotebookSpread.Rules);
        for (var y = pagesTop + pagesHeight * .61f - Top; y < maxLocalY; y += _inset * 2.5f)
            g.DrawLine(rules, _inset * 2, y, rightEnd, y);
    }
}

internal sealed class NotebookSpread : TableLayoutPanel
{
    private readonly int _inset;
    internal static readonly Color Paper = Color.FromArgb(255, 248, 231);
    internal static readonly Color LeftPaper = Color.FromArgb(248, 237, 212);
    internal static readonly Color Ink = Color.FromArgb(66, 54, 41);
    internal static readonly Color Rules = Color.FromArgb(223, 207, 173);
    private static readonly Color Cover = Color.FromArgb(93, 105, 76);
    private static readonly Color RuleRed = Color.FromArgb(221, 185, 161);

    public NotebookSpread(int inset)
    {
        _inset = inset;
        DoubleBuffered = true;
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? BackColor);
        if (Width < 40 || Height < 40) return;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var cover = new Rectangle(1, 1, Width - 2, Height - 3);
        using (var shape = HomeSurface.Rounded(cover, _inset * 2))
        using (var fill = new SolidBrush(Cover))
            g.FillPath(fill, shape);

        var pages = new Rectangle(_inset, _inset, Width - 2 * _inset, Height - 2 * _inset - 2);
        var columns = GetColumnWidths();
        var spine = columns.Length > 0 ? Padding.Left + columns[0] : Width / 3;
        using (var edges = HomeSurface.Rounded(new Rectangle(pages.X, pages.Y + 3, pages.Width, pages.Height), _inset))
        using (var edgeColor = new SolidBrush(Color.FromArgb(215, 203, 174)))
            g.FillPath(edgeColor, edges);

        var state = g.Save();
        using var pageShape = HomeSurface.Rounded(pages, _inset);
        g.SetClip(pageShape, CombineMode.Intersect);
        using var left = new SolidBrush(LeftPaper);
        using var right = new SolidBrush(Paper);
        g.FillRectangle(left, pages.Left, pages.Top, spine - pages.Left, pages.Height);
        g.FillRectangle(right, spine, pages.Top, pages.Right - spine, pages.Height);

        using var fold = new LinearGradientBrush(new Rectangle(spine - _inset * 2, pages.Top, _inset * 4, pages.Height),
            LeftPaper, Paper, LinearGradientMode.Horizontal);
        fold.InterpolationColors = new ColorBlend
        {
            Positions = [0, .44f, .52f, 1],
            Colors = [LeftPaper, Color.FromArgb(218, 201, 173), Color.FromArgb(234, 220, 193), Paper]
        };
        g.FillRectangle(fold, spine - _inset * 2, pages.Top, _inset * 4, pages.Height);
        using var margin = new Pen(RuleRed);
        g.DrawLine(margin, spine + _inset * 2, pages.Top + _inset * 2, spine + _inset * 2, pages.Bottom - _inset * 2);

        using var ribbon = new SolidBrush(Color.FromArgb(178, 100, 73));
        var tab = pages.Left + _inset * 3;
        g.FillPolygon(ribbon, [new Point(tab, pages.Top), new Point(tab + _inset * 2, pages.Top),
            new Point(tab + _inset * 2, pages.Top + _inset * 3), new Point(tab + _inset, pages.Top + _inset * 2),
            new Point(tab, pages.Top + _inset * 3)]);
        g.Restore(state);
    }
}
