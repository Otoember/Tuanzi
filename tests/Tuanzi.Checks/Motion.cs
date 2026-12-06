using System.Drawing.Imaging;
using System.Globalization;
using System.Runtime.InteropServices;

namespace Tuanzi;

internal static partial class Checks
{
    private static void CheckFestivalFeeding(string root)
    {
        var catalog = Catalog.LoadBuiltIn();
        var game = new GameSession(catalog, Path.Combine(root, "feeding-save.json"));
        using var sprites = new SpriteLibrary();
        var foods = new[]
        {
            ("端午粽子", "festival_zongzi", "zongzi"), ("冬至饺子", "festival_jiaozi", "jiaozi"),
            ("元宵汤圆", "festival_tangyuan", "tangyuan"), ("清明青团", "festival_qingtuan", "qingtuan"),
            ("中秋月饼", "festival_mooncake", "mooncake"), ("Egg", "egg", "egg")
        };
        const int size = 176;
        const int labelWidth = 113;
        const int headingHeight = 34;
        using var preview = new Bitmap(labelWidth + 4 * size, headingHeight + foods.Length * size);
        using var graphics = Graphics.FromImage(preview);
        graphics.Clear(Color.FromArgb(250, 243, 231));
        graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
        using var font = new Font("Microsoft YaHei UI", 14, GraphicsUnit.Pixel);
        var phases = new[] { "端上来", "取食", "咀嚼或舔食", "吃完" };
        for (var index = 0; index < phases.Length; index++)
            graphics.DrawString(phases[index], font, Brushes.SaddleBrown, labelWidth + index * size + 48, 10);

        for (var row = 0; row < foods.Length; row++)
        {
            var (code, item, stem) = foods[row];
            Assert(game.RedeemCode(code).Success, $"{item} is available through its normal redemption path");
            var count = game.State.Inventory.GetValueOrDefault(item);
            var result = game.Use(item);
            Assert(result is { Success: true } && result.Pose == "feed_" + stem
                && game.State.Inventory.GetValueOrDefault(item) == count - 1, $"{item} consumes one portion and selects its own animation");
            var clip = MotionPlan.Create(MotionPlan.Idle, result.Pose!);
            var poses = clip.Where(frame => frame.Pose.StartsWith(stem + "_", StringComparison.Ordinal)).ToArray();
            Assert(poses.Select(frame => frame.Pose).Distinct().Count() == 4 && poses.Length == 4
                && clip.Contains(new MotionFrame("sit", 105)) && clip[^1].Pose == MotionPlan.Idle,
                $"{item} has four meal poses and transitions back to idle");
            var view = new Rectangle(0, 0, SpriteLibrary.Canvas, SpriteLibrary.Canvas);
            var ink = poses.Select(frame => sprites.InkBounds(frame.Pose, 100)).ToArray();
            Assert(ink.All(bounds => view.Contains(bounds) && bounds.Bottom == SpriteLibrary.Canvas - 12)
                && ink.Max(bounds => bounds.Left) - ink.Min(bounds => bounds.Left) <= 4,
                $"{item} stays anchored without clipping its dish");
            var top = headingHeight + row * size;
            graphics.DrawString(catalog.Items.Single(entry => entry.Id == item).Name, font, Brushes.SaddleBrown, 12, top + 78);
            string[] referencePoses = ["sit", "goat_milk_lower", stem == "tangyuan" ? "goat_milk_lap" : "chicken_chew", "chicken_done"];
            for (var column = 0; column < poses.Length; column++)
            {
                using var frame = sprites.Render(poses[column].Pose, 100);
                using var reference = sprites.Render(referencePoses[column], 100);
                // The head and upper body must match the existing actor before food masking begins.
                for (var y = ink[column].Top; y < 140; y += 3)
                for (var x = ink[column].Left; x < ink[column].Right; x += 3)
                    Assert(frame.GetPixel(x, y) == reference.GetPixel(x, y),
                        $"{item} {poses[column].Pose} preserves the original character art at {x},{y}");
                graphics.DrawImage(frame, new Rectangle(labelWidth + column * size, top, size, size));
            }
        }
        preview.Save(Path.Combine(root, "festival-feeding.png"), ImageFormat.Png);
        Console.WriteLine("PASS: six feeding clips, original character frames, inventory use, return to idle and stable anchors");
    }

