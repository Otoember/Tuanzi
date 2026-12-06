using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using Tuanzi.P1;

namespace Tuanzi;

internal sealed class PetWindow : Form
{
    public static readonly (string Label, int Value)[] Sizes = [("小", 75), ("标准", 100), ("大", 125), ("特大", 150)];
    private const int TransparentStyle = 0x20;
    private const int ExStyle = -20;
    private const int DragStartDistance = 6;
    private const int DragTurnDistance = 8;
    private readonly SpriteLibrary _sprites;
    private readonly System.Windows.Forms.Timer _frames = new() { Interval = 16 };
    private readonly Stopwatch _frameClock = new();
    private readonly Dictionary<string, Bitmap> _cache = new(StringComparer.Ordinal);
    private readonly Action<PetZone, ReactionOption> _pet;
    private readonly BehaviorOptions _behavior;
    private readonly ReactionSequence _clicks;
    private PetZone _pressedZone;
    private readonly Action _hoverPet;
    private readonly Action<Point> _rememberPosition;
    private readonly Action _openDashboard;
    private readonly Rectangle? _initial;
    private readonly System.Windows.Forms.Timer _hover = new() { Interval = 55 };
    private readonly Stopwatch _hoverClock = new();
    private SpriteOverlay? _hand;
    private Bitmap[]? _handFrames;
    private Point? _handAnchor;
    private DesktopSettings _settings;
    private Point? _dragStart;
    private Point _dragOffset;
    private int _dragDirectionX;
    private bool _dragLeft;
    private Stroll? _stroll;
    private bool _moved;
    private bool _ready;
    private bool _sceneMotion;
    private bool _idleGesture;
    private bool _sleeping;
    private string _pose = MotionPlan.Idle;
    private MotionFrame[]? _clip;
    private int _frame;
    private int _motionOrigin;
    private double _motionOffsetAtFrameStart;
    private sealed record Stroll(int Top, StrollPlan Plan);

    public PetWindow(SpriteLibrary sprites, DesktopSettings settings, BehaviorOptions behavior, Action<PetZone, ReactionOption> pet, Action hoverPet,
        Action<Point> rememberPosition, Action openDashboard)
    {
        _sprites = sprites;
        _settings = settings;
        _pet = pet;
        _behavior = behavior;
        _clicks = new ReactionSequence(behavior.RepeatSeconds);
        _hoverPet = hoverPet;
        _rememberPosition = rememberPosition;
        _openDashboard = openDashboard;
        Text = "团子桌宠";
        StartPosition = FormStartPosition.Manual;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        AutoScaleMode = AutoScaleMode.None;
        TopMost = settings.Topmost;
        Cursor = Cursors.Hand;
        KeyPreview = true;
        var size = CurrentBitmap.Size;
        Size = size;
        var area = Screen.FromPoint(System.Windows.Forms.Cursor.Position).WorkingArea;
        if (settings.HasPosition) _initial = new Rectangle(settings.X, settings.Y, size.Width, size.Height);
        Location = _initial is { } initial && Screen.AllScreens.Any(screen => screen.WorkingArea.IntersectsWith(initial))
            ? Clamp(initial.Location, size, Screen.FromRectangle(initial).WorkingArea)
            : DefaultPosition(size, area);
        _frames.Tick += (_, _) => Animate();
        _hover.Tick += (_, _) => AdvanceHover();
        SystemEvents.DisplaySettingsChanged += DisplayChanged;
    }

    internal bool IsBusy => _clip is not null || _dragStart is not null || _sceneMotion || _hover.Enabled || _stroll is not null;
    internal event Action? DirectInteractionStarted;
    internal float InteractionScale => _settings.Size / 100f;
    internal Point Ground => new(Left + Width / 2, Bottom - GroundPadding);
    internal string Pose => _pose;
    internal void PrepareEntrancePose(string pose) => _pose = pose;
    private int GroundPadding => (int)Math.Round(12 * InteractionScale);

