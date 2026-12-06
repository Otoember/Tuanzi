using System.IO.Compression;
using System.Runtime.InteropServices;

namespace Tuanzi;

internal static partial class Checks
{
    private static void CheckFestivalCodes(string root)
    {
        var catalog = Catalog.LoadBuiltIn();
        var date = new ManualClock(new DateTimeOffset(2026, 6, 1, 4, 0, 0, TimeSpan.Zero));
        var save = Path.Combine(root, "festival-codes.json");
        var game = new GameSession(catalog, save, date);
        var foods = new[]
        {
            ("端午粽子", "festival_zongzi", 20), ("冬至饺子", "festival_jiaozi", 20),
            ("元宵汤圆", "festival_tangyuan", 12), ("清明青团", "festival_qingtuan", 12),
            ("中秋月饼", "festival_mooncake", 12)
        };
        foreach (var (code, id, quantity) in foods)
        {
            Assert(game.RedeemCode(code) is { Success: true, Pose: MotionPlan.GiftClip }
                && game.State.Inventory.GetValueOrDefault(id) == quantity
                && game.RedeemCode(code).Success && game.State.Inventory.GetValueOrDefault(id) == quantity * 2,
                $"{code} grants the intended food and can be redeemed twice");
        }

        var toys = new[]
        {
            ("蓝莓小汽车", "festival_car"), ("新春醒狮", "festival_lion"),
            ("红金风车", "festival_pinwheel"), ("新年星星", "festival_star")
        };
        foreach (var (code, id) in toys)
        {
            Assert(game.RedeemCode(code) is { Success: true, Pose: MotionPlan.GiftClip }
                && game.State.Inventory.GetValueOrDefault(id) == 1, $"{code} grants the intended toy once");
        }
        game = new GameSession(catalog, save, date);
        foreach (var (code, id) in toys)
            Assert(!game.RedeemCode(code).Success && game.State.Inventory.GetValueOrDefault(id) == 1, $"{code} stays single after reload");

        var fromFestival = new GameSession(catalog, Path.Combine(root, "festival-gift.json"), date);
        Assert(fromFestival.DeliverFestivalGifts(fromFestival.Today) is { Success: true }
            && !fromFestival.RedeemCode("蓝莓小汽车").Success && fromFestival.State.Inventory.GetValueOrDefault("festival_car") == 1,
            "a car from the holiday is also protected against duplicate redemption");
        Console.WriteLine("PASS: nine festival codes, repeatable food, one-per-save toys and holiday gift deduplication");
    }

    private static void CheckRedeem(string root)
    {
        var catalog = Catalog.LoadBuiltIn();
        var date = new ManualClock(new DateTimeOffset(2026, 12, 22, 4, 0, 0, TimeSpan.Zero));
        var save = Path.Combine(root, "promo-save.json");
        var game = new GameSession(catalog, save, date);
        Assert(!game.RedeemCode("unknown").Success && !File.Exists(save), "invalid codes leave the save untouched");
        Assert(game.RedeemCode(" I love Tuanzi ") is { Success: true, Pose: MotionPlan.GiftClip }
            && game.RedeemCode("I Love Tuanzi").Success && game.State.Coins == 2025, "repeatable coin code grants the full 1000 each time");
        Assert(game.RedeemCode("Egg").Success && game.RedeemCode("Egg").Success && game.State.Inventory["egg"] == 20
            && game.Use("egg").Success && game.State.Inventory["egg"] == 19, "repeatable egg code adds ten usable eggs");

        var zip = Path.Combine(root, "wallpapers.zip");
        Assert(game.RedeemCode("Tuanzi", zip) is { Success: true, Pose: MotionPlan.GiftClip }, "wallpaper code exports a gift archive");
        using (var archive = ZipFile.OpenRead(zip))
        {
            Assert(archive.Entries.Count == 3 && archive.Entries.Select(entry => entry.Name).Distinct().Count() == 3,
                "wallpaper pack contains exactly three named designs");
            foreach (var entry in archive.Entries)
            {
                using var stream = entry.Open();
                using var image = Image.FromStream(stream);
                Assert(image.Size == new Size(2560, 1440), "all wallpapers export as 2560×1440 JPEGs");
            }
        }
        Assert(game.DeliverFestivalGifts(game.Today) is { Success: true, Pose: MotionPlan.GiftClip }, "festival delivery requests the same opening animation");
        var previous = File.ReadAllBytes(save);
        Assert(game.ResetProgress().Success && game.State.Coins == 25 && game.State.Inventory.Count == 0
            && game.State.Diary.Count == 0 && game.DeliverFestivalGifts(game.Today) is null, "reset clears progress, preserves earned festival receipts");
        Assert(Directory.GetFiles(root, "promo-save.json.*.previous").Any(backup => previous.SequenceEqual(File.ReadAllBytes(backup)))
            && new GameSession(catalog, save, date).State.Coins == 25 && File.Exists(zip), "reset backup and exported wallpapers survive");
        var recoveredPath = Path.Combine(root, "recovered-promo.json");
        File.WriteAllBytes(recoveredPath + ".bak", previous);
        var recovered = new GameSession(catalog, recoveredPath, date);
        Assert(recovered.ResetProgress().Success && recovered.SaveMemo("重置后重新开始。 ").Success
            && Directory.GetFiles(root, "recovered-promo.json.*.previous").Any(backup => previous.SequenceEqual(File.ReadAllBytes(backup))),
            "reset also archives the recovery backup before subsequent saves rotate it");
        Console.WriteLine("PASS: repeating rewards, three 1440p wallpapers, reset backup and gift receipts");
    }

