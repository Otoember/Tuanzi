namespace Tuanzi;

internal sealed partial class Dashboard
{
    private readonly OutingArtwork _outingArtwork = new();
    private readonly SpriteLibrary _sprites;
    private readonly Func<Func<Result>, Result> _runOuting;
    private OutingStage? _outingStage;

    private void ShowExplore()
    {
        var place = _game.ActivePlace;
        var accent = ControlPaint.Dark(ColorTranslator.FromHtml(place.Accent), .22f);
        var pending = _game.Pending;
        var energy = _game.Content.Balance.ExploreEnergyCost;
        _outingStage ??= new OutingStage(_outingArtwork, _sprites, Px(14))
        { Height = Px(199), Margin = new Padding(0, 0, 0, Px(8)) };
        _outingStage.ShowPlace(place, _game.IsSleeping);
        Add(_outingStage);

        var details = Surface(2, 13);
        details.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        details.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var title = TextLabel(place.Name, Heading, accent);
        title.Margin = new Padding(0, 0, 0, Px(1));
        details.Controls.Add(title, 0, 0);
        var description = TextLabel(place.Description, Small, Muted);
        details.Controls.Add(description, 0, 1);
        var hasEnergy = _game.State.Energy >= energy;
        var tip = _game.IsSleeping ? "团子睡醒后就可以继续"
            : pending is not null ? "先处理这次的小插曲"
            : hasEnergy ? $"每次探索消耗 {energy} 点精力" : "团子有点累了，休息或吃点零食再出发";
        details.Controls.Add(TextLabel(tip, _productText, accent), 0, 2);
        var canExplore = !_game.IsSleeping && pending is null && hasEnergy;
        var explore = MakeButton("开始探索", () => RunOuting(_game.Explore, place.Scene?.Action ?? OutingAction.Walk), primary: canExplore);
        explore.Enabled = canExplore;
        explore.Anchor = AnchorStyles.Right;
        explore.Margin = new Padding(Px(10), 0, 0, 0);
        details.Controls.Add(explore, 1, 0);
        details.SetRowSpan(explore, 3);
        WrapOutingText(details, description, () => details.Padding.Horizontal + explore.Width + explore.Margin.Horizontal);
        Add(details);

        if (pending is not null)
        {
            Add(HeadingLabel(pending.Title));
            var narration = TextLabel(pending.Description, Small, Muted);
            narration.Margin = new Padding(0, 0, 0, Px(10));
            Add(narration);
            var choices = OutingGrid();
            for (var i = 0; i < pending.Choices.Length; i++)
                choices.Controls.Add(OutingChoice(pending.Choices[i]), i % 2, i / 2);
            Add(choices);
        }

        Add(HeadingLabel("选择目的地"));
        var destinations = OutingGrid();
        var routes = _game.Content.Places.Where(entry => entry.Id != place.Id).ToArray();
        for (var i = 0; i < routes.Length; i++)
            destinations.Controls.Add(OutingDestination(routes[i], pending is not null), i % 2, i / 2);
        Add(destinations);
    }

    private TableLayoutPanel OutingGrid()
    {
        var grid = new HomeLayout
        {
            AutoSize = true, ColumnCount = 2, GrowStyle = TableLayoutPanelGrowStyle.AddRows,
            Margin = Padding.Empty, BackColor = Paper
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        return grid;
    }

    private Control OutingDestination(Place entry, bool pending)
    {
        var unlocked = _game.State.Affection >= entry.RequiredAffection;
        var accent = ColorTranslator.FromHtml(entry.Accent);
        var card = Surface(1, 7);
        card.Dock = DockStyle.Fill;
        card.Margin = new Padding(0, 0, Px(9), Px(9));
        card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        card.Controls.Add(new HomePicture("OutingPlaceArt_" + entry.Id, entry.Name + "场景插画",
            (g, area) => _outingArtwork.DrawScene(g, entry.Scene?.Artwork, area, accent, muted: !unlocked), radius: Px(9))
        {
            Height = Px(75), Margin = Padding.Empty, Dock = DockStyle.Top
        }, 0, 0);
        var outline = new HomeLayout
        {
            AutoSize = true, Dock = DockStyle.Top, ColumnCount = 1, Margin = Padding.Empty,
            BackColor = PanelColor, Padding = new Padding(Px(8), Px(8), Px(6), Px(5))
        };
        outline.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        outline.Controls.Add(TextLabel(entry.Name, Bold, ControlPaint.Dark(accent, .24f)), 0, 0);
        var caption = TextLabel(unlocked ? entry.Description : "多陪团子一段时间后解锁。", _productText, Muted);
        outline.Controls.Add(caption, 0, 1);
        var travel = MakeButton(unlocked ? "前往" : "未解锁", () => RunOuting(() => _game.Travel(entry.Id), OutingAction.Walk),
            primary: unlocked && !pending && !_game.IsSleeping);
        travel.Name = "OutingTravel_" + entry.Id;
        travel.AccessibleName = unlocked ? "前往" + entry.Name : entry.Name + "尚未解锁";
        travel.Enabled = unlocked && !pending && !_game.IsSleeping;
        travel.MinimumSize = new Size(0, Px(28));
        travel.Margin = Padding.Empty;
        outline.Controls.Add(travel, 0, 2);
        WrapOutingText(outline, caption, () => outline.Padding.Horizontal);
        card.Controls.Add(outline, 0, 1);
        return card;
    }

    private Control OutingChoice(EventChoice choice)
    {
        var card = Surface(2, 8);
        card.Dock = DockStyle.Fill;
        card.Margin = new Padding(0, 0, Px(9), Px(9));
        card.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Px(51)));
        card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        card.Controls.Add(new HomePicture("OutingOptionArt_" + choice.Id, choice.Label + "插画", (g, area) =>
        {
            if (choice.Illustration is { } art) _outingArtwork.DrawOption(g, art, area);
            else _outingArtwork.DrawScene(g, null, area, Color.BurlyWood);
        }, radius: Px(8))
        {
            Size = new Size(Px(45), Px(45)), Anchor = AnchorStyles.Left, Margin = Padding.Empty
        }, 0, 0);
        var action = choice.Action ?? (choice.CountsAsRest ? OutingAction.Rest : OutingAction.Sit);
        var button = MakeButton(choice.Label, () => RunOuting(() => _game.Choose(choice.Id), action), primary: false);
        button.Name = "OutingChoice_" + choice.Id;
        button.Enabled = !_game.IsSleeping;
        button.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        button.Margin = Padding.Empty;
        button.Padding = new Padding(Px(4), Px(2), Px(4), Px(2));
        void FitButton() => button.MaximumSize = new Size(Math.Max(Px(55), card.ClientSize.Width - card.Padding.Horizontal - Px(51)), 0);
        card.SizeChanged += (_, _) => FitButton();
        card.Controls.Add(button, 1, 0);
        return card;
    }

    private void WrapOutingText(Control panel, Label text, Func<int> reservedWidth)
    {
        panel.SizeChanged += (_, _) => text.MaximumSize = new Size(Math.Max(Px(80), panel.ClientSize.Width - reservedWidth()), 0);
    }

    private void RunOuting(Func<Result> command, OutingAction action)
    {
        if (!_runOuting(command).Success) return;
        _scroll.AutoScrollPosition = Point.Empty;
        _outingStage?.Play(action);
    }
}
