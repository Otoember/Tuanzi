using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Tuanzi;

internal enum ItemKind { Food, Toy }
internal enum ToyShape { Ball, Disc, Rope }
internal enum Metric { Pet, Feed, Play, Explore, Buy, Head, Muzzle, Back, Chest, Paws, Rest, Travel, HangoutHours, BondLevel, Sleep }

internal sealed record Effect(int Coins, int Affection, int Joy, int Energy);
internal sealed record Balance(int StartingCoins, int MaxCoins, int MaxMeter, int PetCooldownSeconds,
    int PlayCooldownSeconds, int RestCooldownSeconds, Effect Pet, Effect Play, Effect Rest, int MinimumPlayEnergy,
    int ExploreEnergyCost, int ExploreAffection, int ExploreJoy, int DefaultJoy, int DefaultEnergy,
    int TiredEnergy, int QuietJoy, int CheerfulJoy, int DiaryLimit, int MemoLimit);
internal sealed record ToyAppearance([property: JsonRequired] ToyShape Shape, string Color);
internal sealed record Item(string Id, string Name, string Description, ItemKind Kind, int Price, int MaxQuantity,
    Effect? Effect, string? FeedAnimation, ToyAppearance? Appearance = null, string? Illustration = null, bool GiftOnly = false);
internal sealed record PromoCode(string Code, int Coins = 0, string? ItemId = null, int Quantity = 0, bool Wallpapers = false);
internal enum OutingAction { Walk, Sniff, Rest, Listen, Stretch, Hop, Sit, Play }
internal sealed record OutingScene(int Artwork, OutingAction Action, float Ground = .82f, float Light = 1f);
internal sealed record Place(string Id, string Name, string Description, string Accent, int RequiredAffection,
    int RewardCoins, int CooldownSeconds, int EventChancePercent, string[] Events, OutingScene? Scene = null);
internal sealed record EventChoice(string Id, string Label, string Result, Effect Effect, bool CountsAsRest = false,
    int? Illustration = null, OutingAction? Action = null);
internal sealed record Encounter(string Id, string Title, string Description, int Weight, EventChoice[] Choices);
internal sealed record Achievement(string Id, string Name, string Description, Metric Metric, int Target, int RewardCoins,
    string Group = "陪伴", bool Hidden = false, int? LegacyTarget = null, int? Illustration = null);