    private static void CheckMotion(string root)
    {
        var directory = Directory.CreateDirectory(Path.Combine(root, "motions")).FullName;
        using var sprites = new SpriteLibrary();
        var frames = new List<string> { "ffconcat version 1.0" };
        var count = 0;
        foreach (var gesture in new[] { "walk", "sit", "paw", "ball", "sleep", "feed_biscuit", "feed_berry",
            "feed_chicken", "feed_sweet_potato", "feed_goat_milk" })
        {
            var clip = MotionPlan.Create(MotionPlan.Idle, gesture);
            Assert(clip[^1].Pose == MotionPlan.Idle, $"return to idle: {gesture}");
            var distinct = clip.Select(frame => frame.Pose).Distinct().Count();
            Assert(distinct >= 4, $"each animation needs distinct poses: {gesture}");
            var sequence = new[] { new MotionFrame(MotionPlan.Idle, 500) }.Concat(clip);
            (bool[] Pixels, int Ground, int Ink)? previous = null;
            var lowestOverlap = 1d;
            foreach (var frame in sequence)
            {
                using var bitmap = sprites.Render(frame.Pose, 100);
                var mask = ReadSilhouette(bitmap);
                Assert(mask.Ink > 2500, $"{gesture}/{frame.Pose} silhouette is empty");
                Assert(Math.Abs(mask.Ground - (SpriteLibrary.Canvas - 13)) <= 1, $"{gesture}/{frame.Pose} left ground anchor");
                if (previous is { } from)
                {
                    var common = mask.Pixels.Zip(from.Pixels).Count(pair => pair.First && pair.Second);
                    lowestOverlap = Math.Min(lowestOverlap, 2d * common / (mask.Ink + from.Ink));
                }
                previous = mask;
                var name = $"frame-{count++:D3}.png";
                bitmap.Save(Path.Combine(directory, name), ImageFormat.Png);
                frames.Add($"file '{name}'");
                frames.Add("duration " + (frame.Milliseconds / 1000d).ToString("0.000", CultureInfo.InvariantCulture));
            }
            Assert(lowestOverlap >= 0.80, $"large adjacent silhouette jump in {gesture}: {lowestOverlap:F3}");
            Console.WriteLine($"PASS: {gesture} has {distinct} poses, stable ground within 1 px; minimum adjacent silhouette overlap {lowestOverlap:P1}");
        }
        var interrupt = MotionPlan.Create("sleep", "paw");
        var inbound = interrupt.TakeWhile(frame => frame.Pose != "paw_ready").Select(frame => frame.Pose);
        Assert(inbound.SequenceEqual(new[] { "lie_low", "lie_bend", "lie_ready", "sit" }),
            "sleep interrupted by a greeting reverses to the shared seated pose before rising paw");
        var walk = MotionPlan.Create(MotionPlan.Idle, "walk").Where(frame => frame.Walking).ToArray();
        Assert(walk.Length == 8 && walk.Take(4).SequenceEqual(walk.Skip(4)), "four authored walk frames, closed cycle and identical timing");
        Assert(MotionPlan.LowerDrag("drag_sway", left: false).Select(frame => frame.Pose)
            .SequenceEqual(new[] { "drag_hold", "drag_lift", "drag_ready", "stand" }), "right drag ends through lowering poses");
        Assert(MotionPlan.LowerDrag("drag_sway_left", left: true).Select(frame => frame.Pose)
            .SequenceEqual(new[] { "drag_hold_left", "drag_lift_left", "drag_ready_left", MotionPlan.LeftIdle }),
            "left drag ends through lowering poses");
        Assert(MotionPlan.LiftOrTurnDrag("drag_sway", left: true)[0].Pose == "drag_sway_left"
            && MotionPlan.LiftOrTurnDrag("drag_hold_left", left: false)[0].Pose == "drag_hold"
            && MotionPlan.LiftOrTurnDrag("drag_lift_left", left: false)[0].Pose == "drag_lift",
            "reversals preserve the active lift stage");
        Assert(PetWindow.DragDirection(false, 100, 94, true, 1) == (true, 94)
            && PetWindow.DragDirection(true, 100, 106, true, 1) == (false, 106),
            "initial lift follows horizontal input in either direction");
        var heading = PetWindow.DragDirection(true, 100, 100, true, 1);
        Assert(heading == (true, 100), "a vertical lift keeps the dog's previous facing");
        foreach (var x in new[] { 72, 64, 64, 70, 69, 71 })
            heading = PetWindow.DragDirection(heading.Left, heading.EdgeX, x, false, 1);
        Assert(heading == (true, 64), "a pause, vertical motion and small horizontal jitter do not turn the dog");
        heading = PetWindow.DragDirection(heading.Left, heading.EdgeX, 72, false, 1);
        Assert(heading == (false, 72), "horizontal reversal turns right even before crossing the original grab point");
        foreach (var x in new[] { 90, 115, 109, 102 })
            heading = PetWindow.DragDirection(heading.Left, heading.EdgeX, x, false, 1.5f);
        Assert(heading == (true, 102), "a second reversal turns left at the larger size's threshold");
        frames.Add($"file 'frame-{count - 1:D3}.png'");
        File.WriteAllLines(Path.Combine(directory, "frames.ffconcat"), frames);
        CheckDragSprites(root, sprites);
        ExportReactions(root, sprites);
        ExportStrolls(root, sprites);
        Console.WriteLine("PASS: stable cycle wrap and mid-action redirection uses shared pose");
    }

