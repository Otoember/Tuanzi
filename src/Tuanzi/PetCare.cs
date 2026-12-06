namespace Tuanzi;

internal static class PetCare
{
    public static void BeginSleep(PetSave state, CareRules rules, int maxEnergy)
    {
        state.SleepSecondsRemaining = Math.Max(rules.MinimumSleepSeconds, (maxEnergy - state.Energy) * rules.SleepRecoverySeconds);
        state.RecoveryRemainder = 0;
        state.QuietSeconds = 0;
    }

    public static void Advance(PetSave state, Catalog content, int seconds)
    {
        var rules = content.Care;
        var max = content.Balance.MaxMeter;
        var paid = state.OnlineSeconds / rules.CoinIntervalSeconds;
        state.OnlineSeconds = Math.Min(state.OnlineSeconds + seconds, int.MaxValue * 3600L);
        var newPayments = state.OnlineSeconds / rules.CoinIntervalSeconds - paid;
        state.Coins = (int)Math.Min(content.Balance.MaxCoins, state.Coins + newPayments * rules.IntervalCoins);
        state.BondSeconds = Math.Min(rules.FullBondSeconds, state.BondSeconds + seconds);

        while (seconds > 0)
        {
            if (state.SleepSecondsRemaining > 0)
            {
                var asleep = Math.Min(state.SleepSecondsRemaining, seconds);
                state.SleepSecondsRemaining -= asleep;
                seconds -= asleep;
                var recovery = asleep + state.RecoveryRemainder;
                state.Energy = Math.Min(max, state.Energy + recovery / rules.SleepRecoverySeconds);
                state.RecoveryRemainder = recovery % rules.SleepRecoverySeconds;
                if (state.SleepSecondsRemaining == 0)
                {
                    state.RecoveryRemainder = 0;
                    state.Progress[Metric.Sleep] = (int)Math.Min(int.MaxValue, state.Progress.GetValueOrDefault(Metric.Sleep) + 1L);
                }
                continue;
            }

            if (state.Energy == 0 || state.QuietSeconds >= rules.InactivitySeconds)
            {
                BeginSleep(state, rules, max);
                continue;
            }
            var untilEmpty = (long)state.Energy * rules.AwakeDrainSeconds - state.DrainRemainder;
            var awake = (int)Math.Min(seconds, Math.Min(untilEmpty, rules.InactivitySeconds - state.QuietSeconds));
            state.QuietSeconds += awake;
            seconds -= awake;
            var drain = (long)state.DrainRemainder + awake;
            state.Energy -= (int)(drain / rules.AwakeDrainSeconds);
            state.DrainRemainder = (int)(drain % rules.AwakeDrainSeconds);
        }

        if (state.SleepSecondsRemaining == 0 && (state.Energy == 0 || state.QuietSeconds >= rules.InactivitySeconds))
            BeginSleep(state, rules, max);
    }
}
