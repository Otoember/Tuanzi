using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace Tuanzi;

internal sealed class OutingStage : Control
{
    private readonly SpriteLibrary _sprites;
    private readonly OutingArtwork _art;
    private readonly int _radius;
    private readonly Dictionary<string, Bitmap> _frames = new(StringComparer.Ordinal);
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 240 };
    private readonly Stopwatch _animation = new();
    private MotionFrame[] _clip = [];
    private OutingAction _action;
    private OutingAction? _queued;
    private Place? _place;
    private ImageAttributes? _lighting;
    private long _idleAt;
    private string _pose = MotionPlan.Idle;
    private Color _accent = Color.SaddleBrown;
    private bool _sleeping;
    private double _x = .40;
    private double _from, _to, _lift;
    private int _movingMs;

    public OutingStage(OutingArtwork art, SpriteLibrary sprites, int radius)
    {
        _art = art;
        _sprites = sprites;
        _radius = radius;
        Name = "OutingStage";
        AccessibleRole = AccessibleRole.Graphic;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint
            | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        _timer.Tick += (_, _) => Advance();
    }

    internal string Pose => _pose;
    internal double Position => _x;
    internal double Lift => _lift;

    public void ShowPlace(Place place, bool sleeping)
    {
        if (_place?.Id == place.Id && _sleeping == sleeping) return;
        if (_place?.Id != place.Id) _x = .40;
        _place = place;
        _sleeping = sleeping;
        _accent = ColorTranslator.FromHtml(place.Accent);
        _lighting?.Dispose();
        _lighting = null;
        if (place.Scene is { Light: < 1 } scene)
        {
            _lighting = new ImageAttributes();
            _lighting.SetColorMatrix(new ColorMatrix
            {
                Matrix00 = scene.Light, Matrix11 = scene.Light, Matrix22 = scene.Light
            });
        }
        AccessibleName = $"团子在{place.Name}的场景动画";
        _queued = null;
        _clip = [];
        _animation.Reset();
        _lift = 0;
        _pose = sleeping ? MotionPlan.SleepingPose(false) : MotionPlan.Idle;
        _idleAt = Environment.TickCount64 + 3500;
        _timer.Interval = 240;
        Invalidate();
    }

    public void Play(OutingAction action)
    {
        if (_sleeping) return;
        if (_clip.Length > 0)
        {
            _queued = action;
            return;
        }
        _action = action;
        _from = _x;
        var left = action == OutingAction.Walk ? _x > .56 : action != OutingAction.Hop && MotionPlan.FacesLeft(_pose);
        _to = Math.Clamp(_x + (left ? -.19 : .19), .27, .73);
        _clip = BuildClip(action, left);
        _movingMs = _clip.Where(frame => frame.Walking).Sum(frame => frame.Milliseconds);
        _animation.Restart();
        _timer.Interval = 30;
        Advance();
    }

    private MotionFrame[] BuildClip(OutingAction action, bool left)
    {
        if (action is not (OutingAction.Walk or OutingAction.Hop))
        {
            var gesture = action switch
            {
                OutingAction.Sniff => PetGesture.Sniff,
                OutingAction.Rest => PetGesture.Nap,
                OutingAction.Listen => PetGesture.Listen,
                OutingAction.Stretch => PetGesture.Stretch,
                OutingAction.Play => PetGesture.Shake,
                _ => PetGesture.Sit
            };
            return MotionPlan.CreateReaction(_pose, gesture, left);
        }

        var frames = MotionPlan.ReturnToIdle(_pose).ToList();
        var idle = left ? MotionPlan.LeftIdle : MotionPlan.Idle;
        if (MotionPlan.FacesLeft(_pose) != left)
        {
            for (var phase = 0; phase < 4; phase++) frames.Add(new(StrollPlan.TurnPose(left, phase / 4d), 88));
            frames.Add(new(idle, 90));
        }
        if (action == OutingAction.Hop)
        {
            frames.AddRange([new("entrance_crouch", 190), new("entrance_push", 100),
                new("entrance_air", 265, Walking: true), new("entrance_land", 160), new("stroll_plant_right", 105)]);
        }
        else
        {
            var facing = left ? "left" : "right";
            frames.Add(new("stroll_step_" + facing, 125, Walking: true));
            for (var step = 0; step < 8; step++)
                frames.Add(new(StrollPlan.WalkPose(left, step), 118, Walking: true));
            frames.Add(new("stroll_plant_" + facing, 125, Walking: true));
        }
        frames.Add(new(idle, 110));
        return frames.ToArray();
    }

    private void Advance()
    {
        if (_clip.Length == 0)
        {
            if (!_sleeping && _place is not null && Environment.TickCount64 >= _idleAt)
                Play(_place.Scene?.Action ?? OutingAction.Sit);
            return;
        }

        var time = (double)_animation.ElapsedMilliseconds;
        var moved = 0d;
        foreach (var frame in _clip)
        {
            if (time < frame.Milliseconds)
            {
                if (frame.Walking) moved += time;
                var progress = _movingMs == 0 ? 0 : moved / _movingMs;
                var position = _action == OutingAction.Walk ? progress * progress * (3 - 2 * progress) : progress;
                _x = _from + (_to - _from) * position;
                _lift = _action == OutingAction.Hop && frame.Walking ? Math.Sin(Math.PI * progress) : 0;
                _pose = frame.Pose;
                Invalidate();
                return;
            }
            time -= frame.Milliseconds;
            if (frame.Walking) moved += frame.Milliseconds;
        }
        _pose = _clip[^1].Pose;
        _x = _movingMs == 0 ? _from : _to;
        _lift = 0;
        _clip = [];
        _animation.Reset();
        _timer.Interval = 240;
        _idleAt = Environment.TickCount64 + 9500;
        Invalidate();
        if (_queued is { } queued)
        {
            _queued = null;
            Play(queued);
        }
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (Disposing || IsDisposed) return;
        if (Visible)
        {
            _timer.Start();
            if (_clip.Length > 0) _animation.Start();
        }
        else
        {
            _animation.Stop();
            _timer.Stop();
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (Visible) _timer.Start();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (_place is null || Width < 8 || Height < 8) return;
        var g = e.Graphics;
        using var outline = HomeSurface.Rounded(ClientRectangle, _radius);
        g.SetClip(outline, CombineMode.Intersect);
        _art.DrawScene(g, _place.Scene?.Artwork, ClientRectangle, _accent);
        var x = (int)Math.Round(Width * _x);
        var ground = (int)Math.Round(Height * (_place.Scene?.Ground ?? .82f));
        var size = (int)Math.Round(Height * .67);
        var elevation = (int)Math.Round(Height * .135 * _lift);
        var shadow = (int)Math.Round(size * (.69 - _lift * .20));
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var soft = new SolidBrush(Color.FromArgb(33, 39, 25, 19)))
            g.FillEllipse(soft, x - shadow / 2, ground - size / 24, shadow, size / 10);
        using (var contact = new SolidBrush(Color.FromArgb((int)(47 - 35 * _lift), 39, 25, 19)))
            g.FillEllipse(contact, x - shadow * .38f, ground - size * .021f, shadow * .76f, size * .046f);
        if (!_frames.TryGetValue(_pose, out var image))
            _frames[_pose] = image = _sprites.Render(_pose, 78);
        var bottomPadding = (int)Math.Round(size * 12d / SpriteLibrary.Canvas);
        var target = new Rectangle(x - size / 2, ground + bottomPadding - size - elevation, size, size);
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        if (_lighting is null) g.DrawImage(image, target);
        else g.DrawImage(image, target, 0, 0, image.Width, image.Height, GraphicsUnit.Pixel, _lighting);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer.Dispose();
            _lighting?.Dispose();
            foreach (var frame in _frames.Values) frame.Dispose();
        }
        base.Dispose(disposing);
    }
}