    private static void ExportStrolls(string root, SpriteLibrary sprites)
    {
        var dir = Directory.CreateDirectory(Path.Combine(root, "stroll-frames")).FullName;
        using var line = new Pen(Color.FromArgb(218, 205, 186), 1);
        using var ball = SpriteOverlay.BlueBall(28);
        foreach (var left in new[] { true, false })
        {
            var origin = left ? 165 : 2;
            var target = left ? 2 : 165;
            var startPose = left ? MotionPlan.Idle : MotionPlan.LeftIdle;
            var path = new StrollPlan(origin, target, 1, initiallyLeft: !left);
            var oldDuration = 163000d / 102;
            var frames = (int)Math.Ceiling((path.FinishMilliseconds + 650) / 45) + 1;
            var cache = new Dictionary<string, Bitmap>();
            Bitmap Drawn(string pose)
            {
                if (!cache.TryGetValue(pose, out var result)) cache.Add(pose, result = sprites.Render(pose, 100));
                return result;
            }
            try
            {
                var silhouette = new Dictionary<string, (bool[] Pixels, int Ground, int Ink)>();
                var last = startPose;
                var lowest = 1d;
                (bool[] Pixels, int Ground, int Ink) Mask(string pose)
                {
                    if (!silhouette.TryGetValue(pose, out var result)) silhouette.Add(pose, result = ReadSilhouette(Drawn(pose)));
                    return result;
                }
                for (var phase = 0; phase < 4; phase++)
                {
                    var pose = StrollPlan.WalkPose(left, phase);
                    var paw = Mask(pose);
                    // This strip lies below the leading hind paw, well behind the forelegs.
                    // The paw reaches the baseline on contact and clears it while swinging.
                    var strip = Enumerable.Range(85, 8).Select(x => left ? SpriteLibrary.Canvas - 1 - x : x);
                    var onGround = strip.Count(x => paw.Pixels[(paw.Ground - 5) * SpriteLibrary.Canvas + x]);
                    Assert(phase % 2 == 0 ? onGround >= 4 : onGround <= 1,
                        $"rear paw contacts and then clears the ground: {pose}, ink pixels {onGround}");
                    Drawn(pose).Save(Path.Combine(dir, $"gait-{(left ? "L" : "R")}-{phase}.png"), ImageFormat.Png);
                    using var carryFrame = new Bitmap(SpriteLibrary.Canvas + 40, SpriteLibrary.Canvas);
                    using (var graphics = Graphics.FromImage(carryFrame))
                    {
                        graphics.DrawImageUnscaled(Drawn(pose), 20, 0);
                        var center = DesktopFetch.CarryPoint(new Point(20 + SpriteLibrary.Canvas / 2, SpriteLibrary.Canvas - 12), pose, 1);
                        graphics.DrawImageUnscaled(ball, center.X - ball.Width / 2, center.Y - ball.Height / 2);
                    }
                    carryFrame.Save(Path.Combine(dir, $"carry-{(left ? "L" : "R")}-{phase}.png"), ImageFormat.Png);
                }
                for (var ms = 0; ms <= path.FinishMilliseconds + 1; ms++)
                {
                    var pose = path.Sample(ms).Pose;
                    if (pose == last) continue;
                    var a = Mask(last);
                    var b = Mask(pose);
                    var overlap = 2d * a.Pixels.Zip(b.Pixels).Count(pair => pair.First && pair.Second) / (a.Ink + b.Ink);
                    lowest = Math.Min(lowest, overlap);
                    Assert(Math.Abs(b.Ground - (SpriteLibrary.Canvas - 13)) <= 1, "stroll feet share a baseline: " + pose);
                    last = pose;
                }
                var originalCut = 2d * Mask(startPose).Pixels.Zip(Mask(MotionPlan.FetchWalk(left, 0)).Pixels)
                    .Count(pair => pair.First && pair.Second) / (Mask(startPose).Ink + Mask(MotionPlan.FetchWalk(left, 0)).Ink);
                Assert(lowest > originalCut && lowest > .66, $"turn improves over original cut {left}: {lowest:P1} vs {originalCut:P1}");
                Console.WriteLine($"PASS: {(left ? "left" : "right")} stroll adjacent pose overlap {lowest:P1}, old direct turn {originalCut:P1}");
                for (var index = 0; index < frames; index++)
                {
                    var time = index * 45 - 350;
                    var legacy = time < 0 ? startPose : time >= oldDuration ? left ? "fetch_hold_left" : MotionPlan.Idle
                        : MotionPlan.FetchWalk(left, (int)(time / 110));
                    var beforeX = origin + (target - origin) * Math.Clamp(time / oldDuration, 0, 1);
                    var after = time < 0 ? new StrollSample(origin, startPose, false) : path.Sample(time);
                    using var comparison = new Bitmap(830, 248);
                    using var g = Graphics.FromImage(comparison);
                    g.Clear(Color.FromArgb(249, 242, 230));
                    g.DrawLine(line, 0, 234, 830, 234);
                    g.DrawImageUnscaled(Drawn(legacy), 6 + (int)Math.Round(beforeX), 0);
                    g.DrawImageUnscaled(Drawn(after.Pose), 421 + (int)Math.Round(after.X), 0);
                    comparison.Save(Path.Combine(dir, $"{(left ? "L" : "R")}-{index:D3}.png"), ImageFormat.Png);
                }
            }
            finally { foreach (var bitmap in cache.Values) bitmap.Dispose(); }
        }
    }

