using System.Drawing.Imaging;
using System.Diagnostics;
using System.Text.Json;

namespace Tuanzi;

internal static partial class Checks
{
    private static void CheckEntranceLoop(string root)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        using var sprites = new SpriteLibrary();
        var game = new GameSession(Catalog.LoadBuiltIn(), Path.Combine(root, "game.json"));
        using var context = new TuanziContext(game, Path.Combine(root, "settings.json"), sprites, welcome: false, EntranceKind.Wiggle);
        using var observer = new System.Windows.Forms.Timer { Interval = 12 };
        var clock = Stopwatch.StartNew();
        var sawEntrance = false;
        var sawEarlyPet = false;
        var sawIdle = false;
        var overlapping = false;
        observer.Tick += (_, _) =>
        {
            var visiblePet = Application.OpenForms.OfType<PetWindow>().FirstOrDefault(pet => pet.Visible);
            var visibleEntrance = Application.OpenForms.OfType<SpriteOverlay>().Any(sprite => sprite.Name == "TuanziEntrance" && sprite.Visible);
            if (visiblePet is not null && !sawEntrance && !visibleEntrance) sawEarlyPet = true;
            sawEntrance |= visibleEntrance;
            overlapping |= visiblePet is not null && visibleEntrance;
            sawIdle = sawEntrance && !visibleEntrance && visiblePet?.Pose == MotionPlan.Idle;
            if (overlapping || sawIdle || clock.ElapsedMilliseconds > 7000) context.ExitThread();
        };
        observer.Start();
        Application.Run(context);
        Assert(sawEntrance && sawIdle && !sawEarlyPet && !overlapping,
            $"real startup must show exactly one pet in sequence; entrance={sawEntrance}, idle={sawIdle}, early idle={sawEarlyPet}, simultaneous={overlapping}");
        Console.WriteLine("PASS: real application message loop shows no idle pet before or during the entrance and one after it");
    }

    private static void CheckEntranceDesktop(string root)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        using var sprites = new SpriteLibrary();
        var catalog = Catalog.LoadBuiltIn();
        var area = Screen.PrimaryScreen!.WorkingArea;
        Assert(Enumerable.Range(0, 100).GroupBy(EntranceAnimation.Choose).Select(group => group.Count())
            .SequenceEqual(new[] { 60, 30, 10 }), "entrance weights");
        double[] phases = [.05, .28, .62, .85];
        Assert(Enumerable.Range(0, 2).SelectMany(step => phases.Select(phase => EntranceAnimation.MarchStep(step, phase).Frame))
            .SequenceEqual(Enumerable.Range(0, 8)), "near and far legs each pick up, lift, lower and land in order");
        Assert(EntranceAnimation.MarchStep(0, .79).Travel < 1 && EntranceAnimation.MarchStep(0, .80).Travel == 1
            && EntranceAnimation.MarchStep(0, .98).Travel == 1 && EntranceAnimation.MarchStep(1, 0).Travel == 0,
            "touchdown holds the footprint and the next step starts at the same position");

        foreach (var (name, kind, sampleTime, homeOnLeft) in new[]
        {
            ("March-left", EntranceKind.March, 2900, false), ("March-right", EntranceKind.March, 2900, true),
            ("Wiggle", EntranceKind.Wiggle, 1250, false), ("Scooter", EntranceKind.Scooter, 2790, false)
        })
        {
            var settings = Path.Combine(root, name + "-settings.json");
            var startingPosition = new DesktopSettings
            {
                HasPosition = true, X = area.Left + area.Width * (homeOnLeft ? 1 : 2) / 3,
                Y = area.Bottom - 300, Activity = ActivityLevel.Off
            };
            File.WriteAllText(settings, JsonSerializer.Serialize(startingPosition, Catalog.Json));
            var game = new GameSession(catalog, Path.Combine(root, name + "-game.json"));
            using var context = new TuanziContext(game, settings, sprites, welcome: false, kind);
            Assert(context.MainForm is null, $"{kind} owns the screen before the main pet window is registered");
            Pump(sampleTime);
            var overlay = Application.OpenForms.OfType<SpriteOverlay>().Single(form => form.Name == "TuanziEntrance");
            using (var preview = Screenshot(overlay.Bounds)) preview.Save(Path.Combine(root, name + ".png"), ImageFormat.Png);
            if (kind == EntranceKind.Wiggle)
            {
                Pump(320);
                using var opposite = Screenshot(overlay.Bounds);
                opposite.Save(Path.Combine(root, "Wiggle-opposite.png"), ImageFormat.Png);
            }
            if (kind == EntranceKind.Scooter)
            {
                Pump(1100);
                using (var jump = Screenshot(overlay.Bounds)) jump.Save(Path.Combine(root, "Scooter-jump.png"), ImageFormat.Png);
                Pump(455);
                using var landing = Screenshot(overlay.Bounds);
                landing.Save(Path.Combine(root, "Scooter-land.png"), ImageFormat.Png);
            }
            var clock = Stopwatch.StartNew();
            while (context.MainForm is not { Visible: true } && clock.ElapsedMilliseconds < 6500) Pump(40);
            Assert(context.MainForm is PetWindow { Visible: true }, $"{kind} hands off to the desktop pet");
            var pet = (PetWindow)context.MainForm!;
            var ground = new Point(startingPosition.X + SpriteLibrary.Canvas / 2,
                startingPosition.Y + SpriteLibrary.Canvas - 12);
            var expected = kind == EntranceKind.March && !homeOnLeft ? MotionPlan.LeftIdle : MotionPlan.Idle;
            Assert(pet.Pose == expected && pet.Ground == ground && pet.Width == SpriteLibrary.Canvas && overlay.IsDisposed,
                $"{kind} finishes at the saved ground, size and facing");
            pet.Close();
        }
        Console.WriteLine("PASS: 60/30/10 weights, eight marching phases with planted holds, both desktop directions and three idle handoffs");
    }
}
