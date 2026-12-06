using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace Tuanzi;

internal sealed partial class SpriteLibrary
{
    private sealed record MealFrame(string Body, Bitmap Dish, Rectangle DishBounds, Point[]? RemoveOriginalFood = null);

    // Coordinates are on the same 244-pixel canvas used to render the original sprites.
    private static readonly Point[] LoweredMilkBowl =
        [new(191, 217), new(192, 212), new(196, 209), new(202, 213), new(211, 211),
            new(220, 209), new(225, 204), new(244, 202), new(244, 244), new(190, 244)];
    private static readonly Point[] LappingMilkBowl =
        [new(188, 218), new(190, 212), new(194, 209), new(199, 211), new(203, 216),
            new(212, 217), new(218, 216), new(218, 212), new(215, 208), new(222, 206), new(244, 202),
            new(244, 244), new(187, 244)];
    private static readonly Point[] ChickenCrumb =
        [new(203, 148), new(214, 147), new(220, 148), new(226, 144),
            new(232, 160), new(207, 160), new(208, 155)];

    private readonly Dictionary<string, MealFrame> _festivalFrames = new(StringComparer.Ordinal);
    private readonly List<Bitmap> _festivalDishes = [];

    private void LoadFestivalMeals()
    {
        using var firstStream = Open("Tuanzi.festival-food-1.png");
        using var secondStream = Open("Tuanzi.festival-food-2.png");
        using var first = new Bitmap(firstStream);
        using var second = new Bitmap(secondStream);

        // Each source rectangle selects the dish in its cell, below and beside the old portrait.
        LoadMeal(first, 0, "zongzi", new(271, 267, 92, 68), new(254, 284, 95, 51), new(245, 300, 100, 35));
        LoadMeal(first, 1, "jiaozi", new(265, 263, 101, 57), new(256, 263, 100, 58), new(246, 276, 104, 45));
        LoadMeal(first, 2, "tangyuan", new(270, 258, 88, 60), null, new(248, 264, 92, 58), lapping: true);
        LoadMeal(second, 0, "qingtuan", new(275, 273, 86, 62), new(257, 276, 84, 58), new(248, 290, 93, 44));
        LoadMeal(second, 1, "mooncake", new(265, 255, 97, 65), new(257, 256, 86, 65), new(251, 272, 92, 49));
        LoadMeal(second, 2, "egg", new(270, 266, 86, 54), null, new(249, 275, 92, 45));
    }

    private void LoadMeal(Bitmap atlas, int row, string item, Rectangle fullArea, Rectangle? partlyEatenArea,
        Rectangle emptyArea, bool lapping = false)
    {
        var full = ReadDish(atlas, row, 0, fullArea);
        var empty = ReadDish(atlas, row, 3, emptyArea);
        var partlyEaten = partlyEatenArea is { } region ? ReadDish(atlas, row, 2, region) : empty;

        AddMealFrame(item + "_ready", "sit", full);
        if (lapping)
        {
            AddMealFrame(item + "_lap", "goat_milk_lower", full, LoweredMilkBowl);
            AddMealFrame(item + "_lick", "goat_milk_lap", full, LappingMilkBowl);
        }
        else
        {
            AddMealFrame(item + "_bite", "goat_milk_lower", full, LoweredMilkBowl);
            AddMealFrame(item + "_chew", "chicken_chew", partlyEaten, ChickenCrumb);
        }
        AddMealFrame(item + "_done", "chicken_done", empty);
    }

    private Bitmap ReadDish(Bitmap atlas, int row, int column, Rectangle area)
    {
        area.Offset(column * atlas.Width / 4, row * atlas.Height / 3);
        using var source = atlas.Clone(area, PixelFormat.Format32bppArgb);
        var dish = Crop(source, out _, 48);
        _festivalDishes.Add(dish);
        return dish;
    }

    private void AddMealFrame(string pose, string body, Bitmap dish, Point[]? removeOriginalFood = null)
    {
        const int width = 47;
        const int bottom = Canvas - 12;
        var height = (int)Math.Round(width * dish.Height / (float)dish.Width);
        _festivalFrames.Add(pose, new(body, dish, new Rectangle(191, bottom - height, width, height), removeOriginalFood));
    }

    private static Rectangle ScaleBounds(Rectangle bounds, int size)
    {
        var zoom = size / 100f;
        return Rectangle.Round(new RectangleF(bounds.X * zoom, bounds.Y * zoom, bounds.Width * zoom, bounds.Height * zoom));
    }

    private static void DrawFestivalDish(Graphics graphics, MealFrame meal, int size)
    {
        graphics.DrawImage(meal.Dish, ScaleBounds(meal.DishBounds, size));
        if (meal.RemoveOriginalFood is not { } mask) return;

        var zoom = size / 100f;
        using var path = new GraphicsPath();
        path.AddPolygon(mask.Select(point => new PointF(point.X * zoom, point.Y * zoom)).ToArray());
        graphics.SetClip(path, CombineMode.Exclude);
    }
}
