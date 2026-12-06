using System.Diagnostics;
using System.Media;
using System.Reflection;

namespace Tuanzi;

internal sealed partial class TuanziContext
{
    private readonly Stopwatch _onlineClock = Stopwatch.StartNew();
    private readonly System.Windows.Forms.Timer _careTimer = new() { Interval = 1000 };
    private long _lastOnlineTick;
    private int _uncommittedOnlineSeconds;
    private long _nextSnoreAt;
    private DateOnly? _checkedFestivalDate;
    private long _festivalRetryAt;
    private SoundPlayer? _snore;

    private void CheckFestivalGifts()
    {
        var date = _game.Today;
        var now = _onlineClock.ElapsedMilliseconds;
        if (_checkedFestivalDate == date || now < _festivalRetryAt) return;
        var result = _game.DeliverFestivalGifts(date);
        if (result is { Success: false })
        {
            _festivalRetryAt = now + 30_000;
            return;
        }
        _checkedFestivalDate = date;
        if (result is not { Message.Length: > 0 }) return;
        ShowResult(result);
        _tray.ShowBalloonTip(5000, "团子的节日礼物", result.Message, ToolTipIcon.Info);
    }

    private void PulseCare(bool force = false, bool refresh = true)
    {
        var now = _onlineClock.ElapsedMilliseconds;
        var elapsed = (now - _lastOnlineTick) / 1000;
        if (elapsed > 20)
        {
            // Skip the time between ticks when Windows suspended the session.
            _lastOnlineTick = now;
        }
        else if (elapsed > 0)
        {
            _lastOnlineTick += elapsed * 1000;
            _uncommittedOnlineSeconds += (int)elapsed;
        }

        if (_uncommittedOnlineSeconds >= 30 || force && _uncommittedOnlineSeconds > 0)
        {
            var result = _game.AdvanceOnline(_uncommittedOnlineSeconds);
            if (result.Success)
            {
                _uncommittedOnlineSeconds = 0;
                if (refresh)
                {
                    NotifyUnlock(result);
                    if (_dashboard?.Visible == true)
                        _dashboard.RefreshState();
                }
            }
            else if (_uncommittedOnlineSeconds > 3600)
            {
                // Keep retrying a transient I/O failure without allowing an unbounded batch.
                _uncommittedOnlineSeconds = 3600;
            }
        }
        if (refresh)
        {
            SyncCarePresentation();
            PlayPendingGift();
        }
    }

    private void SyncCarePresentation()
    {
        if (_window.IsDisposed) return;
        if (!_fetch.IsActive) _window.SetSleeping(_game.IsSleeping);
        if (!_game.IsSleeping || !_window.Visible)
        {
            if (_nextSnoreAt != 0) _snore?.Stop();
            _nextSnoreAt = 0;
            return;
        }
        if (_window.Pose != MotionPlan.SleepingPose(MotionPlan.FacesLeft(_window.Pose))) return;
        var now = _onlineClock.ElapsedMilliseconds;
        if (now < _nextSnoreAt) return;
        _nextSnoreAt = now + 24000;
        try
        {
            if (_snore is null && Assembly.GetExecutingAssembly().GetManifestResourceStream("Tuanzi.snore.wav") is { } clip)
            {
                using (clip)
                {
                    var buffer = new MemoryStream();
                    clip.CopyTo(buffer);
                    buffer.Position = 0;
                    _snore = new SoundPlayer(buffer);
                }
            }
            _snore?.Play();
        }
        catch (Exception error) when (error is InvalidOperationException or TimeoutException or System.ComponentModel.Win32Exception) { }
    }
}