    private static void ExportReactions(string root, SpriteLibrary sprites)
    {
        var dir = Directory.CreateDirectory(Path.Combine(root, "reaction-frames")).FullName;
        foreach (var left in new[] { true, false })
        foreach (var gesture in Enum.GetValues<PetGesture>())
        {
            var idle = left ? MotionPlan.LeftIdle : MotionPlan.Idle;
            var frames = new[] { new MotionFrame(idle, 350) }.Concat(MotionPlan.CreateReaction(idle, gesture, left)).ToArray();
            (bool[] Pixels, int Ground, int Ink)? previous = null;
            var least = 1d;
            for (var i = 0; i < frames.Length; i++)
            {
                using var rendered = sprites.Render(frames[i].Pose, 100);
                var info = ReadSilhouette(rendered);
                var reachesBelowPaws = frames[i].Pose.StartsWith("sniff_peak_", StringComparison.Ordinal);
                var expectedBottom = SpriteLibrary.Canvas - (reachesBelowPaws ? 3 : 13);
                Assert(info.Ink > 2500 && Math.Abs(info.Ground - expectedBottom) <= 1,
                    $"reaction retains ground and character: {frames[i].Pose}");
                if (reachesBelowPaws)
                {
                    var rearGround = Enumerable.Range(0, rendered.Height).Last(y => Enumerable.Range(left ? 145 : 24, 66)
                        .Any(x => info.Pixels[y * rendered.Width + x]));
                    Assert(Math.Abs(rearGround - (SpriteLibrary.Canvas - 17)) <= 3, "deep sniff reanchors on the rear paws");
                }
                Assert(Enumerable.Range(0, rendered.Height).All(y =>
                    rendered.GetPixel(0, y).A <= 30 && rendered.GetPixel(rendered.Width - 1, y).A <= 30),
                    $"reaction must leave transparent side padding: {frames[i].Pose}");
                if (previous is { } before)
                {
                    var common = info.Pixels.Zip(before.Pixels).Count(pair => pair.First && pair.Second);
                    least = Math.Min(least, 2d * common / (info.Ink + before.Ink));
                }
                previous = info;
                rendered.Save(Path.Combine(dir, $"{gesture}-{(left ? "L" : "R")}-{i:D2}-{frames[i].Milliseconds}.png"), ImageFormat.Png);
            }
            Assert(least >= .65, $"unexpected overlap for {gesture}/{left}: {least:P1}");
            Console.WriteLine($"PASS: drawn {gesture}/{(left ? "left" : "right")}, {frames.Length} timings, min overlap {least:P1}");
        }
    }