internal sealed record CareRules(int BondHours = 500, int BondSecondsPerEffect = 45, int CoinIntervalSeconds = 3600,
    int IntervalCoins = 5, int InactivitySeconds = 3600, int AwakeDrainSeconds = 3600, int MinimumSleepSeconds = 1800,
    int SleepRecoverySeconds = 30)
{
    [JsonIgnore] public long FullBondSeconds => BondHours * 3600L;
}
internal sealed class Catalog
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) }
    };

    public required int SchemaVersion { get; init; }
    public required string Revision { get; init; }
    public required string HomeId { get; init; }
    public required BehaviorOptions Behavior { get; init; }
    public required Balance Balance { get; init; }
    public CareRules Care { get; init; } = new();
    public required Item[] Items { get; init; }
    public required Place[] Places { get; init; }
    public required Encounter[] Events { get; init; }
    public required Achievement[] Achievements { get; init; }
    public required Festival[] Festivals { get; init; }
    public PromoCode[] PromoCodes { get; init; } = [];

    public PromoCode? FindPromoCode(string code) => PromoCodes.FirstOrDefault(entry =>
        string.Equals(entry.Code, code.Trim(), StringComparison.OrdinalIgnoreCase));

    public static Catalog Load(Stream stream)
    {
        var catalog = JsonSerializer.Deserialize<Catalog>(stream, Json)
            ?? throw new InvalidDataException("内容目录为空。");
        catalog.Validate();
        return catalog;
    }

    public static Catalog LoadBuiltIn()
    {
        using var source = Assembly.GetExecutingAssembly().GetManifestResourceStream("Tuanzi.catalog.json")
            ?? throw new InvalidDataException("内容目录缺失。");
        return Load(source);
    }

    private void Validate()
    {
        var balance = Balance;
        Check(SchemaVersion == 1 && !string.IsNullOrWhiteSpace(Revision), "版本");
        Check(Care is { BondHours: > 0 and <= 10000, BondSecondsPerEffect: >= 0 and <= 3600,
            CoinIntervalSeconds: >= 60, IntervalCoins: > 0 and <= 1000, InactivitySeconds: >= 60,
            AwakeDrainSeconds: >= 60, MinimumSleepSeconds: >= 1800 and <= 86400, SleepRecoverySeconds: > 0 and <= 600 }, "挂机与睡眠");
        if (Items is null || Places is null || Events is null || Achievements is null || Festivals is null || PromoCodes is null
            || Items.Any(x => x is null) || Places.Any(x => x is null) || Events.Any(x => x is null)
            || Achievements.Any(x => x is null) || Festivals.Any(x => x is null) || PromoCodes.Any(x => x is null))
            throw new InvalidDataException("内容目录缺少有效的定义列表。");
        Check(balance is not null && balance.MaxMeter is > 0 and <= 1000 && balance.MaxCoins is > 0 and <= 10000000
            && balance.StartingCoins >= 0 && balance.StartingCoins <= balance.MaxCoins
            && balance.DefaultJoy >= 0 && balance.DefaultJoy <= balance.MaxMeter
            && balance.DefaultEnergy >= 0 && balance.DefaultEnergy <= balance.MaxMeter
            && balance.MinimumPlayEnergy > 0 && balance.MinimumPlayEnergy <= balance.MaxMeter
            && balance.ExploreEnergyCost > 0 && balance.ExploreEnergyCost <= balance.MaxMeter
            && balance.ExploreAffection >= 0 && balance.ExploreAffection <= balance.MaxMeter
            && balance.ExploreJoy >= 0 && balance.ExploreJoy <= balance.MaxMeter
            && balance.TiredEnergy >= 0 && balance.TiredEnergy <= balance.MaxMeter
            && balance.QuietJoy >= 0 && balance.QuietJoy < balance.CheerfulJoy && balance.CheerfulJoy <= balance.MaxMeter
            && balance.DiaryLimit is > 0 and <= 5000 && balance.MemoLimit is > 0 and <= 500
            && balance.PetCooldownSeconds > 0 && balance.PlayCooldownSeconds > 0 && balance.RestCooldownSeconds > 0
            && ValidEffect(balance.Pet)
            && ValidEffect(balance.Play) && ValidEffect(balance.Rest), "养成规则");
        Check(Behavior is { RepeatSeconds: >= 1 and <= 30, Clicks: not null, Idle: not null }
            && Behavior.Clicks.All(zone => zone is not null && zone.Options is { Length: > 0 }
                && zone.Options.All(option => option is not null && HasText(option.Text))
                && zone.Options.Select(option => option.Text).Distinct(StringComparer.Ordinal).Count() == zone.Options.Length)
            && Behavior.Clicks.Select(zone => zone.Zone).Order().SequenceEqual(Enum.GetValues<PetZone>())
            && Behavior.Idle.Any(option => option?.Mood is null)
            && Behavior.Idle.All(option => option is not null && option.Weight is > 0 and <= 1000)
            && Behavior.Idle.Length <= 100, "动作与待机行为");
        CheckIds(Items.Select(x => x.Id), "物品");
        CheckIds(Places.Select(x => x.Id), "地点");
        CheckIds(Events.Select(x => x.Id), "事件");
        CheckIds(Achievements.Select(x => x.Id), "成就");
        CheckIds(Festivals.Select(x => x.Id), "活动");
        Check(Places.Any(x => x.Id == HomeId && x.RequiredAffection == 0), "初始地点");
        foreach (var item in Items)
            Check(HasText(item.Name, item.Description) && (item.GiftOnly ? item.Price == 0 && item.Illustration is not null : item.Price > 0)
                && item.MaxQuantity is > 0 and <= 999
                && (item.Kind == ItemKind.Food || item.MaxQuantity == 1)
                && (item.FeedAnimation is null || item.Kind == ItemKind.Food && MotionPlan.HasFeedAnimation(item.FeedAnimation))
                && (item.Appearance is null || item.Kind == ItemKind.Toy && ValidColor(item.Appearance.Color))
                && (item.Illustration is null || MarketArtwork.Contains(item.Illustration))
                && ValidEffect(item.Effect), item.Id);
        foreach (var place in Places)
            Check(HasText(place.Name, place.Description) && ValidColor(place.Accent) && place.RequiredAffection >= 0
                && place.RequiredAffection <= Balance.MaxMeter && place.RewardCoins is >= 0 and <= 10000
                && place.CooldownSeconds > 0 && place.EventChancePercent is >= 0 and <= 100
                && (place.Scene is null || place.Scene is { Artwork: >= 1 and <= OutingArtwork.SceneCount,
                    Ground: >= .65f and <= .92f, Light: >= .60f and <= 1f })
                && place.Events is not null
                && place.Events.Distinct().Count() == place.Events.Length
                && place.Events.All(id => Events.Any(x => x.Id == id)), place.Id);
        foreach (var entry in Events)
        {
            Check(HasText(entry.Title, entry.Description) && entry.Weight is > 0 and <= 100000
                && entry.Choices is { Length: > 0 } && entry.Choices.All(x => x is not null), entry.Id);
            CheckIds(entry.Choices.Select(x => x.Id), entry.Id);
            foreach (var choice in entry.Choices)
                Check(HasText(choice.Label, choice.Result) && ValidEffect(choice.Effect)
                    && choice.Illustration is null or (>= 1 and <= OutingArtwork.OptionCount), entry.Id + "/" + choice.Id);
        }
        foreach (var achievement in Achievements)
            Check(HasText(achievement.Name, achievement.Description, achievement.Group) && achievement.Target > 0
                && achievement.RewardCoins is > 0 and <= 10000
                && achievement.Illustration is null or (>= 1 and <= AchievementArtwork.TileCount), achievement.Id);
        foreach (var festival in Festivals)
            Check(HasText(festival.Name) && festival.ValidSchedule && festival.Quantity > 0
                && Items.Any(item => item.Id == festival.ItemId && item.Illustration is not null && festival.Quantity <= item.MaxQuantity), festival.Id);
        var seenCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var promo in PromoCodes)
        {
            Check(HasText(promo.Code) && promo.Code.Trim() == promo.Code
                && promo.Code.Length <= 64 && seenCodes.Add(promo.Code), "兑换码");
            Check(promo.ItemId is { } id
                ? !promo.Wallpapers && promo.Coins == 0 && promo.Quantity > 0
                    && Items.Any(item => item.Id == id && promo.Quantity <= item.MaxQuantity)
                : promo.Quantity == 0 && (promo.Wallpapers ? promo.Coins == 0 : promo.Coins > 0 && promo.Coins <= Balance.MaxCoins), promo.Code);
        }
    }

    private static bool ValidEffect(Effect? x) => x is not null && x.Coins is >= 0 and <= 10000
        && x.Affection is >= -1000 and <= 1000 && x.Joy is >= -1000 and <= 1000 && x.Energy is >= -1000 and <= 1000;

    private static bool HasText(params string[] values) => values.All(value => !string.IsNullOrWhiteSpace(value));
    private static bool ValidColor(string? color) => color is { Length: 7 } && color[0] == '#'
        && color.AsSpan(1).ToString().All(Uri.IsHexDigit);

    private static void CheckIds(IEnumerable<string> ids, string context)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var id in ids)
            Check(!string.IsNullOrWhiteSpace(id) && id.Length <= 48
                && id.All(ch => ch is >= 'a' and <= 'z' or >= '0' and <= '9' or '_') && seen.Add(id), context);
    }

    private static void Check(bool value, string context)
    {
        if (!value)
            throw new InvalidDataException($"内容校验失败（{context}）。");
    }
}
