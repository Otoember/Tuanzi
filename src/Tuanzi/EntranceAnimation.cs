using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace Tuanzi;

internal enum EntranceKind { March, Wiggle, Scooter }

internal sealed class EntranceAnimation : IDisposable
{
    private const double MarchPlaybackRate = .75;
    private const int ScooterArrival = 2550;
    private const int JumpStart = 3480;
    private const int JumpEnd = 4310;
    private static readonly string[] BowCycle = ["entrance_bow_center", "entrance_bow_left", "entrance_bow_center", "entrance_bow_right"];
    private readonly SpriteOverlay _overlay = new("TuanziEntrance");
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 24 };
    private readonly Stopwatch _clock = new();
    private readonly Dictionary<string, Bitmap> _dogFrames = new(StringComparer.Ordinal);
    private readonly SpriteLibrary _sprites;
    private readonly EntranceKind _kind;
    private readonly Rectangle _area;
    private readonly Point _home;
    private readonly int _size;
    private readonly bool _facesLeft;
    private readonly int _marchStart;
    private readonly int _marchSteps;
    private readonly double _marchTime;
    private readonly Action _finish;
    private Bitmap? _surface;

    public EntranceAnimation(EntranceKind kind, SpriteLibrary sprites, Rectangle area, Point home, int size, bool topmost, Action finish)
    {
        _kind = kind;
        _sprites = sprites;
        _area = area;
        _home = home;
        _size = size;
        _finish = finish;
        _overlay.TopMost = topmost;
        _facesLeft = kind == EntranceKind.March && home.X > area.Left + area.Width / 2;
        _marchStart = _facesLeft ? area.Right + Scale(125) : area.Left - Scale(125);
        var marchCycles = Math.Max(2, (int)Math.Round(Math.Abs(home.X - _marchStart) / (double)Scale(97)));
        _marchSteps = 2 * marchCycles;
        _marchTime = Math.Clamp(marchCycles * 950d, 2600, 6300) / MarchPlaybackRate;
        _timer.Tick += (_, _) => Tick();
    }

    public string IdlePose => _facesLeft ? MotionPlan.LeftIdle : MotionPlan.Idle;

    public static EntranceKind Choose(int roll) => roll < 60 ? EntranceKind.March : roll < 90 ? EntranceKind.Wiggle : EntranceKind.Scooter;

    public void Start()
    {
        _clock.Start();
        _timer.Start();
    }

    private void Tick()
    {
        var time = _clock.Elapsed.TotalMilliseconds;
        var duration = _kind switch { EntranceKind.March => _marchTime + 440, EntranceKind.Wiggle => 4250, _ => 5460 };
        if (time >= duration)
        {
            _finish();
            return;
        }
        switch (_kind)
        {
            case EntranceKind.March: March(time); break;
            case EntranceKind.Wiggle: Wiggle(time); break;
            case EntranceKind.Scooter: Scooter(time); break;
        }
    }

    private void March(double time)
    {
        var facing = _facesLeft ? "left" : "right";
        if (time >= _marchTime)
        {
            Draw(time < _marchTime + 180 ? "stroll_plant_" + facing : IdlePose, _home, 0);
            return;
        }

        var count = Ease(time / _marchTime) * _marchSteps;
        var whole = (int)count;
        var (frame, travel) = MarchStep(whole, count - whole);
        var x = Mix(_marchStart, _home.X, (whole + travel) / _marchSteps);
        Draw($"march_{frame}_{facing}", new Point(x, _home.Y), 0);
    }

    internal static (int Frame, double Travel) MarchStep(int step, double phase)
    {
        const double touchdown = .80;
        var frame = phase < .17 ? 0 : phase < .46 ? 1 : phase < touchdown ? 2 : 3;
        var moving = Math.Min(1, phase / touchdown);
        // Complete each advance before touchdown. Hold the last drawing at that footprint before transferring weight.
        var travel = (moving + Ease(moving)) / 2;
        return (frame + step % 2 * 4, travel);
    }

    private void Wiggle(double time)
    {
        var rise = Math.Min(1, time / 850);
        var y = Mix(_area.Bottom + Scale(195), _home.Y, 1 - Math.Pow(1 - rise, 3)) - Scale(42 * Math.Sin(Math.PI * rise));
        var pose = time switch
        {
            < 910 => "entrance_rear", < 1020 => "entrance_bow_center",
            < 3000 => BowCycle[(int)((time - 1020) / 165) % BowCycle.Length],
            < 3100 => "entrance_bow_center", < 3230 => "entrance_bow_first_turn", < 3370 => "entrance_bow_threequarter",
            < 3500 => "entrance_bow_turn", < 3640 => "entrance_bow_side", < 3800 => "lie_ready",
            < 3970 => "stroll_plant_right", _ => IdlePose
        };
        Draw(pose, new Point(_home.X, y), 0);
    }

    private void Scooter(double time)
    {
        var launchX = _home.X - Scale(270);
        var departure = Math.Clamp((time - JumpEnd - 115) / 930, 0, 1);
        var deck = time < ScooterArrival
            ? Mix(_area.Left - Scale(262), launchX, Ease(time / ScooterArrival))
            : launchX + Mix(0, _area.Right - launchX + Scale(330), departure * departure);
        var parkedWheels = _home.Y - Scale(12);
        var wheels = parkedWheels - Scale(28 * departure);
        var deckHeight = Scale(64);
        var dog = new Point(deck, wheels - deckHeight);
        var pose = "lie_low";
        var tilt = 0d;
        var shield = 1d;
        if (time >= JumpStart)
        {
            var p = Math.Min(1, (time - JumpStart) / (JumpEnd - JumpStart));
            var forward = Ease(p);
            dog = new Point(Mix(launchX, _home.X, forward), Mix(parkedWheels - deckHeight, _home.Y, forward)
                - Scale(82 * Math.Sin(Math.PI * p)));
            tilt = -7 * Math.Sin(2 * Math.PI * p);
            shield = 1 - Ease(Math.Clamp((p - .08) / .23, 0, 1));
            pose = p < .26 ? "entrance_push" : p < .86 ? "entrance_air" : time < JumpEnd + 175 ? "entrance_land"
                : time < JumpEnd + 330 ? "stroll_step_right" : time < JumpEnd + 490 ? "stroll_plant_right" : IdlePose;
        }
        else if (time >= ScooterArrival + 410) pose = "entrance_crouch";

        var vehicle = _sprites.EntranceScooter;
        var scooter = new Rectangle(deck - Scale(295), wheels - Scale(vehicle.Height * .87),
            Scale(vehicle.Width * .87), Scale(vehicle.Height * .87));
        Draw(pose, dog, tilt, scooter, shield);
    }

    private void Draw(string pose, Point feet, double angle, Rectangle scooter = default, double shield = 0)
    {
        if (!_dogFrames.TryGetValue(pose, out var dog)) _dogFrames[pose] = dog = _sprites.Render(pose, _size);
        var dogBounds = new Rectangle(feet.X - dog.Width / 2, feet.Y - dog.Height + Scale(12), dog.Width, dog.Height);
        var view = dogBounds;
        if (Math.Abs(angle) > .01) view.Inflate(Scale(35), Scale(35));
        if (!scooter.IsEmpty) view = Rectangle.Union(view, scooter);
        view.Intersect(_area);
        if (view.Width <= 0 || view.Height <= 0) return;

        var frame = new Bitmap(view.Width, view.Height, PixelFormat.Format32bppPArgb);
        using (var art = Graphics.FromImage(frame))
        {
            art.InterpolationMode = InterpolationMode.HighQualityBicubic;
            art.TranslateTransform(-view.X, -view.Y);
            if (!scooter.IsEmpty) art.DrawImage(_sprites.EntranceScooter, scooter);
            var saved = art.Save();
            art.TranslateTransform(feet.X, feet.Y);
            art.RotateTransform((float)angle);
            art.DrawImage(dog, dogBounds.X - feet.X, dogBounds.Y - feet.Y, dog.Width, dog.Height);
            art.Restore(saved);
            if (shield > 0)
            {
                var edge = scooter.Right - (int)(scooter.Width * .337 * shield);
                art.SetClip(Rectangle.FromLTRB(edge, scooter.Top + (int)(scooter.Height * .46), scooter.Right, scooter.Bottom));
                art.DrawImage(_sprites.EntranceScooter, scooter);
            }
        }
        _overlay.Display(frame, view.Location);
        _surface?.Dispose();
        _surface = frame;
    }

    private int Scale(double value) => (int)Math.Round(value * _size / 100);
    private static int Mix(int start, int end, double progress) => (int)Math.Round(start + (end - start) * progress);
    private static double Ease(double p) => p * p * (3 - 2 * p);

    public void Dispose()
    {
        _timer.Dispose();
        _overlay.Dispose();
        _surface?.Dispose();
        foreach (var dog in _dogFrames.Values) dog.Dispose();
    }
}
