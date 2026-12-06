namespace Tuanzi;

internal sealed partial class Dashboard
{
    private readonly MarketArtwork _marketArtwork;
    private readonly Font _productText;
    private ItemKind? _marketFilter;
    private bool _showInventory;

    private void ShowMarket()
    {
        Add(MarketHero());
        var toolbar = new HomeLayout
        {
            AutoSize = true, ColumnCount = 2, Margin = new Padding(0, 0, 0, Px(12)), BackColor = Paper
        };
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        toolbar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        var views = MarketSwitches("商店与背包视图");
        views.Controls.Add(MarketToggle("商店", "MarketBrowse", !_showInventory, () => SelectMarketView(false)));
        views.Controls.Add(MarketToggle("背包", "MarketInventory", _showInventory, () => SelectMarketView(true)));
        toolbar.Controls.Add(views, 0, 0);

        if (!_showInventory)
        {
            var filters = MarketSwitches("商品分类");
            foreach (var (name, label, kind) in new (string, string, ItemKind?)[]
                { ("MarketAll", "全部", null), ("MarketFood", "零食", ItemKind.Food), ("MarketToy", "玩具", ItemKind.Toy) })
            {
                filters.Controls.Add(MarketToggle(label, name, kind == _marketFilter, () =>
                {
                    if (_marketFilter == kind) return;
                    _marketFilter = kind;
                    ResetMarketScroll(name);
                }));
            }
            toolbar.Controls.Add(filters, 1, 0);
        }
        Add(toolbar);

        var stock = _game.Content.Items.Where(item => _showInventory
                ? _game.State.Inventory.ContainsKey(item.Id)
                : !item.GiftOnly && (_marketFilter is null || item.Kind == _marketFilter))
            .OrderBy(item => item.Kind).ThenBy(item => item.Price).ToArray();
        if (stock.Length > 0)
        {
            Add(new MarketGrid(stock.Select(ProductCard).ToArray(), Px(188), Px(262), Px(12)));
            return;
        }
        if (_showInventory)
            Add(Card("背包还是空的", "买到的零食和玩具会收在这里。", MakeButton("去商店", () => SelectMarketView(false), primary: true)));
        else
            Add(Card("这个分类还没有商品", "可以切换到其他分类看看。"));
    }

    private static FlowLayoutPanel MarketSwitches(string name) => new HomeFlow
    {
        AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = false,
        Margin = Padding.Empty, BackColor = Paper, AccessibleName = name
    };

    private Button MarketToggle(string text, string name, bool current, Action select)
    {
        var button = MakeButton(text, select, primary: false);
        button.Name = name;
        button.AccessibleDescription = current ? "当前选中" : null;
        button.BackColor = current ? Brand : PanelColor;
        button.ForeColor = current ? Color.White : Ink;
        button.Outline = current ? Color.Transparent : Line;
        button.Margin = new Padding(0, 0, Px(5), 0);
        return button;
    }

