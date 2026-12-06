using System.Runtime.InteropServices;

namespace Tuanzi;

internal sealed partial class TuanziContext : ApplicationContext
{
    private readonly GameSession _game;
    private readonly SpriteLibrary _sprites;
    private readonly LocalStore<DesktopSettings> _store;
    private readonly NotifyIcon _tray;
    private readonly ContextMenuStrip _menu = new();
    private readonly PetWindow _window;
    private readonly ToolStripMenuItem _visibilityItem;
    private readonly DesktopFetch _fetch;
    private readonly Lazy<MarketArtwork> _marketArtwork = new();
    private readonly Icon _icon;
    private readonly System.Windows.Forms.Timer _autonomous;
    private Dashboard? _dashboard;
    private EntranceAnimation? _entrance;
    private DesktopSettings _settings;
    private string? _lastMessage;
    private PetGesture? _lastIdleGesture;
    private int _pendingGiftAnimations;

    public TuanziContext(GameSession game, string settingsFile, SpriteLibrary sprites, bool welcome, EntranceKind? entrance = null)
    {
        _game = game;
        _sprites = sprites;
        _store = new LocalStore<DesktopSettings>(settingsFile, DesktopSettings.CurrentVersion,
            value => value.SchemaVersion == DesktopSettings.CurrentVersion
                && PetWindow.Sizes.Any(size => size.Value == value.Size)
                && Enum.IsDefined(value.Activity) && (!value.PositionLocked || value.HasPosition));
        _settings = _store.Load(() => new DesktopSettings(), DesktopSettings.Migrate);
        _lastMessage = game.Notice ?? _store.Notice;
        _icon = CreateIcon(sprites);
        _window = new PetWindow(sprites, _settings, game.Content.Behavior, ReactToClick, () => Run(_game.Pet, animate: false),
            RememberPosition, OpenDashboard)
        {
            Icon = _icon,
            ContextMenuStrip = _menu
        };
        _fetch = new DesktopFetch(_window, ShowFetchStatus, _marketArtwork);
        _window.DirectInteractionStarted += _fetch.Cancel;
        _visibilityItem = ConfigureMenu();
        _tray = new NotifyIcon { Icon = _icon, Text = "团子桌宠", ContextMenuStrip = _menu, Visible = true };
        _tray.DoubleClick += (_, _) => OpenDashboard();

        _autonomous = new System.Windows.Forms.Timer();
        _autonomous.Tick += (_, _) => OnActivityDue();
        if (welcome || _lastMessage is not null)
            _window.Shown += (_, _) => _window.BeginInvoke(OpenDashboard);
        if (entrance is { } kind && !_settings.PositionLocked && !game.IsSleeping)
        {
            _entrance = new EntranceAnimation(kind, sprites, Screen.FromRectangle(_window.Bounds).WorkingArea,
                _window.Ground, _settings.Size, _settings.Topmost, FinishEntrance);
            _entrance.Start();
        }
        else ShowDesktopPet();
        ScheduleActivity();
        _careTimer.Tick += (_, _) => { CheckFestivalGifts(); PulseCare(); };
        _careTimer.Start();
        CheckFestivalGifts();
        SyncCarePresentation();
    }

    private void FinishEntrance()
    {
        if (_entrance is not { } entrance) return;
        _entrance = null;
        _window.PrepareEntrancePose(entrance.IdlePose);
        entrance.Dispose();
        ShowDesktopPet();
        ScheduleActivity();
        SyncCarePresentation();
    }

    private void ShowDesktopPet()
    {
        // Application.Run displays the main form automatically. Register it only after the entrance.
        MainForm = _window;
        _window.Show();
    }

    private void ScheduleActivity()
    {
        _autonomous.Stop();
        if (!_window.Visible || DesktopActivity.NextDelay(_settings.Activity, Random.Shared) is not int delay) return;
        _autonomous.Interval = delay;
        _autonomous.Start();
    }

    private void OnActivityDue()
    {
        if (!_game.IsSleeping && _window.Visible && !_window.IsBusy && _settings.Activity != ActivityLevel.Off && !_fetch.IsActive)
        {
            var random = Random.Shared;
            var mood = _game.Mood;
            var walked = !_settings.PositionLocked && mood != "困倦" && random.Next(3) == 0 && _window.TryStroll(random);
            if (!walked)
            {
                var gesture = DesktopActivity.ChooseGesture(_game.Content.Behavior.Idle, mood, random, _lastIdleGesture);
                if (_window.TryIdleGesture(gesture)) _lastIdleGesture = gesture;
            }
        }
        ScheduleActivity();
    }

