using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Tuanzi;

internal static partial class Checks
{
    [DllImport("user32.dll")] private static extern IntPtr GetAncestor(IntPtr window, uint flags);
    [DllImport("user32.dll")] private static extern IntPtr GetDC(IntPtr window);
    [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr window, IntPtr dc);
    [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr window, int index);
    [DllImport("gdi32.dll")] private static extern bool BitBlt(IntPtr destination, int x, int y, int width, int height,
        IntPtr source, int sourceX, int sourceY, uint operation);

    private static void CheckDiarySwitchPaint(string root)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        using var sprites = new SpriteLibrary();
        using var art = new MarketArtwork();
        var game = new GameSession(Catalog.LoadBuiltIn(), Path.Combine(root, "diary-paint-save.json"));
        Assert(game.RedeemCode("Egg").Success, "seed inventory before switch paint checks");
        for (var index = 0; index < 22; index++)
            Assert(game.SaveMemo($"团子在窗边晒了会儿太阳。第 {index + 1} 条测试日记。").Success, "seed diary history");

        using var dashboard = new Dashboard(game, action => action(), _ => { }, null, SystemIcons.Application, art, sprites, action => action())
        { TopMost = true };
        dashboard.Show();
        dashboard.Activate();
        Pump(170);
        var host = dashboard.Controls.Find("HomePages", true).Single();
        Assert((GetWindowLong(host.Handle, -20) & 0x02000000) != 0, "page host keeps permanent composited style");
        var bounds = host.RectangleToScreen(host.ClientRectangle);
        var area = new Rectangle(bounds.X + bounds.Width / 8, bounds.Y + 36, bounds.Width * 3 / 4, bounds.Height / 5);
        var clientArea = dashboard.RectangleToClient(area);
        var probe = new Point(area.Left + area.Width / 2, area.Top + area.Height / 2);
        Assert(GetAncestor(WindowFromPoint(probe), 2) == dashboard.Handle, "screen sampling is over the test dashboard");
        var paper = host.BackColor.ToArgb();
        var store = ButtonOf(dashboard, "商店与背包");
        var diary = ButtonOf(dashboard, "陪伴日记");
        var gaps = 0;
        var unfinished = 0;
        var blankFrames = 0;
        var multiStepTransitions = 0;
        var samples = 0;

