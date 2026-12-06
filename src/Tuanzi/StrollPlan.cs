namespace Tuanzi;

internal readonly record struct StrollSample(double X, string Pose, bool Finished);

internal sealed class StrollPlan
{
    private const double CruiseSpeed = 97;
    private const double RampSeconds = .22;
    private const int TurnFrameMs = 88;
    private const int PlantMs = 125;
    private const double Stride = 54;
    private static readonly string[][] Gait =
    [
        ["stroll_contact_near_right", "stroll_pass_far_right", "stroll_contact_far_right", "stroll_pass_near_right"],
        ["stroll_contact_near_left", "stroll_pass_far_left", "stroll_contact_far_left", "stroll_pass_near_left"]
    ];
    private static readonly string[] ToLeft =
        ["stroll_front_quarter_right", "stroll_front_right", "stroll_front_left", "stroll_front_quarter_left"];

    private readonly double _distance;
    private readonly double _ramp;
    private readonly double _run;
    private readonly double _phaseDistance;
    private readonly double _lead;
    private readonly double _brake;
    private readonly float _scale;

    public StrollPlan(int origin, int destination, float scale, bool initiallyLeft)
    {
        Origin = origin;
        Destination = destination;
        FacesLeft = destination < origin;
        _scale = scale;
        _distance = Math.Abs((double)destination - origin) / scale;
        TurnMilliseconds = initiallyLeft == FacesLeft ? 0 : ToLeft.Length * TurnFrameMs;
        var flatTime = _distance / CruiseSpeed;
        _ramp = Math.Min(RampSeconds, flatTime * .55);
        // Integrated trapezoid: full speed in the middle, smooth ramps at the ends.
        _run = flatTime + _ramp;
        _lead = Math.Min(6, _distance * .16);
        _brake = Math.Min(7, _distance * .24);
        var walkingDistance = _distance - _lead - _brake;
        // End on a contact phase so the final step always has the same support paw.
        var phases = 4 * Math.Max(0, Math.Round((walkingDistance / Stride * 4 - 3) / 4)) + 3;
        _phaseDistance = walkingDistance / phases;
    }

    public int Origin { get; }
    public int Destination { get; }
    public bool FacesLeft { get; }
    public int TurnMilliseconds { get; }
    public double ArriveMilliseconds => TurnMilliseconds + _run * 1000;
    public double FinishMilliseconds => ArriveMilliseconds + PlantMs;
    public string Standing => FacesLeft ? MotionPlan.LeftIdle : MotionPlan.Idle;
    private string Step => FacesLeft ? "stroll_step_left" : "stroll_step_right";
    private string Plant => FacesLeft ? "stroll_plant_left" : "stroll_plant_right";

    internal static string WalkPose(bool left, int phase) => Gait[left ? 1 : 0][phase % 4];
    internal static bool IsWalkPose(string pose) => Gait[0].Contains(pose) || Gait[1].Contains(pose);
    internal static string TurnPose(bool left, double progress)
    {
        var ordinal = Math.Clamp((int)(progress * ToLeft.Length), 0, ToLeft.Length - 1);
        return ToLeft[left ? ordinal : ToLeft.Length - 1 - ordinal];
    }

    public StrollSample Sample(double milliseconds)
    {
        milliseconds = Math.Max(0, milliseconds);
        if (milliseconds < TurnMilliseconds)
            return new(Origin, TurnPose(FacesLeft, milliseconds / TurnMilliseconds), false);
        if (milliseconds >= FinishMilliseconds) return new(Destination, Standing, true);
        if (milliseconds >= ArriveMilliseconds) return new(Destination, Plant, false);
        var time = (milliseconds - TurnMilliseconds) / 1000;
        var along = Math.Clamp(Distance(time), 0, _distance);
        string pose;
        if (along < _lead) pose = Step;
        else if (_distance - along <= _brake) pose = Step;
        else
        {
            // Each gait frame represents one quarter of a stride. Acceleration
            // or a delayed timer changes distance, not the relation of feet to ground.
            var phase = (int)((along - _lead) / _phaseDistance);
            pose = WalkPose(FacesLeft, phase);
        }
        return new(Origin + (FacesLeft ? -1 : 1) * along * _scale, pose, false);
    }

    public MotionFrame[] Halt(string current)
    {
        if (current == Standing) return [];
        if (!IsWalkPose(current) && current != Step && current != Plant)
            return MotionPlan.ReturnToIdle(current);
        return current == Plant ? [new(Standing, 95)] : current == Step
            ? [new(Plant, PlantMs), new(Standing, 95)]
            : [new(Step, 80), new(Plant, PlantMs), new(Standing, 95)];
    }

    private double Distance(double seconds)
    {
        if (seconds < _ramp) return CruiseSpeed * _ramp * RampDistance(seconds / _ramp);
        if (seconds <= _run - _ramp) return CruiseSpeed * (seconds - _ramp / 2);
        return _distance - CruiseSpeed * _ramp * RampDistance((_run - seconds) / _ramp);
    }

    // Integral of 3t² - 2t³; even the change in acceleration eases at endpoints.
    private static double RampDistance(double t) => t * t * t * (1 - .5 * t);
}
