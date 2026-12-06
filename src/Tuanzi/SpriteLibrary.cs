using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Reflection;
using System.Runtime.InteropServices;

namespace Tuanzi;

internal sealed record Sprite(Bitmap Image, float Scale, float CenterOffset, float BottomOffset = 0);
internal sealed partial class SpriteLibrary : IDisposable
{
    private static readonly string[] Motion =
    [
        "walk_a", "walk_b", "walk_c", "walk_d",
        "stand", "sit_bend", "sit_low", "sit",
        "lie_ready", "lie_bend", "lie_low", "sleep"
    ];
    private static readonly string[] Interactions =
    [
        "paw_ready", "paw_lift", "paw_mid", "paw_up",
        "ball_ready", "ball_lean", "ball_lower", "ball_play"
    ];
    private static readonly string[] DesktopActions =
    [
        "left_a", "left_b", "left_c", "left_d",
        "fetch_down_right", "fetch_down_left",
        "fetch_hold_right", "fetch_hold_left",
        "drag_ready", "drag_lift",
        "drag_hold", "drag_sway"
    ];
    private static readonly string[] LeftDrag =
    [
        "drag_ready_left", "drag_lift_left",
        "drag_hold_left", "drag_sway_left"
    ];
    private static readonly string[] Food =
    [
        "biscuit_ready", "biscuit_bite",
        "biscuit_crunch", "biscuit_done",
        "berry_ready", "berry_bite",
        "berry_lick", "berry_done"
    ];
    private static readonly string[] MarketFood =
    [
        "chicken_ready", "chicken_bite", "chicken_chew", "chicken_done",
        "sweet_potato_ready", "sweet_potato_bite", "sweet_potato_chew", "sweet_potato_done",
        "goat_milk_ready", "goat_milk_lower", "goat_milk_lap", "goat_milk_done"
    ];
    private static readonly string[] TouchLeft =
    [
        "touch_stand_left", "sit_bend_left", "sit_low_left", "sit_left",
        "paw_ready_left", "paw_lift_left", "paw_mid_left", "paw_up_left",
        "lie_ready_left", "lie_bend_left", "lie_lower_left", "lie_low_left"
    ];
    private static readonly string[] ScratchAndRoll =
    [
        "scratch_ready_right", "scratch_up_right", "scratch_contact_right", "scratch_release_right",
        "scratch_ready_left", "scratch_up_left", "scratch_contact_left", "scratch_release_left",
        "roll_ready_right", "roll_in_right", "roll_back_right", "roll_out_right",
        "roll_ready_left", "roll_in_left", "roll_back_left", "roll_out_left"
    ];
    private static readonly string[] StrollTransitions =
    [
        "stroll_front_quarter_right", "stroll_front_right", "stroll_front_left", "stroll_front_quarter_left",
        "stroll_step_left", "stroll_plant_left", "stroll_step_right", "stroll_plant_right"
    ];
    private static readonly string[] StrollGait =
    [
        "stroll_contact_near_right", "stroll_pass_far_right", "stroll_contact_far_right", "stroll_pass_near_right",
        "stroll_contact_near_left", "stroll_pass_far_left", "stroll_contact_far_left", "stroll_pass_near_left"
    ];
    private static readonly string[] IdleRest =
    [
        "yawn_ready_right", "yawn_peak_right", "stretch_ready_right", "stretch_peak_right",
        "yawn_ready_left", "yawn_peak_left", "stretch_ready_left", "stretch_peak_left"
    ];
    private static readonly string[] IdleCurious =
    [
        "sniff_ready_right", "sniff_peak_right", "listen_ready_right", "listen_peak_right",
        "sniff_ready_left", "sniff_peak_left", "listen_ready_left", "listen_peak_left"
    ];
    private readonly Dictionary<string, Sprite> _sprites = new(StringComparer.Ordinal);
    public const int Canvas = 244;

