using System.Diagnostics;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Reflection;

namespace Tuanzi;

internal static partial class Checks
{
    [StructLayout(LayoutKind.Sequential)]
    private struct Edges { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr handle, out Edges rect);
    [DllImport("user32.dll")] private static extern IntPtr WindowFromPoint(Point point);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr handle);
    [DllImport("user32.dll")] private static extern uint GetDpiForWindow(IntPtr handle);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr handle, IntPtr after,
        int x, int y, int width, int height, uint flags);
    [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr handle, uint message, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")] private static extern void mouse_event(uint flags, uint dx, uint dy, uint data, UIntPtr extra);

    private static void CheckDesktop(string root)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        using var sprites = new SpriteLibrary();
        using var stand = sprites.Render("stand", 100);
        using var asleep = sprites.Render("sleep", 100);
        var difference = FindDifference(stand, asleep);
        var state = Path.Combine(root, "desktop-game.json");
        var settings = Path.Combine(root, "desktop-settings.json");
        var time = new ManualClock(DateTimeOffset.UtcNow);
        var game = new GameSession(Catalog.LoadBuiltIn(), state, time, new ZeroRandom());
        var area = Screen.FromPoint(Cursor.Position).WorkingArea;
        var middle = new Point(area.Left + area.Width / 2, area.Top + area.Height / 2);
        var background = Color.FromArgb(44, 73, 84);
        using var backdrop = new Form
        {
            Bounds = new Rectangle(middle.X - 235, middle.Y - 235, 470, 470),
            FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.Manual,
            BackColor = background, ShowInTaskbar = false, TopMost = true
        };
        var backdropClicks = 0;
        backdrop.MouseClick += (_, _) => backdropClicks++;
        backdrop.Show();
        using var context = new TuanziContext(game, settings, sprites, welcome: false);
        Pump(280);
        var pet = Application.OpenForms.OfType<PetWindow>().Single();
        pet.Location = new Point(middle.X - 122, middle.Y - 122);
        Assert(SetWindowPos(backdrop.Handle, new IntPtr(-1), 0, 0, 0, 0, 0x13)
            && SetWindowPos(pet.Handle, new IntPtr(-1), 0, 0, 0, 0, 0x13), "controlled topmost order");
        Pump(120);
        var initial = Bounds(pet);
        Console.WriteLine($"Windows work area={area}, DPI={GetDpiForWindow(pet.Handle)}; original={initial}");
        Assert(initial.Size == new Size(244, 244), "default physical pet dimensions");
        var body = FindBody(stand);
        Point At(Point offset) => new(pet.Left + offset.X, pet.Top + offset.Y);
        var margin = new Point(3, 3);
        var bodyHit = WindowFromPoint(At(body));
        var marginHit = WindowFromPoint(At(margin));
        Assert(bodyHit == pet.Handle && marginHit == backdrop.Handle,
            $"native hit testing: body={bodyHit}/{pet.Handle}, margin={marginHit}/{backdrop.Handle}, backdrop={Bounds(backdrop)}");
        var menu = pet.ContextMenuStrip!;
        SendMessage(pet.Handle, 0x007b, pet.Handle, Coordinates(At(body)));
        Pump(120);
        Assert(menu.Visible, "native context menu opens");
        menu.Close();
        var sizes = Menu(menu, "大小");
        var options = sizes.DropDownItems.Cast<ToolStripMenuItem>().ToArray();
        foreach (var (index, pixels) in new[] { (0, 183), (2, 305), (3, 366), (1, 244) })
        {
            options[index].PerformClick();
            Pump(70);
            var current = Bounds(pet);
            Assert(current.Size == new Size(pixels, pixels) && current.Bottom == initial.Bottom &&
                   current.Left + current.Width / 2 == initial.Left + initial.Width / 2, "size preset and stable ground anchor");
        }
        Console.WriteLine("PASS: native context menu and four reversible, bottom-anchored sizes");

        var pointer = Cursor.Position;
        var held = false;
        try
        {
            Cursor.Position = At(margin);
            Assert(WindowFromPoint(Cursor.Position) == backdrop.Handle, "controlled click location");
            mouse_event(2, 0, 0, 0, UIntPtr.Zero);
            mouse_event(4, 0, 0, 0, UIntPtr.Zero);
            Pump(140);
            Assert(backdropClicks == 1, "real click through transparent pixel");
            // Clicking a topmost test backdrop can raise it above the pet.
            Assert(SetWindowPos(pet.Handle, new IntPtr(-1), 0, 0, 0, 0, 0x13)
                && WindowFromPoint(At(body)) == pet.Handle, "controlled stacking after backdrop activation");
            Menu(menu, "整只鼠标穿透").PerformClick();
            Pump(100);
            Assert(WindowFromPoint(At(body)) == backdrop.Handle, "full click-through affects opaque body");
            Menu(menu, "整只鼠标穿透").PerformClick(); // Shared tray action.
            Pump(100);
            Assert(WindowFromPoint(At(body)) == pet.Handle, "the shared tray action restores input");

            pet.Activate();
            Pump(120);
            var beforeDrag = Bounds(pet);
            var from = At(body);
            Cursor.Position = from;
            Assert(WindowFromPoint(Cursor.Position) == pet.Handle, "controlled drag location");
            mouse_event(2, 0, 0, 0, UIntPtr.Zero);
            held = true;
            for (var attempt = 0; attempt < 4 && !pet.Capture; attempt++) Pump(80);
            Assert(pet.Capture, "the test window did not acquire drag capture");
            Cursor.Position = Point.Add(from, new Size(32, -16));
            WaitForPose(() => pet.Pose is "drag_hold" or "drag_sway", "held dog reaches lifted animation frames", pet);
            Cursor.Position = Point.Add(from, new Size(-30, -16));
            WaitForPose(() => pet.Capture && pet.Pose is "drag_hold_left" or "drag_sway_left",
                "right to left keeps the dog lifted", pet);
            Cursor.Position = Point.Add(from, new Size(-26, 28));
            Pump(235);
            Assert(pet.Pose is "drag_hold_left" or "drag_sway_left", "vertical movement with slight jitter keeps the dog facing left");
            var actual = Cursor.Position;
            mouse_event(4, 0, 0, 0, UIntPtr.Zero);
            held = false;
            Pump(550);
            var latest = Bounds(pet);
            var expected = Point.Add(beforeDrag.Location, new Size(actual.X - from.X, actual.Y - from.Y));
            // The input API and WinForms events round fractional logical distances into physical pixels.
            var inputTolerance = (int)Math.Ceiling(GetDpiForWindow(pet.Handle) / 96d * 2);
            Assert(Math.Abs(latest.Left - expected.X) <= inputTolerance && Math.Abs(latest.Top - expected.Y) <= inputTolerance
                && latest.Size == initial.Size && !pet.Capture,
                $"real desktop drag after restoring click input: expected={expected}, actual={latest}, capture={pet.Capture}");
            Assert(pet.Pose == MotionPlan.LeftIdle, "left drag releases into a left-facing standing frame");

            using var leftIdle = sprites.Render(MotionPlan.LeftIdle, 100);
            var secondGrab = At(FindBody(leftIdle));
            Cursor.Position = secondGrab;
            Assert(WindowFromPoint(secondGrab) == pet.Handle, "second grab starts on the left-facing dog");
            mouse_event(2, 0, 0, 0, UIntPtr.Zero);
            held = true;
            Pump(120);
            Cursor.Position = Point.Add(secondGrab, new Size(0, -25));
            WaitForPose(() => pet.Capture && pet.Pose is "drag_hold_left" or "drag_sway_left",
                "a vertical drag lifts the left-facing dog without turning", pet);
            Cursor.Position = Point.Add(secondGrab, new Size(40, -25));
            WaitForPose(() => pet.Capture && pet.Pose is "drag_hold" or "drag_sway",
                "left to right keeps the dog lifted", pet);
            mouse_event(4, 0, 0, 0, UIntPtr.Zero);
            held = false;
            Pump(550);
            Assert(!pet.Capture && pet.Pose == MotionPlan.Idle, "right drag releases into a right-facing standing frame");
            Console.WriteLine("PASS: native drag reverses both directions while held, ignores vertical jitter, and settles facing the final way");

            Assert(WindowFromPoint(At(difference)) == pet.Handle, "standing occludes hit point above sleeping pose");
            pet.Play("sleep");
            Pump(1250);
            using (var preview = Screenshot(Bounds(pet)))
            {
                preview.Save(Path.Combine(root, "sleep-preview.png"), ImageFormat.Png);
                Assert(preview.GetPixel(difference.X, difference.Y).ToArgb() == background.ToArgb(),
                    $"newly transparent animation pixel renders the backdrop: point={difference}, " +
                    $"pixel={preview.GetPixel(difference.X, difference.Y)}, expected={background}");
            }
            Assert(WindowFromPoint(At(difference)) == backdrop.Handle,
                $"new transparent pixels become clickable: hit={WindowFromPoint(At(difference))}, expected={backdrop.Handle}");
            pet.Play("walk");
            var walkFrom = pet.Left;
            var displacements = new List<int> { walkFrom };
            for (var step = 0; step < 50; step++)
            {
                Pump(24);
                displacements.Add(pet.Left);
            }
            var steps = displacements.Zip(displacements.Skip(1)).Select(pair => pair.Second - pair.First).ToArray();
            Assert(displacements.Distinct().Count() >= 6 && steps.All(step => step is >= 0 and <= 5),
                "walking movement is monotonic and uses small increments between sprite frames");
        }
        finally
        {
            if (held) mouse_event(4, 0, 0, 0, UIntPtr.Zero);
            Cursor.Position = pointer;
        }
        Console.WriteLine("PASS: real pointer click and drag, full pass-through with shared recovery command, animated alpha hit change and walking");

        Menu(menu, "打开团子的小窝").PerformClick();
        Pump(320);
        var dashboard = Application.OpenForms.OfType<Dashboard>().Single();
        Assert(dashboard.Visible, "open dashboard from menu");
        backdrop.Bounds = area;
        Assert(SetWindowPos(backdrop.Handle, new IntPtr(-1), 0, 0, 0, 0, 0x13), "isolated screenshot background");
        dashboard.TopMost = true;
        Assert(SetWindowPos(dashboard.Handle, new IntPtr(-1), 0, 0, 0, 0, 0x13), "bring dashboard over backdrop");
        dashboard.Activate();
        Pump(200);
        using (var image = Screenshot(Bounds(dashboard)))
            image.Save(Path.Combine(root, "dashboard-preview.png"), ImageFormat.Png);
        CheckDashboardNavigation(dashboard, game);
        dashboard.Hide();
        CheckInteractionExtensions(root, area, pet, backdrop, game, time, body);
        var beforeIdle = game.State;
        CheckStrolling(context, pet, area, sprites);
        Assert(game.State.Progress.GetValueOrDefault(Metric.Pet) == beforeIdle.Progress.GetValueOrDefault(Metric.Pet)
            && game.State.Diary.SequenceEqual(beforeIdle.Diary), "autonomous animations add no interaction or diary entry");
        CheckBodyClickReactions(pet, area, sprites, root);
        dashboard.Show();
        dashboard.Activate();
        ButtonOf(dashboard, "成就").PerformClick();
        var achievementFilter = dashboard.Controls.Find("AchievementFilter", true).OfType<ComboBox>().Single();
        achievementFilter.SelectedIndex = 1;
        Assert(game.State.Progress.GetValueOrDefault(Metric.Pet) > 0, "the achievement page retains recorded interactions");
        Pump(220);
        using (var shot = Screenshot(Bounds(dashboard)))
            shot.Save(Path.Combine(root, "achievement-window.png"), ImageFormat.Png);
        dashboard.Close();
        Pump(100);
        Assert(!pet.IsDisposed, "closing dashboard keeps pet running");
        CheckTrayVisibility(context, pet, state, settings, time, sprites);
        Menu(menu, "退出团子").PerformClick();
        Pump(100);
        Assert(pet.IsDisposed, "pet and tray exit");
        var reloaded = new GameSession(Catalog.LoadBuiltIn(), state);
        Assert(reloaded.State.Progress[Metric.Explore] == 1
            && reloaded.State.Diary.Last().Text == "测试窗口上的共同回忆", "desktop actions persisted");
        using (var restarted = new TuanziContext(reloaded, settings, sprites, welcome: false))
        {
            var newPet = Application.OpenForms.OfType<PetWindow>().Single();
            Assert(IsWindowVisible(newPet.Handle), "session-only visibility resets after restarting the pet context");
            newPet.Close();
        }
        Console.WriteLine("PASS: dashboard navigation and real controls for pet, shop, feeding, exploration and diary, exit and reload");
    }

    private static void CheckDashboardDesktop(string root)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        using var sprites = new SpriteLibrary();
        var save = Path.Combine(root, "dashboard-game.json");
        var game = new GameSession(Catalog.LoadBuiltIn(), save, new ManualClock(DateTimeOffset.UtcNow), new ZeroRandom());
        Assert(game.Pet().Success, "seed the save before dashboard verification");
        Assert(game.SaveMemo("团子在窗边晒了会儿太阳。").Success, "seed the dated diary layout");
        using var context = new TuanziContext(game, Path.Combine(root, "dashboard-settings.json"), sprites, welcome: false);
        var pet = Application.OpenForms.OfType<PetWindow>().Single();
        var menu = pet.ContextMenuStrip!;
        var tray = (NotifyIcon)typeof(TuanziContext).GetField("_tray", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(context)!;
        Assert(ReferenceEquals(menu, tray.ContextMenuStrip), "pet and tray share the same native menu");
        menu.Show(pet, new Point(0, 0));
        var shown = menu.Items.OfType<ToolStripMenuItem>().Where(item => item.Visible).Select(item => item.Text).ToArray();
        Assert(shown.SequenceEqual(new[] { "打开团子的小窝", "暂时隐藏团子", "在桌面扔球", "大小", "保持置顶", "活跃程度",
                "锁定当前位置", "整只鼠标穿透", "找回团子", "退出团子" }), "both shortcuts are absent from the open menu");
        using (var preview = new Bitmap(menu.Width, menu.Height))
        {
            menu.DrawToBitmap(preview, new Rectangle(Point.Empty, preview.Size));
            preview.Save(Path.Combine(root, "context-menu-preview.png"), ImageFormat.Png);
        }
        menu.Close();
        Menu(menu, "打开团子的小窝").PerformClick();
        var dashboard = Application.OpenForms.OfType<Dashboard>().Single();
        dashboard.Activate();
        Pump(250);
        Assert(dashboard.Visible, "small home opens from the native menu");
        CheckHomeLayout(dashboard, root);
        using (var image = new Bitmap(dashboard.Width, dashboard.Height))
        {
            dashboard.DrawToBitmap(image, new Rectangle(Point.Empty, image.Size));
            image.Save(Path.Combine(root, "dashboard-preview.png"), ImageFormat.Png);
        }
        dashboard.Size = dashboard.MinimumSize;
        Pump(140);
        var labels = Descendants(dashboard).OfType<Label>().ToArray();
        var summary = labels.Single(label => label.Text.StartsWith(game.Mood + "  ·  精力", StringComparison.Ordinal));
        Assert(summary.Visible && summary.Parent!.ClientRectangle.Contains(summary.Bounds)
            && dashboard.ClientRectangle.Contains(dashboard.RectangleToClient(summary.RectangleToScreen(summary.ClientRectangle))),
            "compact pet status remains visible at minimum size");
        CheckDashboardNavigation(dashboard, game);
        ButtonOf(dashboard, "成就").PerformClick();
        Assert(dashboard.Controls.Find("AchievementFilter", true).Length == 1
            && !game.State.UnlockedAchievements.ContainsKey("hello"), "harder achievements remain reachable from the dashboard");
        dashboard.Close();
        Pump(100);
        Assert(pet.Visible && !pet.IsDisposed, "closing the dashboard keeps desktop pet running");
        var restored = new GameSession(Catalog.LoadBuiltIn(), save);
        Assert(restored.State.Progress[Metric.Rest] == 1 && restored.State.Diary.Last().Text == "测试窗口上的共同回忆",
            "exploration rest progress and diary survive reload");
        pet.Close();
        Console.WriteLine("PASS: shared native menu is trimmed; dashboard and exploration rest work and persist");
    }

    private static void CheckHomeLayout(Dashboard dashboard, string root)
    {
        var normal = dashboard.Size;
        var title = (Label)dashboard.Controls.Find("HomePageTitle", true).Single();
        var views = new[]
        {
            ("商店与背包", "商店", "shop"), ("外出探索", "外出探索", "outing"),
            ("成就", "成就", "achievements"), ("陪伴日记", "陪伴日记", "diary"), ("设置", "设置", "settings")
        };
        foreach (var (size, suffix) in new[] { (normal, "regular"), (dashboard.MinimumSize, "compact") })
        {
            dashboard.Size = size;
            foreach (var (navigation, heading, id) in views)
            {
                var tab = ButtonOf(dashboard, navigation);
                tab.PerformClick();
                Pump(65);
                var viewport = (Panel)Descendants(dashboard).Single(control => control.Name == "HomeViewport");
                Assert(title.Text == heading && tab.AccessibleDescription == "当前页面"
                    && !viewport.HorizontalScroll.Visible, $"{id} shows its heading and scrolls vertically at {suffix}");
                if (id == "diary")
                {
                    var notebook = dashboard.Controls.Find("DiaryNotebook", true).OfType<NotebookSpread>().Single();
                    var editor = notebook.Controls.Find("DiaryEntry", true).OfType<TextBox>().Single();
                    var count = notebook.Controls.Find("DiaryCharacterCount", true).OfType<Label>().Single();
                    var history = Descendants(dashboard).OfType<Label>().Single(text => text.Text == "团子在窗边晒了会儿太阳。");
                    using var installed = new System.Drawing.Text.InstalledFontCollection();
                    var writingFonts = new[] { "KaiTi", "STKaiti", "FangSong" };
                    var expected = writingFonts.FirstOrDefault(name => installed.Families.Any(family => family.GetName(1033) == name));
                    using var selected = editor.Font.FontFamily;
                    editor.Text = "今天陪团子去了花园。\r\n回到小窝，它趴在窗边晒太阳。";
                    Assert((expected is null || selected.GetName(1033) == expected)
                        && editor.Font.Name == history.Font.Name && editor.Font.Size == history.Font.Size
                        && editor.Font.Size > dashboard.Font.Size && count.Text.StartsWith($"{editor.TextLength} /")
                        && editor.ScrollBars == ScrollBars.None, "the notebook uses the same type in the editor and history without a permanent scrollbar");
                    SaveDashboardPreview(dashboard, root, $"diary-{suffix}.png");
                    editor.Text = string.Join("\r\n", Enumerable.Repeat("团子在看窗外。", 24));
                    Assert(editor.ScrollBars == ScrollBars.Vertical, "long drafts retain native scrolling");
                    editor.Clear();
                }
                else SaveDashboardPreview(dashboard, root, $"{id}-{suffix}.png");
                if (id != "shop") continue;
                ButtonOf(dashboard, "背包").PerformClick();
                Assert(title.Text == "背包" && Descendants(dashboard).Count(control => control.Name == "MarketHeroArt") == 1,
                    "backpack has its own heading and art");
                SaveDashboardPreview(dashboard, root, $"backpack-{suffix}.png");
                ButtonOf(dashboard, "商店").PerformClick();
            }
        }
        dashboard.Size = normal;
        ButtonOf(dashboard, "商店与背包").PerformClick();
    }

    private static void CheckDashboardNavigation(Dashboard dashboard, GameSession game)
    {
        var market = ButtonOf(dashboard, "商店与背包");
        Assert(market.Parent!.Controls.OfType<Button>().Select(button => button.Text)
                .SequenceEqual(new[] { "商店与背包", "外出探索", "成就", "陪伴日记", "设置" })
            && Descendants(dashboard).OfType<Label>().Any(label => label.Text == "南瓜小饼干"),
            "navigation opens directly to the market and includes Settings");
        ButtonOf(dashboard, "购买 · 8 金币").PerformClick();
        ButtonOf(dashboard, "背包").PerformClick();
        ButtonOf(dashboard, "喂给团子").PerformClick();
        Assert(game.State.Progress.GetValueOrDefault(Metric.Feed) == 1, "dashboard buy and feed");
        ButtonOf(dashboard, "商店").PerformClick();
        ButtonOf(dashboard, "外出探索").PerformClick();
        ButtonOf(dashboard, "开始探索").PerformClick();
        var energy = game.State.Energy;
        ButtonOf(dashboard, "躺一会儿").PerformClick();
        Assert(game.Pending is null && game.State.Progress.GetValueOrDefault(Metric.Explore) == 1, "dashboard exploration and encounter");
        Assert(game.State.Energy > energy && game.State.Progress.GetValueOrDefault(Metric.Rest) == 1,
            "recovering energy in an exploration rest also credits the achievement");
        ButtonOf(dashboard, "陪伴日记").PerformClick();
        var memo = dashboard.Controls.Find("DiaryEntry", true).OfType<TextBox>().Single();
        memo.Text = "测试窗口上的共同回忆";
        var saveButton = ButtonOf(dashboard, "保存这条日记");
        Assert(game.AdvanceOnline(30).Success, "simulate a background checkpoint while editing");
        dashboard.RefreshState("团子在旁边陪着你。");
        Assert(ReferenceEquals(saveButton, ButtonOf(dashboard, "保存这条日记")) && memo.Text == "测试窗口上的共同回忆",
            "status and background time preserve the existing diary controls and draft");
        Assert(game.SaveMemo("自动更新时也保留草稿。 ").Success, "simulate a background diary update");
        dashboard.RefreshState();
        Assert(Descendants(dashboard).OfType<Label>().Any(label => label.Text == "自动更新时也保留草稿。")
            && memo.Text == "测试窗口上的共同回忆", "new diary history appears without replacing the draft");
        market.PerformClick();
        ButtonOf(dashboard, "陪伴日记").PerformClick();
        Assert(ReferenceEquals(memo, dashboard.Controls.Find("DiaryEntry", true).OfType<TextBox>().Single()),
            "switching pages returns to the same draft");
        ButtonOf(dashboard, "保存这条日记").PerformClick();
        Assert(game.State.Diary.Last().Text == "测试窗口上的共同回忆" && memo.Text == "", "saving the draft clears the editor");
        market.PerformClick();
        var current = game.State;
        var max = game.Content.Balance.MaxMeter;
        Assert(Descendants(dashboard).OfType<Label>().Any(label => label.Text == $"{game.Mood}  ·  精力 {current.Energy}/{max}")
            && Descendants(dashboard).OfType<Label>().Any(label => label.Text == $"金币  {current.Coins:N0}"),
            "dashboard status refreshes mood, energy and wallet while keeping bond private");
    }

    private static void CheckTouchDesktop(string root)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        using var sprites = new SpriteLibrary();
        var game = new GameSession(Catalog.LoadBuiltIn(), Path.Combine(root, "touch-save.json"));
        using var context = new TuanziContext(game, Path.Combine(root, "touch-settings.json"), sprites, welcome: false);
        var pet = Application.OpenForms.OfType<PetWindow>().Single();
        try
        {
            CheckBodyClickReactions(pet, Screen.FromPoint(Cursor.Position).WorkingArea, sprites, root);
        }
        finally { pet.Close(); }
    }

    private static void CheckBodyClickReactions(PetWindow pet, Rectangle area, SpriteLibrary sprites, string root)
    {
        var pointer = Cursor.Position;
        try
        {
            var before = pet.Location;
            var size = (int)Math.Round(pet.InteractionScale * 100);
            foreach (var left in new[] { false, true })
            foreach (var click in BodyClicks)
            {
                Cursor.Position = new Point(area.Left + 12, area.Top + 14);
                pet.HidePet();
                pet.PrepareEntrancePose(left ? MotionPlan.LeftIdle : MotionPlan.Idle);
                pet.ShowPet();
                Assert(SetWindowPos(pet.Handle, new IntPtr(-1), 0, 0, 0, 0, 0x13), "controlled topmost order for click reactions");
                var ink = sprites.InkBounds(pet.Pose, size);
                ClickBody(BodyPoint(ink, click.X, click.Y, left), left ? click.Left : click.Right);
                if (click.Zone is PetZone.Ears or PetZone.Head)
                {
                    using var frame = sprites.Render(pet.Pose, size);
                    frame.Save(Path.Combine(root, pet.Pose + ".png"), ImageFormat.Png);
                }
            }
            var seatedInk = sprites.InkBounds(pet.Pose, size);
            ClickBody(BodyPoint(seatedInk, .965f, .23f, left: true), "yawn_peak_left");
            Console.WriteLine("PASS: 14 native body clicks and a mid-animation seated nose click reach the expected poses");

            void ClickBody(Point client, string expected)
            {
                var position = pet.PointToScreen(client);
                Cursor.Position = position;
                Assert(WindowFromPoint(position) == pet.Handle, $"opaque native hit for {expected} at {client} in {pet.Pose}");
                mouse_event(2, 0, 0, 0, UIntPtr.Zero);
                mouse_event(4, 0, 0, 0, UIntPtr.Zero);
                WaitForPose(() => pet.Pose == expected, $"click visibly reaches {expected}", pet, timeoutMs: 3200);
                Assert(pet.Location == before, $"{expected} keeps placement");
            }
        }
        finally { Cursor.Position = pointer; }
    }

    private static void CheckTrayVisibility(TuanziContext context, PetWindow pet, string state, string settings, ManualClock time, SpriteLibrary sprites)
    {
        var tray = (NotifyIcon)typeof(TuanziContext).GetField("_tray", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(context)!;
        var timer = (System.Windows.Forms.Timer)typeof(TuanziContext).GetField("_autonomous",
            BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(context)!;
        var menu = tray.ContextMenuStrip!;
        var start = Bounds(pet);
        var settingsBytes = File.ReadAllBytes(settings);
        var saveBytes = File.ReadAllBytes(state);
        Menu(menu, "暂时隐藏团子").PerformClick();
        Assert(tray.Visible && !IsWindowVisible(pet.Handle) && !timer.Enabled, "hide removes only the pet from the desktop");
        Menu(menu, "打开团子的小窝").PerformClick();
        var dashboard = Application.OpenForms.OfType<Dashboard>().Single();
        Assert(dashboard.Visible && !IsWindowVisible(pet.Handle), "tray opens dashboard while pet remains hidden");
        dashboard.Hide();
        Menu(menu, "显示团子").PerformClick();
        Assert(IsWindowVisible(pet.Handle) && Bounds(pet) == start && timer.Enabled && !pet.TryStroll(new FixedDirection(true)),
            "show restores the same position, resumes stationary idle and preserves position lock");
        Assert(settingsBytes.SequenceEqual(File.ReadAllBytes(settings)) && saveBytes.SequenceEqual(File.ReadAllBytes(state)),
            "hide and show do not write desktop settings or game progress");

        Menu(menu, "锁定当前位置").PerformClick();
        Assert(timer.Enabled, "unlocked pet can schedule walks");
        Assert(pet.TryStroll(new FixedDirection(true)), "start an in-flight stroll before hiding");
        Pump(200);
        Menu(menu, "暂时隐藏团子").PerformClick();
        var parkedAt = Bounds(pet);
        Pump(430);
        Assert(Bounds(pet) == parkedAt && !pet.IsBusy && !timer.Enabled, "hiding stops running motion and the next walk");
        Menu(menu, "显示团子").PerformClick();
        Assert(IsWindowVisible(pet.Handle) && Bounds(pet) == parkedAt && timer.Enabled && pet.Pose == MotionPlan.LeftIdle,
            "show returns in left idle and schedules a new walk");

        Form? Overlay(string name) => Application.OpenForms.Cast<Form>().FirstOrDefault(form => form.Name == name && form.Visible);
        Form? Aim() => Overlay("DesktopBallTarget");
        time.Now = time.Now.AddMinutes(5);
        Menu(menu, "在桌面扔球").PerformClick();
        Menu(menu, "暂时隐藏团子").PerformClick();
        Pump(120);
        Assert(Aim() is null && !IsWindowVisible(pet.Handle), "a pending throw cannot open over the hidden pet");
        Menu(menu, "在桌面扔球").PerformClick();
        Pump(170);
        Assert(Aim() is not null && IsWindowVisible(pet.Handle), "an explicit throw from the tray recalls the hidden pet before aiming");
        Menu(menu, "暂时隐藏团子").PerformClick();
        Assert(Aim() is null && !IsWindowVisible(pet.Handle), "hiding dismisses live aim overlay");

        var pointer = Cursor.Position;
        try
        {
            Menu(menu, "在桌面扔球").PerformClick();
            Pump(170);
            var target = Aim() ?? throw new InvalidOperationException("second aim should be available after canceling");
            Cursor.Position = Point.Add(pet.Ground, new Size(185, -90));
            Assert(WindowFromPoint(Cursor.Position) == target.Handle, "controlled target for mid-fetch hide");
            mouse_event(2, 0, 0, 0, UIntPtr.Zero);
            mouse_event(4, 0, 0, 0, UIntPtr.Zero);
            Pump(190);
            Assert(Overlay("DesktopBall") is not null && pet.IsBusy, "a real throw is animating before hide");
            var committedThrow = File.ReadAllBytes(state);
            Menu(menu, "暂时隐藏团子").PerformClick();
            Pump(210);
            Assert(Overlay("DesktopBall") is null && !pet.IsBusy && !IsWindowVisible(pet.Handle)
                && committedThrow.SequenceEqual(File.ReadAllBytes(state)), "hiding removes ball and motion without changing the committed throw");
        }
        finally { Cursor.Position = pointer; }

        Menu(menu, "整只鼠标穿透").PerformClick();
        Menu(menu, "显示团子").PerformClick();
        using var leftStand = sprites.Render(pet.Pose, 100);
        Assert(WindowFromPoint(pet.PointToScreen(FindBody(leftStand))) != pet.Handle, "show preserves mouse pass-through");
        Menu(menu, "暂时隐藏团子").PerformClick();
        Menu(menu, "找回团子").PerformClick();
        Assert(IsWindowVisible(pet.Handle) && WindowFromPoint(pet.PointToScreen(FindBody(leftStand))) == pet.Handle,
            "recover also shows the pet and clears its click-through style");
        Menu(menu, "暂时隐藏团子").PerformClick();
        Assert(!IsWindowVisible(pet.Handle), "exit path is tested while hidden");
        Console.WriteLine("PASS: tray hides and restores pet without saving visibility, closes aim and active ball, pauses and rearms walks, and allows recovery");
    }

    private static void CheckInteractionExtensions(string root, Rectangle area, PetWindow pet, Form backdrop, GameSession game,
        ManualClock clock, Point body)
    {
        Assert(SetWindowPos(pet.Handle, new IntPtr(-1), 0, 0, 0, 0, 0x13), "isolate pet interaction z-order");
        var original = Cursor.Position;
        var outside = new Point(area.Left + area.Width / 5, area.Top + area.Height / 3);
        Point Fur() => new(pet.Left + body.X, pet.Top + body.Y);
        Form? Overlay(string name) => Application.OpenForms.Cast<Form>().FirstOrDefault(form => form.Name == name && form.Visible);
        try
        {
            clock.Now = clock.Now.AddMinutes(1);
            Cursor.Position = outside;
            pet.Play("idle");
            Pump(1250);
            var beforePet = game.State.Progress.GetValueOrDefault(Metric.Pet);
            Cursor.Position = Fur();
            Assert(WindowFromPoint(Cursor.Position) == pet.Handle, "pointer starts on visible fur");
            for (var i = 0; Overlay("HoverPalm") is null && i < 25; i++) Pump(60);
            var hand = Overlay("HoverPalm");
            Assert(hand is not null && game.State.Progress.GetValueOrDefault(Metric.Pet) == beforePet + 1,
                $"hover alone shows hand and records one pet interaction (hand={hand is not null}, previous={beforePet}, " +
                $"now={game.State.Progress.GetValueOrDefault(Metric.Pet)}, pose={pet.Pose}, pointer={Cursor.Position}, fur={Fur()})");
            Assert(WindowFromPoint(Fur()) == pet.Handle, "hand overlay passes clicks through to the pet");
            using var firstHandFrame = Screenshot(Bounds(hand!));
            firstHandFrame.Save(Path.Combine(root, "hover-hand.png"), ImageFormat.Png);
            Pump(165);
            using (var next = Screenshot(Bounds(hand!)))
                Assert(Enumerable.Range(0, next.Width).Any(x => Enumerable.Range(0, next.Height)
                    .Any(y => firstHandFrame.GetPixel(x, y) != next.GetPixel(x, y))), "hover hand visibly changes frames");
            clock.Now = clock.Now.AddMinutes(1);
            Pump(800);
            Assert(Overlay("HoverPalm") is not null && game.State.Progress.GetValueOrDefault(Metric.Pet) == beforePet + 1,
                "held hover keeps hand visible without repeat reward");
            Menu(pet.ContextMenuStrip!, "暂时隐藏团子").PerformClick();
            Assert(!IsWindowVisible(pet.Handle) && Overlay("HoverPalm") is null, "hide immediately dismisses an active hover hand");
            Cursor.Position = outside;
            Menu(pet.ContextMenuStrip!, "显示团子").PerformClick();
            Pump(250);
            Assert(Overlay("HoverPalm") is null, "show does not restore a stale hover hand");

            var menu = pet.ContextMenuStrip!;
            var beforePlay = game.State.Progress.GetValueOrDefault(Metric.Play);
            Menu(menu, "在桌面扔球").PerformClick();
            Pump(220);
            var target = Overlay("DesktopBallTarget");
            Assert(target is not null, "desktop target selection opens");
            Cursor.Position = outside;
            Assert(WindowFromPoint(Cursor.Position) == target!.Handle, "right-click cancel hits the owned aim window");
            mouse_event(8, 0, 0, 0, UIntPtr.Zero);
            mouse_event(16, 0, 0, 0, UIntPtr.Zero);
            Pump(230);
            Assert(Overlay("DesktopBallTarget") is null && Overlay("DesktopBall") is null
                && game.State.Progress.GetValueOrDefault(Metric.Play) == beforePlay, "cancelled targeting never spends a play");

            var home = pet.Ground;
            Menu(menu, "在桌面扔球").PerformClick();
            Pump(200);
            target = Overlay("DesktopBallTarget");
            Assert(target is not null, "reopening the aim after cancellation");
            Cursor.Position = Point.Add(home, new Size(-330, 70));
            Assert(WindowFromPoint(Cursor.Position) == target!.Handle, "left-click ball target belongs to this test");
            mouse_event(2, 0, 0, 0, UIntPtr.Zero);
            mouse_event(4, 0, 0, 0, UIntPtr.Zero);
            Pump(130);
            Assert(Overlay("DesktopBallTarget") is null && Overlay("DesktopBall") is not null, "left-click throws ball and closes aim");
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var farthest = home.X;
            var ballPositions = new HashSet<Point>();
            var attachedFrames = 0;
            for (var i = 0; i < 108 && Overlay("DesktopBall") is { } ball; i++)
            {
                seen.Add(pet.Pose);
                ballPositions.Add(ball.Location);
                farthest = Math.Min(farthest, pet.Ground.X);
                if (StrollPlan.IsWalkPose(pet.Pose) && !MotionPlan.FacesLeft(pet.Pose))
                {
                    var actualCenter = Point.Add(ball.Location, new Size(ball.Width / 2, ball.Height / 2));
                    var anchor = DesktopFetch.CarryPoint(pet.Ground, pet.Pose, pet.InteractionScale);
                    Assert(actualCenter == anchor, "ball stays at the muzzle during the return gait");
                    attachedFrames++;
                }
                if (pet.Pose == "fetch_hold_left" && !File.Exists(Path.Combine(root, "fetch-pickup.png")))
                    using (var frame = Screenshot(Rectangle.Union(Bounds(pet), Bounds(ball))))
                        frame.Save(Path.Combine(root, "fetch-pickup.png"), ImageFormat.Png);
                Pump(40);
            }
            Assert(Enumerable.Range(0, 4).All(i => seen.Contains(StrollPlan.WalkPose(true, i))
                    && seen.Contains(StrollPlan.WalkPose(false, i)))
                && seen.Contains("fetch_down_left") && seen.Contains("stroll_front_right")
                && attachedFrames >= 4 && farthest < home.X - 120 && ballPositions.Count > 10,
                "ball arc, four alternating chase and carry phases, pick-up and gradual turn");
            Assert(pet.Ground == home && Overlay("DesktopBall") is null
                && game.State.Progress.GetValueOrDefault(Metric.Play) == beforePlay + 1,
                "one play reward, returns to start, removes ball");

            clock.Now = clock.Now.AddMinutes(1);
            Menu(menu, "在桌面扔球").PerformClick();
            Pump(230);
            var edge = new Point(area.Right - 6, area.Top + 100);
            Cursor.Position = edge;
            Assert(WindowFromPoint(edge) == Overlay("DesktopBallTarget")?.Handle, "edge target belongs to aim window");
            mouse_event(2, 0, 0, 0, UIntPtr.Zero);
            mouse_event(4, 0, 0, 0, UIntPtr.Zero);
            Pump(170);
            var reachedRight = false;
            var edgePhases = new HashSet<string>(StringComparer.Ordinal);
            for (var i = 0; i < 175 && Overlay("DesktopBall") is { } edgeBall; i++)
            {
                Assert(area.Contains(Bounds(edgeBall)) && area.Contains(Bounds(pet)), "both pet and ball stay inside work area");
                reachedRight |= pet.Pose == "fetch_down_right";
                if (StrollPlan.IsWalkPose(pet.Pose)) edgePhases.Add(pet.Pose);
                Pump(55);
            }
            Assert(reachedRight && edgePhases.Count == 8 && pet.Ground == home && Overlay("DesktopBall") is null,
                "near-edge throw exercises right chase and left return without going outside the work area");

            var balanceBeforeFeeding = game.State.Coins;
            Assert(balanceBeforeFeeding >= 15 && game.Buy("berry").Success, "test bought berry pastry");
            var berry = game.Use("berry");
            Assert(berry is { Success: true, Pose: "feed_berry" }, "berry item selects the licking animation");
            Console.WriteLine("PASS: persistent hand without clicks, native aim/cancel, ball fly/chase/carry/return and distinct item animations");
        }
        finally { Cursor.Position = original; }
    }

    private static ToolStripMenuItem Menu(ContextMenuStrip menu, string title) =>
        menu.Items.OfType<ToolStripMenuItem>().Single(item => item.Text == title);
    private static Button ButtonOf(Control parent, string caption) =>
        Descendants(parent).OfType<Button>().Single(button => button.Text == caption);
    private static IEnumerable<Control> Descendants(Control parent)
    {
        foreach (Control child in parent.Controls)
        {
            if (child is { Name: "HomeViewport", Visible: false }) continue;
            yield return child;
            foreach (var grandchild in Descendants(child)) yield return grandchild;
        }
    }

    private static Point FindBody(Bitmap bitmap) =>
        Enumerable.Range(bitmap.Height / 3, bitmap.Height / 3).SelectMany(y =>
            Enumerable.Range(bitmap.Width / 3, bitmap.Width / 3).Select(x => new Point(x, y)))
            .First(point => bitmap.GetPixel(point.X, point.Y).A >= 235);

    private static Point FindDifference(Bitmap first, Bitmap second) =>
        Enumerable.Range(16, first.Height / 2).SelectMany(y =>
            Enumerable.Range(18, first.Width - 36).Select(x => new Point(x, y)))
            .First(point => first.GetPixel(point.X, point.Y).A >= 235 && second.GetPixel(point.X, point.Y).A == 0);

    private static Rectangle Bounds(Form form)
    {
        Assert(GetWindowRect(form.Handle, out var rect), "query native window bounds");
        return Rectangle.FromLTRB(rect.Left, rect.Top, rect.Right, rect.Bottom);
    }

    private static IntPtr Coordinates(Point point) => (IntPtr)((point.X & 0xffff) | (point.Y << 16));

    private static void WaitForPose(Func<bool> condition, string check, PetWindow pet, int timeoutMs = 1000)
    {
        var timer = Stopwatch.StartNew();
        while (!condition() && timer.ElapsedMilliseconds < timeoutMs) Pump(40);
        Assert(condition(), $"{check}; pose={pet.Pose}, capture={pet.Capture}, cursor={Cursor.Position}");
    }

    private static void Pump(int time)
    {
        var clock = Stopwatch.StartNew();
        do { Application.DoEvents(); Thread.Sleep(12); } while (clock.ElapsedMilliseconds < time);
    }

    private static Bitmap Screenshot(Rectangle rect)
    {
        var bitmap = new Bitmap(rect.Width, rect.Height);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.CopyFromScreen(rect.Location, Point.Empty, rect.Size);
        return bitmap;
    }
}