    protected override CreateParams CreateParams
    {
        get
        {
            var settings = base.CreateParams;
            settings.ExStyle |= LayeredSurface.LayeredWindowStyle;
            if (_settings?.ClickThrough == true) settings.ExStyle |= TransparentStyle;
            return settings;
        }
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _ready = true;
        var point = _initial is { } initial && Screen.AllScreens.Any(screen => screen.WorkingArea.IntersectsWith(initial))
            ? initial.Location : DefaultPosition(CurrentBitmap.Size, Screen.FromPoint(Location).WorkingArea);
        Present(point);
    }

    public void UpdateSettings(DesktopSettings settings)
    {
        var old = _settings;
        var bounds = Bounds;
        _settings = settings;
        if (old.Topmost != settings.Topmost) TopMost = settings.Topmost;
        if (old.ClickThrough != settings.ClickThrough && IsHandleCreated)
        {
            StopHover();
            var style = GetWindowLong(Handle, ExStyle);
            SetWindowLong(Handle, ExStyle, settings.ClickThrough ? style | TransparentStyle : style & ~TransparentStyle);
            // Apply the changed extended style without changing position, size, focus, or stacking order.
            SetWindowPos(Handle, IntPtr.Zero, 0, 0, 0, 0, 0x37);
        }
        if (old.Size != settings.Size)
        {
            StopStroll();
            StopHover();
            ClearHandFrames();
            ClearCache();
            if (_ready)
            {
                var size = CurrentBitmap.Size;
                Present(new Point(bounds.Left + bounds.Width / 2 - size.Width / 2, bounds.Bottom - size.Height));
                ReanchorMotion();
            }
        }
        if (old.Activity != settings.Activity && settings.Activity == ActivityLevel.Off) StopAutonomous();
        if (!old.PositionLocked && settings.PositionLocked)
        {
            StopStroll();
            if (_dragStart is not null)
            {
                _dragStart = null;
                Capture = false;
                _frames.Stop();
                _clip = null;
                if (_moved) StartFrames(MotionPlan.LowerDrag(_pose, _dragLeft));
                else Settle();
            }
        }
    }

    internal void HidePet()
    {
        StopHover();
        StopStroll(settle: false);
        _dragStart = null;
        _idleGesture = false;
        Capture = false;
        _frames.Stop();
        _clip = null;
        var left = MotionPlan.FacesLeft(_pose);
        Hide();
        _pose = _sleeping ? MotionPlan.SleepingPose(left) : left ? MotionPlan.LeftIdle : MotionPlan.Idle;
    }

    internal void ShowPet()
    {
        // Refresh the alpha surface while hidden so the previous action never flashes on return.
        Present(Location);
        Show();
    }

    internal void SetSleeping(bool sleeping)
    {
        if (_sleeping == sleeping) return;
        _sleeping = sleeping;
        var left = MotionPlan.FacesLeft(_pose);
        if (!Visible || !_ready)
        {
            _pose = sleeping ? MotionPlan.SleepingPose(left) : left ? MotionPlan.LeftIdle : MotionPlan.Idle;
            return;
        }
        StopHover();
        StopStroll(settle: false);
        _dragStart = null;
        Capture = false;
        _frames.Stop();
        _clip = null;
        _idleGesture = false;
        StartFrames(sleeping ? MotionPlan.EnterSleep(_pose, left) : MotionPlan.CreateReaction(_pose, PetGesture.Yawn, left));
    }

    public void RecoverPosition()
    {
        if (_settings.PositionLocked) return;
        StopStroll();
        var area = Screen.FromPoint(System.Windows.Forms.Cursor.Position).WorkingArea;
        Present(DefaultPosition(CurrentBitmap.Size, area));
        ReanchorMotion();
    }

    public void Play(string clip)
    {
        if (_sleeping || _dragStart is not null || _sceneMotion || !_ready || !Visible)
            return;
        StopStroll(settle: false);
        StartFrames(MotionPlan.Create(_pose, _settings.PositionLocked && clip == "walk" ? "sit" : clip));
    }

    internal bool TryPlayGift()
    {
        if (!_ready || !Visible || _sleeping || IsBusy || ContextMenuStrip?.Visible == true) return false;
        Play(MotionPlan.GiftClip);
        return true;
    }

