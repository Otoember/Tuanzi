namespace Tuanzi;

internal sealed partial class Dashboard
{
    private static readonly Color LedgerTrack = Color.FromArgb(88, 114, 97);
    private readonly AchievementArtwork _achievementArtwork = new();
    private int _achievementFilter;
    private string? _achievementGroup;

    private void ShowRewards()
    {
        var entries = _game.Content.Achievements;
        var state = _game.State;
        var earned = entries.Count(entry => state.UnlockedAchievements.ContainsKey(entry.Id));
        var available = entries.Count(entry => state.UnlockedAchievements.ContainsKey(entry.Id)
            && !state.ClaimedAchievements.Contains(entry.Id));
        Add(AchievementSummary(earned, entries.Length, available));

        bool Revealed(Achievement entry) => !entry.Hidden || state.UnlockedAchievements.ContainsKey(entry.Id);
        var groups = entries.Where(Revealed).Select(entry => entry.Group).Distinct(StringComparer.Ordinal).ToArray();
        var groupIndex = Array.IndexOf(groups, _achievementGroup) + 1;
        var filters = new HomeLayout { AutoSize = true, ColumnCount = 2, Margin = new Padding(0, Px(11), 0, Px(2)), BackColor = Paper };
        filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        filters.Controls.Add(AchievementFilter("AchievementFilter", "按解锁状态筛选",
            ["全部状态", "已解锁", "未解锁", "待领奖"], _achievementFilter, index => _achievementFilter = index), 0, 0);
        filters.Controls.Add(AchievementFilter("AchievementGroup", "按成就分类筛选",
            ["全部分类", .. groups], groupIndex, index => _achievementGroup = index == 0 ? null : groups[index - 1]), 1, 0);
        Add(filters);

        bool Matches(Achievement entry)
        {
            var unlocked = state.UnlockedAchievements.ContainsKey(entry.Id);
            return _achievementFilter switch
            {
                1 => unlocked,
                2 => !unlocked,
                3 => unlocked && !state.ClaimedAchievements.Contains(entry.Id),
                _ => true
            };
        }

        var matching = entries.Where(entry => Matches(entry) &&
            (groupIndex == 0 || entry.Group == _achievementGroup)).ToArray();
        var visible = matching.Where(Revealed).ToArray();
        var secrets = groupIndex == 0 ? matching.Length - visible.Length : 0;
        if (visible.Length == 0 && secrets == 0)
            Add(Card("这里暂时没有成就", "可以切换状态或分类查看其他成就。"));

        foreach (var group in visible.GroupBy(entry => entry.Group))
        {
            var members = entries.Where(entry => entry.Group == group.Key && Revealed(entry)).ToArray();
            var count = members.Count(entry => state.UnlockedAchievements.ContainsKey(entry.Id));
            var grouping = new HomeLayout
            {
                ColumnCount = 2, AutoSize = true, Margin = new Padding(0, Px(9), 0, Px(8)),
                BackColor = Paper, Padding = new Padding(Px(2), 0, Px(3), 0)
            };
            grouping.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            grouping.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            grouping.Controls.Add(TextLabel(group.Key, Heading), 0, 0);
            grouping.Controls.Add(TextLabel($"{count} / {members.Length} 已解锁", _productText, Muted), 1, 0);
            Add(grouping);
            foreach (var entry in group.OrderByDescending(entry => state.UnlockedAchievements.ContainsKey(entry.Id))
                         .ThenBy(entry => state.ClaimedAchievements.Contains(entry.Id)))
                Add(AchievementCard(entry, state));
        }
        if (secrets > 0)
        {
            var secret = AchievementFrame(entry: null, earned: false);
            secret.Controls.Add(TextLabel($"还有 {secrets} 项隐藏成就", Bold), 1, 0);
            secret.Controls.Add(TextLabel("达成后会展示名称和插画。", Small, Muted), 1, 1);
            Add(secret);
        }
    }

    private Control AchievementSummary(int earned, int total, int available)
    {
        var panel = Surface(2, 17, Rail, border: false);
        panel.Margin = Padding.Empty;
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        panel.Controls.Add(TextLabel("收藏进度", Heading, Color.White), 0, 0);
        var percent = total == 0 ? 0 : earned * 100 / total;
        var percentage = TextLabel($"{percent}%", Heading, Trophy);
        percentage.Anchor = AnchorStyles.Right;
        panel.Controls.Add(percentage, 1, 0);
        panel.Controls.Add(TextLabel($"已解锁 {earned} / {total}", Small, RailText), 0, 1);
        if (available > 0)
        {
            var pending = MakeButton($"{available} 项待领奖", () =>
            {
                _achievementFilter = 3;
                _achievementGroup = null;
                _scroll.AutoScrollPosition = Point.Empty;
                Rebuild();
                _pages.Controls.Find("AchievementFilter", true).FirstOrDefault()?.Focus();
            }, primary: false);
            pending.Name = "AchievementPending";
            pending.Font = Small;
            pending.MinimumSize = new Size(0, Px(24));
            pending.Margin = new Padding(0, 0, 0, Px(5));
            pending.Anchor = AnchorStyles.Right;
            pending.BackColor = Color.FromArgb(246, 227, 192);
            pending.Outline = Color.Transparent;
            panel.Controls.Add(pending, 1, 1);
        }
        var meter = Progress(earned, total, "成就完成进度", LedgerTrack);
        panel.Controls.Add(meter, 0, 2);
        panel.SetColumnSpan(meter, 2);
        return panel;
    }

