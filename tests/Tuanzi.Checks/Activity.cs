using System.Drawing.Imaging;
using System.Reflection;

namespace Tuanzi;

internal static partial class Checks
{
    private sealed class FixedDirection(bool left) : Random
    {
        public override int Next(int maxValue) => left ? 0 : 1;
        public override int Next(int minValue, int maxValue) => minValue;
    }

    private static void CheckActivity(string root)
    {
        var area = new Rectangle(-1300, -200, 800, 500);
        var pet = new Rectangle(-1050, -100, 244, 244);
        var left = DesktopActivity.WalkDestination(pet, area, 1, new FixedDirection(true));
        var right = DesktopActivity.WalkDestination(pet, area, 1, new FixedDirection(false));
        Assert(left < pet.Left && right > pet.Left, "independent travel direction within a work area with negative coordinates");
        pet.X = area.Right - pet.Width;
        Assert(DesktopActivity.WalkDestination(pet, area, 1, new FixedDirection(false)) < pet.Left, "walk inward at right edge");
        Assert(DesktopActivity.NextDelay(ActivityLevel.Off, Random.Shared) is null, "off never schedules activity");
        foreach (var option in DesktopActivity.Options.Where(x => x.Level != ActivityLevel.Off))
        {
            var random = new Random(122);
            var sample = Enumerable.Range(0, 20).Select(_ => DesktopActivity.NextDelay(option.Level, random)!.Value).ToArray();
            Assert(sample.Distinct().Count() > 1 && sample.All(ms => ms >= option.MinSeconds * 1000 && ms <= option.MaxSeconds * 1000),
                "activity intervals are randomized inside the setting's range");
        }

        var file = Path.Combine(root, "legacy-desktop-settings.json");
        File.WriteAllText(file, """{"schemaVersion":1,"autoMotion":false,"size":125,"hasPosition":true,"x":-320,"y":240}""");
        var store = new LocalStore<DesktopSettings>(file, DesktopSettings.CurrentVersion, _ => true);
        var migrated = store.Load(() => new DesktopSettings(), DesktopSettings.Migrate);
        Assert(migrated.Activity == ActivityLevel.Off && migrated.Size == 125 && migrated.X == -320 && migrated.Y == 240,
            "legacy settings preserve position, scale and disabled activity");
        store.Save(migrated with { Activity = ActivityLevel.High, PositionLocked = true });
        var restored = new LocalStore<DesktopSettings>(file, DesktopSettings.CurrentVersion, _ => true)
            .Load(() => new DesktopSettings(), DesktopSettings.Migrate);
        Assert(restored.Activity == ActivityLevel.High && restored.PositionLocked && restored.X == -320 && restored.Y == 240,
            "activity and lock settings survive reload");
        Console.WriteLine("PASS: randomized activity levels, safe left/right direction, legacy settings migration and lock reload");
    }

    private static void CheckStrollProfile()
    {
        foreach (var scale in new[] { .75f, 1, 1.25f, 1.5f })
        foreach (var distance in new[] { 24, 95, 280 })
        foreach (var left in new[] { false, true })
        {
            var origin = -400;
            var target = origin + (left ? -1 : 1) * (int)Math.Round(distance * scale);
            var plan = new StrollPlan(origin, target, scale, initiallyLeft: !left);
            var sameDirection = new StrollPlan(origin, target, scale, initiallyLeft: left);
            Assert(sameDirection.TurnMilliseconds == 0 && plan.TurnMilliseconds > 0, "turns only when heading changes");
            var turn = Enumerable.Range(0, plan.TurnMilliseconds).Select(ms => plan.Sample(ms)).ToArray();
            Assert(turn.All(sample => sample.X == origin && !sample.Finished) && turn.Select(sample => sample.Pose).Distinct().Count() == 4,
                "complete in-place turn before moving");
            var start = plan.TurnMilliseconds;
            var early = Math.Abs(plan.Sample(start + 30).X - origin);
            var middleAt = (start + plan.ArriveMilliseconds) / 2;
            var mid = Math.Abs(plan.Sample(middleAt + 15).X - plan.Sample(middleAt - 15).X);
            var late = Math.Abs(target - plan.Sample(plan.ArriveMilliseconds - 30).X);
            Assert(early < mid * .45 && late < mid * .45, "start and stop are measurably slower than mid-stroll");
            var timed = Enumerable.Range(0, (int)plan.FinishMilliseconds + 2).Select(ms => plan.Sample(ms)).ToArray();
            foreach (var (a, b) in timed.Zip(timed.Skip(1)))
                Assert((left ? a.X >= b.X : a.X <= b.X) && Math.Abs(b.X - a.X) < scale * .1, "continuous monotonic position");
            Assert(timed.All(frame => frame.X >= Math.Min(origin, target) && frame.X <= Math.Max(origin, target)),
                "planted stride never overshoots");
            Assert(timed.Any(frame => frame.Pose == (left ? "stroll_step_left" : "stroll_step_right"))
                && timed.Any(frame => frame.Pose == (left ? "stroll_plant_left" : "stroll_plant_right") && frame.X == target)
                && timed[^1] == new StrollSample(target, left ? MotionPlan.LeftIdle : MotionPlan.Idle, true),
                "planted paws then same-direction standing, no prop poses");
            var gait = timed.Where(frame => StrollPlan.IsWalkPose(frame.Pose)).Select(frame => frame.Pose).ToArray();
            var changes = gait.Where((pose, i) => i == 0 || pose != gait[i - 1]).ToArray();
            Assert(changes.Length >= 3 && changes.Select((pose, i) => pose == StrollPlan.WalkPose(left, i)).All(match => match)
                && changes[^1] == StrollPlan.WalkPose(left, 2), "both rear-paw contacts alternate before a consistent braking step");
            var braking = plan.Halt(StrollPlan.WalkPose(left, 2));
            Assert(braking[^1].Pose == plan.Standing && braking.All(frame => MotionPlan.FacesLeft(frame.Pose) == left)
                && braking.All(frame => !frame.Walking), "interruption settles in place without changing direction");
        }
        Console.WriteLine("PASS: eased speed, turns, alternating strides and planting across four sizes and three distances");
    }