        void SampleTransition(Action trigger, bool checkDiaryEditor, out bool sawNotebookPaper)
        {
            var outgoing = host.Controls.Cast<Control>().Single(view => view.Visible);
            void ObserveExit(object? sender, EventArgs args)
            {
                if (outgoing.Visible) return;
                var incoming = host.Controls.Cast<Control>().SingleOrDefault(view => view.Visible);
                if (incoming is null)
                {
                    gaps++;
                    return;
                }
                Assert((GetWindowLong(incoming.Handle, -20) & 0x02000000) == 0,
                    "individual page viewports do not toggle child compositing");
                if (!checkDiaryEditor) return;
                var notebook = incoming.Controls.Find("DiaryNotebook", true).SingleOrDefault();
                var editor = incoming.Controls.Find("DiaryEntry", true).SingleOrDefault();
                if (notebook is not { Visible: true } || editor is not { IsHandleCreated: true, Visible: true }
                    || !notebook.ClientRectangle.Contains(notebook.RectangleToClient(editor.RectangleToScreen(editor.ClientRectangle))))
                {
                    Console.WriteLine($"Transition: notebook {notebook?.ClientSize}, editor {editor?.Bounds}, created {editor?.IsHandleCreated}");
                    unfinished++;
                }
            }
            outgoing.VisibleChanged += ObserveExit;

            using var stop = new CancellationTokenSource();
            using var ready = new ManualResetEventSlim();
            var localSawPaper = false;
            var transitions = 0;
            var formHandle = dashboard.Handle;
            var capture = Task.Factory.StartNew(() =>
            {
                using var frame = new Bitmap(area.Width, area.Height);
                using var graphics = Graphics.FromImage(frame);
                var previousSignature = 0L;
                var hasSignature = false;
                do
                {
                    CaptureRegion(graphics, formHandle, area, clientArea);
                    samples++;
                    if (frame.GetPixel(frame.Width * 3 / 4, frame.Height / 2).ToArgb() == NotebookSpread.Paper.ToArgb())
                        localSawPaper = true;
                    var matching = 0;
                    long signature = 17;
                    for (var y = 1; y < 8; y++)
                    for (var x = 1; x < 8; x++)
                    {
                        var pixel = frame.GetPixel(x * frame.Width / 8, y * frame.Height / 8).ToArgb();
                        if (pixel == paper) matching++;
                        signature = signature * 31 + pixel;
                    }
                    if (hasSignature && signature != previousSignature) transitions++;
                    previousSignature = signature;
                    hasSignature = true;
                    if (matching >= 46 && ++blankFrames == 1)
                        frame.Save(Path.Combine(root, "blank-frame.png"), ImageFormat.Png);
                    ready.Set();
                } while (!stop.Token.WaitHandle.WaitOne(2));
            }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
            try
            {
                Assert(ready.Wait(TimeSpan.FromSeconds(2)), "surface sampling starts");
                trigger();
                Pump(95);
            }
            finally
            {
                stop.Cancel();
                capture.GetAwaiter().GetResult();
                outgoing.VisibleChanged -= ObserveExit;
            }
            if (transitions > 1) multiStepTransitions++;
            sawNotebookPaper = localSawPaper;
        }

        for (var index = 0; index < 6; index++)
        {
            store.PerformClick();
            Pump(75);
            if (index % 2 == 1)
            {
                Assert(game.SaveMemo("在商店收到一条新日记。").Success, "refresh diary offscreen before returning");
                dashboard.RefreshState();
            }
            SampleTransition(() => diary.PerformClick(), checkDiaryEditor: true, out var sawNotebookPaper);
            var notebook = dashboard.Controls.Find("DiaryNotebook", true).Single();
            Assert(notebook.Visible, "diary is visible after navigation");
            Assert(sawNotebookPaper, "the presented diary is visible in capture");
        }

        foreach (var tab in new[] { "外出探索", "成就", "设置", "商店与背包", "陪伴日记" })
        {
            SampleTransition(() => ButtonOf(dashboard, tab).PerformClick(),
                checkDiaryEditor: tab == "陪伴日记", out _);
        }
        ButtonOf(dashboard, "商店与背包").PerformClick();
        Pump(50);
        SampleTransition(() => ButtonOf(dashboard, "背包").PerformClick(), checkDiaryEditor: false, out _);
        SampleTransition(() => diary.PerformClick(), checkDiaryEditor: true, out var finalDiaryPaper);
        Assert(finalDiaryPaper, "diary remains visible after full page tour");

        var settledBounds = host.RectangleToScreen(host.ClientRectangle);
        var settledClient = dashboard.RectangleToClient(settledBounds);
        using (var settled = new Bitmap(settledBounds.Width, settledBounds.Height))
        using (var graphics = Graphics.FromImage(settled))
        {
            CaptureRegion(graphics, dashboard.Handle, settledBounds, settledClient);
            settled.Save(Path.Combine(root, "diary-settled.png"), ImageFormat.Png);
        }
        Console.WriteLine($"Switch paint: visibility gaps {gaps}, unfinished notebooks {unfinished}, blank frames {blankFrames}/{samples}, multi-step transitions {multiStepTransitions}");
        Assert(gaps == 0, "switching pages always keeps a viewport visible");
        Assert(unfinished == 0, "the notebook and native editor are ready before the previous page is hidden");
        Assert(blankFrames == 0, "the window never presents a blank page during page switches");
        Assert(multiStepTransitions == 0, "each single-page switch presents atomically without intermediate partial frames");
    }

    private static void CaptureRegion(Graphics graphics, IntPtr window, Rectangle screenArea, Rectangle clientArea)
    {
        const uint copySourceAndLayeredWindows = 0x40CC0020;
        const uint sourceCopy = 0x00CC0020;
        var destination = graphics.GetHdc();
        try
        {
            var desktop = GetDC(IntPtr.Zero);
            if (desktop != IntPtr.Zero)
            {
                try
                {
                    if (BitBlt(destination, 0, 0, screenArea.Width, screenArea.Height, desktop,
                            screenArea.X, screenArea.Y, copySourceAndLayeredWindows))
                        return;
                }
                finally { ReleaseDC(IntPtr.Zero, desktop); }
            }

            var windowDc = GetDC(window);
            Assert(windowDc != IntPtr.Zero, "dashboard surface is available for capture");
            try
            {
                Assert(BitBlt(destination, 0, 0, clientArea.Width, clientArea.Height, windowDc,
                    clientArea.X, clientArea.Y, sourceCopy), "window surface capture succeeded");
            }
            finally { ReleaseDC(window, windowDc); }
        }
        finally { graphics.ReleaseHdc(destination); }
    }
}
