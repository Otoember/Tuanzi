namespace Tuanzi;

internal sealed record MotionFrame(string Pose, int Milliseconds, bool Walking = false);

internal static class MotionPlan
{
    public const string Idle = "stand";
    public const string LeftIdle = "left_a";
    public const int WalkPixelsPerSecond = 36;
    private const int TransitionMs = 105;
    private static readonly string[] WalkCycle = ["walk_a", "walk_b", "walk_c", "walk_d"];
    private static readonly string[] LeftWalkCycle = ["left_a", "left_b", "left_c", "left_d"];
    private static readonly MotionFrame[] RightDragLoop = [new("drag_sway", 200), new("drag_hold", 200)];
    private static readonly MotionFrame[] LeftDragLoop = [new("drag_sway_left", 200), new("drag_hold_left", 200)];
    private static readonly Dictionary<string, MotionFrame[]> Feeding = new(StringComparer.Ordinal)
    {
        ["feed_biscuit"] = [new("biscuit_ready", 245), new("biscuit_bite", 220), new("biscuit_crunch", 280), new("biscuit_done", 420)],
        ["feed_berry"] = [new("berry_ready", 260), new("berry_bite", 240), new("berry_lick", 300),
            new("berry_done", 280), new("berry_lick", 160)],
        ["feed_chicken"] = [new("chicken_ready", 210), new("chicken_bite", 220), new("chicken_chew", 315), new("chicken_done", 300)],
        ["feed_sweet_potato"] = [new("sweet_potato_ready", 245), new("sweet_potato_bite", 275),
            new("sweet_potato_chew", 560), new("sweet_potato_done", 365)],
        ["feed_goat_milk"] = [new("goat_milk_ready", 245), new("goat_milk_lower", 235), new("goat_milk_lap", 230),
            new("goat_milk_lower", 150), new("goat_milk_lap", 290), new("goat_milk_done", 350)],
        ["feed_zongzi"] = [new("zongzi_ready", 400), new("zongzi_bite", 290), new("zongzi_chew", 530), new("zongzi_done", 360)],
        ["feed_jiaozi"] = [new("jiaozi_ready", 390), new("jiaozi_bite", 270), new("jiaozi_chew", 430), new("jiaozi_done", 350)],
        ["feed_tangyuan"] = [new("tangyuan_ready", 430), new("tangyuan_lap", 440), new("tangyuan_lick", 265), new("tangyuan_done", 355)],
        ["feed_qingtuan"] = [new("qingtuan_ready", 420), new("qingtuan_bite", 300), new("qingtuan_chew", 510), new("qingtuan_done", 365)],
        ["feed_mooncake"] = [new("mooncake_ready", 395), new("mooncake_bite", 270), new("mooncake_chew", 490), new("mooncake_done", 365)],
        ["feed_egg"] = [new("egg_ready", 355), new("egg_bite", 265), new("egg_chew", 390), new("egg_done", 340)]
    };
    private static readonly HashSet<string> FeedingPoses = Feeding.Values.SelectMany(clip => clip)
        .Select(frame => frame.Pose).ToHashSet(StringComparer.Ordinal);
    private static readonly Dictionary<string, (string End, int Hold)> Gestures = new(StringComparer.Ordinal)
    {
        ["sit"] = ("sit", 950), ["paw"] = ("paw_up", 460), ["ball"] = ("ball_play", 1500), ["sleep"] = ("sleep", 6200)
    };
    private static readonly Dictionary<PetGesture, (string Stem, int Hold)> IdleGestures = new()
    {
        [PetGesture.Yawn] = ("yawn", 480), [PetGesture.Stretch] = ("stretch", 920),
        [PetGesture.Sniff] = ("sniff", 260), [PetGesture.Listen] = ("listen", 795),
        [PetGesture.HeadRub] = ("head_rub", 920)
    };
    private static readonly Dictionary<string, string> Parent = new(StringComparer.Ordinal)
    {
        ["sit_bend"] = Idle, ["sit_low"] = "sit_bend", ["sit"] = "sit_low",
        ["lie_ready"] = "sit", ["lie_bend"] = "lie_ready", ["lie_low"] = "lie_bend", ["sleep"] = "lie_low",
        ["paw_ready"] = "sit", ["paw_lift"] = "paw_ready", ["paw_mid"] = "paw_lift", ["paw_up"] = "paw_mid",
        ["ball_ready"] = "sit", ["ball_lean"] = "ball_ready", ["ball_lower"] = "ball_lean", ["ball_play"] = "ball_lower",
        ["walk_a"] = Idle, ["walk_b"] = Idle, ["walk_c"] = Idle, ["walk_d"] = Idle,
        ["left_a"] = Idle, ["left_b"] = LeftIdle, ["left_c"] = LeftIdle, ["left_d"] = LeftIdle,
        ["fetch_down_right"] = Idle, ["fetch_hold_right"] = Idle,
        ["stroll_front_quarter_right"] = Idle, ["stroll_front_right"] = "stroll_front_quarter_right",
        ["stroll_front_quarter_left"] = LeftIdle, ["stroll_front_left"] = "stroll_front_quarter_left",
        ["stroll_step_right"] = "stroll_plant_right", ["stroll_plant_right"] = Idle,
        ["stroll_step_left"] = "stroll_plant_left", ["stroll_plant_left"] = LeftIdle,
        ["yawn_ready_right"] = Idle, ["yawn_peak_right"] = "yawn_ready_right",
        ["yawn_ready_left"] = LeftIdle, ["yawn_peak_left"] = "yawn_ready_left",
        ["stretch_ready_right"] = Idle, ["stretch_peak_right"] = "stretch_ready_right",
        ["stretch_ready_left"] = LeftIdle, ["stretch_peak_left"] = "stretch_ready_left",
        ["sniff_ready_right"] = Idle, ["sniff_peak_right"] = "sniff_ready_right",
        ["sniff_ready_left"] = LeftIdle, ["sniff_peak_left"] = "sniff_ready_left",
        ["listen_ready_right"] = Idle, ["listen_peak_right"] = "listen_ready_right",
        ["listen_ready_left"] = LeftIdle, ["listen_peak_left"] = "listen_ready_left",
        ["fetch_down_left"] = LeftIdle, ["fetch_hold_left"] = LeftIdle,
        ["touch_stand_left"] = LeftIdle,
        ["sit_bend_left"] = "touch_stand_left", ["sit_low_left"] = "sit_bend_left", ["sit_left"] = "sit_low_left",
        ["paw_ready_left"] = "sit_left", ["paw_lift_left"] = "paw_ready_left",
        ["paw_mid_left"] = "paw_lift_left", ["paw_up_left"] = "paw_mid_left",
        ["lie_ready_left"] = "sit_left", ["lie_bend_left"] = "lie_ready_left",
        ["lie_lower_left"] = "lie_bend_left", ["lie_low_left"] = "lie_lower_left", ["sleep_left"] = "lie_low_left",
        ["scratch_ready_right"] = "sit", ["scratch_up_right"] = "scratch_ready_right",
        ["scratch_contact_right"] = "scratch_up_right", ["scratch_release_right"] = "scratch_contact_right",
        ["scratch_ready_left"] = "sit_left", ["scratch_up_left"] = "scratch_ready_left",
        ["scratch_contact_left"] = "scratch_up_left", ["scratch_release_left"] = "scratch_contact_left",
        ["ear_perk_right"] = "sit", ["ear_flick_right"] = "ear_perk_right",
        ["ear_perk_left"] = "sit_left", ["ear_flick_left"] = "ear_perk_left",
        ["head_rub_ready_right"] = "ear_perk_right", ["head_rub_peak_right"] = "head_rub_ready_right",
        ["head_rub_ready_left"] = "ear_perk_left", ["head_rub_peak_left"] = "head_rub_ready_left",
        ["roll_ready_right"] = "lie_low", ["roll_in_right"] = "roll_ready_right",
        ["roll_back_right"] = "roll_in_right", ["roll_out_right"] = "roll_ready_right",
        ["roll_ready_left"] = "lie_low_left", ["roll_in_left"] = "roll_ready_left",
        ["roll_back_left"] = "roll_in_left", ["roll_out_left"] = "roll_ready_left",
        ["drag_ready"] = Idle, ["drag_lift"] = "drag_ready",
        ["drag_hold"] = "drag_lift", ["drag_sway"] = "drag_hold",
        ["drag_ready_left"] = LeftIdle, ["drag_lift_left"] = "drag_ready_left",
        ["drag_hold_left"] = "drag_lift_left", ["drag_sway_left"] = "drag_hold_left"
    };

