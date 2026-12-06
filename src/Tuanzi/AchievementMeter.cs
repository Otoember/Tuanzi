namespace Tuanzi;

internal sealed class AchievementMeter : Control
{
    private readonly float _ratio;
    private readonly Color _fill;
    private readonly Color _track;

    public AchievementMeter(int value, int maximum, Color fill, Color track)
    {
        _ratio = maximum == 0 ? 0 : Math.Clamp(value / (float)maximum, 0, 1);
        _fill = fill;
        _track = track;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
            | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        AccessibleRole = AccessibleRole.ProgressBar;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (Width < 1 || Height < 1) return;
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using var empty = new SolidBrush(_track);
        using var filled = new SolidBrush(_fill);
        var radius = new SizeF(Height / 2f, Height / 2f);
        e.Graphics.FillRoundedRectangle(empty, ClientRectangle, radius);
        var width = (int)Math.Round(Width * _ratio);
        if (width > 0)
            e.Graphics.FillRoundedRectangle(filled, new Rectangle(0, 0, width, Height),
                new SizeF(Math.Min(radius.Width, width / 2f), radius.Height));
    }
}
