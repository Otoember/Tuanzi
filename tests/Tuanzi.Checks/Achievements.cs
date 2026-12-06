namespace Tuanzi;

internal static partial class Checks
{
    private const string GalleryProfile = """
        {"schemaVersion":4,"contentRevision":"1.21.0","coins":140,"affection":0,"joy":72,"energy":80,
        "activePlaceId":"home","progress":{"pet":29,"paws":16,"head":9,"buy":15,"play":10,"explore":121},
        "unlockedAchievements":{"hello":"2026-11-19T03:00:00Z"},"claimedAchievements":["hello"]}
        """;

    private static void CheckAchievementGallery(string root)
    {
        var catalog = Catalog.LoadBuiltIn();
        Assert(catalog.Achievements.Select(entry => entry.Illustration ?? 0).Order()
            .SequenceEqual(Enumerable.Range(1, AchievementArtwork.TileCount)), "every achievement has its own valid image");
        var path = Path.Combine(root, "gallery-save.json");
        File.WriteAllText(path, GalleryProfile);
        var game = new GameSession(catalog, path);
        Assert(game.State.UnlockedAchievements.TryGetValue("market_regular", out var history) && history is null
            && game.State.UnlockedAchievements["hello"] == DateTimeOffset.Parse("2026-11-19T03:00:00Z")
            && game.State.ClaimedAchievements.SetEquals(["hello"]) && File.ReadAllText(path) == GalleryProfile,
            "old progress is credited without fabricating a time, overwriting the profile, or claiming rewards");
        var reward = catalog.Achievements.Single(entry => entry.Id == "market_regular").RewardCoins;
        Assert(game.ClaimAchievement("market_regular").Success && game.State.Coins == 140 + reward,
            "an eligible historical achievement can be claimed immediately");
        game = new GameSession(catalog, path);
        Assert(!game.ClaimAchievement("market_regular").Success && !game.ClaimAchievement("hello").Success,
            "both old and new rewards remain one-time after reopening the save");
        Console.WriteLine("PASS: unique achievement artwork, historical progress, preserved timestamps and single claims");
    }

    private static void CheckAchievementDesktop(string root)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        using var sprites = new SpriteLibrary();
        var path = Path.Combine(root, "gallery-save.json");
        File.WriteAllText(path, GalleryProfile);
        var clock = new ManualClock(new DateTimeOffset(2026, 11, 26, 4, 0, 0, TimeSpan.Zero));
        var game = new GameSession(Catalog.LoadBuiltIn(), path, clock);
        using var context = new TuanziContext(game, Path.Combine(root, "gallery-settings.json"), sprites, welcome: false);
        var pet = Application.OpenForms.OfType<PetWindow>().Single();
        Menu(pet.ContextMenuStrip!, "打开团子的小窝").PerformClick();
        var dashboard = Application.OpenForms.OfType<Dashboard>().Single();
        var cursor = Cursor.Position;
        Cursor.Position = dashboard.PointToScreen(new Point(35, 35));
        ButtonOf(dashboard, "成就").PerformClick();
        Pump(250);

        Control[] Find(string name) => dashboard.Controls.Find(name, true);
        ComboBox Filter(string name) => (ComboBox)Find(name).Single();
        Assert(Find("AchievementArt_hello").Single() is AchievementPicture
            && Find("AchievementArt_Secret").Length == 1 && Find("AchievementArt_full_bond").Length == 0,
            "gallery uses original images and never gives a locked hidden achievement identifying art");
        Assert(Find("AchievementArt_long_walks").Length == 1, "earned hidden achievement uses its real illustration");
        var walletBefore = game.State.Coins;
        SaveDashboardPreview(dashboard, root, "achievement-gallery.png");

        ((Button)Find("AchievementPending").Single()).PerformClick();
        Assert(Filter("AchievementFilter").SelectedIndex == 3
            && Find("AchievementClaim_market_regular").Length == 1 && Find("AchievementArt_hello").Length == 0,
            "the summary button opens all pending rewards");
        Filter("AchievementFilter").SelectedIndex = 0;
        dashboard.Size = dashboard.MinimumSize;
        var categories = Filter("AchievementGroup");
        var beforeFilter = File.ReadAllText(path);
        categories.SelectedIndex = categories.Items.IndexOf("商店常客");
        Pump(150);
        Assert(Find("AchievementArt_hello").Length == 0 && Find("AchievementArt_market_patron").Length == 1
            && Find("AchievementArt_Secret").Length == 0, "category filtering shows only shop goals");
        Assert(File.ReadAllText(path) == beforeFilter, "selecting a category leaves the profile untouched");
        var claim = (Button)Find("AchievementClaim_market_regular").Single();
        SaveDashboardPreview(dashboard, root, "achievement-gallery-compact.png");
        var claimBounds = dashboard.RectangleToClient(claim.RectangleToScreen(claim.ClientRectangle));
        var meters = Descendants(dashboard).OfType<AchievementMeter>().Count();
        Assert(dashboard.ClientRectangle.Contains(claimBounds) && meters == 2,
            $"the reward button and locked progress meter are visible in a narrow gallery: {claimBounds} in {dashboard.ClientRectangle}, {meters} meters");

        Filter("AchievementFilter").SelectedIndex = 3;
        Assert(Find("AchievementArt_market_patron").Length == 0, "the pending reward filter excludes unfinished entries");
        ((Button)Find("AchievementClaim_market_regular").Single()).PerformClick();
        Assert(game.State.Coins > walletBefore && game.State.ClaimedAchievements.Contains("market_regular")
            && Find("AchievementClaim_market_regular").Length == 0
            && Filter("AchievementGroup").SelectedItem?.ToString() == "商店常客"
            && Filter("AchievementFilter").SelectedIndex == 3, "claim credits the wallet and refreshes the current filters");
        pet.Close();
        Cursor.Position = cursor;
        Console.WriteLine("PASS: Windows gallery artwork, hidden states, compact layout, filters and reward button");
    }
}