    public static bool HasFeedAnimation(string name) => Feeding.ContainsKey(name);
    public const string GiftClip = "open_gift";
    public static string FetchWalk(bool left, int step) => (left ? LeftWalkCycle : WalkCycle)[step % WalkCycle.Length];

    public static bool FacesLeft(string pose) => pose.StartsWith("left_", StringComparison.Ordinal)
        || pose.EndsWith("_left", StringComparison.Ordinal);

    public static MotionFrame[] DragLoop(bool left) => left ? LeftDragLoop : RightDragLoop;

    public static MotionFrame[] LiftOrTurnDrag(string current, bool left)
    {
        var timeline = new List<MotionFrame>();
        var stage = DragStage(current);
        if (stage == "drag_hold") return [new MotionFrame(DragPose(stage, left), 200)];
        if (stage == "drag_sway") return DragLoop(left);

        var source = stage is not null ? DragPose(stage, left) : current;
        if (source == Idle || source.StartsWith("left_", StringComparison.Ordinal)) source = DragIdle(left);
        if (source != current) timeline.Add(new MotionFrame(source, TransitionMs));
        Connect(timeline, source, DragPose("drag_hold", left));
        return timeline.ToArray();
    }

    public static MotionFrame[] LowerDrag(string current, bool left)
    {
        var timeline = new List<MotionFrame>();
        Connect(timeline, current, DragIdle(left));
        return timeline.ToArray();
    }

