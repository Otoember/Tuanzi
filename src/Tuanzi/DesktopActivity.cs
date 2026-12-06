namespace Tuanzi;

internal enum ActivityLevel { Off, Low, Normal, High }

internal sealed record ActivityOption(ActivityLevel Level, string Label, int MinSeconds, int MaxSeconds);

internal static class DesktopActivity
{
    public static readonly ActivityOption[] Options =
    [
        new(ActivityLevel.Off, "关闭自主活动", 0, 0),
        new(ActivityLevel.Low, "安静（100–220 秒）", 100, 220),
        new(ActivityLevel.Normal, "适中（55–115 秒）", 55, 115),
        new(ActivityLevel.High, "活跃（18–45 秒）", 18, 45)
    ];

    public static int? NextDelay(ActivityLevel level, Random random)
    {
        var option = Options.Single(item => item.Level == level);
        return option.MaxSeconds == 0 ? null : random.Next(option.MinSeconds * 1000, option.MaxSeconds * 1000 + 1);
    }

    public static PetGesture ChooseGesture(IdleOption[] options, string mood, Random random, PetGesture? previous = null)
    {
        var eligible = options.Where(option => option.Mood is null || option.Mood == mood).ToArray();
        if (previous is not null && eligible.Any(option => option.Gesture != previous))
            eligible = eligible.Where(option => option.Gesture != previous).ToArray();
        var roll = random.Next(eligible.Sum(option => option.Weight));
        foreach (var option in eligible)
        {
            if (roll < option.Weight) return option.Gesture;
            roll -= option.Weight;
        }
        throw new InvalidOperationException("待机动作配置为空。");
    }

    public static int? WalkDestination(Rectangle pet, Rectangle area, float scale, Random random)
    {
        var leftRoom = Math.Max(0, pet.Left - area.Left);
        var rightRoom = Math.Max(0, area.Right - pet.Right);
        var minimum = (int)Math.Round(95 * scale);
        var maximum = (int)Math.Round(280 * scale);
        if (Math.Max(leftRoom, rightRoom) < Math.Round(24 * scale)) return null;

        var left = leftRoom >= minimum && rightRoom >= minimum
            ? random.Next(2) == 0
            : leftRoom > rightRoom;
        var available = Math.Min(maximum, left ? leftRoom : rightRoom);
        var distance = random.Next(Math.Min(minimum, available), available + 1);
        return pet.Left + (left ? -distance : distance);
    }
}
