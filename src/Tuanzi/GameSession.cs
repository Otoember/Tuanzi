using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Nodes;

namespace Tuanzi;

internal sealed record DiaryEntry(DateTimeOffset At, string Text);
internal sealed record Result(bool Success, string Message, string? Pose = null, string[]? Unlocks = null)
{
    public static Result Ok(string text, string? pose = null) => new(true, text, pose);
    public static Result Reject(string text) => new(false, text);
}

internal sealed record PetSave
{
    public const int CurrentVersion = 4;
    [JsonRequired] public int SchemaVersion { get; init; } = CurrentVersion;
    [JsonRequired] public required string ContentRevision { get; init; }
    [JsonRequired] public int Coins { get; set; }
    public int Affection { get; set; }
    public int Joy { get; set; }
    public int Energy { get; set; }
    public long OnlineSeconds { get; set; }
    public long BondSeconds { get; set; }
    public int QuietSeconds { get; set; }
    public int DrainRemainder { get; set; }
    public int SleepSecondsRemaining { get; set; }
    public int RecoveryRemainder { get; set; }
    [JsonRequired] public required string ActivePlaceId { get; set; }
    public string? PendingEventId { get; set; }
    public Dictionary<string, int> Inventory { get; init; } = [];
    public Dictionary<Metric, int> Progress { get; init; } = [];
    public Dictionary<string, DateTimeOffset> Cooldowns { get; init; } = [];
    public Dictionary<string, DateTimeOffset?> UnlockedAchievements { get; init; } = [];
    public HashSet<string> ClaimedAchievements { get; init; } = [];
    public HashSet<string> ClaimedFestivals { get; init; } = [];
    public List<DiaryEntry> Diary { get; init; } = [];

    public PetSave Copy(string revision) => this with
    {
        ContentRevision = revision,
        Inventory = new(Inventory, StringComparer.Ordinal), Progress = new(Progress), Cooldowns = new(Cooldowns, StringComparer.Ordinal),
        UnlockedAchievements = new(UnlockedAchievements, StringComparer.Ordinal),
        ClaimedAchievements = new(ClaimedAchievements, StringComparer.Ordinal), ClaimedFestivals = new(ClaimedFestivals, StringComparer.Ordinal),
        Diary = new(Diary)
    };
}

internal sealed class GameSession
{
    private readonly LocalStore<PetSave> _store;
    private readonly TimeProvider _time;
    private readonly Random _random;
    private static readonly TimeZoneInfo FestivalZone = TimeZoneInfo.FindSystemTimeZoneById("China Standard Time");

    public GameSession(Catalog catalog, string path, TimeProvider? time = null, Random? random = null)
    {
        Content = catalog;
        _time = time ?? TimeProvider.System;
        _random = random ?? Random.Shared;
        _store = new LocalStore<PetSave>(path, PetSave.CurrentVersion, Valid);
        State = _store.Load(Create, Migrate);
        foreach (var entry in EligibleAchievements(State))
            State.UnlockedAchievements.Add(entry.Id, null);
    }

