using System.Runtime.InteropServices;

namespace Tuanzi;

internal sealed partial class Dashboard : Form
{
    private const uint RdwAllChildren = 0x0080;
    private const uint RdwUpdateNow = 0x0100;

    [DllImport("user32.dll")]
    private static extern bool RedrawWindow(IntPtr hWnd, IntPtr lprcUpdate, IntPtr hrgnUpdate, uint flags);

    private enum Page { Market, Explore, Rewards, Diary, Settings }

    private sealed class PageView(Panel viewport, TableLayoutPanel content)
    {
        public Panel Viewport { get; } = viewport;
        public TableLayoutPanel Content { get; set; } = content;
        public PetSave? State { get; set; }
        public DateTime DiaryDate { get; set; }
    }

    private static readonly Color Paper = Color.FromArgb(246, 243, 234);
    private static readonly Color PanelColor = Color.FromArgb(255, 253, 247);
    private static readonly Color Ink = Color.FromArgb(36, 49, 42);
    private static readonly Color Muted = Color.FromArgb(81, 95, 85);
    private static readonly Color Brand = Color.FromArgb(46, 85, 70);
    private static readonly Color Trophy = Color.FromArgb(226, 177, 99);
    private static readonly Color Line = Color.FromArgb(221, 222, 208);
    private readonly Font TextFont;
    private readonly Font Small;
    private readonly Font Title;
    private readonly Font Heading;
    private readonly Font Bold;
    private readonly float _scale;

    private readonly GameSession _game;
    private readonly Func<Func<Result>, Result> _run;
    private readonly Action<string?> _fetch;
    private readonly Dictionary<(Page Page, bool Inventory), PageView> _views = [];
    private TableLayoutPanel _pages = null!;
    private readonly TableLayoutPanel _header;
    private readonly Label _pageTitle;
    private readonly Label _wallet;
    private readonly Label _petState;
    private readonly Label _status;
    private readonly Dictionary<Page, HomeButton> _tabs = [];
    private readonly Panel _pageHost;
    private Panel _scroll = null!;
    private Page _page;
    private bool _showMoreEntries;
    private TextBox? _memoInput;

