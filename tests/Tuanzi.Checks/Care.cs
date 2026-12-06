using System.Reflection;
using System.Text.Json;

namespace Tuanzi;

internal static partial class Checks
{
    private static void CheckCare(string root)
    {
        var catalog = Catalog.LoadBuiltIn();
        var clock = new ManualClock(new DateTimeOffset(2026, 11, 25, 4, 0, 0, TimeSpan.Zero));
        var path = Path.Combine(root, "care.json");
        var game = new GameSession(catalog, path, clock);
        Assert(game.AdvanceOnline(3599).Success && game.State.Coins == 25 && game.State.Energy == 80 && !game.IsSleeping,
            "no hourly income or energy loss before an hour awake");
        Assert(game.AdvanceOnline(1).Success && game.State.Coins == 30 && game.State.Energy == 79
            && game.State.SleepSecondsRemaining == 1800, "one hour earns five coins and starts a thirty-minute nap");
        Assert(game.AdvanceOnline(1799).Success && game.State.Energy == 100 && game.IsSleeping
            && !game.Play().Success, "recovery can fill energy before the minimum nap ends");
        clock.Now = clock.Now.AddHours(12);
        game = new GameSession(catalog, path, clock);
        Assert(game.State.SleepSecondsRemaining == 1 && game.State.OnlineSeconds == 5399,
            "closing the app pauses sleep and online time");
        Assert(game.AdvanceOnline(1).Success && !game.IsSleeping && game.State.Progress[Metric.Sleep] == 1,
            "completed natural sleep is counted exactly once");
        Assert(game.AdvanceOnline(3599).Success, "start another awake interval");
        game.RecordDrag();
        Assert(game.AdvanceOnline(1).Success && game.State.QuietSeconds == 1 && !game.IsSleeping,
            "dragging resets inactivity without preventing slow awake drain");

        var milestone = new GameSession(catalog, Path.Combine(root, "milestones.json"), clock);
        Assert(milestone.AdvanceOnline(500 * 3600 - 1).Success
            && milestone.State.Coins == 25 + 499 * 5 && milestone.State.Affection == 99
            && !milestone.State.UnlockedAchievements.ContainsKey("full_bond")
            && !milestone.State.UnlockedAchievements.ContainsKey("five_hundred_hours"), "both milestones wait for the last second");
        Assert(milestone.AdvanceOnline(1).Success && milestone.State.Affection == 100
            && milestone.State.Coins == 25 + 500 * 5 && milestone.State.UnlockedAchievements.ContainsKey("full_bond")
            && milestone.State.UnlockedAchievements.ContainsKey("five_hundred_hours"), "500 hours maxes hidden bond and unlocks both milestones");
        var balance = milestone.State.Coins;
        Assert(milestone.ClaimAchievement("full_bond").Success && !milestone.ClaimAchievement("full_bond").Success
            && milestone.State.Coins == balance + 550, "bond milestone pays only once");

        var play = Path.Combine(root, "care-play.json");
        var fixture = new PetSave { ContentRevision = catalog.Revision, ActivePlaceId = catalog.HomeId, Coins = 25, Energy = 3 };
        File.WriteAllText(play, JsonSerializer.Serialize(fixture, Catalog.Json));
        game = new GameSession(catalog, play, clock);
        Assert(game.Play().Success && game.State.Coins == 25 && game.State.Energy == 0 && game.State.BondSeconds == 135
            && game.State.SleepSecondsRemaining == 3000, "play trades energy for a little bond and exhaustion starts fifty minutes of sleep");
        Assert(!game.Pet().Success && game.AdvanceOnline(3000).Success && game.State.Energy == 100 && !game.IsSleeping,
            "sleep restores fully depleted energy");

        var oldPath = Path.Combine(root, "care-v3.json");
        var old = """{"schemaVersion":3,"contentRevision":"1.16.0","coins":42,"affection":25,"energy":80,"activePlaceId":"home","progress":{"pet":1},"unlockedAchievements":{"hello":"2026-11-19T03:00:00Z"},"claimedAchievements":["hello"]}""";
        File.WriteAllText(oldPath, old);
        game = new GameSession(catalog, oldPath, clock);
        Assert(game.State.Coins == 42 && game.State.Affection == 25 && game.State.OnlineSeconds == 0
            && game.State.UnlockedAchievements["hello"] == DateTimeOffset.Parse("2026-11-19T03:00:00Z")
            && !game.ClaimAchievement("hello").Success && File.ReadAllText(oldPath) == old, "v3 preserves earned milestones and affinity");
        Assert(game.AdvanceOnline(1).Success && new GameSession(catalog, oldPath, clock).State.OnlineSeconds == 1
            && Directory.GetFiles(root, "care-v3.json.*.previous").Select(File.ReadAllText).Single() == old,
            "first online save persists v4 with an untouched v3 copy");
        Console.WriteLine("PASS: hourly economy, minimum and exhaustion sleep, 500-hour milestones, gradual bond, and v3 migration");
    }

