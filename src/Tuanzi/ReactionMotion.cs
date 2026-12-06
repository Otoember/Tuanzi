namespace Tuanzi;

internal enum PetZone { Head, Muzzle, Back, Chest, Paws, Ears, Rump, Belly }
internal enum PetGesture { Shake, Sit, Lie, Scratch, Roll, Nap, Yawn, Stretch, Sniff, Listen, EarFlick, HeadRub }
internal sealed record ReactionOption(PetGesture Gesture, string Text);
internal sealed record ReactionZone(PetZone Zone, ReactionOption[] Options);
internal sealed record IdleOption(PetGesture Gesture, int Weight, string? Mood = null);
internal sealed record BehaviorOptions(int RepeatSeconds, ReactionZone[] Clicks, IdleOption[] Idle)
{
    public ReactionOption Reaction(PetZone zone, int index)
    {
        var choices = Clicks.Single(entry => entry.Zone == zone).Options;
        return choices[index % choices.Length];
    }
}

internal sealed class ReactionSequence(int seconds)
{
    private PetZone? _last;
    private int _index;
    private long _at;
    public int Next(PetZone zone, long milliseconds)
    {
        _index = _last == zone && milliseconds - _at <= seconds * 1000L ? (_index + 1) % 3000 : 0;
        (_last, _at) = (zone, milliseconds);
        return _index;
    }
}

internal static class ReactionMotion
{
    private sealed record Profile(float HeadStart, float EarBottom, float HeadBottom,
        float NoseStart, float NoseY, float FrontLegStart, float PawTop, float RumpEnd, float BellyTop);

    // Fractions of the visible artwork, expressed with the nose facing right.
    private static readonly Profile Standing = new(.54f, .25f, .54f, .91f, .37f, .60f, .88f, .24f, .73f);
    private static readonly Profile Seated = new(.42f, .24f, .52f, .89f, .33f, .56f, .90f, .27f, .74f);
    private static readonly Profile HeadRaised = Seated with { NoseY = .24f };
    private static readonly Profile Lying = new(.50f, .31f, .69f, .87f, .52f, .64f, .87f, .23f, .72f);

    public static PetZone Zone(Point point, Rectangle ink, string pose)
    {
        var x = (point.X - ink.Left) / (float)Math.Max(1, ink.Width);
        if (MotionPlan.FacesLeft(pose)) x = 1 - x;
        var y = (point.Y - ink.Top) / (float)Math.Max(1, ink.Height);

        if (pose.StartsWith("roll_back_", StringComparison.Ordinal))
        {
            if (x is > .70f and < .85f && y < .32f) return PetZone.Muzzle;
            if (x > .91f) return PetZone.Ears;
            if (x > .73f) return PetZone.Head;
            if (y < .24f || (x is > .54f and < .69f && y < .65f)) return PetZone.Paws;
            if (x < .23f && y > .66f) return PetZone.Rump;
            return PetZone.Belly;
        }

        if (pose is "stroll_front_left" or "stroll_front_right")
        {
            if (y < .22f) return PetZone.Ears;
            if (x is > .38f and < .62f && y is > .36f and < .49f) return PetZone.Muzzle;
            if (y < .53f) return PetZone.Head;
            if (y > .87f) return PetZone.Paws;
            return y > .72f ? PetZone.Belly : PetZone.Chest;
        }

        var profile = ProfileFor(pose);
        if (x >= profile.NoseStart && Math.Abs(y - profile.NoseY) < .09f) return PetZone.Muzzle;
        if (x >= profile.HeadStart && y < profile.EarBottom) return PetZone.Ears;
        if (x >= profile.HeadStart && y < profile.HeadBottom) return PetZone.Head;
        if (x >= profile.FrontLegStart && y > profile.PawTop) return PetZone.Paws;
        if (x < profile.RumpEnd) return PetZone.Rump;
        if (x >= profile.FrontLegStart) return PetZone.Chest;
        if (y > profile.BellyTop) return PetZone.Belly;
        return PetZone.Back;
    }

    private static Profile ProfileFor(string pose)
    {
        if (pose.StartsWith("head_rub_peak_", StringComparison.Ordinal)) return HeadRaised;
        if (pose.StartsWith("lie_low", StringComparison.Ordinal) || pose.StartsWith("lie_lower", StringComparison.Ordinal)
            || pose.StartsWith("roll_", StringComparison.Ordinal)) return Lying;
        if (pose is "sit" or "sit_left" or "sit_low" or "sit_low_left"
            || pose.StartsWith("lie_", StringComparison.Ordinal)
            || pose.StartsWith("paw_", StringComparison.Ordinal)
            || pose.StartsWith("scratch_", StringComparison.Ordinal)
            || pose.StartsWith("ear_", StringComparison.Ordinal)
            || pose.StartsWith("head_rub_", StringComparison.Ordinal)) return Seated;
        return Standing;
    }
}
