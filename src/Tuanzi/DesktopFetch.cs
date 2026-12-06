using System.Diagnostics;

namespace Tuanzi;

internal sealed class DesktopFetch(PetWindow pet, Action<string, bool> status, Lazy<MarketArtwork> artwork) : IDisposable
{
    private const int FlightTime = 520;
    private const int PickupTime = 420;
    private const int TurnTime = 320;
    private const int DropTime = 440;
    private readonly Stopwatch _clock = new();
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 16 };
    private TargetWindow? _aim;
    private SpriteOverlay? _ball;
    private Bitmap? _ballImage;
    private Round? _round;

    private sealed record Round(Point Home, Point Catch, Point Ball, Rectangle Area, bool StartsLeft, bool OutboundLeft,
        bool InboundLeft, double Distance, double TravelMilliseconds, float Scale, string? ToyName);

    public bool IsActive => _aim is not null || _round is not null;

    public void Aim(Item? toy, Func<Result> begin)
    {
        Cancel();
        var area = Screen.FromRectangle(pet.Bounds).WorkingArea;
        var aim = new TargetWindow(area, toy?.Name);
        _aim = aim;
        aim.FormClosed += (_, _) =>
        {
            if (_aim != aim) return;
            _aim = null;
            status(toy is null ? "已取消扔球。" : $"已取消抛出{toy.Name}。", true);
        };
        aim.TargetChosen += point =>
        {
            _aim = null;
            aim.Close();
            var result = begin();
            if (result.Success)
                Start(area, point, toy);
            else
                status(result.Message, false);
        };
        aim.Show();
        aim.Activate();
    }

    private void Start(Rectangle area, Point destination, Item? toy)
    {
        var home = pet.Ground;
        var scale = pet.InteractionScale;
        var left = destination.X < home.X;
        var inboundLeft = !left;
        var groundOffset = new Point(Scale(left ? -101 : 86, scale), Scale(-12, scale));
        var halfWidth = pet.Width / 2;
        var padding = Scale(12, scale);
        var minGroundY = area.Top + pet.Height - padding;
        var minGroundX = area.Left + halfWidth;
        var maxGroundX = Math.Max(minGroundX, area.Right - pet.Width + halfWidth);
        var homeX = Math.Clamp(home.X, minGroundX, maxGroundX);
        var catchPoint = new Point(
            Math.Clamp(destination.X - groundOffset.X, left ? minGroundX : homeX, left ? homeX : maxGroundX),
            Math.Clamp(destination.Y - groundOffset.Y, minGroundY, Math.Max(minGroundY, area.Bottom - padding)));
        // Keep the landing within reach of the muzzle, including near the pet and near a screen edge.
        var actualBall = Point.Add(catchPoint, new Size(groundOffset));
        if (catchPoint.X != home.X) inboundLeft = catchPoint.X > home.X;
        var distance = Math.Sqrt(Math.Pow(catchPoint.X - home.X, 2) + Math.Pow(catchPoint.Y - home.Y, 2));
        var distanceAtStandardSize = distance / scale;
        var travel = Math.Clamp(distanceAtStandardSize * 1000 / 490, 360, 4200);

        _round = new Round(home, catchPoint, actualBall, area, MotionPlan.FacesLeft(pet.Pose),
            left, inboundLeft, distanceAtStandardSize, travel, scale, toy?.Name);
        _ball ??= new SpriteOverlay("DesktopBall");
        var giftArt = toy is { GiftOnly: true, Illustration: { } illustration } ? artwork.Value.Get(illustration)?.Image : null;
        _ballImage = SpriteOverlay.Toy(Scale(giftArt is null ? 28 : 42, scale), toy?.Appearance, giftArt);
        pet.BeginSceneMotion();
        _timer.Tick += OnTick;
        _clock.Restart();
        Render(_round, 0);
        _timer.Start();
        status(toy is null ? "球扔出去了，团子正在追。" : $"团子正在追{toy.Name}。", true);
    }

    private void OnTick(object? sender, EventArgs e)
    {
        if (_round is { } round) Render(round, _clock.Elapsed.TotalMilliseconds);
    }

    private void Render(Round round, double elapsed)
    {
        if (elapsed < FlightTime)
        {
            var progress = elapsed / FlightTime;
            var start = Mouth(round.Home, round.OutboundLeft, round.Scale);
            var point = Between(start, round.Ball, progress);
            var height = Math.Clamp(Math.Min(start.Y, round.Ball.Y) - round.Area.Top - 24, 0, Scale(90, round.Scale));
            point.Y -= (int)Math.Round(Math.Sin(progress * Math.PI) * height);
            if (round.StartsLeft != round.OutboundLeft && elapsed >= FlightTime - TurnTime)
                pet.SetScenePose(round.Home, StrollPlan.TurnPose(round.OutboundLeft, (elapsed - FlightTime + TurnTime) / TurnTime));
            ShowBall(round, point);
            return;
        }

        elapsed -= FlightTime;
        if (elapsed < round.TravelMilliseconds)
        {
            var progress = Ease(elapsed / round.TravelMilliseconds);
            pet.SetScenePose(Between(round.Home, round.Catch, progress), TravelPose(round.OutboundLeft, round.Distance, progress));
            ShowBall(round, round.Ball);
            return;
        }

        elapsed -= round.TravelMilliseconds;
        if (elapsed < PickupTime)
        {
            var lift = Math.Clamp((elapsed - 155) / (PickupTime - 155), 0, 1);
            pet.SetScenePose(round.Catch, Facing(lift < .35 ? "fetch_down" : "fetch_hold", round.OutboundLeft));
            ShowBall(round, Between(round.Ball, Mouth(round.Catch, round.OutboundLeft, round.Scale), Ease(lift)));
            return;
        }

        elapsed -= PickupTime;
        if (elapsed < TurnTime)
        {
            var pose = StrollPlan.TurnPose(round.InboundLeft, elapsed / TurnTime);
            pet.SetScenePose(round.Catch, pose);
            ShowBall(round, CarryPoint(round.Catch, pose, round.Scale));
            return;
        }

        elapsed -= TurnTime;
        if (elapsed < round.TravelMilliseconds)
        {
            var progress = Ease(elapsed / round.TravelMilliseconds);
            var pose = TravelPose(round.InboundLeft, round.Distance, progress);
            pet.SetScenePose(Between(round.Catch, round.Home, progress), pose);
            ShowBall(round, CarryPoint(pet.Ground, pose, round.Scale));
            return;
        }

        elapsed -= round.TravelMilliseconds;
        if (elapsed < DropTime)
        {
            var pose = Facing(elapsed < 150 ? "fetch_hold" : elapsed < 320 ? "fetch_down" : "stroll_plant", round.InboundLeft);
            pet.SetScenePose(round.Home, pose);
            var release = Point.Add(round.Home, new Size(Scale(round.InboundLeft ? -87 : 87, round.Scale), Scale(-12, round.Scale)));
            ShowBall(round, Between(Mouth(round.Home, round.InboundLeft, round.Scale), release,
                Ease(Math.Clamp((elapsed - 90) / 210, 0, 1))));
            return;
        }

        Cancel();
        status(round.ToyName is null ? "团子把球捡回来了。" : $"团子把{round.ToyName}捡回来了。", true);
    }

    private void ShowBall(Round round, Point center)
    {
        var bitmap = _ballImage!;
        var position = new Point(
            Math.Clamp(center.X - bitmap.Width / 2, round.Area.Left, Math.Max(round.Area.Left, round.Area.Right - bitmap.Width)),
            Math.Clamp(center.Y - bitmap.Height / 2, round.Area.Top, Math.Max(round.Area.Top, round.Area.Bottom - bitmap.Height)));
        _ball!.Display(bitmap, position);
    }

    public void Cancel()
    {
        var aim = _aim;
        _aim = null;
        aim?.Close();
        if (_round is null) return;
        _round = null;
        _timer.Stop();
        _timer.Tick -= OnTick;
        _ball?.Hide();
        _ballImage?.Dispose();
        _ballImage = null;
        pet.EndSceneMotion();
    }

    public void Dispose()
    {
        Cancel();
        _timer.Dispose();
        _ball?.Dispose();
    }

    private static int Scale(int value, float zoom) => (int)Math.Round(value * zoom);
    private static string Facing(string pose, bool left) => pose + (left ? "_left" : "_right");
    private static Point Mouth(Point ground, bool left, float zoom) =>
        Point.Add(ground, new Size(Scale(left ? -91 : 90, zoom), Scale(-99, zoom)));

    internal static string TravelPose(bool left, double distance, double progress)
    {
        var step = Math.Min(7, distance * .1);
        var along = progress * distance;
        if (along <= step || distance - along <= step)
            return Facing(distance < 1 ? "stroll_plant" : "stroll_step", left);

        // At a run the legs cover more distance per stride than during a stroll.
        var strides = Math.Max(1, Math.Round(distance / 142));
        var phase = (int)((along - step) / (distance - 2 * step) * strides * 4);
        return StrollPlan.WalkPose(left, phase);
    }

    internal static Point CarryPoint(Point ground, string pose, float zoom)
    {
        // Muzzle locations measured relative to the standing ground anchor at 100%.
        var (x, y) = pose switch
        {
            "stroll_front_quarter_right" => (93, -107),
            "stroll_front_right" => (38, -103),
            "stroll_front_left" => (-31, -104),
            "stroll_front_quarter_left" => (-97, -107),
            "stroll_step_right" => (91, -99),
            "stroll_step_left" => (-94, -99),
            _ => MotionPlan.FacesLeft(pose) ? (-101, -96) : (99, -96)
        };
        return Point.Add(ground, new Size(Scale(x, zoom), Scale(y, zoom)));
    }

    private static double Ease(double fraction) => fraction * fraction * (3 - 2 * fraction);
    private static Point Between(Point start, Point end, double fraction) => new(
        start.X + (int)Math.Round((end.X - start.X) * fraction),
        start.Y + (int)Math.Round((end.Y - start.Y) * fraction));

    private sealed class TargetWindow : Form
    {
        internal event Action<Point>? TargetChosen;

        public TargetWindow(Rectangle area, string? toyName)
        {
            Name = "DesktopBallTarget";
            Text = "选择扔球落点";
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            Cursor = Cursors.Cross;
            BackColor = Color.FromArgb(27, 62, 73);
            Opacity = .36;
            Bounds = area;

            var help = new Label
            {
                Text = toyName is null ? "点击桌面选落点   ·   Esc 或右键取消"
                    : $"为{toyName}选择落点   ·   Esc 或右键取消",
                AutoSize = false, Height = 64, Dock = DockStyle.Top,
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.White, UseMnemonic = false
            };
            help.MouseUp += (_, e) => HandleTarget(e, help.PointToScreen(e.Location));
            Controls.Add(help);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            HandleTarget(e, PointToScreen(e.Location));
        }

        private void HandleTarget(MouseEventArgs e, Point screen)
        {
            if (e.Button == MouseButtons.Left) TargetChosen?.Invoke(screen);
            else if (e.Button == MouseButtons.Right) Close();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape) { Close(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            if (!Disposing && !IsDisposed && Visible) Close();
        }
    }
}