    public Dashboard(GameSession game, Func<Func<Result>, Result> run, Action<string?> fetch,
        string? notice, Icon icon, MarketArtwork marketArtwork, SpriteLibrary sprites, Func<Func<Result>, Result> runOuting)
    {
        _game = game;
        _marketArtwork = marketArtwork;
        _run = run;
        _fetch = fetch;
        _sprites = sprites;
        _runOuting = runOuting;
        var screen = Screen.FromPoint(Cursor.Position).WorkingArea;
        _scale = Math.Max(0.80f, Math.Min(DeviceDpi / 96f,
            Math.Min(1.55f, Math.Min(screen.Width / 920f, screen.Height / 720f))));
        TextFont = MakeFont(15);
        Small = MakeFont(14);
        Title = MakeFont(29, FontStyle.Bold);
        Heading = MakeFont(20, FontStyle.Bold);
        Bold = MakeFont(15, FontStyle.Bold);
        _productText = MakeFont(13);
        Text = "团子的小窝";
        Icon = icon;
        AutoScaleMode = AutoScaleMode.None;
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(Px(660), Px(500));
        Size = new Size(Px(970), Px(718));
        Font = TextFont;
        ForeColor = Ink;
        BackColor = Paper;
        DoubleBuffered = true;

        var layout = new HomeLayout
        {
            Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3, Margin = Padding.Empty, BackColor = Paper
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Px(176)));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, Px(77)));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, Px(39)));
        Controls.Add(layout);

        var rail = BuildNavigation(icon);
        layout.Controls.Add(rail, 0, 0);
        layout.SetRowSpan(rail, 3);

        _header = new HomeLayout
        {
            Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(Px(24), 0, Px(24), 0),
            Margin = Padding.Empty, BackColor = Paper
        };
        _header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _pageTitle = new HomeLabel
        {
            Name = "HomePageTitle", Font = Title, ForeColor = Ink, BackColor = Paper,
            Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, UseMnemonic = false, Margin = Padding.Empty
        };
        _header.Controls.Add(_pageTitle, 0, 0);
        var counters = Surface(1, 0, Mint, border: false);
        counters.Anchor = AnchorStyles.Right;
        counters.Margin = Padding.Empty;
        counters.Padding = new Padding(Px(13), Px(6), Px(13), Px(6));
        counters.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        _wallet = TextLabel("", Bold, Brand);
        _wallet.BackColor = Mint;
        _wallet.Margin = new Padding(0, 0, 0, Px(2));
        _petState = TextLabel("", _productText, Muted);
        _petState.BackColor = Mint;
        _petState.Margin = Padding.Empty;
        counters.Controls.Add(_wallet, 0, 0);
        counters.Controls.Add(_petState, 0, 1);
        _header.Controls.Add(counters, 1, 0);
        layout.Controls.Add(_header, 1, 0);

        _pageHost = new CompositedHost { Name = "HomePages", Dock = DockStyle.Fill, Margin = Padding.Empty, BackColor = Paper };
        _pageHost.SizeChanged += (_, _) => CenterPage();
        layout.Controls.Add(_pageHost, 1, 1);
        CenterPage();

        _status = new HomeLabel
        {
            Name = "HomeStatus", Dock = DockStyle.Fill, AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft,
            Font = Small, Padding = new Padding(Px(24), 0, Px(19), 0), BackColor = FooterPaper, ForeColor = Muted,
            Margin = Padding.Empty, Text = notice ?? ""
        };
        layout.Controls.Add(_status, 1, 2);

        Navigate(Page.Market);
    }

    public void RefreshState(string? message = null, bool success = true)
    {
        if (message is not null)
        {
            _status.Text = message;
            _status.ForeColor = success ? Brand : Danger;
            _status.BackColor = success ? Mint : Rose;
            _status.AccessibleName = message;
        }
        RefreshCounters();
        RefreshPage(_views[ViewKey]);
    }

    private (Page Page, bool Inventory) ViewKey => (_page, _page == Page.Market && _showInventory);

    private bool RefreshPage(PageView view)
    {
        var current = _game.State;
        var date = _page == Page.Diary ? DateTime.Today : default;
        var changed = view.State is not { } previous || view.DiaryDate != date
            || (!ReferenceEquals(previous, current) && PageChanged(previous, current));
        if (changed) Rebuild();
        view.State = current;
        view.DiaryDate = date;
        return changed;
    }

    private bool PageChanged(PetSave previous, PetSave current)
    {
        var sleepChanged = (previous.SleepSecondsRemaining > 0) != _game.IsSleeping;
        return _page switch
        {
            Page.Market when _showInventory => sleepChanged || previous.Inventory.Count != current.Inventory.Count
                || previous.Inventory.Any(item => current.Inventory.GetValueOrDefault(item.Key) != item.Value),
            Page.Market => ShopActionsChanged(previous, current),
            Page.Explore => sleepChanged || previous.ActivePlaceId != current.ActivePlaceId
                || previous.PendingEventId != current.PendingEventId
                || (previous.Energy >= _game.Content.Balance.ExploreEnergyCost) != (current.Energy >= _game.Content.Balance.ExploreEnergyCost)
                || _game.Content.Places.Any(place => (previous.Affection >= place.RequiredAffection)
                    != (current.Affection >= place.RequiredAffection)),
            Page.Rewards => previous.UnlockedAchievements.Count != current.UnlockedAchievements.Count
                || previous.UnlockedAchievements.Any(entry => !current.UnlockedAchievements.TryGetValue(entry.Key, out var unlockedAt)
                    || entry.Value != unlockedAt)
                || !previous.ClaimedAchievements.SetEquals(current.ClaimedAchievements)
                || _game.Content.Achievements.Any(entry => !entry.Hidden && !current.UnlockedAchievements.ContainsKey(entry.Id)
                    && entry.Metric != Metric.BondLevel
                    && previous.Progress.GetValueOrDefault(entry.Metric) != current.Progress.GetValueOrDefault(entry.Metric)),
            Page.Diary => !previous.Diary.SequenceEqual(current.Diary),
            _ => false
        };
    }

    private void Navigate(Page page)
    {
        if (_pages is not null && _page == page)
        {
            if (_scroll.AutoScrollPosition != Point.Empty) _scroll.AutoScrollPosition = Point.Empty;
            return;
        }
        _page = page;
        foreach (var (key, tab) in _tabs)
        {
            var selected = key == page;
            tab.BackColor = selected ? RailSelected : Rail;
            tab.ForeColor = selected ? Color.White : RailText;
            tab.HoverFill = selected ? RailSelected : RailHover;
            tab.AccessibleDescription = selected ? "当前页面" : null;
            tab.Invalidate();
        }
        ShowPage();
    }

    private static HomeLayout CreateContentTable(int width, Padding padding)
    {
        var content = new HomeLayout
        {
            Dock = DockStyle.Top, ColumnCount = 1, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Margin = Padding.Empty, Padding = padding, BackColor = Paper,
            GrowStyle = TableLayoutPanelGrowStyle.AddRows, Width = width
        };
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        return content;
    }

    private void ShowPage()
    {
        if (!_views.TryGetValue(ViewKey, out var view))
        {
            var viewport = new HomePanel
            {
                Name = "HomeViewport", Dock = DockStyle.Fill, AutoScroll = true,
                Margin = Padding.Empty, BackColor = Paper, Visible = false, Size = _pageHost.ClientSize
            };
            var side = ContentSidePadding;
            var content = CreateContentTable(viewport.ClientSize.Width, new Padding(side, Px(3), side, Px(14)));
            viewport.Controls.Add(content);
            _views.Add(ViewKey, view = new PageView(viewport, content));
        }

        var previousViewport = _scroll;
        var switchingViewport = previousViewport is not null && !ReferenceEquals(previousViewport, view.Viewport);
        _pageHost.SuspendLayout();
        try
        {
            _scroll = view.Viewport;
            _pages = view.Content;
            var targetBounds = _pageHost.ClientRectangle;
            var sizeChanged = _scroll.Size != targetBounds.Size;
            if (_scroll.Parent is null) _pageHost.Controls.Add(_scroll);
            if (switchingViewport)
                _pageHost.Controls.SetChildIndex(_scroll, _pageHost.Controls.Count - 1);
            if (_scroll.Bounds != targetBounds) _scroll.Bounds = targetBounds;
            if (_pages.Width != _scroll.ClientSize.Width) _pages.Width = _scroll.ClientSize.Width;
            CenterPage();
            var changed = RefreshPage(view);
            _pages = view.Content;
            if (_scroll.AutoScrollPosition != Point.Empty) _scroll.AutoScrollPosition = Point.Empty;
            var needsLayout = changed || !_scroll.IsHandleCreated || sizeChanged;
            if (switchingViewport)
            {
                // Prepare handles and inner layouts behind the currently visible viewport so the handoff has no blank gap.
                ShowWithBatchedLayout(_scroll, needsLayout);
                RefreshCounters();
                _scroll.BringToFront();
                previousViewport!.Hide();
            }
            else
            {
                ShowWithBatchedLayout(_scroll, needsLayout);
                RefreshCounters();
            }
        }
        finally { _pageHost.ResumeLayout(false); }
        FlushPendingPaint();
    }

    private void FlushPendingPaint()
    {
        if (IsHandleCreated && Visible)
            RedrawWindow(Handle, IntPtr.Zero, IntPtr.Zero, RdwUpdateNow | RdwAllChildren);
    }

    private static void ShowWithBatchedLayout(Control page, bool needsLayout)
    {
        var containers = new List<Control> { page };
        for (var index = 0; index < containers.Count; index++)
        {
            var container = containers[index];
            container.SuspendLayout();
            foreach (Control child in container.Controls)
                if (child.HasChildren) containers.Add(child);
        }

        // Showing a WinForms parent propagates visibility to every child, which queues redundant layouts.
        try { page.Show(); }
        finally
        {
            // Complete inner layouts while their parents are still suspended.
            for (var index = containers.Count - 1; index >= 0; index--)
                containers[index].ResumeLayout(needsLayout);
        }
    }

    private void Rebuild()
    {
        var scroll = -_scroll.AutoScrollPosition.Y;
        var restoreMemoFocus = _page == Page.Diary && _memoInput?.Focused == true;
        var swapLiveContent = _scroll.Visible && IsHandleCreated && Visible && _pages.Controls.Count > 0;
        if (swapLiveContent)
        {
            var previousPages = _pages;
            var nextPages = CreateContentTable(_scroll.ClientSize.Width, previousPages.Padding);
            nextPages.Visible = false;
            _pages = nextPages;
            if (_views.TryGetValue(ViewKey, out var activeView)) activeView.Content = nextPages;
            nextPages.SuspendLayout();
            try
            {
                if (_page == Page.Diary && _memoInput?.Parent is { } composer) composer.Controls.Remove(_memoInput);
                if (_outingStage?.Parent == previousPages) previousPages.Controls.Remove(_outingStage);
                PopulateCurrentPage();
            }
            finally { nextPages.ResumeLayout(false); }

            _scroll.SuspendLayout();
            try
            {
                _scroll.Controls.Add(nextPages);
                _scroll.Controls.SetChildIndex(nextPages, _scroll.Controls.Count - 1);
                ShowWithBatchedLayout(nextPages, needsLayout: true);
                nextPages.BringToFront();
                previousPages.Hide();
                _scroll.Controls.Remove(previousPages);
            }
            finally { _scroll.ResumeLayout(true); }
            previousPages.Dispose();
            _scroll.AutoScrollPosition = new Point(0, scroll);
            if (restoreMemoFocus) _memoInput?.Focus();
            FlushPendingPaint();
            return;
        }

        _pages.SuspendLayout();
        try
        {
            if (_page == Page.Diary && _memoInput?.Parent is { } composer) composer.Controls.Remove(_memoInput);
            if (_outingStage?.Parent == _pages) _pages.Controls.Remove(_outingStage);
            while (_pages.Controls.Count > 0) _pages.Controls[0].Dispose();
            _pages.RowStyles.Clear();
            _pages.RowCount = 0;
            PopulateCurrentPage();
        }
        finally { _pages.ResumeLayout(true); }
        _scroll.AutoScrollPosition = new Point(0, scroll);
        if (restoreMemoFocus) _memoInput?.Focus();
    }

    private void PopulateCurrentPage()
    {
        switch (_page)
        {
            case Page.Market: ShowMarket(); break;
            case Page.Explore: ShowExplore(); break;
            case Page.Rewards: ShowRewards(); break;
            case Page.Diary: ShowDiary(); break;
            case Page.Settings: ShowSettings(); break;
        }
    }

    private void RefreshCounters()
    {
        var state = _game.State;
        _pageTitle.Text = _page == Page.Market ? (_showInventory ? "背包" : "商店") : _tabs[_page].Text;
        _wallet.Text = $"金币  {state.Coins:N0}";
        _petState.Text = $"{_game.Mood}  ·  精力 {state.Energy}/{_game.Content.Balance.MaxMeter}";
    }

    private Button ActionButton(string label, Func<Result> action, bool enabled = true)
    {
        var button = MakeButton(label, () => _run(action), primary: true);
        button.Enabled = enabled;
        return button;
    }

    private HomeButton MakeButton(string label, Action? click, bool primary)
    {
        var button = new HomeButton(Px(10))
        {
            Text = label, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, MinimumSize = new Size(0, Px(33)),
            Font = Bold, BackColor = primary ? Brand : PanelColor, ForeColor = primary ? Color.White : Ink,
            FlatStyle = FlatStyle.Flat, Padding = new Padding(Px(10), 1, Px(10), 1), Margin = new Padding(0, 0, 0, Px(5)),
            UseVisualStyleBackColor = false, Cursor = Cursors.Hand
        };
        button.FlatAppearance.BorderSize = 0;
        button.Outline = primary ? Color.Transparent : Line;
        if (click is not null) button.Click += (_, _) => click();
        return button;
    }

    private static Label TextLabel(string text, Font font, Color? color = null) => new HomeLabel
    {
        Text = text, Font = font, ForeColor = color ?? Ink, AutoSize = true, UseMnemonic = false,
        Margin = new Padding(0, 0, 0, 4)
    };

    private Label HeadingLabel(string text)
    {
        var result = TextLabel(text, Heading);
        result.BackColor = Paper;
        result.Margin = new Padding(0, Px(10), 0, Px(8));
        return result;
    }

    private Control Card(string title, string description, Button? action = null)
    {
        var card = Surface(action is null ? 1 : 2, 17);
        card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        card.Controls.Add(TextLabel(title, Bold), 0, 0);
        var text = TextLabel(description, Small, Muted);
        var actionSpace = (action?.Width ?? 0) + (action?.Margin.Horizontal ?? 0);
        text.MaximumSize = new Size(Math.Max(Px(85), ContentBodyWidth - card.Padding.Horizontal - actionSpace), 0);
        card.Controls.Add(text, 0, 1);
        card.SizeChanged += (_, _) =>
        {
            var maxWidth = Math.Max(Px(85), card.ClientSize.Width - card.Padding.Horizontal - ((action?.Width ?? 0) + (action?.Margin.Horizontal ?? 0)));
            if (text.MaximumSize.Width != maxWidth) text.MaximumSize = new Size(maxWidth, 0);
        };
        if (action is not null)
        {
            card.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            action.Anchor = AnchorStyles.Right;
            action.Margin = new Padding(Px(14), 0, 0, 0);
            card.Controls.Add(action, 1, 0);
            card.SetRowSpan(action, 2);
        }
        return card;
    }

    private void Add(Control control)
    {
        if (control is not Button) control.Dock = DockStyle.Top;
        _pages.Controls.Add(control, 0, _pages.RowCount++);
    }

    private int Px(int value) => (int)Math.Round(value * _scale);
    private Font MakeFont(int pixels, FontStyle style = FontStyle.Regular) =>
        new("Microsoft YaHei UI", Px(pixels), style, GraphicsUnit.Pixel);

    protected override void Dispose(bool disposing)
    {
        if (disposing) _memoInput?.Dispose();
        base.Dispose(disposing);
        if (!disposing) return;
        _brandAvatar.Dispose();
        _homeArtwork.Dispose();
        _outingArtwork.Dispose();
        _achievementArtwork.Dispose();
        _journalBody?.Dispose();
        _journalTitle?.Dispose();
        _journalDate?.Dispose();
        _productText.Dispose();
        TextFont.Dispose();
        Small.Dispose();
        Title.Dispose();
        Heading.Dispose();
        Bold.Dispose();
    }
}