    private static void CheckCareDesktop(string root)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        using var sprites = new SpriteLibrary();
        var game = new GameSession(Catalog.LoadBuiltIn(), Path.Combine(root, "game.json"));
        var settings = Path.Combine(root, "settings.json");
        var area = Screen.PrimaryScreen!.WorkingArea;
        File.WriteAllText(settings, JsonSerializer.Serialize(new DesktopSettings
        {
            HasPosition = true, X = area.Left + area.Width / 3, Y = area.Top + area.Height / 3, PositionLocked = true
        }, Catalog.Json));
        using var context = new TuanziContext(game, settings, sprites, welcome: false);
        var pet = Application.OpenForms.OfType<PetWindow>().Single();
        using (var leftSleep = sprites.Render(MotionPlan.SleepingPose(left: true), 100))
            leftSleep.Save(Path.Combine(root, "sleep-left-sprite.png"));
        Assert(MotionPlan.EnterSleep(MotionPlan.LeftIdle, left: true).All(frame => MotionPlan.FacesLeft(frame.Pose))
            && MotionPlan.CreateReaction(MotionPlan.SleepingPose(left: true), PetGesture.Yawn, true).Any(frame => frame.Pose == "yawn_peak_left"),
            "left-facing sleep reaches the closed-eye pose and wakes left");
        Assert(game.AdvanceOnline(3600).Success, "simulate one hour with no input");
        WaitForPose(() => pet.Pose == MotionPlan.SleepingPose(left: false), "settles into sleep", pet, 4500);
        var scheduledSnore = typeof(TuanziContext).GetField("_nextSnoreAt", BindingFlags.Instance | BindingFlags.NonPublic)!;
        WaitForPose(() => (long)scheduledSnore.GetValue(context)! > 0, "sleep schedules snoring from the window timer", pet, 3000);
        var snore = typeof(TuanziContext).GetField("_snore", BindingFlags.Instance | BindingFlags.NonPublic)!;
        Assert(snore.GetValue(context) is System.Media.SoundPlayer, "embedded snore clip is loaded");
        Pump(300);
        Assert(pet.Pose == MotionPlan.SleepingPose(left: false), "sleep pose holds between snores");
        using (var image = Screenshot(pet.Bounds)) image.Save(Path.Combine(root, "sleep.png"));
        Assert(game.AdvanceOnline(game.State.SleepSecondsRemaining).Success, "simulate the rest of the nap");
        WaitForPose(() => pet.Pose == "yawn_peak_right", "waking transitions through the wide yawn", pet, 4500);
        using (var image = Screenshot(pet.Bounds)) image.Save(Path.Combine(root, "wake-yawn.png"));
        WaitForPose(() => pet.Pose == MotionPlan.Idle && (long)scheduledSnore.GetValue(context)! == 0, "waking stops the snore and stands up", pet, 4500);
        pet.Close();
        Console.WriteLine("PASS: desktop sleep pose, snore scheduling, wake-up yawn and return to idle");
    }
}
