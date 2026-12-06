using System.Drawing.Imaging;
using System.Reflection;
using System.Text;
using System.Text.Json;

namespace Tuanzi;

internal static partial class Checks
{
    private static readonly string[] NewFood = ["chicken_bites", "sweet_potato", "goat_milk"];
    private static readonly string[] NewToys = ["orange_ball", "mint_disc", "purple_rope"];

    private static void CheckMarketCatalog(string root)
    {
        var catalog = Catalog.LoadBuiltIn();
        var save = Path.Combine(root, "market-save.json");
        var original = new PetSave
        {
            ContentRevision = "1.9.0", ActivePlaceId = catalog.HomeId, Coins = 400, Joy = 20, Energy = 35,
            Inventory = new() { ["biscuit"] = 2, ["blue_ball"] = 1 }
        };
        File.WriteAllText(save, JsonSerializer.Serialize(original, Catalog.Json));
        var clock = new ManualClock(new DateTimeOffset(2026, 11, 25, 4, 0, 0, TimeSpan.Zero));
        var game = new GameSession(catalog, save, clock);
        Assert(catalog.Items.Select(item => item.Illustration).Distinct().Count() == catalog.Items.Length
            && catalog.Items.All(item => item.Illustration is not null), "each built-in item has a distinct illustration");
        Assert(game.State.Inventory["biscuit"] == 2 && game.State.Inventory["blue_ball"] == 1,
            "old catalog inventory loads without discarding stable IDs");
        var animations = new HashSet<string>();
        foreach (var id in NewFood)
        {
            var item = catalog.Items.Single(entry => entry.Id == id);
            var before = game.State;
            Assert(game.Buy(id).Success && game.State.Coins == before.Coins - item.Price, "food debits the displayed price");
            var result = game.Use(id);
            var effect = item.Effect!;
            Assert(result.Success && result.Pose is { } pose && animations.Add(pose) && MotionPlan.HasFeedAnimation(pose)
                && game.State.Energy == before.Energy + effect.Energy
                && game.State.BondSeconds == before.BondSeconds + effect.Affection * catalog.Care.BondSecondsPerEffect
                && game.State.Joy == before.Joy + effect.Joy && !game.State.Inventory.ContainsKey(id),
                "each new food has the advertised effects, its own animation and consumes one serving");
        }
        foreach (var id in NewToys)
        {
            var item = catalog.Items.Single(entry => entry.Id == id);
            Assert(game.Buy(id).Success && !game.Buy(id).Success, "each new toy is purchased at most once");
            var before = game.State;
            Assert(game.Use(id).Success && !game.Use(id).Success && game.State.Inventory[id] == 1
                && game.State.Joy == before.Joy + catalog.Balance.Play.Joy + item.Effect!.Joy
                && game.State.Progress[Metric.Play] == before.Progress.GetValueOrDefault(Metric.Play) + 1,
                "toy bonus applies once under the normal cooldown and does not consume the item");
            clock.Now = clock.Now.AddMinutes(1);
        }
        var restored = new GameSession(catalog, save, clock);
        Assert(restored.State.ContentRevision == catalog.Revision && NewToys.All(id => restored.State.Inventory[id] == 1)
            && restored.State.Inventory["biscuit"] == 2 && restored.State.Inventory["blue_ball"] == 1
            && restored.Use("mint_disc").Success, "old and new items round-trip together and toys remain reusable");

        var json = JsonSerializer.SerializeToNode(catalog, Catalog.Json)!;
        var appearance = json["items"]!.AsArray().Single(entry => entry!["id"]!.GetValue<string>() == "mint_disc")!["appearance"]!;
        json["items"]![0]!["appearance"] = appearance.DeepClone();
        using var invalid = new MemoryStream(Encoding.UTF8.GetBytes(json.ToJsonString()));
        try { Catalog.Load(invalid); throw new InvalidOperationException("food accepted a toy appearance"); }
        catch (InvalidDataException) { }
        json["items"]![0]!["appearance"] = null;
        json["items"]![0]!["illustration"] = "missing_art";
        using var invalidArt = new MemoryStream(Encoding.UTF8.GetBytes(json.ToJsonString()));
        try { Catalog.Load(invalidArt); throw new InvalidOperationException("catalog accepted a missing illustration"); }
        catch (InvalidDataException) { }
        Console.WriteLine("PASS: expanded catalog, prices, distinct feeding motions and effects, reusable toys, legacy inventory, validation and reload");
    }

