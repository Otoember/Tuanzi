namespace Tuanzi;

internal static partial class Checks
{
    private const string OutingProfile = """
        {"schemaVersion":4,"contentRevision":"1.22.0","coins":420,"affection":100,
        "bondSeconds":1800000,"joy":65,"energy":100,"activePlaceId":"home",
        "progress":{"bondLevel":100},"unlockedAchievements":{"full_bond":null}}
        """;

    private static void CheckOutings(string root)
    {
        var catalog = Catalog.LoadBuiltIn();
        Assert(catalog.Places.Select(place => place.Scene?.Artwork ?? 0).Order()
                .SequenceEqual(Enumerable.Range(1, OutingArtwork.SceneCount))
            && catalog.Events.Length == 12 && catalog.Events.Sum(entry => entry.Choices.Length) == 25
            && catalog.Events.SelectMany(entry => entry.Choices).All(choice => choice.Illustration is not null && choice.Action is not null),
            "all six destinations and 25 event choices have art and corresponding actions");
        var save = Path.Combine(root, "outing-catalog.json");
        File.WriteAllText(save, OutingProfile);
        var time = new ManualClock(new DateTimeOffset(2026, 11, 26, 4, 0, 0, TimeSpan.Zero));
        var game = new GameSession(catalog, save, time, new ZeroRandom());
        foreach (var place in catalog.Places.Where(place => place.RequiredAffection > 20))
        {
            Assert(game.Travel(place.Id).Success && game.Explore().Success
                && game.Pending?.Id == place.Events[0], $"exploration reaches the encounter pool at {place.Id}");
            var before = game.State.Progress.GetValueOrDefault(Metric.Explore);
            Assert(!game.Travel("home").Success && !game.Explore().Success && game.Choose(game.Pending!.Choices[0].Id).Success
                && !game.Explore().Success && game.State.Progress[Metric.Explore] == before,
                "events settle once and retain the per-destination cooldown");
        }
        game = new GameSession(catalog, save, time);
        Assert(game.State.ActivePlaceId == "meadow" && game.State.Diary.Count == 6 && game.State.Coins == 420,
            "new exploration preserves location, event outcomes and the existing coin economy");
        Console.WriteLine("PASS: six illustrated places, twelve events, matching actions and saved trip outcomes");
    }

    private static void CheckOutingsDesktop(string root)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        using var sprites = new SpriteLibrary();
        var save = Path.Combine(root, "outing-ui.json");
        File.WriteAllText(save, OutingProfile);
        var time = new ManualClock(new DateTimeOffset(2026, 11, 26, 4, 0, 0, TimeSpan.Zero));
        var game = new GameSession(Catalog.LoadBuiltIn(), save, time, new SnowOutingRandom());
        using var context = new TuanziContext(game, Path.Combine(root, "outing-settings.json"), sprites, welcome: false);
        var pet = Application.OpenForms.OfType<PetWindow>().Single();
        var cursor = Cursor.Position;
        try
        {
            Menu(pet.ContextMenuStrip!, "打开团子的小窝").PerformClick();
            var dashboard = Application.OpenForms.OfType<Dashboard>().Single();
            Cursor.Position = dashboard.PointToScreen(new Point(35, 35));
            ButtonOf(dashboard, "外出探索").PerformClick();
            var stage = (OutingStage)dashboard.Controls.Find("OutingStage", true).Single();
            Assert(dashboard.Controls.Find("OutingPlaceArt_garden", true).Single() is HomePicture
                && dashboard.Controls.Find("OutingPlaceArt_meadow", true).Single() is HomePicture,
                "the destination chooser paints the old and new locations");
            SaveDashboardPreview(dashboard, root, "outing-home.png");

            ButtonNamed("OutingTravel_snow").PerformClick();
            Assert(game.ActivePlace.Id == "snow" && ReferenceEquals(stage, dashboard.Controls.Find("OutingStage", true).Single()),
                "switching destinations swaps the background on the existing stage");
            WaitForPose(() => stage.Position > .49, "walking advances across the illustration", pet, 3600);
            ButtonOf(dashboard, "开始探索").PerformClick();
            Assert(game.Pending?.Id == "snowprint" && dashboard.Controls.Find("OutingOptionArt_remember", true).Length == 1
                && dashboard.Controls.Find("OutingOptionArt_home", true).Length == 1,
                "the live snow encounter shows actions with illustrations");
            WaitForPose(() => stage.Pose == "entrance_air" && stage.Lift > .55, "the snow jump uses an airborne frame on the stage", pet, 4100);
            SaveDashboardPreview(dashboard, root, "outing-snow-event.png");

            ButtonNamed("OutingChoice_home").PerformClick();
            WaitForPose(() => stage.Pose == MotionPlan.SleepingPose(false), "the illustrated rest choice makes the dog lie down", pet, 4500);
            Assert(game.Pending is null && game.State.Progress.GetValueOrDefault(Metric.Rest) == 1
                && game.State.Progress.GetValueOrDefault(Metric.Explore) == 1 && !game.IsSleeping,
                "the scene animation plays after one committed choice and leaves real sleep state alone");

            ButtonNamed("OutingTravel_meadow").PerformClick();
            Assert(game.ActivePlace.Id == "meadow", "travel reaches the new night scene");
            WaitForPose(() => stage.Position > .52, "the dog walks across the moonlit backdrop", pet, 3200);
            dashboard.Size = dashboard.MinimumSize;
            Pump(110);
            Assert(dashboard.ClientRectangle.Contains(dashboard.RectangleToClient(stage.RectangleToScreen(stage.ClientRectangle)))
                && dashboard.Controls.Find("OutingTravel_river", true).Single().Enabled, "the small dashboard keeps the stage and route controls usable");
            SaveDashboardPreview(dashboard, root, "outing-meadow-compact.png");

            Button ButtonNamed(string name) => (Button)dashboard.Controls.Find(name, true).Single();
        }
        finally
        {
            pet.Close();
            Cursor.Position = cursor;
        }
        Console.WriteLine("PASS: Windows outings page, travel, scene movement, illustrated event choices, snowy jump and rest");
    }

    private sealed class SnowOutingRandom : Random
    {
        public override int Next(int maxValue) => 0;
        public override long NextInt64(long maxValue) => Math.Min(3, maxValue - 1);
    }
}