    private static void CheckDragSprites(string root, SpriteLibrary sprites)
    {
        var directory = Directory.CreateDirectory(Path.Combine(root, "directional-drag")).FullName;
        var frames = new List<string> { "ffconcat version 1.0" };
        var count = 0;
        foreach (var left in new[] { false, true })
        {
            var idle = left ? MotionPlan.LeftIdle : MotionPlan.Idle;
            var loop = MotionPlan.DragLoop(left);
            var sequence = new[] { new MotionFrame(idle, 450) }.Concat(MotionPlan.LiftOrTurnDrag(idle, left))
                .Concat(loop).Concat(loop).Concat(MotionPlan.LowerDrag(loop[^1].Pose, left))
                .Append(new MotionFrame(idle, 450));
            (bool[] Pixels, int Ground, int Ink)? previous = null;
            string? previousPose = null;
            var lowestOverlap = 1d;
            foreach (var frame in sequence)
            {
                Assert(MotionPlan.FacesLeft(frame.Pose) == left, $"drag pose facing the wrong way: {frame.Pose}");
                using var bitmap = sprites.Render(frame.Pose, 100);
                var mask = ReadSilhouette(bitmap);
                Assert(mask.Ink > 2500 && Math.Abs(mask.Ground - (SpriteLibrary.Canvas - 13)) <= 1,
                    $"drag pose does not share the desktop baseline: {frame.Pose}");
                if (previous is { } from)
                {
                    var common = mask.Pixels.Zip(from.Pixels).Count(pair => pair.First && pair.Second);
                    var overlap = 2d * common / (mask.Ink + from.Ink);
                    if (frame.Pose != idle && previousPose != idle) lowestOverlap = Math.Min(lowestOverlap, overlap);
                    else if (frame.Pose != previousPose)
                        Console.WriteLine($"      drag transition {previousPose} => {frame.Pose}: silhouette overlap {overlap:P1}");
                }
                previous = mask;
                previousPose = frame.Pose;
                var name = $"frame-{count++:D2}.png";
                bitmap.Save(Path.Combine(directory, name), ImageFormat.Png);
                frames.Add($"file '{name}'");
                frames.Add("duration " + (frame.Milliseconds / 1000d).ToString("0.000", CultureInfo.InvariantCulture));
            }
            Assert(lowestOverlap >= 0.80, $"large adjacent silhouette jump in left={left} drag: {lowestOverlap:F3}");
            Console.WriteLine($"PASS: drag left={left}, common baseline; minimum overlap between lifted frames {lowestOverlap:P1}");
        }
        frames.Add($"file 'frame-{count - 1:D2}.png'");
        File.WriteAllLines(Path.Combine(directory, "frames.ffconcat"), frames);
    }

    private static (bool[] Pixels, int Ground, int Ink) ReadSilhouette(Bitmap image)
    {
        var imageData = image.LockBits(new Rectangle(Point.Empty, image.Size), ImageLockMode.ReadOnly,
            PixelFormat.Format32bppPArgb);
        try
        {
            var row = new byte[image.Width * 4];
            var pixels = new bool[image.Width * image.Height];
            var ground = 0;
            var count = 0;
            for (var y = 0; y < image.Height; y++)
            {
                Marshal.Copy(IntPtr.Add(imageData.Scan0, y * imageData.Stride), row, 0, row.Length);
                for (var x = 0; x < image.Width; x++)
                {
                    if (row[x * 4 + 3] < 30) continue;
                    pixels[y * image.Width + x] = true;
                    count++;
                    ground = y;
                }
            }
            return (pixels, ground, count);
        }
        finally { image.UnlockBits(imageData); }
    }
}