    internal bool TryStroll(Random random)
    {
        if (_sleeping || !_ready || !Visible || _settings.PositionLocked || _settings.Activity == ActivityLevel.Off
            || IsBusy || ContextMenuStrip?.Visible == true) return false;
        var area = Screen.FromRectangle(Bounds).WorkingArea;
        var destination = DesktopActivity.WalkDestination(Bounds, area, InteractionScale, random);
        if (destination is not int x) return false;
        _stroll = new Stroll(Top, new StrollPlan(Left, x, InteractionScale, MotionPlan.FacesLeft(_pose)));
        _frameClock.Restart();
        _frames.Start();
        return true;
    }

    internal void StopStroll(bool settle = true)
    {
        if (_stroll is not { } stroll) return;
        _stroll = null;
        _frames.Stop();
        if (settle) StartFrames(stroll.Plan.Halt(_pose));
    }

    private void StopAutonomous()
    {
        if (_stroll is not null) { StopStroll(); return; }
        if (!_idleGesture) return;
        _idleGesture = false;
        _frames.Stop();
        _clip = null;
        Settle();
    }

    private void StartFrames(MotionFrame[] frames)
    {
        if (frames.Length == 0) return;
        _idleGesture = false;
        _frames.Stop();
        _clip = frames;
        _frame = -1;
        AdvanceFrame();
        _frames.Start();
    }

    private void AdvanceFrame()
    {
        if (_clip is null) return;
        if (++_frame >= _clip.Length)
        {
            if (_dragStart is not null && _moved)
            {
                _clip = MotionPlan.DragLoop(_dragLeft);
                _frame = 0;
            }
            else
            {
                _frames.Stop();
                _clip = null;
                _idleGesture = false;
                return;
            }
        }

        _pose = _clip[_frame].Pose;
        Present(Location);
        _motionOrigin = Left;
        _motionOffsetAtFrameStart = 0;
        _frameClock.Restart();
    }

    private void Animate()
    {
        if (_stroll is { } stroll)
        {
            var sample = stroll.Plan.Sample(_frameClock.Elapsed.TotalMilliseconds);
            var position = new Point((int)Math.Round(sample.X), stroll.Top);
            if (_pose != sample.Pose)
            {
                _pose = sample.Pose;
                Present(position);
            }
            else if (Location != position)
            {
                Location = position;
            }
            if (sample.Finished) StopStroll(settle: false);
            return;
        }
        if (_clip is null) return;
        var frame = _clip[_frame];
        var elapsed = _frameClock.Elapsed.TotalMilliseconds;
        if (frame.Walking && !_settings.PositionLocked)
        {
            var offset = WalkOffset(Math.Min(elapsed, frame.Milliseconds)) - _motionOffsetAtFrameStart;
            var next = new Point(_motionOrigin + (int)Math.Round(offset), Top);
            var area = Screen.FromRectangle(Bounds).WorkingArea;
            if (next != Location) Location = Clamp(next, Size, area);
        }
        if (elapsed >= frame.Milliseconds) AdvanceFrame();
    }

    private void ReanchorMotion()
    {
        if (_clip is null || !_clip[_frame].Walking) return;
        _motionOrigin = Left;
        _motionOffsetAtFrameStart = WalkOffset(Math.Min(_frameClock.Elapsed.TotalMilliseconds, _clip[_frame].Milliseconds));
    }

    private double WalkOffset(double milliseconds) => milliseconds * MotionPlan.WalkPixelsPerSecond * _settings.Size / 100000d;

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        StopHover();
        if (_sleeping || e.Button != MouseButtons.Left) return;
        _dragLeft = MotionPlan.FacesLeft(_pose);
        _idleGesture = false;
        _pressedZone = ReactionMotion.Zone(e.Location, _sprites.InkBounds(_pose, _settings.Size), _pose);
        DirectInteractionStarted?.Invoke();
        StopStroll(settle: false);
        var point = System.Windows.Forms.Cursor.Position;
        _dragStart = point;
        _dragOffset = new Point(point.X - Left, point.Y - Top);
        _dragDirectionX = point.X;
        _moved = false;
        Capture = true;
        if (_clip is not null)
        {
            _frames.Stop();
            _clip = null;
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        FollowPointer();
        if (e.Button == MouseButtons.None) BeginHoverTracking();
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        BeginHoverTracking();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        StopHover();
    }