    private static void CheckMarketDesktop(string root)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        using var sprites = new SpriteLibrary();
        var catalog = Catalog.LoadBuiltIn();
        var save = Path.Combine(root, "market-desktop.json");
        File.WriteAllText(save, JsonSerializer.Serialize(new PetSave
        {
            ContentRevision = catalog.Revision, ActivePlaceId = catalog.HomeId, Coins = 250, Joy = 24, Energy = 60
        }, Catalog.Json));
        var clock = new ManualClock(DateTimeOffset.UtcNow);
        var game = new GameSession(catalog, save, clock);
        using var context = new TuanziContext(game, Path.Combine(root, "market-settings.json"), sprites, welcome: false);
        var pet = Application.OpenForms.OfType<PetWindow>().Single();
        var menu = pet.ContextMenuStrip!;
        Menu(menu, "打开团子的小窝").PerformClick();
        var dashboard = Application.OpenForms.OfType<Dashboard>().Single();
        Pump(220);
        bool HasItem(string name) => Descendants(dashboard).OfType<Label>().Any(label => label.Text == name);
        var products = catalog.Items.Where(item => !item.GiftOnly).ToArray();
        Assert(products.All(item => HasItem(item.Name)) && catalog.Items.Where(item => item.GiftOnly).All(item => !HasItem(item.Name)),
            "all regular products appear in the shop and festival exclusives are backpack-only");
        var pictures = Descendants(dashboard).OfType<ProductPicture>().ToArray();
        Assert(pictures.Length == products.Length && pictures.All(picture => picture.ClientRectangle.Width > 60),
            "all nine illustrated products have image regions within their cards");
        var grid = dashboard.Controls.Find("MarketGrid", true).Single();
        Assert(grid.Controls.Cast<Control>().Select(card => card.Left).Distinct().Count() == 3,
            "a full-width shop displays three columns");
        SaveDashboardPreview(dashboard, root, "market-preview.png");
        var normalSize = dashboard.Size;
        dashboard.Size = dashboard.MinimumSize;
        Pump(120);
        Assert(grid.Controls.Cast<Control>().Select(card => card.Left).Distinct().Count() == 2
            && grid.Controls.Cast<Control>().All(card => card.Right <= grid.ClientSize.Width)
            && Descendants(grid).OfType<Button>().All(action => action.Parent!.ClientRectangle.Contains(action.Bounds) && action.TabStop),
            "a narrow shop reflows to two columns with keyboard-reachable, unclipped actions");
        SaveDashboardPreview(dashboard, root, "market-narrow.png");
        dashboard.Size = normalSize;
        Pump(120);
        ButtonOf(dashboard, "零食").PerformClick();
        Assert(HasItem("羊奶小杯") && !HasItem("薄荷飞盘"), "food filter excludes the toys");
        ButtonOf(dashboard, "购买 · 7 金币").PerformClick();
        ButtonOf(dashboard, "背包").PerformClick();
        Assert(Descendants(dashboard).Count(control => control.Name == "ProductArt_chicken_bites") == 1,
            "inventory reuses the purchased item's illustration");
        ButtonOf(dashboard, "喂给团子").PerformClick();
        WaitForPose(() => pet.Pose == "chicken_chew", "new shop food plays its actual chewing pose", pet, timeoutMs: 1800);
        Assert(HasItem("背包还是空的"), "the consumed food disappears from the backpack");
        ButtonOf(dashboard, "商店").PerformClick();
        Assert(game.State.Progress[Metric.Feed] == 1 && HasItem("原味鸡肉丁") && !HasItem("薄荷飞盘"),
            "using a food preserves the selected category");

        ButtonOf(dashboard, "玩具").PerformClick();
        Assert(HasItem("紫色绳结") && !HasItem("羊奶小杯"), "toy filter excludes foods");
        SaveDashboardPreview(dashboard, root, "market-toys.png");
        var sprite = typeof(SpriteOverlay).GetField("_lastFrame", BindingFlags.NonPublic | BindingFlags.Instance)!;
        foreach (var id in NewToys)
        {
            var item = catalog.Items.Single(entry => entry.Id == id);
            ButtonOf(dashboard, $"购买 · {item.Price} 金币").PerformClick();
            Assert(Descendants(dashboard).OfType<Button>().Any(button => button.Text == "已拥有" && !button.Enabled),
                "owned toys have a disabled duplicate-purchase button");
            ButtonOf(dashboard, "背包").PerformClick();
            var owned = Descendants(dashboard).OfType<Label>().Single(label => label.Text == $"{item.Name}  ×1");
            var home = pet.Ground;
            ButtonOf(owned.Parent!, "抛出玩具").PerformClick();
            Form? Target() => Application.OpenForms.Cast<Form>().FirstOrDefault(form => form.Name == "DesktopBallTarget" && form.Visible);
            WaitForPose(() => Target() is not null, "a purchased toy opens the desktop target window", pet);
            var target = Target()!;
            var field = target.Bounds;
            var landing = new Point(Math.Clamp(home.X - 300, field.Left + 100, field.Right - 100),
                Math.Clamp(home.Y - 75, field.Top + 110, field.Bottom - 45));
            SendMessage(target.Handle, 0x0202, IntPtr.Zero, Coordinates(target.PointToClient(landing)));
            var prop = Application.OpenForms.OfType<SpriteOverlay>().Single(overlay => overlay.Name == "DesktopBall" && overlay.Visible);
            using var rendered = SpriteOverlay.Toy(prop.Width, item.Appearance);
            var active = (Bitmap)sprite.GetValue(prop)!;
            Assert(active.Size == rendered.Size && Enumerable.Range(0, active.Width).All(x => Enumerable.Range(0, active.Height)
                .All(y => active.GetPixel(x, y).ToArgb() == rendered.GetPixel(x, y).ToArgb())), "live throw uses the selected toy's shape and palette");
            WaitForPose(() => !prop.Visible, "the pet returns and drops the selected toy", pet, timeoutMs: 5500);
            Assert(pet.Ground == home && game.State.Inventory[id] == 1 && game.Remaining("play") > 0,
                "throw finishes at the starting point, credits one play and keeps the toy");
            clock.Now = clock.Now.AddMinutes(1);
            Menu(menu, "打开团子的小窝").PerformClick();
            ButtonOf(dashboard, "商店").PerformClick();
        }
        Assert(game.State.Progress[Metric.Play] == NewToys.Length, "one play is credited per thrown toy");
        pet.Close();
        Console.WriteLine("PASS: Windows shop filters, purchase, actual feeding and all three throwable toy shapes");
    }

    private static void SaveDashboardPreview(Form dashboard, string root, string name)
    {
        using var image = new Bitmap(dashboard.Width, dashboard.Height);
        dashboard.DrawToBitmap(image, new Rectangle(Point.Empty, image.Size));
        image.Save(Path.Combine(root, name), ImageFormat.Png);
    }
}