    private static string? DragStage(string pose) => pose.StartsWith("drag_", StringComparison.Ordinal)
        ? (FacesLeft(pose) ? pose[..^"_left".Length] : pose)
        : null;

    private static string DragPose(string stage, bool left) => left ? stage + "_left" : stage;
    private static string DragIdle(bool left) => left ? LeftIdle : Idle;


    public static MotionFrame[] Create(string current, string gesture)
    {
        var timeline = new List<MotionFrame>();
        if (gesture == GiftClip)
        {
            var left = FacesLeft(current);
            var side = left ? "left" : "right";
            var sit = left ? "sit_left" : "sit";
            Connect(timeline, current, sit);
            timeline.Add(new MotionFrame("gift_ready_" + side, 300));
            timeline.Add(new MotionFrame("gift_paw_" + side, 240));
            timeline.Add(new MotionFrame("gift_open_" + side, 360));
            timeline.Add(new MotionFrame("gift_happy_" + side, 760));
            timeline.Add(new MotionFrame(sit, TransitionMs));
            Connect(timeline, sit, DragIdle(left));
        }
        else if (gesture == "walk")
        {
            Connect(timeline, current, Idle);
            for (var cycle = 0; cycle < 2; cycle++)
                foreach (var pose in WalkCycle) timeline.Add(new MotionFrame(pose, 110, Walking: true));
            timeline.Add(new MotionFrame(Idle, TransitionMs));
        }
        else if (Feeding.TryGetValue(gesture, out var food))
        {
            Connect(timeline, current, "sit");
            timeline.AddRange(food);
            timeline.Add(new MotionFrame("sit", TransitionMs));
            Connect(timeline, "sit", Idle);
        }
        else if (Gestures.TryGetValue(gesture, out var target))
        {
            Connect(timeline, current, target.End);
            if (timeline.Count > 0) timeline[^1] = new MotionFrame(target.End, target.Hold);
            else timeline.Add(new MotionFrame(target.End, target.Hold));
            Connect(timeline, target.End, Idle);
        }
        else
        {
            Connect(timeline, current, Idle);
        }
        return timeline.ToArray();
    }