    private void BeginHoverTracking()
    {
        if (_sleeping || _hover.Enabled || !_ready || _settings.ClickThrough || _sceneMotion || _dragStart is not null) return;
        if (WindowFromPoint(System.Windows.Forms.Cursor.Position) != Handle) return;
        StopAutonomous();
        _hoverClock.Restart();
        _hover.Start();
    }

    private void AdvanceHover()
    {
        var pointer = System.Windows.Forms.Cursor.Position;
        if (_settings.ClickThrough || _sceneMotion || _dragStart is not null || ContextMenuStrip?.Visible == true
            || WindowFromPoint(pointer) != Handle)
        {
            StopHover();
            return;
        }
        var elapsed = _hoverClock.ElapsedMilliseconds;
        if (elapsed < 380) return;
        if (_handAnchor is null)
        {
            _handAnchor = PointToClient(pointer);
            _handFrames ??= new[] { -2, -1, 0, 1, 2, 1, 0, -1 }
                .Select(phase => SpriteOverlay.Palm(phase, InteractionScale)).ToArray();
            _hand ??= new SpriteOverlay("HoverPalm");
            _hoverPet();
        }
        var anchor = PointToScreen(_handAnchor.Value);
        var index = (int)((elapsed - 380) / 90 % _handFrames!.Length);
        var hand = _handFrames[index];
        _hand!.Display(hand, new Point(anchor.X - hand.Width / 2, anchor.Y - (int)Math.Round(42 * InteractionScale)));
    }

    private void StopHover()
    {
        _hover.Stop();
        _handAnchor = null;
        _hand?.Hide();
    }

    private void ClearHandFrames()
    {
        if (_handFrames is null) return;
        foreach (var frame in _handFrames) frame.Dispose();
        _handFrames = null;
    }

    private void FollowPointer()
    {
        if (_dragStart is not { } start) return;
        var point = System.Windows.Forms.Cursor.Position;
        var horizontal = point.X - start.X;
        if (!_moved && Math.Abs(horizontal) + Math.Abs(point.Y - start.Y) < DragStartDistance) return;
        var startLift = !_moved;
        _moved = true;
        if (_settings.PositionLocked) return;
        Location = new Point(point.X - _dragOffset.X, point.Y - _dragOffset.Y);
        var oldLeft = _dragLeft;
        (_dragLeft, _dragDirectionX) = DragDirection(_dragLeft, _dragDirectionX, point.X, startLift, InteractionScale);
        if (startLift || oldLeft != _dragLeft) StartFrames(MotionPlan.LiftOrTurnDrag(_pose, _dragLeft));
    }

