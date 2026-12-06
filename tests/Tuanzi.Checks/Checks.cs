using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Tuanzi;

internal static partial class Checks
{
    [STAThread]
    private static int Main(string[] args)
    {
        try
        {
            var root = Path.GetFullPath(args[0]);
            if (Directory.Exists(root)) throw new ArgumentException("Use a fresh QA directory.");
            Directory.CreateDirectory(root);
            if (args.Contains("touch-desktop")) { CheckTouchDesktop(root); return 0; }
            if (args.Contains("idle-desktop")) { CheckIdleDesktop(root); return 0; }
            if (args.Contains("dashboard-desktop")) { CheckDashboardDesktop(root); return 0; }
            if (args.Contains("dashboard-switches")) { CheckDashboardSwitches(root); return 0; }
            if (args.Contains("diary-switch-paint")) { CheckDiarySwitchPaint(root); return 0; }
            if (args.Contains("achievements-desktop")) { CheckAchievementDesktop(root); return 0; }
            if (args.Contains("outings-desktop")) { CheckOutingsDesktop(root); return 0; }
            if (args.Contains("market-desktop")) { CheckMarketDesktop(root); return 0; }
            if (args.Contains("festival-desktop")) { CheckFestivalDesktop(root); return 0; }
            if (args.Contains("festival-codes")) { CheckFestivalCodes(root); return 0; }
            if (args.Contains("festival-feeding")) { CheckFestivalFeeding(root); return 0; }
            if (args.Contains("redeem-desktop")) { CheckRedeemDesktop(root); return 0; }
            if (args.Contains("care-desktop")) { CheckCareDesktop(root); return 0; }
            if (args.Contains("entrance-desktop")) { CheckEntranceDesktop(root); return 0; }
            if (args.Contains("entrance-loop")) { CheckEntranceLoop(root); return 0; }
            CheckCare(root);
            CheckFestivals(root);
            CheckRedeem(root);
            CheckDomain(root);
            CheckMarketCatalog(root);
            CheckActivity(root);
            CheckStrollProfile();
            CheckReactionsAndAchievements(root);
            CheckAchievementGallery(root);
            CheckOutings(root);
            var desktop = args.Contains("desktop");
            if (desktop || args.Contains("motions"))
            {
                CheckMotion(root);
            }
            if (desktop) CheckDesktop(root);
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
    }

    private static void Assert(bool condition, string failure)
    {
        if (!condition) throw new InvalidOperationException(failure);
    }

    private static void CheckDomain(string root)
    {
        var now = new ManualClock(new DateTimeOffset(2026, 11, 19, 4, 0, 0, TimeSpan.Zero));
        var catalog = Catalog.LoadBuiltIn();
        var file = Path.Combine(root, "game.json");
        var game = new GameSession(catalog, file, now, new ZeroRandom());
        Assert(game.State.Coins == 25, "initial coins");
        Assert(!game.Travel("garden").Success, "lock garden");
        Assert(game.Pet().Success && game.State.Coins == 25 && game.State.BondSeconds == 2 * catalog.Care.BondSecondsPerEffect,
            "pet adds a little bond and keeps coins unchanged");
        Assert(!game.Pet().Success && game.State.Coins == 25, "cooldown");
        Assert(!game.ClaimAchievement("hello").Success, "achievement cannot be claimed early");
        Assert(game.Buy("biscuit").Success && game.State.Coins == 17, "purchase atomic debit");
        Assert(game.Use("biscuit") is { Success: true, Pose: "feed_biscuit" } && !game.State.Inventory.ContainsKey("biscuit")
            && game.State.Progress[Metric.Feed] == 1, "consumable semantics");
        Assert(!game.Buy("test_item_missing").Success && game.State.Coins == 17, "unknown purchase does not debit the balance");
        Assert(game.DeliverFestivalGifts(game.Today) is null, "ordinary days leave the backpack and wallet alone");
        Assert(game.Explore().Success && game.Pending?.Id == "sunbeam", "weighted encounter");
        game = new GameSession(catalog, file, now, new ZeroRandom());
        Assert(game.Pending?.Id == "sunbeam" && !game.Travel("garden").Success, "pending encounter survived restart");
        var beforeChoice = game.State.BondSeconds;
        Assert(game.Choose("watch").Success && !game.Choose("watch").Success
            && game.State.BondSeconds > beforeChoice && game.State.Coins == 17, "choice idempotency without repeatable coins");
        Assert(!game.Explore().Success && !game.Travel("garden").Success, "exploration cooldown and locked location");
        var garden = catalog.Places.Single(place => place.Id == "garden");
        Assert(game.AdvanceOnline((int)(garden.RequiredAffection * catalog.Care.FullBondSeconds / catalog.Balance.MaxMeter)).Success,
            "online companionship unlocks the garden");
        if (game.IsSleeping) Assert(game.AdvanceOnline(game.State.SleepSecondsRemaining).Success, "wake up before travelling");
        Assert(game.Travel("garden").Success && game.ActivePlace.Id == "garden", "travel to unlocked location");
        Assert(game.SaveMemo("今天和团子一起晒太阳。").Success, "companion diary");
        now.Now = new DateTimeOffset(2027, 1, 2, 4, 0, 0, TimeSpan.Zero);
        game = new GameSession(catalog, file, now, new ZeroRandom());
        Assert(!game.ClaimAchievement("hello").Success, "achievement stays locked after restart and new year");
        Assert(game.State.Diary.Last().Text == "今天和团子一起晒太阳。" && game.ActivePlace.Id == "garden", "reload diary and place");
        Console.WriteLine("PASS: interactions, cooldown, economy, inventory, exploration, event choices, achievements, festival and diary");

        var restPath = Path.Combine(root, "rest-progress.json");
        var resting = new GameSession(catalog, restPath, now, new ZeroRandom());
        var restTarget = catalog.Achievements.Single(item => item.Id == "well_rested").Target;
        for (var i = 1; i <= restTarget; i++)
        {
            Assert(resting.Explore().Success && resting.Pending?.Id == "sunbeam", "rest encounter fixture");
            Assert(resting.Choose("rest").Success && !resting.Choose("rest").Success
                && resting.State.Progress[Metric.Rest] == i, "exploration rest advances progress exactly once per encounter");
            now.Now = now.Now.AddMinutes(2);
        }
        resting = new GameSession(catalog, restPath, now);
        Assert(resting.State.UnlockedAchievements.ContainsKey("well_rested")
            && resting.ClaimAchievement("well_rested").Success && !resting.ClaimAchievement("well_rested").Success,
            "rest achievement progress and one-time rewards survive reload");

        var balance = game.State.Coins;
        var blockedPath = Path.Combine(root, "blocked");
        File.WriteAllText(blockedPath, "Cannot be a directory.");
        var blocked = new GameSession(catalog, Path.Combine(blockedPath, "save.json"), now);
        var original = blocked.State;
        Assert(!blocked.Pet().Success && ReferenceEquals(original, blocked.State) && blocked.State.Coins == 25 && blocked.State.UnlockedAchievements.Count == 0, "save failure rolls back both rewards and unlocks");

        // One valid backup survives recovery and is never rotated from a damaged source.
        File.WriteAllText(file, "{bad");
        var backup = File.ReadAllText(file + ".bak");
        game = new GameSession(catalog, file, now);
        Assert(game.Notice?.Contains("已读取备份") == true && game.State.Coins == balance, "backup recovery");
        Assert(game.SaveMemo("恢复完成。").Success && File.ReadAllText(file + ".bak") == backup
            && Directory.GetFiles(root, "game.json.*.previous").Length == 1, "preserve damaged file and valid backup");

        var future = "{\"schemaVersion\":5,\"coins\":101}";
        File.WriteAllText(file, future);
        game = new GameSession(catalog, file, now);
        Assert(game.Notice?.Contains("更新版本") == true && !game.Pet().Success && File.ReadAllText(file) == future, "future primary read-only");
        var v1 = Path.Combine(root, "v1.json");
        File.WriteAllText(v1, "{\"schemaVersion\":1,\"contentRevision\":\"0.9.0\",\"coins\":14,\"activePlaceId\":\"home\"}");
        game = new GameSession(catalog, v1, now);
        Assert(game.State.SchemaVersion == PetSave.CurrentVersion && game.State.Coins == 14 && game.Pet().Success, "v1 migration");
        Assert(Directory.GetFiles(root, "v1.json.*.previous").Length == 1
            && new GameSession(catalog, v1, now).State.Coins == 14, "v1 preserved and migrated data persists");
        var broken = Path.Combine(root, "broken.json");
        File.WriteAllText(broken, "{}");
        Assert(!new GameSession(catalog, broken, now).Pet().Success && File.ReadAllText(broken) == "{}", "unrecoverable file protection");
        var missing = Path.Combine(root, "missing-primary.json");
        File.WriteAllText(missing + ".bak", backup);
        game = new GameSession(catalog, missing, now);
        Assert(!File.Exists(missing) && game.Notice?.Contains("已读取备份") == true
            && game.State.Coins == balance && game.SaveMemo("主档缺失时从备份恢复。").Success,
            "missing primary recovers from backup; does not write until a command succeeds");
        File.WriteAllText(missing + ".bak", future);
        File.Delete(missing); // Removes only the test's reconstructed primary, exercising the backup-only path.
        game = new GameSession(catalog, missing, now);
        Assert(!game.Pet().Success && !File.Exists(missing) && File.ReadAllText(missing + ".bak") == future,
            "future backup stays read-only even if the primary is absent");
        Console.WriteLine("PASS: local transaction rollback, backup recovery, future version protection and v1 migration");

        var json = JsonSerializer.SerializeToNode(catalog, Catalog.Json)!;
        var newItem = json["items"]![0]!.DeepClone();
        newItem["id"] = "extra_cookie";
        newItem["name"] = "试验小点心";
        json["items"]!.AsArray().Add(newItem);
        var newPlace = json["places"]![0]!.DeepClone();
        newPlace["id"] = "extra_place";
        newPlace["name"] = "试验小路";
        var eventCopy = json["events"]![0]!.DeepClone();
        eventCopy["id"] = "test_encounter";
        eventCopy["title"] = "试验风铃";
        json["events"]!.AsArray().Add(eventCopy);
        newPlace["events"] = new JsonArray(JsonValue.Create("test_encounter"));
        newPlace["eventChancePercent"] = 100;
        json["places"]!.AsArray().Add(newPlace);
        json["balance"]!["pet"]!["coins"] = 9;
        var newAchievement = json["achievements"]![0]!.DeepClone();
        newAchievement["id"] = "extra_achievement";
        newAchievement["name"] = "试验成就";
        newAchievement["target"] = 1;
        json["achievements"]!.AsArray().Add(newAchievement);
        using var extended = new MemoryStream(Encoding.UTF8.GetBytes(json.ToJsonString()));
        var extendedCatalog = Catalog.Load(extended);
        var extendedSave = Path.Combine(root, "extended.json");
        game = new GameSession(extendedCatalog, extendedSave, now, new ZeroRandom());
        Assert(game.Buy("extra_cookie").Success && game.Use("extra_cookie").Success, "new JSON item works through standard commands");
        Assert(game.Travel("extra_place").Success && game.Explore().Success && game.Pending?.Id == "test_encounter",
            "new JSON place and event load and run through the standard event pool");
        game = new GameSession(extendedCatalog, extendedSave, now, new ZeroRandom());
        Assert(game.Pending?.Id == "test_encounter" && game.Choose("watch").Success && !game.Choose("watch").Success,
            "new data-only encounter round trips and can only be claimed once");
        var coinsBeforePet = game.State.Coins;
        Assert(game.Pet().Success && game.State.Coins == coinsBeforePet + 9
            && game.ClaimAchievement("extra_achievement").Success,
            "data-only balance update changes the reward and new achievement works through ordinary metrics");
        json["places"]![0]!["events"]![0] = "missing_event";
        using var invalid = new MemoryStream(Encoding.UTF8.GetBytes(json.ToJsonString()));
        try { Catalog.Load(invalid); throw new InvalidOperationException("missing content reference unexpectedly accepted"); }
        catch (InvalidDataException) { }
        Console.WriteLine("PASS: data-only item, place, event, achievement and reward tuning; rejected dangling reference");
    }

    private static readonly (PetZone Zone, float X, float Y, PetGesture Gesture, string Right, string Left)[] BodyClicks =
    [
        (PetZone.Paws, .67f, .93f, PetGesture.Shake, "paw_up", "paw_up_left"),
        (PetZone.Back, .37f, .48f, PetGesture.Lie, "lie_low", "lie_low_left"),
        (PetZone.Rump, .13f, .61f, PetGesture.Sit, "sit", "sit_left"),
        (PetZone.Belly, .43f, .78f, PetGesture.Roll, "roll_back_right", "roll_back_left"),
        (PetZone.Ears, .85f, .14f, PetGesture.EarFlick, "ear_flick_right", "ear_flick_left"),
        (PetZone.Muzzle, .965f, .375f, PetGesture.Yawn, "yawn_peak_right", "yawn_peak_left"),
        (PetZone.Head, .77f, .31f, PetGesture.HeadRub, "head_rub_peak_right", "head_rub_peak_left")
    ];

    private static Point BodyPoint(Rectangle ink, float x, float y, bool left) => new(
        ink.Left + (int)(ink.Width * (left ? 1 - x : x)), ink.Top + (int)(ink.Height * y));

    private static void CheckReactionsAndAchievements(string root)
    {
        var book = Catalog.LoadBuiltIn();
        var sequence = new ReactionSequence(book.Behavior.RepeatSeconds);
        var ink = new Rectangle(0, 0, 240, 200);
        foreach (var left in new[] { false, true })
        {
            var stand = left ? MotionPlan.LeftIdle : MotionPlan.Idle;
            foreach (var click in BodyClicks)
                Assert(ReactionMotion.Zone(BodyPoint(ink, click.X, click.Y, left), ink, stand) == click.Zone
                    && book.Behavior.Reaction(click.Zone, 5).Gesture == click.Gesture, $"standing {click.Zone} maps by facing and keeps its gesture");
            Assert(ReactionMotion.Zone(BodyPoint(ink, .75f, .67f, left), ink, stand) == PetZone.Chest,
                "the chest remains separate from the belly and forepaws");
            Assert(ReactionMotion.Zone(BodyPoint(ink, .965f, .33f, left), ink, left ? "sit_left" : "sit") == PetZone.Muzzle
                && ReactionMotion.Zone(BodyPoint(ink, .94f, .53f, left), ink, left ? "lie_low_left" : "lie_low") == PetZone.Muzzle
                && ReactionMotion.Zone(BodyPoint(ink, .43f, .61f, left), ink, left ? "roll_back_left" : "roll_back_right") == PetZone.Belly,
                "the visible nose and exposed belly move with the pose");
        }
        var first = book.Behavior.Reaction(PetZone.Head, sequence.Next(PetZone.Head, 0));
        var second = book.Behavior.Reaction(PetZone.Head, sequence.Next(PetZone.Head, 350));
        var third = book.Behavior.Reaction(PetZone.Head, sequence.Next(PetZone.Head, 750));
        Assert(new[] { first, second, third }.Distinct().Count() == 3 && third.Gesture == PetGesture.HeadRub
            && sequence.Next(PetZone.Paws, 800) == 0 && sequence.Next(PetZone.Paws, 9000) == 0, "repeat advances and resets by zone and time");
        foreach (var left in new[] { false, true })
        foreach (var gesture in Enum.GetValues<PetGesture>())
            Assert(MotionPlan.CreateReaction(left ? MotionPlan.LeftIdle : MotionPlan.Idle, gesture, left).All(frame => MotionPlan.FacesLeft(frame.Pose) == left),
                "reacting never changes the direction");
        for (var walkStep = 0; walkStep < 4; walkStep++)
            Assert(MotionPlan.CreateReaction(MotionPlan.FetchWalk(true, walkStep), PetGesture.Scratch, true)
                .All(frame => MotionPlan.FacesLeft(frame.Pose)), "clicking during any left walking frame never takes a right-facing detour");
        var fromBelly = MotionPlan.CreateReaction("roll_back_left", PetGesture.Shake, true);
        Assert(fromBelly[0].Pose == "roll_in_left" && fromBelly.Any(frame => frame.Pose == "paw_up_left")
            && fromBelly.All(frame => frame.Pose != MotionPlan.LeftIdle || frame == fromBelly[^1]),
            "interrupted roll lowers back to the side and reaches handshake without a detour through standing");
        var fromPaw = MotionPlan.CreateReaction("paw_up", PetGesture.Lie, false);
        Assert(fromPaw[0].Pose == "paw_mid" && fromPaw.Any(frame => frame.Pose == "sit")
            && fromPaw.Any(frame => frame.Pose == "lie_low"), "switching from handshake to lying uses seated bridge poses");
        var normalIdle = new Random(775);
        var tiredIdle = new Random(775);
        var normalChoices = Enumerable.Range(0, 500).Select(_ => DesktopActivity.ChooseGesture(book.Behavior.Idle, "放松", normalIdle)).ToArray();
        var tiredChoices = Enumerable.Range(0, 500).Select(_ => DesktopActivity.ChooseGesture(book.Behavior.Idle, "困倦", tiredIdle)).ToArray();
        Assert(new[] { PetGesture.Yawn, PetGesture.Stretch, PetGesture.Sniff, PetGesture.Listen, PetGesture.Scratch, PetGesture.EarFlick }.All(normalChoices.Contains)
            && !normalChoices.Contains(PetGesture.Nap) && tiredChoices.Contains(PetGesture.Nap)
            && tiredChoices.Count(g => g == PetGesture.Yawn) > normalChoices.Count(g => g == PetGesture.Yawn),
            "new idle animations enter the normal pool, with sleepy yawn and nap weighted separately");
        Assert(Enumerable.Range(0, 100).All(_ => DesktopActivity.ChooseGesture(book.Behavior.Idle, "困倦", tiredIdle, PetGesture.Yawn) != PetGesture.Yawn)
            && DesktopActivity.ChooseGesture([new(PetGesture.Yawn, 1)], "放松", normalIdle, PetGesture.Yawn) == PetGesture.Yawn,
            "exclude all previous gesture entries, with fallback when it is the only eligible gesture");

        var now = new ManualClock(new DateTimeOffset(2026, 11, 25, 4, 0, 0, TimeSpan.Zero));
        var snap = Path.Combine(root, "achievement-data.json");
        var game = new GameSession(book, snap, now);
        var hello = book.Achievements.Single(item => item.Id == "hello");
        var head = book.Achievements.Single(item => item.Id == "head_pat");
        Assert(game.Touch(PetZone.Head, first.Text).Success && !game.State.UnlockedAchievements.ContainsKey(hello.Id),
            "one pet no longer unlocks the introductory achievement");
        var coins = game.State.Coins;
        Assert(!game.Touch(PetZone.Head, second.Text).Success && game.State.Coins == coins, "repeated feedback cannot farm rewards");
        for (var count = 2; count <= head.Target; count++)
        {
            now.Now = now.Now.AddMinutes(1);
            var touch = game.Touch(count == 2 ? PetZone.Ears : PetZone.Head, third.Text);
            Assert(touch.Success, "head interaction after cooldown");
            if (count == hello.Target)
                Assert(touch.Unlocks?.Contains(hello.Name) == true && game.State.UnlockedAchievements[hello.Id] == now.Now,
                    "the harder threshold records the exact unlock time");
        }
        game = new GameSession(book, snap, now);
        Assert(game.State.UnlockedAchievements.ContainsKey("head_pat") && game.ClaimAchievement("hello").Success
            && !game.ClaimAchievement("hello").Success, "unlocks and reward idempotency survive reload");

        var previous = Path.Combine(root, "v2-retired-content.json");
        var old = """{"schemaVersion":2,"contentRevision":"1.5.0","coins":71,"affection":15,"activePlaceId":"home","equippedId":"moss_bandana","inventory":{"moss_bandana":1,"blue_ball":1,"berry":2},"progress":{"pet":4,"equip":2},"claimedAchievements":["hello","wardrobe"],"diary":[{"at":"2026-11-19T03:00:00Z","text":"团子在家。"}]}""";
        File.WriteAllText(previous, old);
        game = new GameSession(book, previous, now);
        Assert(game.State.Coins == 71 && game.State.Affection == 15 && game.State.Inventory.Count == 2
            && game.State.Inventory["blue_ball"] == 1 && game.State.Inventory["berry"] == 2 && game.State.Diary.Count == 1
            && game.State.UnlockedAchievements.TryGetValue("hello", out var legacyTime) && legacyTime is null
            && !game.ClaimAchievement("hello").Success && File.ReadAllText(previous) == old,
            "old save removes retired data without losing unrelated inventory or awarding previous claims again");
        Assert(game.SaveMemo("继续陪伴。").Success && new GameSession(book, previous, now).State.Diary.Count == 2
            && Directory.GetFiles(root, "v2-retired-content.json.*.previous").Select(File.ReadAllText).Single() == old,
            "first new write preserves original version 2 profile for rollback");
        Console.WriteLine("PASS: pose-aware body zones, stable gestures, idle scratch, achievement unlock and v2 migration");
    }

    private sealed class ZeroRandom : Random
    {
        public override int Next(int maxValue) => 0;
        public override long NextInt64(long maxValue) => 0;
    }

    private sealed class ManualClock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
