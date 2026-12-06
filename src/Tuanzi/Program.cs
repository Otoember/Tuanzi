using System.ComponentModel;
using System.Text.Json;

namespace Tuanzi;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        try
        {
            var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Tuanzi");
            var directoryOption = Array.IndexOf(args, "--data-dir");
            if (directoryOption >= 0)
            {
                if (directoryOption + 1 == args.Length) throw new ArgumentException("缺少数据目录。");
                root = Path.GetFullPath(args[directoryOption + 1]);
            }
            Directory.CreateDirectory(root);
            using var instance = new FileStream(Path.Combine(root, "running.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            var catalog = Catalog.LoadBuiltIn();
            var gameFile = Path.Combine(root, "tuanzi-save.json");
            var quiet = args.Contains("--quiet-start");
            var showWelcome = !quiet && !File.Exists(gameFile);
            EntranceKind? entrance = quiet ? null : EntranceAnimation.Choose(Random.Shared.Next(100));
            using var sprites = new SpriteLibrary();
            using var context = new TuanziContext(new GameSession(catalog, gameFile),
                Path.Combine(root, "desktop-settings.json"), sprites, showWelcome, entrance);
            Application.Run(context);
        }
        catch (IOException ex) when ((ex.HResult & 0xffff) is 32 or 33)
        {
            MessageBox.Show("团子已经在运行。可从任务栏通知区域找到团子的图标。", "团子桌宠",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            Environment.ExitCode = 2;
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or Win32Exception or JsonException or InvalidOperationException
                                   or ArgumentException or UnauthorizedAccessException)
        {
            MessageBox.Show($"团子未能启动或继续运行。\n{ex.Message}", "团子桌宠", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Environment.ExitCode = 1;
        }
    }
}