    internal static (bool Left, int EdgeX) DragDirection(bool left, int edgeX, int pointerX, bool startLift, float scale)
    {
        if (startLift && Math.Abs(pointerX - edgeX) >= DragStartDistance) return (pointerX < edgeX, pointerX);
        // A stop or tiny jitter keeps the last direction. Only turn after moving back from the furthest point.
        edgeX = left ? Math.Min(edgeX, pointerX) : Math.Max(edgeX, pointerX);
        var distance = Math.Max(DragTurnDistance, (int)Math.Round(DragTurnDistance * scale));
        return (left ? pointerX - edgeX : edgeX - pointerX) >= distance ? (!left, pointerX) : (left, edgeX);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left || _dragStart is null) return;
        // Windows can coalesce mouse moves. Use the final point before releasing capture.
        FollowPointer();
        _dragStart = null;
        Capture = false;
        if (_settings.PositionLocked)
        {
            if (!_moved) ClickPart();
            else Settle();
            return;
        }
        if (_moved)
        {
            _frames.Stop();
            _clip = null;
            var area = Screen.FromPoint(System.Windows.Forms.Cursor.Position).WorkingArea;
            Present(Clamp(Location, CurrentBitmap.Size, area));
            _rememberPosition(Location);
            StartFrames(MotionPlan.LowerDrag(_pose, _dragLeft));
        }
        else
        {
            ClickPart();
        }
    }

    private void ClickPart()
    {
        var reaction = _behavior.Reaction(_pressedZone, _clicks.Next(_pressedZone, Environment.TickCount64));
        StartFrames(MotionPlan.CreateReaction(_pose, reaction.Gesture, _dragLeft));
        _pet(_pressedZone, reaction);
    }

    private void Settle()
    {
        var frames = MotionPlan.ReturnToIdle(_pose);
        if (frames.Length != 0) StartFrames(frames);
    }

    internal bool TryIdleGesture(PetGesture gesture)
    {
        if (_sleeping || !_ready || !Visible || _settings.Activity == ActivityLevel.Off || IsBusy || ContextMenuStrip?.Visible == true) return false;
        var left = MotionPlan.FacesLeft(_pose);
        StartFrames(MotionPlan.CreateReaction(_pose, gesture, left));
        _idleGesture = true;
        return true;
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        base.OnMouseCaptureChanged(e);
        if (Capture || _dragStart is null) return;
        _dragStart = null;
        _frames.Stop();
        _clip = null;
        if (!_ready) return;
        if (_moved && !_settings.PositionLocked) StartFrames(MotionPlan.LowerDrag(_pose, _dragLeft));
        else Settle();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Enter) { _openDashboard(); return true; }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private Bitmap CurrentBitmap
    {
        get
        {
            if (!_cache.TryGetValue(_pose, out var bitmap))
            {
                bitmap = _sprites.Render(_pose, _settings.Size);
                _cache.Add(_pose, bitmap);
            }
            return bitmap;
        }
    }

    internal void BeginSceneMotion()
    {
        _idleGesture = false;
        StopHover();
        StopStroll(settle: false);
        _frames.Stop();
        _clip = null;
        _sceneMotion = true;
    }

    internal void SetScenePose(Point ground, string pose)
    {
        if (!_sceneMotion || _settings.PositionLocked) return;
        var point = new Point(ground.X - Width / 2, ground.Y - Height + GroundPadding);
        if (pose != _pose)
        {
            _pose = pose;
            Present(point);
        }
        else if (point != Location)
        {
            var area = Screen.FromRectangle(new Rectangle(point, Size)).WorkingArea;
            Location = Clamp(point, Size, area);
        }
    }

    internal void EndSceneMotion()
    {
        if (!_sceneMotion) return;
        _sceneMotion = false;
        if (_dragStart is null && Visible && _ready) Settle();
    }

    private void Present(Point point)
    {
        var bitmap = CurrentBitmap;
        var area = Screen.FromRectangle(new Rectangle(point, bitmap.Size)).WorkingArea;
        LayeredSurface.Present(Handle, Clamp(point, bitmap.Size, area), bitmap);
        // Native layered updates do not refresh the cached WinForms bounds.
        UpdateBounds();
    }

    private void DisplayChanged(object? sender, EventArgs e)
    {
        if (IsHandleCreated && !IsDisposed)
            BeginInvoke(() =>
            {
                if (!_ready || !Visible) return;
                StopStroll();
                Present(Location);
                ReanchorMotion();
            });
    }

    private static Point DefaultPosition(Size size, Rectangle area) =>
        Clamp(new Point(area.Right - size.Width - 32, area.Bottom - size.Height - 32), size, area);

    private static Point Clamp(Point point, Size size, Rectangle area) => new(
        Math.Clamp(point.X, area.Left, Math.Max(area.Left, area.Right - size.Width)),
        Math.Clamp(point.Y, area.Top, Math.Max(area.Top, area.Bottom - size.Height)));

    private void ClearCache()
    {
        foreach (var image in _cache.Values) image.Dispose();
        _cache.Clear();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            SystemEvents.DisplaySettingsChanged -= DisplayChanged;
            _hover.Dispose();
            _hand?.Dispose();
            ClearHandFrames();
            _frames.Dispose();
            ClearCache();
        }
        base.Dispose(disposing);
    }

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] private static extern int GetWindowLong(IntPtr window, int index);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")] private static extern int SetWindowLong(IntPtr window, int index, int value);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr window, IntPtr after,
        int x, int y, int width, int height, uint flags);
    [DllImport("user32.dll")] private static extern IntPtr WindowFromPoint(Point point);
}