    private static void CheckStrolling(TuanziContext context, PetWindow pet, Rectangle area, SpriteLibrary sprites)
    {
        var original = Cursor.Position;
        var placed = new Point(area.Left + (area.Width - pet.Width) / 2, area.Top + (area.Height - pet.Height) / 2);
        pet.Location = placed;
        var pointerAway = new Point(area.Left + 50, area.Top + 100);
        Cursor.Position = pointerAway;
        pet.Play("idle");
        Pump(850);
        try
        {
            var menu = pet.ContextMenuStrip!;
            var activity = Menu(menu, "活跃程度");
            Menu(menu, "锁定当前位置").PerformClick();
            Assert(!pet.TryStroll(new FixedDirection(true)), "locked pet rejects walking");
            using (var bitmap = sprites.Render(pet.Pose, 100))
            {
                var fur = pet.PointToScreen(FindBody(bitmap));
                Cursor.Position = fur;
                Assert(WindowFromPoint(fur) == pet.Handle, "controlled stationary grab test");
                mouse_event(2, 0, 0, 0, UIntPtr.Zero);
                Pump(100);
                Cursor.Position = new Point(fur.X + 38, fur.Y - 25);
                Pump(170);
                mouse_event(4, 0, 0, 0, UIntPtr.Zero);
                Pump(100);
            }
            Cursor.Position = pointerAway;
            Assert(pet.Location == placed, "locked position ignores actual pointer drag");
            Menu(menu, "找回团子").PerformClick();
            Assert(pet.Location == placed, "locked recovery does not teleport");
            Menu(menu, "锁定当前位置").PerformClick();
            Pump(400);

            var timer = (System.Windows.Forms.Timer)typeof(TuanziContext).GetField("_autonomous",
                BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(context)!;
            // The direct walk samples should not compete with an autonomous tick.
            timer.Stop();
            foreach (var left in new[] { true, false })
            {
                var start = pet.Location;
                Assert(pet.TryStroll(new FixedDirection(left)), "start real horizontal stroll");
                var walking = new HashSet<string>();
                var sawTurn = false;
                var sawPlant = false;
                for (var i = 0; pet.IsBusy && i < 100; i++)
                {
                    Pump(24);
                    if (StrollPlan.IsWalkPose(pet.Pose) && MotionPlan.FacesLeft(pet.Pose) == left) walking.Add(pet.Pose);
                    sawTurn |= pet.Pose.StartsWith("stroll_front_", StringComparison.Ordinal);
                    sawPlant |= pet.Pose == (left ? "stroll_plant_left" : "stroll_plant_right");
                    Assert(pet.Top == start.Y && area.Contains(pet.Bounds), "every sampled window stays inside area and on a horizontal line");
                }
                Assert(walking.Count == 4 && sawTurn && sawPlant && !pet.IsBusy
                    && pet.Pose == (left ? MotionPlan.LeftIdle : MotionPlan.Idle)
                    && (left ? pet.Left < start.X : pet.Left > start.X),
                    $"native stroll pivots, alternates rear paws, plants and stands: left={left}, turn={sawTurn}, phases={walking.Count}, plant={sawPlant}, pose={pet.Pose}");
            }
            Pump(500);
            activity.DropDownItems.OfType<ToolStripMenuItem>().Single(item => item.Text?.StartsWith("活跃") == true).PerformClick();
            Assert(timer.Enabled && timer.Interval is >= 18000 and <= 45000, "high activity schedules the actual desktop timer");
            // Accelerate only this test instance's first scheduled tick.
            timer.Interval = 150;
            timer.Start();
            var before = pet.Location;
            Pump(490);
            Assert((pet.Location != before || pet.IsBusy) && pet.Top == before.Y,
                "one-shot timer triggers walking or an in-place idle gesture and rearms");
            Assert(timer.Interval is >= 18000 and <= 45000, "scheduled walk rerolls the next interval");
            Menu(menu, "锁定当前位置").PerformClick();
            var stoppedAt = pet.Location;
            Pump(650);
            Assert(pet.Location == stoppedAt && timer.Enabled, "lock freezes translation and keeps scheduling stationary gestures");
            Console.WriteLine("PASS: horizontal left/right strolls, real scheduler, lock freezes current motion and prevents dragging");
        }
        finally { Cursor.Position = original; }
    }

    private static void CheckIdleDesktop(string root)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        using var sprites = new SpriteLibrary();
        var save = Path.Combine(root, "idle-game.json");
        var game = new GameSession(Catalog.LoadBuiltIn(), save);
        Assert(game.Pet().Success, "create isolated progress fixture");
        var saved = File.ReadAllBytes(save);
        using var context = new TuanziContext(game, Path.Combine(root, "idle-settings.json"), sprites, welcome: false);
        Pump(280);
        var pet = Application.OpenForms.OfType<PetWindow>().Single();
        var area = Screen.FromPoint(Cursor.Position).WorkingArea;
        var offset = Cursor.Position.X < area.Left + area.Width / 2 ? area.Width - pet.Width - 16 : 16;
        pet.Location = new Point(area.Left + offset, area.Top + 25);
        var location = pet.Location;
        var menu = pet.ContextMenuStrip!;
        // Keep physical pointer activity out of the stationary animation fixture.
        Menu(menu, "整只鼠标穿透").PerformClick();
        Menu(menu, "锁定当前位置").PerformClick();
        var timer = (System.Windows.Forms.Timer)typeof(TuanziContext).GetField("_autonomous", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(context)!;
        var previous = typeof(TuanziContext).GetField("_lastIdleGesture", BindingFlags.NonPublic | BindingFlags.Instance)!;
        var activity = Menu(menu, "活跃程度");
        var high = activity.DropDownItems.OfType<ToolStripMenuItem>().Single(item => item.Tag is ActivityLevel.High);
        var off = activity.DropDownItems.OfType<ToolStripMenuItem>().Single(item => item.Tag is ActivityLevel.Off);
        high.PerformClick();
        PetGesture? last = null;
        for (var i = 0; i < 2; i++)
        {
            timer.Stop();
            timer.Interval = 130;
            timer.Start();
            WaitForPose(() => pet.IsBusy, "locked timer starts an in-place gesture", pet);
            var gesture = previous.GetValue(context) as PetGesture?;
            Assert(gesture is not null && gesture != last && pet.Location == location && timer.Interval >= 18000,
                $"locked timer chooses a different gesture in place and rearms; selection={gesture}, previous={last}, position={pet.Location}/{location}, interval={timer.Interval}");
            last = gesture;
            WaitForPose(() => !pet.IsBusy, "scheduled gesture returns to idle", pet, timeoutMs: 5000);
        }

        var left = MotionPlan.FacesLeft(pet.Pose);
        foreach (var (gesture, stem) in new[] { (PetGesture.Yawn, "yawn"), (PetGesture.Stretch, "stretch"),
            (PetGesture.Sniff, "sniff"), (PetGesture.Listen, "listen") })
        {
            Assert(pet.TryIdleGesture(gesture), "desktop accepts idle action: " + gesture);
            var peak = stem + (left ? "_peak_left" : "_peak_right");
            WaitForPose(() => pet.Pose == peak, "locked pet reaches " + peak, pet);
            Assert(pet.Location == location && MotionPlan.FacesLeft(pet.Pose) == left, "stationary idle preserves location and direction");
            WaitForPose(() => !pet.IsBusy, "idle finishes and releases the desktop", pet, timeoutMs: 2000);
        }
        Assert(pet.TryIdleGesture(PetGesture.Stretch), "start stretch before switching off activity");
        WaitForPose(() => pet.Pose.StartsWith("stretch_peak_", StringComparison.Ordinal), "stretch reaches the extended posture", pet);
        off.PerformClick();
        Assert(pet.Pose.StartsWith("stretch_ready_", StringComparison.Ordinal), "interrupting the stretch eases out through its ready pose");
        WaitForPose(() => !pet.IsBusy, "activity off settles the interrupted gesture", pet);
        Assert(!timer.Enabled && !pet.TryIdleGesture(PetGesture.Yawn) && pet.Location == location,
            "activity off blocks new idle without moving the pet");
        high.PerformClick();
        Menu(menu, "暂时隐藏团子").PerformClick();
        Assert(!pet.Visible && !timer.Enabled, "hidden pet suspends idle scheduling");
        Menu(menu, "显示团子").PerformClick();
        Assert(pet.Visible && timer.Enabled && pet.Location == location && !pet.TryStroll(new FixedDirection(true)),
            "showing a locked pet resumes idle in place");
        Assert(saved.SequenceEqual(File.ReadAllBytes(save)), "autonomous activity keeps progress bytes unchanged");
        var dpi = GetDpiForWindow(pet.Handle);
        pet.Close();
        Console.WriteLine($"PASS: locked scheduling without repeats, four native idle gestures, graceful cancellation and no save mutation; DPI={dpi}");
    }
}
