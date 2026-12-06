using System.Reflection;
using System.Text.Json;

namespace Tuanzi;

internal static partial class Checks
{
    private static void CheckFestivals(string root)
    {
        var catalog = Catalog.LoadBuiltIn();
        foreach (var (id, month, day) in new[]
        {
            ("spring_festival", 2, 17), ("lantern_festival", 3, 3), ("qingming", 4, 5),
            ("childrens_day", 6, 1), ("dragon_boat", 6, 19), ("mid_autumn", 9, 25), ("winter_solstice", 12, 22)
        })
        {
            var festival = catalog.Festivals.Single(entry => entry.Id == id);
            var date = new DateOnly(2026, month, day);
            Assert(festival.Receipt(date.AddDays(-1)) is null && festival.Receipt(date) == $"{id}:2026"
                && festival.Receipt(date.AddDays(6)) == $"{id}:2026" && festival.Receipt(date.AddDays(7)) is null,
                $"{id} starts on the calendar date and stays open for seven days");
        }
        Assert(catalog.Festivals.Single(festival => festival.Id == "winter_solstice").Receipt(new(2100, 12, 22)) == "winter_solstice:2100",
            "the year-specific offline solstice table covers its final year");

        var path = Path.Combine(root, "festival-gifts.json");
        var clock = new ManualClock(new DateTimeOffset(2026, 12, 21, 15, 59, 59, TimeSpan.Zero));
        File.WriteAllText(path, JsonSerializer.Serialize(new PetSave
        {
            ContentRevision = "1.18.3", ActivePlaceId = catalog.HomeId, Coins = 77, Energy = 60,
            ClaimedFestivals = ["winter_gift:2026"], Inventory = new() { ["blue_ball"] = 1 }
        }, Catalog.Json));
        var game = new GameSession(catalog, path, clock);
        Assert(game.DeliverFestivalGifts(game.Today) is null && !game.Buy("festival_jiaozi").Success, "no early gift, no free storefront purchase");
        clock.Now = clock.Now.AddSeconds(1);
        Assert(game.DeliverFestivalGifts(game.Today) is { Success: true }
            && game.State.Inventory["festival_jiaozi"] == 20 && game.State.Coins == 77, "Beijing midnight automatically gifts twenty dumplings");
        game = new GameSession(catalog, path, clock);
        Assert(game.DeliverFestivalGifts(game.Today) is null && game.State.ClaimedFestivals.Contains("winter_gift:2026")
            && game.State.Inventory["blue_ball"] == 1 && game.Use("festival_jiaozi").Success
            && game.State.Inventory["festival_jiaozi"] == 19, "restart keeps legacy receipts and feeding uses one gift");
        clock.Now = new DateTimeOffset(2027, 12, 23, 4, 0, 0, TimeSpan.Zero);
        Assert(game.DeliverFestivalGifts(game.Today) is { Success: true } && game.State.Inventory["festival_jiaozi"] == 39,
            "the next annual food gift stacks with the remainder");
        clock.Now = new DateTimeOffset(2026, 6, 19, 4, 0, 0, TimeSpan.Zero);
        Assert(game.DeliverFestivalGifts(game.Today) is { Success: true } && game.State.Inventory["festival_zongzi"] == 20,
            "the Dragon Boat Festival gifts twenty zongzi");
        Console.WriteLine("PASS: Beijing date, ten-event calendar, seven-day windows, dedupe, legacy profile and consumable gifts");
    }

    private static void CheckFestivalDesktop(string root)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        using var sprites = new SpriteLibrary();
        var clock = new ManualClock(new DateTimeOffset(2026, 5, 31, 15, 59, 59, TimeSpan.Zero));
        var game = new GameSession(Catalog.LoadBuiltIn(), Path.Combine(root, "game.json"), clock);
        using var context = new TuanziContext(game, Path.Combine(root, "settings.json"), sprites, welcome: false);
        var pet = Application.OpenForms.OfType<PetWindow>().Single();
        Menu(pet.ContextMenuStrip!, "打开团子的小窝").PerformClick();
        var dashboard = Application.OpenForms.OfType<Dashboard>().Single();
        ButtonOf(dashboard, "成就").PerformClick();
        Assert(!Descendants(dashboard).OfType<Label>().Any(label => label.Text == "季节礼物"), "rewards page contains only achievements");
        ButtonOf(dashboard, "商店与背包").PerformClick();
        ButtonOf(dashboard, "背包").PerformClick();
        clock.Now = clock.Now.AddSeconds(1);
        Pump(1300);
        Assert(game.State.Inventory.GetValueOrDefault("festival_car") == 1
            && dashboard.Controls.Find("ProductArt_festival_car", true).Single() is ProductPicture,
            "running across Beijing midnight auto-delivers the illustrated toy to the open backpack");
        SaveDashboardPreview(dashboard, root, "festival-inventory.png");

        var home = pet.Ground;
        ButtonOf(dashboard, "抛出玩具").PerformClick();
        Form? Target() => Application.OpenForms.Cast<Form>().FirstOrDefault(form => form.Name == "DesktopBallTarget" && form.Visible);
        WaitForPose(() => Target() is not null, "holiday toy opens the target picker", pet);
        var target = Target()!;
        var landing = new Point(Math.Clamp(home.X - 240, target.Left + 80, target.Right - 80),
            Math.Clamp(home.Y - 70, target.Top + 100, target.Bottom - 50));
        SendMessage(target.Handle, 0x0202, IntPtr.Zero, Coordinates(target.PointToClient(landing)));
        var prop = Application.OpenForms.OfType<SpriteOverlay>().Single(overlay => overlay.Name == "DesktopBall" && overlay.Visible);
        using var art = new MarketArtwork();
        using var expected = SpriteOverlay.Toy(prop.Width, null, art.Get("festival_car")!.Image);
        var actual = (Bitmap)typeof(SpriteOverlay).GetField("_lastFrame", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(prop)!;
        Assert(Enumerable.Range(0, actual.Width).All(x => Enumerable.Range(0, actual.Height)
            .All(y => actual.GetPixel(x, y).ToArgb() == expected.GetPixel(x, y).ToArgb())), "desktop fetch uses the actual car illustration");
        WaitForPose(() => !prop.Visible, "the pet returns with the car", pet, 5500);
        Assert(game.State.Inventory["festival_car"] == 1, "the car remains reusable");
        pet.Close();
        Console.WriteLine("PASS: hidden festival UI, midnight delivery to an open backpack and actual illustrated car fetch");
    }
}