    public SpriteLibrary()
    {
        using var standingSource = Open("Tuanzi.standing.png");
        using var standing = new Bitmap(standingSource);
        var portrait = Crop(standing, out _);
        _sprites.Add("portrait", new Sprite(portrait, 220f / Math.Max(portrait.Width, portrait.Height), 0));

        LoadAtlas("Tuanzi.motion.png", Motion, rows: 3, scale: .72f, offset: 0);
        // The curled drawing can be reached from either direction. Keep the entry direction for waking.
        var sleep = _sprites["sleep"];
        _sprites.Add("sleep_left", sleep with { Image = (Bitmap)sleep.Image.Clone() });
        LoadAtlas("Tuanzi.interactions.png", Interactions, rows: 2, scale: .62f, offset: 9);
        LoadAtlas("Tuanzi.desktop-actions.png", DesktopActions, rows: 3, scale: .72f, offset: 0, boundaries: [0, 330, 655, 1024]);
        LoadAtlas("Tuanzi.drag-left.png", LeftDrag, rows: 1, scale: .42f, offset: 0);
        LoadAtlas("Tuanzi.food.png", Food, rows: 2, scale: .59f, offset: 16);
        // Align the rump across the twelve poses, even when a dish extends the bounding box.
        LoadAtlas("Tuanzi.market-food.png", MarketFood, rows: 3, scale: .64f, offset: 28,
            rowScales: [.64f, .67f, .65f], cutAlpha: 38,
            horizontalOffsets: [-12, 0, 4, 5, -11, -1, 4, 4, -12, -1, 4, 4]);
        LoadFestivalMeals();
        LoadAtlas("Tuanzi.touch-left.png", TouchLeft, rows: 3, scale: .65f, offset: 0, boundaries: [0, 335, 673, 1024], cutAlpha: 28);
        LoadAtlas("Tuanzi.stroll-transitions.png", StrollTransitions, rows: 2, scale: .62f, offset: 0,
            rowScales: [.60f, .65f], cutAlpha: 38);
        LoadAtlas("Tuanzi.stroll-gait.png", StrollGait, rows: 2, scale: .64f, offset: 0, cutAlpha: 38);
        LoadAtlas("Tuanzi.idle-rest.png", IdleRest, rows: 2, scale: .64f, offset: 0, cutAlpha: 38);
        LoadAtlas("Tuanzi.open-gift.png",
            ["gift_ready_right", "gift_paw_right", "gift_open_right", "gift_happy_right",
                "gift_ready_left", "gift_paw_left", "gift_open_left", "gift_happy_left"],
            rows: 3, scale: .60f, offset: 0, cutAlpha: 40,
            horizontalOffsets: [24, 24, 24, 24, -24, -24, -24, -24]);
        // The lowered muzzle extends below the far paw baseline in the deep sniff poses.
        LoadAtlas("Tuanzi.idle-curious.png", IdleCurious, rows: 2, scale: .64f, offset: 0, cutAlpha: 38,
            bottomOffsets: [0, 10, 0, 0, 0, 10, 0, 0]);
        LoadAtlas("Tuanzi.scratch-roll.png", ScratchAndRoll, rows: 4, scale: .67f, offset: 0, boundaries: [0, 270, 530, 767, 1024], rowScales: [.70f, .70f, .63f, .63f], cutAlpha: 36);
        LoadAtlas("Tuanzi.body-reactions.png",
            ["ear_flick_right", "ear_perk_right", "head_rub_ready_right", "head_rub_peak_right",
                "ear_perk_left", "ear_flick_left", "head_rub_ready_left", "head_rub_peak_left"],
            rows: 2, scale: .505f, offset: 0, rowScales: [.505f, .46f], cutAlpha: 38,
            horizontalOffsets: [20, 20, 20, 20, -13, -13, -13, -13]);
        LoadAtlas("Tuanzi.entrance-march.png",
            ["march_0_right", "march_1_right", "march_2_right", "march_3_right",
                "march_4_right", "march_5_right", "march_6_right", "march_7_right",
                "march_0_left", "march_1_left", "march_2_left", "march_3_left",
                "march_4_left", "march_5_left", "march_6_left", "march_7_left"],
            rows: 4, scale: .68f, offset: 0, boundaries: [0, 260, 515, 770, 1024], cutAlpha: 38);
        LoadAtlas("Tuanzi.entrance-steps.png",
            ["entrance_bow_right", "entrance_bow_center", "entrance_bow_left", "entrance_bow_first_turn"],
            rows: 3, scale: .62f, offset: 0, cutAlpha: 36, firstCell: 8);
        foreach (var pose in new[] { "entrance_bow_right", "entrance_bow_center", "entrance_bow_left" })
        {
            var sprite = _sprites[pose];
            sprite.Image.RotateFlip(RotateFlipType.RotateNoneFlipX);
            _sprites[pose] = sprite with { CenterOffset = -sprite.CenterOffset };
        }
        LoadAtlas("Tuanzi.entrance-motion.png",
            ["entrance_bow_turn", "entrance_bow_threequarter", "entrance_bow_side",
                "entrance_crouch", "entrance_push", "entrance_air", "entrance_land"],
            rows: 4, scale: .70f, offset: 0, cutAlpha: 36, firstCell: 9);
        LoadEntranceArt();
    }

    internal Bitmap EntranceScooter => _sprites["entrance_scooter"].Image;

    private void LoadEntranceArt()
    {
        using var source = Open("Tuanzi.entrance.png");
        using var atlas = new Bitmap(source);
        var width = atlas.Width / 2;
        var height = atlas.Height / 2;
        using var rearCell = atlas.Clone(new Rectangle(0, 0, width, height), PixelFormat.Format32bppArgb);
        var rear = Crop(rearCell, out _, 36);
        // In a straight rear view the anatomical left ear is on the viewer's left.
        rear.RotateFlip(RotateFlipType.RotateNoneFlipX);
        _sprites.Add("entrance_rear", new Sprite(rear, .36f, 0));
        using var scooterCell = atlas.Clone(new Rectangle(width, height, width, height), PixelFormat.Format32bppArgb);
        _sprites.Add("entrance_scooter", new Sprite(Crop(scooterCell, out _, 36), 1, 0));
    }