    public Catalog Content { get; }
    public PetSave State { get; private set; }
    public string? Notice => _store.Notice;
    public DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(_time.GetUtcNow(), FestivalZone).DateTime);
    public Encounter? Pending => Content.Events.FirstOrDefault(item => item.Id == State.PendingEventId);
    public Place ActivePlace => Content.Places.FirstOrDefault(item => item.Id == State.ActivePlaceId)
        ?? Content.Places.First(item => item.Id == Content.HomeId);
    public bool IsSleeping => State.SleepSecondsRemaining > 0;
    public string Mood => IsSleeping ? "睡着了" : State.Energy <= Content.Balance.TiredEnergy ? "困倦"
        : State.Joy >= Content.Balance.CheerfulJoy ? "开心"
        : State.Joy <= Content.Balance.QuietJoy ? "想要陪伴" : "放松";

    public int Remaining(string key)
    {
        var seconds = (State.Cooldowns.GetValueOrDefault(key) - _time.GetUtcNow()).TotalSeconds;
        return (int)Math.Ceiling(Math.Clamp(seconds, 0, int.MaxValue));
    }

    public Result Pet() => Interact("pet", Content.Balance.PetCooldownSeconds, Content.Balance.Pet,
        "团子凑过来蹭了蹭你。", "paw", Metric.Pet);
    public Result Touch(PetZone zone, string text)
    {
        var part = zone switch
        {
            PetZone.Head or PetZone.Ears => Metric.Head, PetZone.Muzzle => Metric.Muzzle,
            PetZone.Back or PetZone.Rump => Metric.Back, PetZone.Chest or PetZone.Belly => Metric.Chest,
            PetZone.Paws => Metric.Paws, _ => throw new ArgumentOutOfRangeException(nameof(zone))
        };
        return Interact("pet", Content.Balance.PetCooldownSeconds, Content.Balance.Pet, text, null, Metric.Pet, part: part);
    }

    public Result Play() => PlayWith(toy: null);

    public Result AdvanceOnline(int seconds) => seconds > 0
        ? Commit(next => { PetCare.Advance(next, Content, seconds); return Result.Ok(""); })
        : Result.Ok("");

    public void RecordDrag()
    {
        if (IsSleeping || State.QuietSeconds == 0) return;
        Commit(next => { next.QuietSeconds = 0; return Result.Ok(""); });
    }

    public Result? CheckPlay()
    {
        if (!_store.CanWrite) return Result.Reject(Notice ?? "数据处于只读模式。");
        if (IsSleeping) return Result.Reject("团子正在睡觉恢复精力，睡醒后再玩吧。");
        if (State.Energy < Content.Balance.MinimumPlayEnergy) return Result.Reject("团子累了，先休息一会儿。");
        var seconds = Remaining("play");
        return seconds > 0 ? WaitResult(seconds) : null;
    }

    public Result Buy(string id)
    {
        var item = Content.Items.FirstOrDefault(x => x.Id == id);
        if (item is null || item.GiftOnly) return Result.Reject("这个商品暂时不可购买。");
        if (State.Coins < item.Price) return Result.Reject("金币不足。");
        if (State.Inventory.GetValueOrDefault(id) >= item.MaxQuantity) return Result.Reject("背包里的这件物品已达到上限。");
        return Commit(next =>
        {
            next.Coins -= item.Price;
            next.Inventory[id] = next.Inventory.GetValueOrDefault(id) + 1;
            Count(next, Metric.Buy);
            return Result.Ok($"已买到{item.Name}。");
        });
    }

    public Result Use(string id)
    {
        var item = Content.Items.FirstOrDefault(x => x.Id == id);
        if (item is null || State.Inventory.GetValueOrDefault(id) < 1) return Result.Reject("背包没有这件物品。");
        if (item.Kind == ItemKind.Toy) return PlayWith(item);
        if (IsSleeping) return Result.Reject("团子正在睡觉，醒来后再吃零食吧。");
        return Commit(next =>
        {
            next.QuietSeconds = 0;
            if (--next.Inventory[id] == 0) next.Inventory.Remove(id);
            Apply(next, item.Effect!);
            Count(next, Metric.Feed);
            return Result.Ok($"团子吃掉了{item.Name}。", item.FeedAnimation ?? "sit");
        });
    }

    public Result Travel(string id)
    {
        var place = Content.Places.FirstOrDefault(x => x.Id == id);
        if (place is null) return Result.Reject("暂时找不到这个地点。");
        if (State.Affection < place.RequiredAffection) return Result.Reject("再多陪团子一段时间，就能去这个地方了。");
        if (IsSleeping) return Result.Reject("团子睡醒后就可以出发了。");
        if (Pending is not null) return Result.Reject("先处理探索中的小插曲。");
        if (State.ActivePlaceId == id) return Result.Ok($"团子已经在{place.Name}。");
        return Commit(next =>
        {
            next.QuietSeconds = 0;
            next.ActivePlaceId = id;
            Count(next, Metric.Travel);
            return Result.Ok($"已前往{place.Name}。", "walk");
        });
    }

    public Result Explore()
    {
        var place = ActivePlace;
        var key = "explore:" + place.Id;
        if (Pending is not null) return Result.Reject("先处理探索中的小插曲。");
        if (IsSleeping) return Result.Reject("团子睡醒后就可以探索了。");
        if (Remaining(key) is var seconds && seconds > 0) return WaitResult(seconds);
        if (State.Energy < Content.Balance.ExploreEnergyCost) return Result.Reject("团子需要先休息或吃点零食。");
        return Commit(next =>
        {
            next.QuietSeconds = 0;
            var balance = Content.Balance;
            Apply(next, new Effect(place.RewardCoins, balance.ExploreAffection, balance.ExploreJoy, -balance.ExploreEnergyCost));
            Count(next, Metric.Explore);
            SetCooldown(next, key, place.CooldownSeconds);
            next.PendingEventId = RollEncounter(place);
            var coins = next.Coins - State.Coins;
            var reward = coins > 0 ? $"在{place.Name}探索，获得 {coins} 金币。" : $"团子在{place.Name}探索了一会儿。";
            AddDiary(next, reward);
            return Result.Ok(reward, "walk");
        });
    }

    public Result Choose(string id)
    {
        var choice = Pending?.Choices.FirstOrDefault(x => x.Id == id);
        if (choice is null) return Result.Reject("这个选择已结束。");
        if (IsSleeping) return Result.Reject("等团子睡醒，再继续处理这件小事吧。");
        return Commit(next =>
        {
            next.QuietSeconds = 0;
            Apply(next, choice.Effect);
            if (choice.CountsAsRest) Count(next, Metric.Rest);
            next.PendingEventId = null;
            AddDiary(next, choice.Result);
            return Result.Ok(choice.Result, "paw");
        });
    }

    public Result ClaimAchievement(string id)
    {
        var entry = Content.Achievements.FirstOrDefault(x => x.Id == id);
        if (entry is null || !State.UnlockedAchievements.ContainsKey(id))
            return Result.Reject("成就目标尚未完成。");
        if (State.ClaimedAchievements.Contains(id)) return Result.Reject("已领取奖励。");
        return Commit(next =>
        {
            next.ClaimedAchievements.Add(id);
            Apply(next, new Effect(entry.RewardCoins, 0, 0, 0));

            return Result.Ok($"已领取「{entry.Name}」奖励。", "paw");
        });
    }

    public Result? DeliverFestivalGifts(DateOnly today)
    {
        if (!_store.CanWrite) return null;
        var due = Content.Festivals.Select(festival => (Festival: festival, Receipt: festival.Receipt(today)))
            .Where(gift => gift.Receipt is { } receipt && !State.ClaimedFestivals.Contains(receipt)).ToArray();
        if (due.Length == 0) return null;
        return Commit(next =>
        {
            var deliveries = new List<string>();
            foreach (var (festival, receipt) in due)
            {
                var item = Content.Items.First(entry => entry.Id == festival.ItemId);
                var held = next.Inventory.GetValueOrDefault(item.Id);
                var delivered = Math.Min(festival.Quantity, item.MaxQuantity - held);
                next.ClaimedFestivals.Add(receipt!);
                if (delivered <= 0) continue;
                next.Inventory[item.Id] = held + delivered;
                var message = $"{festival.Name}礼物已放进背包：{item.Name} ×{delivered}。";
                AddDiary(next, message);
                deliveries.Add(message);
            }
            return Result.Ok(string.Join(" ", deliveries), deliveries.Count > 0 ? MotionPlan.GiftClip : null);
        });
    }

    public Result RedeemCode(string code, string? wallpaperPath = null)
    {
        if (Content.FindPromoCode(code) is not { } promo) return Result.Reject("兑换码不正确。");
        if (promo.Wallpapers)
            return wallpaperPath is null ? Result.Reject("请选择壁纸的保存位置。") : WallpaperPack.Export(wallpaperPath);
        if (promo.ItemId is { } id)
        {
            var item = Content.Items.First(entry => entry.Id == id);
            var held = State.Inventory.GetValueOrDefault(id);
            if (item.Kind == ItemKind.Toy && held > 0) return Result.Reject($"背包里已经有{item.Name}，每种玩具只能领取一个。");
            if (item.MaxQuantity - held < promo.Quantity) return Result.Reject("背包里这件物品的数量已接近上限。");
            return Commit(next =>
            {
                next.Inventory[id] = held + promo.Quantity;
                return Result.Ok($"已兑换 {item.Name} ×{promo.Quantity}，物品已放入背包。", MotionPlan.GiftClip);
            });
        }
        if (Content.Balance.MaxCoins - State.Coins < promo.Coins) return Result.Reject("金币已接近上限。");
        return Commit(next =>
        {
            next.Coins += promo.Coins;
            return Result.Ok($"已兑换 {promo.Coins:N0} 金币。", MotionPlan.GiftClip);
        });
    }

    public Result ResetProgress()
    {
        if (!_store.CanWrite) return Result.Reject(Notice ?? "数据处于只读模式。");
        var next = Create();
        next.ClaimedFestivals.UnionWith(State.ClaimedFestivals);
        return Persist(next, Result.Ok("养成进度已重置，原存档已保留为备份。"), preservePrevious: true);
    }

    public Result SaveMemo(string text)
    {
        text = text.Trim();
        if (text.Length < 1 || text.Length > Content.Balance.MemoLimit)
            return Result.Reject($"日记长度可以是 1–{Content.Balance.MemoLimit} 个字符。");
        return Commit(next =>
        {
            AddDiary(next, text);
            return Result.Ok("这一刻已经记下来了。");
        });
    }

    private Result PlayWith(Item? toy)
    {
        var balance = Content.Balance;
        if (CheckPlay() is { } blocked) return blocked;
        return Interact("play", balance.PlayCooldownSeconds, balance.Play,
            toy is null ? "团子开心地扑向小球。" : $"团子开心地追向{toy.Name}。", "ball", Metric.Play, toy?.Effect);
    }

    private Result Interact(string key, int cooldown, Effect effect, string message, string? pose, Metric? metric = null, Effect? bonus = null, Metric? part = null)
    {
        if (IsSleeping) return Result.Reject("团子正在睡觉恢复精力。");
        if (Remaining(key) is var seconds && seconds > 0) return WaitResult(seconds);
        return Commit(next =>
        {
            next.QuietSeconds = 0;
            Apply(next, effect);
            if (bonus is not null) Apply(next, bonus);
            if (metric is { } value) Count(next, value);
            if (part is { } region) Count(next, region);
            SetCooldown(next, key, cooldown);
            return Result.Ok(message, pose);
        });
    }

    private Result Commit(Func<PetSave, Result> change)
    {
        if (!_store.CanWrite) return Result.Reject(Notice ?? "数据处于只读模式。");
        var next = State.Copy(Content.Revision);
        var result = change(next);
        if (next.Energy == 0 && next.SleepSecondsRemaining == 0)
            PetCare.BeginSleep(next, Content.Care, Content.Balance.MaxMeter);
        next.Affection = (int)(next.BondSeconds * Content.Balance.MaxMeter / Content.Care.FullBondSeconds);
        next.Progress[Metric.HangoutHours] = (int)(next.OnlineSeconds / 3600);
        next.Progress[Metric.BondLevel] = (int)(next.BondSeconds * 100 / Content.Care.FullBondSeconds);
        var achievements = EligibleAchievements(next);
        foreach (var entry in achievements)
        {
            next.UnlockedAchievements.Add(entry.Id, _time.GetUtcNow());
            AddDiary(next, $"解锁成就「{entry.Name}」。");
        }
        return Persist(next, achievements.Length == 0 ? result : result with { Unlocks = achievements.Select(entry => entry.Name).ToArray() });
    }

    private Achievement[] EligibleAchievements(PetSave save) => Content.Achievements.Where(entry =>
        !save.UnlockedAchievements.ContainsKey(entry.Id)
        && save.Progress.GetValueOrDefault(entry.Metric) >= entry.Target).ToArray();

    private Result Persist(PetSave next, Result result, bool preservePrevious = false)
    {
        try { _store.Save(next, preservePrevious); }
        catch (Exception ex) when (LocalStore<PetSave>.IsFileError(ex))
        {
            return Result.Reject("写入本地数据失败，原进度已保留。");
        }
        State = next;
        return result;
    }

    private void Apply(PetSave next, Effect effect)
    {
        var balance = Content.Balance;
        next.Coins = Math.Clamp(next.Coins + effect.Coins, 0, balance.MaxCoins);
        next.BondSeconds = Math.Clamp(next.BondSeconds + (long)effect.Affection * Content.Care.BondSecondsPerEffect,
            0, Content.Care.FullBondSeconds);
        next.Joy = Math.Clamp(next.Joy + effect.Joy, 0, balance.MaxMeter);
        next.Energy = Math.Clamp(next.Energy + effect.Energy, 0, balance.MaxMeter);
    }

    private void AddDiary(PetSave next, string text)
    {
        next.Diary.Add(new DiaryEntry(_time.GetUtcNow(), text));
        var excess = next.Diary.Count - Content.Balance.DiaryLimit;
        if (excess > 0) next.Diary.RemoveRange(0, excess);
    }

    private void SetCooldown(PetSave next, string key, int seconds) => next.Cooldowns[key] = _time.GetUtcNow().AddSeconds(seconds);
    private static Result WaitResult(int seconds) => Result.Reject($"再等 {seconds} 秒就可以继续。");
    private static void Count(PetSave next, Metric metric) => next.Progress[metric] =
        (int)Math.Min((long)next.Progress.GetValueOrDefault(metric) + 1, int.MaxValue);

    private string? RollEncounter(Place place)
    {
        if (place.Events.Length == 0 || _random.Next(100) >= place.EventChancePercent) return null;
        var entries = Content.Events.Where(x => place.Events.Contains(x.Id)).ToArray();
        var roll = _random.NextInt64(entries.Sum(x => (long)x.Weight));
        foreach (var entry in entries)
        {
            if (roll < entry.Weight) return entry.Id;
            roll -= entry.Weight;
        }
        return null;
    }

    private PetSave Create() => new()
    {
        ContentRevision = Content.Revision, Coins = Content.Balance.StartingCoins, ActivePlaceId = Content.HomeId,
        Joy = Content.Balance.DefaultJoy, Energy = Content.Balance.DefaultEnergy
    };

    private PetSave? Migrate(int version, JsonElement data)
    {
        if (version is not (1 or 2 or 3) || JsonNode.Parse(data.GetRawText()) is not JsonObject payload) return null;
        // Read only the current metrics and known content when importing an earlier schema.
        if (payload["progress"] is JsonObject counters)
        {
            var recognized = Enum.GetNames<Metric>().ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var key in counters.Select(pair => pair.Key).Where(key => !recognized.Contains(key)).ToArray())
                counters.Remove(key);
        }
        var legacy = new JsonSerializerOptions(Catalog.Json) { UnmappedMemberHandling = JsonUnmappedMemberHandling.Skip };
        if (payload.Deserialize<PetSave>(legacy) is not { } old || old.Inventory is null || old.Progress is null
            || old.ClaimedAchievements is null || old.UnlockedAchievements is null) return null;
        var known = Content.Items.Select(entry => entry.Id).ToHashSet(StringComparer.Ordinal);
        if (version < 3)
            foreach (var key in old.Inventory.Keys.Where(key => !known.Contains(key)).ToArray()) old.Inventory.Remove(key);
        var defined = Content.Achievements.Select(entry => entry.Id).ToHashSet(StringComparer.Ordinal);
        old.ClaimedAchievements.RemoveWhere(id => !defined.Contains(id));
        foreach (var entry in Content.Achievements)
            if (old.ClaimedAchievements.Contains(entry.Id) || version < 3
                && old.Progress.GetValueOrDefault(entry.Metric) >= (entry.LegacyTarget ?? entry.Target))
                old.UnlockedAchievements.TryAdd(entry.Id, null);
        old.BondSeconds = (old.Affection * Content.Care.FullBondSeconds + Content.Balance.MaxMeter - 1) / Content.Balance.MaxMeter;
        return old with { SchemaVersion = PetSave.CurrentVersion, ContentRevision = Content.Revision };
    }

    private bool Valid(PetSave state) => state.SchemaVersion == PetSave.CurrentVersion
        && !string.IsNullOrWhiteSpace(state.ContentRevision) && !string.IsNullOrWhiteSpace(state.ActivePlaceId)
        && state.Coins >= 0 && state.Coins <= Content.Balance.MaxCoins
        && new[] { state.Affection, state.Joy, state.Energy }.All(x => x >= 0 && x <= Content.Balance.MaxMeter)
        && state.OnlineSeconds is >= 0 and <= int.MaxValue * 3600L
        && state.BondSeconds >= 0 && state.BondSeconds <= Content.Care.FullBondSeconds
        && state.QuietSeconds >= 0 && state.QuietSeconds <= Content.Care.InactivitySeconds
        && state.DrainRemainder >= 0 && state.DrainRemainder < Content.Care.AwakeDrainSeconds
        && state.SleepSecondsRemaining >= 0 && state.SleepSecondsRemaining <= Math.Max(Content.Care.MinimumSleepSeconds,
            Content.Balance.MaxMeter * Content.Care.SleepRecoverySeconds)
        && state.RecoveryRemainder >= 0 && state.RecoveryRemainder < Content.Care.SleepRecoverySeconds
        && state.Inventory is not null && state.Inventory.All(x => !string.IsNullOrWhiteSpace(x.Key) && x.Value is > 0 and <= 999)
        && state.Progress is not null && state.Progress.All(x => x.Value >= 0)
        && state.Cooldowns is not null && state.UnlockedAchievements is not null && state.ClaimedAchievements is not null && state.ClaimedFestivals is not null
        && state.Diary is not null && state.Diary.All(x => x is not null && !string.IsNullOrWhiteSpace(x.Text));
}