    private void ReactToClick(PetZone zone, ReactionOption reaction)
    {
        PulseCare(force: true);
        var result = _game.Touch(zone, reaction.Text);
        ShowResult(result, result.Success ? reaction.Text : null);
    }

    private ToolStripMenuItem ConfigureMenu()
    {
        Add("打开团子的小窝", OpenDashboard);
        var visibility = Add("暂时隐藏团子", () => SetPetVisible(!_window.Visible));
        Add("在桌面扔球", () => StartFetch(null));
        var cancel = Add("取消扔球", () => { _fetch.Cancel(); ShowStatus("已结束扔球。", true); });
        var sizes = new ToolStripMenuItem("大小");
        var selections = new List<(ToolStripMenuItem MenuItem, int Percent)>();
        foreach (var (label, value) in PetWindow.Sizes)
        {
            var option = new ToolStripMenuItem($"{label}  {value}%");
            option.Click += (_, _) => Resize(value);
            selections.Add((option, value));
            sizes.DropDownItems.Add(option);
        }
        _menu.Items.Add(sizes);
        var topmost = Add("保持置顶", () => SaveSettings(_settings with { Topmost = !_settings.Topmost }));
        var activity = new ToolStripMenuItem("活跃程度");
        foreach (var option in DesktopActivity.Options)
        {
            var choice = new ToolStripMenuItem(option.Label) { Tag = option.Level };
            choice.Click += (_, _) => SaveSettings(_settings with { Activity = option.Level });
            activity.DropDownItems.Add(choice);
        }
        _menu.Items.Add(activity);
        var lockPosition = Add("锁定当前位置", TogglePositionLock);
        var pass = Add("整只鼠标穿透", () => SaveSettings(_settings with { ClickThrough = !_settings.ClickThrough }));
        Add("找回团子", Recover);
        _menu.Items.Add(new ToolStripSeparator());
        Add("退出团子", () => _window.Close());
        _menu.Opening += (_, _) =>
        {
            FinishEntrance();
            cancel.Visible = _fetch.IsActive;
            topmost.Checked = _settings.Topmost;
            lockPosition.Checked = _settings.PositionLocked;
            foreach (ToolStripMenuItem item in activity.DropDownItems)
                item.Checked = (ActivityLevel)item.Tag! == _settings.Activity;
            pass.Checked = _settings.ClickThrough;
            foreach (var (item, value) in selections) item.Checked = value == _settings.Size;
        };
        return visibility;
    }

    private ToolStripMenuItem Add(string caption, Action action)
    {
        var item = new ToolStripMenuItem(caption);
        item.Click += (_, _) => action();
        _menu.Items.Add(item);
        return item;
    }

    private void Resize(int value)
    {
        if (value == _settings.Size) return;
        var next = _settings with { Size = value };
        if (next.HasPosition)
        {
            var bounds = _window.Bounds;
            var size = (int)Math.Round(SpriteLibrary.Canvas * (value / 100d));
            next = next with { X = bounds.Left + bounds.Width / 2 - size / 2, Y = bounds.Bottom - size };
        }
        SaveSettings(next);
    }

    private void SetPetVisible(bool visible)
    {
        if (_window.Visible == visible) return;
        if (visible)
        {
            _window.ShowPet();
        }
        else
        {
            _fetch.Cancel();
            _window.HidePet();
        }
        _visibilityItem.Text = visible ? "暂时隐藏团子" : "显示团子";
        ScheduleActivity();
        SyncCarePresentation();
    }

    private void Recover()
    {
        _fetch.Cancel();
        _window.RecoverPosition();
        SaveSettings(_settings with { ClickThrough = false, HasPosition = true, X = _window.Left, Y = _window.Top }, quietly: true);
        // Recovery is available even if a damaged settings file makes saving read-only.
        if (_settings.ClickThrough)
        {
            _settings = _settings with { ClickThrough = false };
            _window.UpdateSettings(_settings);
        }
        SetPetVisible(true);
    }

    private void TogglePositionLock()
    {
        var next = _settings.PositionLocked
            ? _settings with { PositionLocked = false }
            : _settings with { PositionLocked = true, HasPosition = true, X = _window.Left, Y = _window.Top };
        SaveSettings(next);
    }

    private void RememberPosition(Point point)
    {
        PulseCare(force: true);
        _game.RecordDrag();
        SaveSettings(_settings with { HasPosition = true, X = point.X, Y = point.Y }, quietly: true);
    }