    private void LoadAtlas(string resource, string[] poses, int rows, float scale, float offset,
        int[]? boundaries = null, float[]? rowScales = null, byte cutAlpha = 12, float[]? bottomOffsets = null,
        float[]? horizontalOffsets = null, int firstCell = 0)
    {
        using var atlasSource = Open(resource);
        using var atlas = new Bitmap(atlasSource);
        var width = atlas.Width / 4;
        for (var i = 0; i < poses.Length; i++)
        {
            var cell = firstCell + i;
            var row = cell / 4;
            var top = boundaries?[row] ?? row * atlas.Height / rows;
            var bottom = boundaries?[row + 1] ?? (row + 1) * atlas.Height / rows;
            var region = new Rectangle(cell % 4 * width, top, width, bottom - top);
            using var pose = atlas.Clone(region, PixelFormat.Format32bppArgb);
            var cropped = Crop(pose, out var ink, cutAlpha);
            var zoom = rowScales?[row] ?? scale;
            var centerOffset = (ink.Left + ink.Width / 2f - width / 2f) * zoom + offset + (horizontalOffsets?[i] ?? 0);
            _sprites.Add(poses[i], new Sprite(cropped, zoom, centerOffset, bottomOffsets?[i] ?? 0));
        }
    }

    private static Stream Open(string name) => Assembly.GetExecutingAssembly().GetManifestResourceStream(name)
        ?? throw new InvalidDataException("团子图片缺失。");

    // The generated atlas contains sparse near-transparent pixels in its gutters.
    // Zeroing these prevents an invisible hit target far outside a pose.
    internal static Bitmap Crop(Bitmap source, out Rectangle ink, byte cutAlpha = 12)
    {
        var area = new Rectangle(Point.Empty, source.Size);
        var data = source.LockBits(area, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        var left = source.Width;
        var top = source.Height;
        var right = -1;
        var bottom = -1;
        try
        {
            var row = new byte[source.Width * 4];
            for (var y = 0; y < source.Height; y++)
            {
                var pointer = IntPtr.Add(data.Scan0, data.Stride * y);
                Marshal.Copy(pointer, row, 0, row.Length);
                for (var x = 0; x < source.Width; x++)
                {
                    int alpha = x * 4 + 3;
                    if (row[alpha] <= cutAlpha)
                    {
                        row[alpha] = 0;
                        continue;
                    }
                    left = Math.Min(left, x);
                    top = Math.Min(top, y);
                    right = Math.Max(right, x);
                    bottom = y;
                }
                Marshal.Copy(row, 0, pointer, row.Length);
            }
        }
        finally { source.UnlockBits(data); }

        if (right < left) throw new InvalidDataException("角色动作图为空。");
        ink = Rectangle.FromLTRB(left, top, right + 1, bottom + 1);
        return source.Clone(ink, PixelFormat.Format32bppArgb);
    }

    public Bitmap Render(string pose, int size)
    {
        _festivalFrames.TryGetValue(pose, out var meal);
        var sprite = _sprites[meal?.Body ?? pose];
        var target = SpriteBounds(sprite, size);
        var canvas = (int)Math.Round(Canvas * size / 100f);
        var output = new Bitmap(canvas, canvas, PixelFormat.Format32bppPArgb);
        using (var graphics = Graphics.FromImage(output))
        {
            graphics.Clear(Color.Transparent);
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            if (meal is not null) DrawFestivalDish(graphics, meal, size);
            graphics.DrawImage(sprite.Image, target);
        }
        return output;
    }

    internal Rectangle InkBounds(string pose, int size)
    {
        return _festivalFrames.TryGetValue(pose, out var meal)
            ? Rectangle.Union(SpriteBounds(_sprites[meal.Body], size), ScaleBounds(meal.DishBounds, size))
            : SpriteBounds(_sprites[pose], size);
    }

    private static Rectangle SpriteBounds(Sprite sprite, int size)
    {
        var zoom = size / 100f;
        var canvas = (int)Math.Round(Canvas * zoom);
        var ratio = sprite.Scale * zoom;
        var width = Math.Max(1, (int)Math.Round(sprite.Image.Width * ratio));
        var height = Math.Max(1, (int)Math.Round(sprite.Image.Height * ratio));
        var left = (int)Math.Round((canvas - width) / 2f + sprite.CenterOffset * zoom);
        return new Rectangle(left, canvas - (int)Math.Round((12 - sprite.BottomOffset) * zoom) - height, width, height);
    }

    public void Dispose()
    {
        foreach (var sprite in _sprites.Values) sprite.Image.Dispose();
        foreach (var dish in _festivalDishes) dish.Dispose();
    }
}
