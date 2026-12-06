using System.Diagnostics;

namespace Tuanzi;

internal static partial class Checks
{
    private static void CheckDashboardSwitches(string root)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        using var sprites = new SpriteLibrary();
        using var art = new MarketArtwork();
        var game = new GameSession(Catalog.LoadBuiltIn(), Path.Combine(root, "switches-save.json"),
            new ManualClock(DateTimeOffset.UtcNow), new ZeroRandom());
        Assert(game.SaveMemo("切页测试记录").Success, "seed diary");
        Assert(game.RedeemCode("Egg").Success, "seed backpack");
        using var dashboard = new Dashboard(game, action => action(), _ => { }, null, SystemIcons.Application, art, sprites, action => action());
        dashboard.Show();
        Application.DoEvents();
        (string Tab, string? View, string Heading)[] destinations =
        [
            ("商店与背包", "商店", "商店"), ("商店与背包", "背包", "背包"),
            ("外出探索", null, "外出探索"), ("成就", null, "成就"),
            ("陪伴日记", null, "陪伴日记"), ("设置", null, "设置")
        ];
        var title = (Label)dashboard.Controls.Find("HomePageTitle", true).Single();

        TableLayoutPanel Open(int index, out double interaction)
        {
            var (tab, view, heading) = destinations[index];
            var start = Stopwatch.GetTimestamp();
            ButtonOf(dashboard, tab).PerformClick();
            if (view is not null && title.Text != heading) ButtonOf(dashboard, view).PerformClick();
            interaction = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            Application.DoEvents();
            Assert(title.Text == heading, $"show heading for {heading}");
            var viewport = Descendants(dashboard).Single(control => control.Name == "HomeViewport");
            return viewport.Controls.OfType<TableLayoutPanel>().Single();
        }

        var anchors = new Control[destinations.Length];
        for (var i = 0; i < destinations.Length; i++)
        {
            var start = Stopwatch.GetTimestamp();
            anchors[i] = Open(i, out var interaction).Controls[0];
            Console.WriteLine($"Initial {destinations[i].Heading}: {interaction:F1} ms handler / {Stopwatch.GetElapsedTime(start).TotalMilliseconds:F1} ms including paint");
        }

        var samples = new List<(int Page, double Handler, double Total)>();
        var replaced = 0;
        for (var round = 0; round < 6; round++)
        for (var i = 0; i < destinations.Length; i++)
        {
            var start = Stopwatch.GetTimestamp();
            var content = Open(i, out var interaction);
            samples.Add((i, interaction, Stopwatch.GetElapsedTime(start).TotalMilliseconds));
            if (!ReferenceEquals(anchors[i], content.Controls[0])) replaced++;
        }
        foreach (var group in samples.GroupBy(sample => sample.Page))
            Console.WriteLine($"Return {destinations[group.Key].Heading}: {group.Average(sample => sample.Handler):F1} ms handler / {group.Average(sample => sample.Total):F1} ms including paint");
        var elapsed = samples.Select(sample => sample.Total).Order().ToArray();
        Console.WriteLine($"Switches: {samples.Count}; median {elapsed[elapsed.Length / 2]:F1} ms; " +
            $"p95 {elapsed[(int)Math.Ceiling(elapsed.Length * .95) - 1]:F1} ms; rebuilt {replaced}");
        Assert(replaced == 0, "visiting an unchanged page preserves its controls");

        Assert(game.RedeemCode("Egg").Success && game.SaveMemo("在别的页面收到的新记录。").Success,
            "simulate inventory and diary changes while viewing settings");
        dashboard.RefreshState();
        Assert(!anchors[1].IsDisposed && !anchors[4].IsDisposed && !anchors[2].Visible,
            "inactive pages stay suspended until opened");
        Open(1, out _);
        Assert(Descendants(dashboard).OfType<Label>().Any(label => label.Text.EndsWith("×20", StringComparison.Ordinal)),
            "a cached backpack displays the latest quantities on return");
        Open(4, out _);
        Assert(Descendants(dashboard).OfType<Label>().Any(label => label.Text == "在别的页面收到的新记录。"),
            "cached diary displays new history on return");
        var outing = Open(2, out _);
        Assert(ReferenceEquals(anchors[2], outing.Controls[0]) && anchors[2].Visible,
            "the exploration stage is reused and visible again");
        dashboard.Close();
        Assert(anchors.All(anchor => anchor.IsDisposed), "closing the dashboard disposes all cached pages");
    }
}