    private static void CheckRedeemDesktop(string root)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        using var sprites = new SpriteLibrary();
        var clock = new ManualClock(new DateTimeOffset(2026, 12, 21, 15, 59, 59, TimeSpan.Zero));
        var game = new GameSession(Catalog.LoadBuiltIn(), Path.Combine(root, "save.json"), clock);
        using var context = new TuanziContext(game, Path.Combine(root, "settings.json"), sprites, welcome: false);
        var pet = Application.OpenForms.OfType<PetWindow>().Single();
        Menu(pet.ContextMenuStrip!, "打开团子的小窝").PerformClick();
        var dashboard = Application.OpenForms.OfType<Dashboard>().Single();
        ButtonOf(dashboard, "设置").PerformClick();
        var code = (TextBox)dashboard.Controls.Find("RedeemCode", true).Single();
        code.Text = "Egg";
        ButtonOf(dashboard, "兑换").PerformClick();
        Assert(game.State.Inventory["egg"] == 10, "settings redeems through the production action");
        WaitForPose(() => pet.Pose == "gift_open_right", "redeem opens the gift box", pet, 3200);
        WaitForPose(() => pet.Pose == MotionPlan.Idle && !pet.IsBusy, "redeem animation returns to idle", pet, 3200);
        clock.Now = clock.Now.AddSeconds(1);
        WaitForPose(() => pet.Pose == "gift_open_right", "midnight festival delivery also opens a gift box", pet, 4200);
        SaveDashboardPreview(dashboard, root, "settings.png");

        void AnswerConfirmation(int choice)
        {
            using var timer = new System.Windows.Forms.Timer { Interval = 80 };
            var responded = false;
            timer.Tick += (_, _) =>
            {
                var modal = FindWindow("#32770", "确认重置进度");
                if (modal == IntPtr.Zero || GetWindowThreadProcessId(modal, out var owner) == 0 || owner != Environment.ProcessId) return;
                timer.Stop();
                responded = true;
                SendMessage(modal, 0x0111, (IntPtr)choice, IntPtr.Zero);
            };
            timer.Start();
            ButtonOf(dashboard, "重置进度…").PerformClick();
            Assert(responded, "reset waits for an actual confirmation dialog");
        }
        AnswerConfirmation(7);
        Assert(game.State.Inventory["egg"] == 10, "No preserves progress");
        AnswerConfirmation(6);
        Assert(game.State.Inventory.Count == 0 && game.State.Coins == 25, "Yes resets progress");
        pet.Close();
        Console.WriteLine("PASS: Settings UI, both gift animations, reset confirmation cancel and accept");
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindow(string className, string windowName);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr handle, out int processId);
}