    private Control MarketHero()
    {
        var heroFill = _showInventory ? Mint : Color.FromArgb(246, 234, 215);
        var card = Surface(2, 9, heroFill, border: false);
        card.AutoSize = false;
        card.Height = Px(135);
        card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48));
        card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52));
        var copy = new HomeLayout
        {
            AutoSize = true, Anchor = AnchorStyles.Left, ColumnCount = 1, Margin = Padding.Empty,
            BackColor = heroFill, Padding = new Padding(Px(13), 0, Px(7), 0)
        };
        var heroTitle = TextLabel(_showInventory ? "团子的随身物品" : "给团子挑点好东西", Heading);
        heroTitle.BackColor = heroFill;
        copy.Controls.Add(heroTitle, 0, 0);
        var hint = _showInventory
            ? $"已收纳 {_game.State.Inventory.Count} 种物品"
            : $"在售 {_game.Content.Items.Count(item => !item.GiftOnly)} 种零食和玩具";
        var heroHint = TextLabel(hint, Small, Muted);
        heroHint.BackColor = heroFill;
        copy.Controls.Add(heroHint, 0, 1);
        card.Controls.Add(copy, 0, 0);
        var backpack = _showInventory;
        var picture = new HomePicture("MarketHeroArt", backpack ? "团子的绿色背包" : "团子趴在木桌上望着你",
            (g, bounds) => _homeArtwork.Draw(g, bounds, backpack))
        { Dock = DockStyle.Fill, Margin = Padding.Empty, BackColor = heroFill };
        card.Controls.Add(picture, 1, 0);
        return card;
    }

    private void SelectMarketView(bool inventory)
    {
        if (_showInventory == inventory) return;
        _showInventory = inventory;
        ShowPage();
        _pages.Controls.Find(inventory ? "MarketInventory" : "MarketBrowse", true).FirstOrDefault()?.Focus();
    }

    private bool ShopActionsChanged(PetSave previous, PetSave current)
    {
        return _game.Content.Items.Any(item =>
        {
            if (item.GiftOnly || (_marketFilter is not null && item.Kind != _marketFilter)) return false;
            var wasOwned = previous.Inventory.GetValueOrDefault(item.Id) >= item.MaxQuantity;
            var owned = current.Inventory.GetValueOrDefault(item.Id) >= item.MaxQuantity;
            return wasOwned != owned || (!owned && (previous.Coins >= item.Price) != (current.Coins >= item.Price));
        });
    }

    private void ResetMarketScroll(string focus)
    {
        _scroll.AutoScrollPosition = Point.Empty;
        Rebuild();
        _pages.Controls.Find(focus, true).FirstOrDefault()?.Focus();
    }

    private Control ProductCard(Item item)
    {
        var card = Surface(1, 10);
        card.AutoSize = false;
        card.Dock = DockStyle.None;
        card.RowCount = 5;
        card.Margin = Padding.Empty;
        card.AccessibleName = item.Name;
        card.Name = "Product_" + item.Id;
        card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        foreach (var height in new[] { 122, 26, 34, 23 }) card.RowStyles.Add(new RowStyle(SizeType.Absolute, Px(height)));
        card.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        if (_marketArtwork.Get(item.Illustration) is { } illustration)
            card.Controls.Add(new ProductPicture(item, illustration) { Dock = DockStyle.Fill, Margin = Padding.Empty }, 0, 0);

        var quantity = _game.State.Inventory.GetValueOrDefault(item.Id);
        var title = _showInventory ? $"{item.Name}  ×{quantity}" : item.Name;
        card.Controls.Add(ProductLine(title, Bold, Ink, ContentAlignment.MiddleLeft), 0, 1);
        var description = ProductLine(item.Description, _productText, Muted, ContentAlignment.TopLeft);
        description.AutoEllipsis = false;
        card.Controls.Add(description, 0, 2);
        card.Controls.Add(ProductLine(MarketEffects(item), _productText, Brand, ContentAlignment.MiddleLeft), 0, 3);
        card.Controls.Add(ProductAction(item, quantity), 0, 4);
        return card;
    }

    private static Label ProductLine(string text, Font font, Color color, ContentAlignment alignment) => new HomeLabel
    {
        Text = text, TextAlign = alignment, Font = font, ForeColor = color, AutoEllipsis = true,
        Dock = DockStyle.Fill, UseMnemonic = false, Margin = Padding.Empty, BackColor = PanelColor
    };

    private Button ProductAction(Item item, int quantity)
    {
        var name = "MarketAction_" + item.Id;
        var owned = quantity >= item.MaxQuantity;
        var caption = owned ? (item.Kind == ItemKind.Toy ? "已拥有" : "已达上限") : $"购买 · {item.Price} 金币";
        var enabled = !owned && _game.State.Coins >= item.Price;
        Action execute = () => _run(() => _game.Buy(item.Id));
        if (_showInventory)
        {
            enabled = !_game.IsSleeping;
            caption = _game.IsSleeping ? "睡醒后可用" : item.Kind == ItemKind.Toy ? "抛出玩具" : "喂给团子";
            execute = item.Kind == ItemKind.Toy ? () => _fetch(item.Id) : () => _run(() => _game.Use(item.Id));
        }
        var action = MakeButton(caption, () =>
        {
            execute();
            if (!Visible) return;
            if (_pages.Controls.Find(name, true).FirstOrDefault() is Button { Enabled: true } next)
                next.Focus();
            else
                _pages.Controls.Find(_showInventory ? "MarketInventory" : "MarketBrowse", true).FirstOrDefault()?.Focus();
        }, primary: true);
        action.Name = name;
        action.AccessibleName = item.Name + "，" + caption;
        action.Enabled = enabled;
        action.Dock = DockStyle.Fill;
        action.AutoSize = false;
        action.Margin = Padding.Empty;
        action.BackColor = enabled ? Brand : FooterPaper;
        action.ForeColor = enabled ? Color.White : Muted;
        return action;
    }

    private static string MarketEffects(Item item)
    {
        var effect = item.Effect!;
        var effects = new[] { ("心情", effect.Joy), ("精力", effect.Energy), ("金币", effect.Coins) }
            .Where(entry => entry.Item2 != 0).Select(entry => $"{entry.Item1} {entry.Item2:+0;-0}");
        var details = string.Join(" · ", effects);
        if (item.Kind != ItemKind.Toy) return details;
        return details.Length == 0 ? "可反复使用" : "加成  " + details;
    }

    private sealed class MarketGrid : HomePanel
    {
        private readonly Control[] _cards;
        private readonly int _minimumWidth;
        private readonly int _cardHeight;
        private readonly int _gap;
        private int _lastWidth;

        public MarketGrid(Control[] cards, int minimumWidth, int cardHeight, int gap)
        {
            _cards = cards;
            _minimumWidth = minimumWidth;
            _cardHeight = cardHeight;
            _gap = gap;
            Name = "MarketGrid";
            Margin = Padding.Empty;
            BackColor = Paper;
            Controls.AddRange(cards);
            ArrangeCards();
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            if (_cards is not null) ArrangeCards();
        }

        private void ArrangeCards()
        {
            var width = ClientSize.Width;
            if (width <= 0 || width == _lastWidth) return;
            _lastWidth = width;
            var columns = Math.Clamp((width + _gap) / (_minimumWidth + _gap), 1, 3);
            var available = width - (columns - 1) * _gap;
            SuspendLayout();
            try
            {
                for (var index = 0; index < _cards.Length; index++)
                {
                    var column = index % columns;
                    var row = index / columns;
                    var left = column * available / columns;
                    var right = (column + 1) * available / columns;
                    _cards[index].SetBounds(left + column * _gap, row * (_cardHeight + _gap), right - left, _cardHeight);
                }
                var rows = (_cards.Length + columns - 1) / columns;
                Height = rows * (_cardHeight + _gap) - _gap;
            }
            finally { ResumeLayout(); }
        }
    }
}