    public static MotionFrame[] CreateReaction(string current, PetGesture gesture, bool left)
    {
        var timeline = new List<MotionFrame>();
        var idle = DragIdle(left);
        string InDirection(string right, string leftPose) => left ? leftPose : right;
        string Both(string stem) => stem + (left ? "_left" : "_right");
        var sit = InDirection("sit", "sit_left");
        var down = InDirection("lie_low", "lie_low_left");

        // Taps replace the current intention, but the next clip connects from the
        // sprite already on screen. Shared seated/lying frames avoid a stand-up
        // detour if the next reaction starts near the current pose.
        void Hold(string pose, int duration)
        {
            if (timeline.Count > 0 && timeline[^1].Pose == pose)
                timeline[^1] = new(pose, duration);
            else timeline.Add(new(pose, duration));
        }

        if (IdleGestures.TryGetValue(gesture, out var action))
        {
            var ready = Both(action.Stem + "_ready");
            var peak = Both(action.Stem + "_peak");
            Connect(timeline, current, peak);
            Hold(peak, action.Hold);
            if (gesture == PetGesture.Sniff)
            {
                timeline.Add(new(ready, 160));
                timeline.Add(new(peak, 360));
            }
            Connect(timeline, peak, idle);
            return timeline.ToArray();
        }

        switch (gesture)
        {
            case PetGesture.EarFlick:
                var perk = Both("ear_perk");
                var flick = Both("ear_flick");
                Connect(timeline, current, flick);
                Hold(flick, 130);
                timeline.Add(new(perk, 155));
                timeline.Add(new(flick, 120));
                timeline.Add(new(perk, 175));
                Connect(timeline, perk, idle);
                break;
            case PetGesture.Scratch:
                var scratch = Both("scratch_contact");
                Connect(timeline, current, scratch);
                Hold(scratch, 115);
                for (var i = 0; i < 2; i++)
                {
                    timeline.Add(new(Both("scratch_release"), 100));
                    timeline.Add(new(scratch, 135));
                }
                Connect(timeline, scratch, idle);
                break;
            case PetGesture.Roll:
                var ready = Both("roll_ready");
                var inTurn = Both("roll_in");
                var onBack = Both("roll_back");
                var outTurn = Both("roll_out");
                var alreadyRolling = current == inTurn || current == onBack;
                if (!alreadyRolling)
                {
                    Connect(timeline, current, ready);
                    Hold(ready, 140);
                    timeline.Add(new(inTurn, 165));
                }
                Hold(onBack, 1050);
                timeline.Add(new(outTurn, 175));
                timeline.Add(new(ready, 125));
                Connect(timeline, ready, idle);
                break;
            default:
                var (target, hold) = gesture switch
                {
                    PetGesture.Shake => (InDirection("paw_up", "paw_up_left"), 480),
                    PetGesture.Sit => (sit, 750),
                    PetGesture.Lie => (down, 850),
                    PetGesture.Nap => (SleepingPose(left), 2050),
                    _ => throw new ArgumentOutOfRangeException(nameof(gesture))
                };
                Connect(timeline, current, target);
                Hold(target, hold);
                Connect(timeline, target, idle);
                break;
        }
        return timeline.ToArray();
    }

    public static MotionFrame[] ReturnToIdle(string pose)
    {
        var timeline = new List<MotionFrame>();
        Connect(timeline, pose, DragIdle(FacesLeft(pose)));
        return timeline.ToArray();
    }

    public static string SleepingPose(bool left) => left ? "sleep_left" : "sleep";

    public static MotionFrame[] EnterSleep(string current, bool left)
    {
        var timeline = new List<MotionFrame>();
        Connect(timeline, current, SleepingPose(left));
        return timeline.ToArray();
    }

    private static void Connect(List<MotionFrame> timeline, string from, string to)
    {
        var source = Path(from);
        var destination = Path(to);
        var shared = 0;
        while (shared < Math.Min(source.Count, destination.Count) && source[shared] == destination[shared])
            shared++;
        // Reverse to the shared pose first, then approach the new action from that pose.
        for (var index = source.Count - 2; index >= shared - 1; index--)
            timeline.Add(new MotionFrame(source[index], TransitionMs));
        for (var index = shared; index < destination.Count; index++)
            timeline.Add(new MotionFrame(destination[index], TransitionMs));
    }

    private static List<string> Path(string pose)
    {
        var path = new List<string> { pose };
        if (StrollPlan.IsWalkPose(pose))
        {
            pose = FacesLeft(pose) ? "stroll_step_left" : "stroll_step_right";
            path.Add(pose);
        }
        if (FeedingPoses.Contains(pose))
        {
            pose = "sit";
            path.Add(pose);
        }
        if (pose.StartsWith("gift_", StringComparison.Ordinal))
        {
            pose = FacesLeft(pose) ? "sit_left" : "sit";
            path.Add(pose);
        }
        while (Parent.TryGetValue(pose, out var previous))
        {
            path.Add(previous);
            pose = previous;
        }
        path.Reverse();
        return path;
    }
}