    private ComboBox AchievementFilter(string name, string accessibleName, string[] choices, int index, Action<int> select)
    {
        var filter = new ComboBox
        {
            Name = name, AccessibleName = accessibleName, DropDownStyle = ComboBoxStyle.DropDownList,
            Font = Bold, Dock = DockStyle.Fill, BackColor = PanelColor, ForeColor = Ink,
            FlatStyle = FlatStyle.Flat, Margin = new Padding(0, 0, Px(7), 0)
        };
        filter.Items.AddRange(choices);
        filter.SelectedIndex = index;
        filter.SelectedIndexChanged += (_, _) =>
        {
            select(filter.SelectedIndex);
            _scroll.AutoScrollPosition = Point.Empty;
            Rebuild();
            _pages.Controls.Find(name, true).FirstOrDefault()?.Focus();
        };
        return filter;
    }

    private TableLayoutPanel AchievementFrame(Achievement? entry, bool earned)
    {
        var card = Surface(2, 13, earned ? Color.FromArgb(249, 249, 237) : null);
        card.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Px(79)));
        card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        var picture = new AchievementPicture(_achievementArtwork, entry, earned)
        {
            Size = new Size(Px(67), Px(67)), Anchor = AnchorStyles.Top | AnchorStyles.Left, Margin = Padding.Empty
        };
        card.Controls.Add(picture, 0, 0);
        card.SetRowSpan(picture, 4);
        return card;
    }

    private Control AchievementCard(Achievement entry, PetSave state)
    {
        var earned = state.UnlockedAchievements.TryGetValue(entry.Id, out var at);
        var claimed = state.ClaimedAchievements.Contains(entry.Id);
        var amount = earned ? entry.Target : Math.Min(entry.Target, state.Progress.GetValueOrDefault(entry.Metric));
        var card = AchievementFrame(entry, earned);
        card.Name = "AchievementCard_" + entry.Id;
        card.Controls.Add(TextLabel(entry.Name, Bold, earned ? Brand : Ink), 1, 0);
        var description = TextLabel(entry.Description, Small, Muted);
        description.MaximumSize = new Size(Math.Max(Px(80), ContentBodyWidth - Px(79) - card.Padding.Horizontal), 0);
        card.Controls.Add(description, 1, 1);
        card.SizeChanged += (_, _) =>
        {
            var maxWidth = Math.Max(Px(80), card.ClientSize.Width - Px(79) - card.Padding.Horizontal);
            if (description.MaximumSize.Width != maxWidth) description.MaximumSize = new Size(maxWidth, 0);
        };
        if (!earned && entry.Metric != Metric.BondLevel)
            card.Controls.Add(Progress(amount, entry.Target, entry.Name + "进度", Line), 1, 2);

        var footer = new HomeLayout { AutoSize = true, Dock = DockStyle.Top, ColumnCount = 2, Margin = Padding.Empty, BackColor = card.BackColor };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var status = earned
            ? at is { } stamp ? $"{stamp.ToLocalTime():yyyy-MM-dd} 解锁" : "已达成 · 历史进度"
            : entry.Metric == Metric.BondLevel ? "未解锁" : $"进度 {amount:N0} / {entry.Target:N0}";
        var info = TextLabel(status, Small, earned ? Brand : Muted);
        info.Anchor = AnchorStyles.Left;
        footer.Controls.Add(info, 0, 0);
        if (earned && !claimed)
        {
            var claim = ActionButton($"领取 {entry.RewardCoins:N0} 金币", () => _game.ClaimAchievement(entry.Id));
            claim.Name = "AchievementClaim_" + entry.Id;
            claim.Margin = Padding.Empty;
            footer.Controls.Add(claim, 1, 0);
        }
        else
        {
            var reward = TextLabel(claimed ? "已领奖" : $"奖励 {entry.RewardCoins:N0} 金币", Small, earned ? Brand : Muted);
            reward.Anchor = AnchorStyles.Right;
            footer.Controls.Add(reward, 1, 0);
        }
        card.Controls.Add(footer, 1, 3);
        return card;
    }

    private AchievementMeter Progress(int value, int max, string name, Color track) => new(value, max, Trophy, track)
    {
        AccessibleName = $"{name} {value}/{max}", Height = Px(7),
        Margin = new Padding(0, Px(2), 0, Px(5)), Dock = DockStyle.Top
    };
}