    private void SaveSettings(DesktopSettings next, bool quietly = false)
    {
        if (next == _settings) return;
        try { _store.Save(next); }
        catch (Exception ex) when (LocalStore<DesktopSettings>.IsFileError(ex))
        {
            ShowStatus(_store.Notice ?? "无法保存桌面设置。", false);
            if (!quietly) OpenDashboard();
            return;
        }
        if (next.Size != _settings.Size || next.ClickThrough != _settings.ClickThrough || next.PositionLocked) _fetch.Cancel();
        var reschedule = next.Activity != _settings.Activity || next.PositionLocked != _settings.PositionLocked;
        _settings = next;
        _window.UpdateSettings(next);
        if (reschedule) ScheduleActivity();
    }

    private void StartFetch(string? toy)
    {
        PulseCare(force: true);
        if (_settings.PositionLocked)
        {
            ShowFetchStatus("团子的位置已锁定。先在右键菜单解除锁定，再扔球。", false);
            return;
        }
        var item = toy is null ? null : _game.Content.Items.FirstOrDefault(entry => entry.Id == toy && entry.Kind == ItemKind.Toy);
        if (toy is not null && (item is null || _game.State.Inventory.GetValueOrDefault(toy) == 0))
        {
            ShowFetchStatus("背包里没有这件玩具。", false);
            return;
        }
        if (_game.CheckPlay() is { } blocked)
        {
            ShowFetchStatus(blocked.Message, false);
            return;
        }
        SetPetVisible(true);
        _dashboard?.Hide();
        // Let the right-click menu release activation before displaying the target picker.
        _window.BeginInvoke(() =>
        {
            if (_window.Visible && !_settings.PositionLocked) _fetch.Aim(item, () =>
            {
                PulseCare(force: true);
                var result = toy is null ? _game.Play() : _game.Use(toy);
                NotifyUnlock(result);
                return result;
            });
        });
    }

    private void ShowFetchStatus(string message, bool success)
    {
        ShowStatus(message, success);
        if (!success) OpenDashboard();
    }

    private Result Run(Func<Result> action) => Run(action, animate: true);

    private Result Run(Func<Result> action, bool animate)
    {
        if (_fetch.IsActive) _fetch.Cancel();
        PulseCare(force: true);
        var result = action();
        if (result.Success)
        {
            if (animate && !_game.IsSleeping && result.Pose is { } pose && pose != MotionPlan.GiftClip) _window.Play(pose);
        }
        SyncCarePresentation();
        ShowResult(result);
        return result;
    }


    private void ShowResult(Result result, string? display = null)
    {
        ShowStatus(display ?? result.Message, result.Success);
        NotifyUnlock(result);
        if (result is { Success: true, Pose: MotionPlan.GiftClip })
        {
            _pendingGiftAnimations++;
            PlayPendingGift();
        }
    }

    private void PlayPendingGift()
    {
        if (_pendingGiftAnimations > 0 && !_game.IsSleeping && _window.TryPlayGift()) _pendingGiftAnimations--;
    }

    private void NotifyUnlock(Result result)
    {
        if (result.Unlocks is not { Length: > 0 } names) return;
        _tray.ShowBalloonTip(3000, "成就解锁", string.Join(" · ", names), ToolTipIcon.Info);
    }

    private void ShowStatus(string message, bool success)
    {
        _lastMessage = message;
        if (_dashboard?.Visible == true)
            _dashboard.RefreshState(message, success);
    }

    private void OpenDashboard()
    {
        FinishEntrance();
        if (_dashboard is null || _dashboard.IsDisposed)
            _dashboard = new Dashboard(_game, Run, StartFetch, _lastMessage, _icon, _marketArtwork.Value,
                _sprites, action => Run(action, animate: false));
        else if (!_dashboard.Visible)
            _dashboard.RefreshState(_lastMessage);

        if (_dashboard.WindowState == FormWindowState.Minimized) _dashboard.WindowState = FormWindowState.Normal;
        _dashboard.Show();
        _dashboard.Activate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (_entrance is { } entrance)
            {
                _entrance = null;
                entrance.Dispose();
                _window.Dispose();
            }
            _careTimer.Stop();
            PulseCare(force: true, refresh: false);
            _careTimer.Dispose();
            _snore?.Dispose();
            _autonomous.Dispose();
            _fetch.Dispose();
            _tray.Visible = false;
            _tray.Dispose();
            _dashboard?.Dispose();
            if (_marketArtwork.IsValueCreated) _marketArtwork.Value.Dispose();
            _menu.Dispose();
            _icon.Dispose();
        }
        base.Dispose(disposing);
    }

    private static Icon CreateIcon(SpriteLibrary sprites)
    {
        using var original = sprites.Render("portrait", 100);
        using var small = new Bitmap(original, new Size(48, 48));
        var handle = small.GetHicon();
        try { return (Icon)Icon.FromHandle(handle).Clone(); }
        finally { DestroyIcon(handle); }
    }

    [DllImport("user32.dll")] private static extern bool DestroyIcon(IntPtr icon);
}
